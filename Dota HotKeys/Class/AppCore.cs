using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Properties;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Todo lo que vive mientras el programa esta abierto, se vea o no la ventana:
    /// ajustes, atajos, conexion con Dota y aviso en pantalla.
    /// </summary>
    public sealed class AppCore : IDisposable
    {
        private readonly SynchronizationContext _ui;
        private readonly System.Windows.Forms.Timer _timer;
        private readonly OverlayWindow _overlay;
        private GsiServer _gsi;
        private bool _wasConnected;
        private bool _overlayFailed;
        private DateTime _roshanSoundUntil;

        public static AppCore Current { get; private set; }

        public AppSettings Settings { get; private set; }
        public MatchTimings Timings { get; private set; }
        public MatchSession Session { get; private set; }
        public HotkeyManager Hotkeys { get; private set; }
        public Speaker Speaker { get; private set; }
        public MacroRunner Macros { get; private set; }
        /// <summary>Por que no se escucha a Dota; null si todo va bien.</summary>
        public string GsiError { get; private set; }

        /// <summary>Unas cinco veces por segundo.</summary>
        public event Action Ticked;
        /// <summary>Alt+Inicio: mostrar u ocultar la ventana.</summary>
        public event Action WindowToggled;

        public static string AppFolder
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        /// <summary>Crear en el hilo de la ventana.</summary>
        public AppCore()
        {
            Current = this;
            _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

            string notice;
            Settings = AppSettings.Load(AppSettings.DefaultFolder, Path.Combine(AppFolder, "Settings.dat"), out notice);
            if (Settings.Language == "es" || Settings.Language == "en")
                Txt.Spanish = Settings.Language == "es";
            AppLog.Add("Dota HotKeys " + Application.ProductVersion);
            if (notice != null)
                AppLog.Add(notice);

            string timingsError;
            Timings = MatchTimings.Load(Path.Combine(AppFolder, "timings.json"), out timingsError);
            if (timingsError != null)
                AppLog.Add(Txt.Get("timings.json tiene un error (" + timingsError + "): uso los tiempos de fábrica.",
                                   "timings.json has an error (" + timingsError + "): using built-in timings."));
            AppLog.Add(Txt.Get("Tiempos del parche ", "Timings for patch ") + Timings.Patch);

            Stopwatch watch = Stopwatch.StartNew();
            Func<double> now = () => watch.Elapsed.TotalSeconds;
            Session = new MatchSession(Timings, new GameClock(now), now);
            Session.MatchStarted += () => AppLog.Add(Txt.Get("Partida nueva", "New match"));
            Session.KillSeen += (id, clock) => LogKill(id, clock, true);
            ApplyTimerSettings();

            Speaker = new Speaker(Path.Combine(AppFolder, "Sound"));
            Hotkeys = new HotkeyManager();
            Macros = new MacroRunner(Settings, Hotkeys, Path.Combine(AppFolder, "Macros"));
            _overlay = new OverlayWindow(Resources.icon_roshan);
            _overlay.Moved += OverlayMoved;
            BindAppKeys();
            RestartGsi();

            _timer = new System.Windows.Forms.Timer { Interval = 200 };
            _timer.Tick += (s, e) => Tick();
            _timer.Start();
        }

        public void SaveSettings()
        {
            try { Settings.Save(); }
            catch (Exception ex) { AppLog.Error(Txt.Get("guardar ajustes", "saving settings"), ex); }
        }

        /// <summary>Pasa los ajustes de avisos al seguimiento de la partida.</summary>
        public void ApplyTimerSettings()
        {
            Session.Tracker.WarnSeconds = Settings.WarnSeconds;
            Session.Tracker.StackWarnSeconds = Settings.StackWarnSeconds;
            Session.Tracker.Enabled.Clear();
            Session.Tracker.Enabled.UnionWith(Settings.Objectives);
            TurboMode mode = Settings.Turbo == "on" ? TurboMode.On : Settings.Turbo == "off" ? TurboMode.Off : TurboMode.Auto;
            if (mode != Session.Turbo)
                Session.Turbo = mode;
        }

        public void BindAppKeys()
        {
            Bind(AppSettings.WindowKey, () => { Action a = WindowToggled; if (a != null) a(); });
            Bind(AppSettings.RoshanKey, MarkRoshan);
            Bind(AppSettings.TormentorKey, MarkTormentor);
            Bind(AppSettings.OverlayKey, ToggleOverlay);
            Bind(AppSettings.ClockKey, () => Session.StartManual(0));
        }

        private void Bind(string name, Action action)
        {
            string error = Hotkeys.Bind("App." + name, Settings.AppKey(name), action);
            if (error != null)
                AppLog.Add(error);
        }

        // ---- Conexion con Dota ----

        public void RestartGsi()
        {
            if (_gsi != null)
                _gsi.Dispose();
            _gsi = null;
            GsiError = null;
            if (!Settings.GsiEnabled)
                return;
            GsiServer server = new GsiServer(Settings.GsiPort, Settings.GsiToken);
            server.Received += snapshot => _ui.Post(state => { if (_gsi == server) Session.Apply(snapshot); }, null);
            server.Failed += message => AppLog.Add(Txt.Get("Mensaje de Dota ilegible: ", "Unreadable message from Dota: ") + message);
            try
            {
                server.Start();
                _gsi = server;
            }
            catch (Exception ex)
            {
                server.Dispose();
                GsiError = ex.Message;
                AppLog.Add(Txt.Get("No se puede escuchar en el puerto ", "Cannot listen on port ") + Settings.GsiPort + ": " + ex.Message);
            }
        }

        public string DotaFolder
        {
            get { return GsiInstaller.IsDota(Settings.DotaFolder) ? Settings.DotaFolder : GsiInstaller.FindDota(); }
        }

        // ---- Marcas del jugador ----

        public void MarkRoshan()
        {
            if (!Session.Live)
            {
                // Sin partida detectada se cuenta desde ahora, como hacia el aviso antiguo.
                Session.StartRoshanOnly();
                AppLog.Add(Txt.Get("Roshan muerto (sin saber la hora de la partida)", "Roshan killed (match time unknown)"));
                return;
            }
            int clock = Session.Clock.Seconds;
            if (Session.Tracker.RoshanKilled(clock, false))
                LogKill(MatchTracker.Roshan, clock, false);
        }

        public void MarkTormentor()
        {
            if (!Session.Live || Session.RoshanOnly)
                return;
            int clock = Session.Clock.Seconds;
            if (Session.Tracker.TormentorKilled(clock, false))
                LogKill(MatchTracker.Tormentor, clock, false);
        }

        private void LogKill(string id, int clock, bool fromGame)
        {
            string name = ObjectiveTexts.Name(id, Timings);
            AppLog.Add(GameClock.Format(clock) + "  " + Txt.Get(name + " muerto", name + " killed")
                + (fromGame ? Txt.Get(" (lo dijo el juego)", " (from the game)") : Txt.Get(" (con el atajo)", " (hotkey)")));
        }

        // ---- Aviso en pantalla ----

        public bool PlacingOverlay
        {
            get { return _overlay.Moving; }
            set { _overlay.Moving = value; RefreshOverlay(); }
        }

        public void ToggleOverlay()
        {
            Settings.OverlayEnabled = !Settings.OverlayEnabled;
            SaveSettings();
            RefreshOverlay();
        }

        private void OverlayMoved(double x, double y)
        {
            Settings.OverlayX = Math.Max(0, Math.Min(1, x));
            Settings.OverlayY = Math.Max(0, Math.Min(1, y));
            SaveSettings();
            RefreshOverlay();
        }

        private void Tick()
        {
            if (Session.Connected != _wasConnected)
            {
                _wasConnected = Session.Connected;
                AppLog.Add(_wasConnected ? Txt.Get("Dota conectado", "Dota connected")
                                         : Txt.Get("Dota dejó de mandar datos", "Dota stopped sending data"));
            }
            if (Session.Live)
            {
                List<ObjectiveAlert> alerts = Session.Tracker.TakeAlerts(Session.Clock.Seconds);
                if (Session.RoshanOnly)
                    alerts.RemoveAll(a => a.Id != MatchTracker.Roshan);
                if (alerts.Count > 0)
                    Announce(alerts);
            }
            RefreshOverlay();
            Action ticked = Ticked;
            if (ticked != null)
                ticked();
        }

        private void Announce(List<ObjectiveAlert> alerts)
        {
            bool spoken = false;
            foreach (string text in ObjectiveTexts.Alerts(alerts, Timings))
            {
                AppLog.Add(GameClock.Format(Session.Clock.Seconds) + "  " + text);
                spoken = Settings.Voice && Speaker.Say(text);
            }
            if (spoken || !Settings.Sound)
                return;
            // Suspense dura 9 segundos: se queda para Roshan, y lo que sale a menudo suena
            // corto. Solo suena uno a la vez, y el corto no debe cortar el de Roshan.
            if (alerts.Exists(a => a.Id == MatchTracker.Roshan))
            {
                Speaker.Play("Suspense.wav");
                _roshanSoundUntil = DateTime.UtcNow.AddSeconds(8);
            }
            else if (DateTime.UtcNow >= _roshanSoundUntil)
            {
                Speaker.Play("Setting1.wav");
            }
        }

        /// <summary>
        /// Filas que tocan ahora: las que estan a punto de salir y, debajo, las fijas.
        /// El aviso crece hacia arriba, asi que las fijas no se mueven de su sitio.
        /// </summary>
        public List<OverlayRow> BuildRows()
        {
            List<OverlayRow> rows = new List<OverlayRow>();
            int passing = 0;
            foreach (ObjectiveStatus status in Session.Tracker.GetStatuses(Session.Clock.Seconds))
            {
                if (Session.RoshanOnly && status.Id != MatchTracker.Roshan)
                    continue;
                bool always = Settings.AlwaysVisible.Contains(status.Id);
                if (status.Phase == ObjectivePhase.Waiting && !always)
                    continue;
                OverlayRow row = ToRow(status);
                if (Session.RoshanOnly)
                    row.Detail = "";
                row.Passing = !always;
                if (always)
                    rows.Add(row);
                else
                    rows.Insert(passing++, row);
            }
            return rows;
        }

        private OverlayRow ToRow(ObjectiveStatus status)
        {
            return new OverlayRow
            {
                Id = status.Id,
                Title = ObjectiveTexts.Name(status.Id, Timings),
                Detail = ObjectiveTexts.Detail(status, Timings),
                Value = ObjectiveTexts.Value(status),
                Phase = status.Phase
            };
        }

        /// <summary>Filas de muestra para colocar el aviso.</summary>
        private List<OverlayRow> SampleRows()
        {
            return new List<OverlayRow>
            {
                ToRow(new ObjectiveStatus { Id = MatchTracker.Roshan, Phase = ObjectivePhase.Waiting, SecondsLeft = 402, AegisLeft = 222, Top = true }),
                ToRow(new ObjectiveStatus { Id = MatchTracker.Tormentor, Phase = ObjectivePhase.Up, Top = false }),
                ToRow(new ObjectiveStatus { Id = "power", Phase = ObjectivePhase.Soon, SecondsLeft = 24 })
            };
        }

        private void RefreshOverlay()
        {
            if (_overlayFailed)
                return;
            try
            {
                if (_overlay.Moving)
                {
                    Present(SampleRows());
                    return;
                }
                // Se pregunta siempre: asi se recuerda cual es la ventana de Dota.
                bool inFront = _overlay.DotaInFront();
                bool show = Settings.OverlayEnabled && Session.Live && (inFront || !Settings.OverlayOnlyInDota);
                if (show)
                    Present(BuildRows());
                else
                    _overlay.HideOverlay();
            }
            catch (Exception ex)
            {
                // Sin esto un fallo se repetiria cinco veces por segundo.
                _overlayFailed = true;
                AppLog.Error(Txt.Get("aviso en pantalla", "overlay"), ex);
            }
        }

        private void Present(List<OverlayRow> rows)
        {
            _overlay.Present(rows, Settings.OverlayX, Settings.OverlayY, Settings.OverlayScale, Settings.OverlayOpacity);
        }

        public void Dispose()
        {
            _timer.Dispose();
            if (_gsi != null)
                _gsi.Dispose();
            _gsi = null;
            Macros.Dispose();
            Hotkeys.Dispose();
            Speaker.Dispose();
            _overlay.Dispose();
            Current = null;
        }
    }
}
