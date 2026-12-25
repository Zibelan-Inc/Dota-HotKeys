using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Dota_HotKeys.Draft;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Players;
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
        private readonly DotaWindow _dota = new DotaWindow();
        private readonly OverlayWindow _overlay;
        private readonly CardWindow _cardWindow;
        private Card _card;
        // Cuando se quita sola la tarjeta: las notas, al empezar la partida; el resumen, al rato.
        private bool _cardUntilStart;
        private DateTime _cardUntil;
        private readonly CardWindow _streakWindow;
        private bool _streaksShown;
        // La tarjeta de rachas salio sola: se quita al empezar la partida, y no vuelve a salir en esa.
        private bool _streaksAuto;
        private string _streaksSeen;
        private GsiServer _gsi;
        private bool _wasConnected;
        private bool _overlayFailed;
        private DateTime _roshanSoundUntil;
        private readonly MissingTimer _missing = new MissingTimer();

        public static AppCore Current { get; private set; }

        public AppSettings Settings { get; private set; }
        public MatchTimings Timings { get; private set; }
        public MatchSession Session { get; private set; }
        public HotkeyManager Hotkeys { get; private set; }
        public Speaker Speaker { get; private set; }
        public MacroRunner Macros { get; private set; }
        public MatchHistory History { get; private set; }
        public HeroPictures Pictures { get; private set; }
        /// <summary>Lo marcado en la seleccion de heroes.</summary>
        public DraftBoard Draft { get; private set; }
        /// <summary>Quien gana a quien.</summary>
        public MatchupStore Matchups { get; private set; }
        /// <summary>Las rachas del jugador y de los de la partida.</summary>
        public PlayerScout Scout { get; private set; }
        /// <summary>Heroe con el que se juega, o null.</summary>
        public HeroInfo Hero { get { return HeroCatalog.Find(Session.Hero); } }
        /// <summary>Por que no se escucha a Dota; null si todo va bien.</summary>
        public string GsiError { get; private set; }

        /// <summary>Unas cinco veces por segundo.</summary>
        public event Action Ticked;
        /// <summary>Alt+Inicio: mostrar u ocultar la ventana.</summary>
        public event Action WindowToggled;
        /// <summary>El jugador eligio heroe en Dota.</summary>
        public event Action<HeroInfo> HeroPicked;
        /// <summary>Empieza la seleccion de heroes de una partida.</summary>
        public event Action DraftStarted;
        /// <summary>Se guardo una partida mas.</summary>
        public event Action MatchSaved;

        public static string AppFolder
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        /// <summary>Lo que se puede volver a crear: fotos sacadas del juego y archivos de WebView2.</summary>
        public static string LocalFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dota HotKeys"); }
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

            History = new MatchHistory(AppSettings.DefaultFolder, out notice);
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
            Session.MatchStarted += () =>
            {
                _missing.Clear();
                AppLog.Add(Txt.Get("Partida nueva", "New match"));
            };
            Session.PositionsOf = name =>
            {
                HeroInfo hero = HeroCatalog.Find(name);
                return hero == null ? Position.None : hero.Positions;
            };
            Draft = new DraftBoard();
            Session.DraftStarted += OnDraftStarted;
            Session.ClockAdjusted += _missing.Shift;
            Session.KillSeen += (id, clock) => LogKill(id, clock, true);
            Session.EnemySeen += (id, clock) => LogEnemy(id, clock, true);
            Session.HeroPicked += OnHeroPicked;
            Session.Recorder.Finished += OnMatchFinished;
            ApplyTimerSettings();

            Speaker = new Speaker(Path.Combine(AppFolder, "Sound"));
            if (Settings.Voice)
                Speaker.Prepare();
            Hotkeys = new HotkeyManager();
            Macros = new MacroRunner(Settings, Hotkeys, Path.Combine(AppFolder, "Macros"));
            _overlay = new OverlayWindow(_dota, Resources.icon_roshan);
            _cardWindow = new CardWindow(_dota, false);
            _streakWindow = new CardWindow(_dota, true);
            _overlay.Moved += OverlayMoved;
            BindAppKeys();
            RenewConnection();
            RestartGsi();
            Pictures = new HeroPictures(Path.Combine(LocalFolder, "Heroes"), _ui,
                number => (Image)Resources.ResourceManager.GetObject(number.ToString()));
            RefreshPictures();
            Matchups = new MatchupStore(Path.Combine(LocalFolder, "matchups.json"), Settings.MatchupService, _ui);
            Scout = new PlayerScout(Settings, _ui, () => GsiInstaller.SteamFolders(DotaFolder), address => Web.Get(address, 15));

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
            // "auto" no es ninguna posicion: se deduce.
            Session.Role.Chosen = Positions.Parse(Settings.Role);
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
            Bind(AppSettings.CardKey, ToggleCard);
            Bind(AppSettings.MissingKey, ToggleMissing);
            Bind(AppSettings.PlayersKey, ToggleStreaks);
            Bind(AppSettings.GlyphKey, () => MarkEnemy(EnemyTracker.Glyph));
            Bind(AppSettings.BuybackKey, () => MarkEnemy(EnemyTracker.Buyback));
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

        /// <summary>
        /// El archivo de conexion de una version anterior no pide todo lo que hace falta: se
        /// pone al dia. Si el jugador no conecto, o lo quito, no se crea.
        /// </summary>
        private void RenewConnection()
        {
            try
            {
                string dota = DotaFolder;
                if (dota == null || !GsiInstaller.HasFile(dota)
                    || GsiInstaller.IsInstalled(dota, Settings.GsiPort, Settings.GsiToken, Settings.WatchEnemies))
                    return;
                // La clave que va en el archivo puede ser nueva: hay que guardarla.
                SaveSettings();
                AppLog.Add(Txt.Get("Conexión con Dota puesta al día: ", "Dota connection updated: ")
                    + GsiInstaller.Install(dota, Settings.GsiPort, Settings.GsiToken, Settings.WatchEnemies));
            }
            catch (Exception ex)
            {
                AppLog.Error(Txt.Get("conectar con Dota", "connecting to Dota"), ex);
            }
        }

        /// <summary>
        /// Enciende o apaga el aviso automatico de enemigos perdidos. Apagado, a Dota ni
        /// siquiera se le piden esos datos.
        /// </summary>
        public void SetWatchEnemies(bool on)
        {
            Settings.WatchEnemies = on;
            SaveSettings();
            string dota = DotaFolder;
            if (dota != null && GsiInstaller.HasFile(dota))
                GsiInstaller.Install(dota, Settings.GsiPort, Settings.GsiToken, on);
        }

        /// <summary>Vuelve a buscar las fotos: al empezar y al elegir la carpeta de Dota.</summary>
        public void RefreshPictures()
        {
            Pictures.Refresh(() => DotaFolder);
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

        private void MarkEnemy(string id)
        {
            if (!Session.Live || Session.RoshanOnly)
                return;
            int clock = Session.Clock.Seconds;
            if (id == EnemyTracker.Glyph ? Session.Tracker.EnemyGlyph(clock, false) : Session.Tracker.EnemyBuyback(-1, clock, false))
                LogEnemy(id, clock, false);
        }

        private void ToggleMissing()
        {
            if (Session.Live && !Session.RoshanOnly)
                _missing.Toggle(Session.Clock.Seconds);
            RefreshOverlay();
        }

        private void LogEnemy(string id, int clock, bool fromGame)
        {
            AppLog.Add(GameClock.Format(clock) + "  " + (id == EnemyTracker.Glyph
                ? Txt.Get("El enemigo usó el glifo", "Enemy used glyph")
                : Txt.Get("Buyback de un enemigo", "Enemy buyback")) + Source(fromGame));
        }

        private static string Source(bool fromGame)
        {
            return fromGame ? Txt.Get(" (lo dijo el juego)", " (from the game)") : Txt.Get(" (con el atajo)", " (hotkey)");
        }

        private void LogKill(string id, int clock, bool fromGame)
        {
            string name = ObjectiveTexts.Name(id, Timings);
            AppLog.Add(GameClock.Format(clock) + "  " + Txt.Get(name + " muerto", name + " killed") + Source(fromGame));
        }

        // ---- Seleccion de heroes ----

        private void OnDraftStarted(bool another)
        {
            if (another)
                Draft.Clear();
            Action started = DraftStarted;
            if (started != null)
                started();
        }

        /// <summary>
        /// Los heroes del jugador: los que marco en DRAFT o, si no marco ninguno, los que ha
        /// jugado con el programa abierto.
        /// </summary>
        public HashSet<HeroInfo> MyHeroes()
        {
            IEnumerable<HeroInfo> mine = Settings.MyHeroes != null
                ? Settings.MyHeroes.Select(HeroCatalog.FindKey)
                : History.Records.Select(r => HeroCatalog.Find(r.Hero));
            return new HashSet<HeroInfo>(mine.Where(h => h != null));
        }

        public void ToggleMyHero(HeroInfo hero)
        {
            HashSet<HeroInfo> mine = MyHeroes();
            if (!mine.Remove(hero))
                mine.Add(hero);
            // Marcar uno por error y quitarlo no es decir "ninguno": seguiran valiendo los que juegue.
            Settings.MyHeroes = mine.Count == 0 && History.Records.Count == 0 ? null : mine.OrderBy(h => h.Number).Select(h => h.Key).ToList();
            SaveSettings();
        }

        // ---- Tarjetas: notas al elegir heroe y resumen al acabar ----

        private void OnHeroPicked(string internalName)
        {
            HeroInfo hero = HeroCatalog.Find(internalName);
            AppLog.Add(Txt.Get("Héroe: ", "Hero: ") + (hero == null ? internalName : hero.Name));
            if (hero == null)
                return;
            bool early = !Session.Live || Session.Clock.Seconds < NotesUntil;
            if (Settings.NotesOnPick && early && NotesFor(hero).Trim().Length > 0)
                ShowNotes(hero, true);
            else
                _card = null;
            Action<HeroInfo> picked = HeroPicked;
            if (picked != null)
                picked(hero);
        }

        /// <summary>Las notas se quitan solas a los 30 segundos de partida.</summary>
        private const int NotesUntil = 30;

        private string NotesFor(HeroInfo hero)
        {
            string notes;
            return Settings.HeroNotes.TryGetValue(hero.Name, out notes) ? notes ?? "" : "";
        }

        private void ShowNotes(HeroInfo hero, bool untilStart)
        {
            _card = Card.Notes(hero, NotesFor(hero), Settings.AppKey(AppSettings.CardKey));
            _cardUntilStart = untilStart;
            _cardUntil = DateTime.MaxValue;
        }

        /// <summary>Quita la tarjeta que haya o, si no hay, ensena las notas del heroe.</summary>
        private void ToggleCard()
        {
            if (_card != null)
                _card = null;
            else if (Hero != null)
                ShowNotes(Hero, false);
            RefreshOverlay();
        }

        private void OnMatchFinished(MatchRecord record)
        {
            try
            {
                if (!History.Add(record))
                    return;
            }
            catch (Exception ex)
            {
                AppLog.Error(Txt.Get("guardar la partida", "saving the match"), ex);
            }
            Card card = Card.Summary(record, History.Usual(record), Settings.AppKey(AppSettings.CardKey));
            AppLog.Add(card.Title + "  " + card.Subtitle + "  " + record.GoldPerMinute + Txt.Get(" de oro/min  ", " gold/min  ")
                + record.LastHitsPerMinute().ToString("0.0") + " last hits/min");
            _card = null;
            if (Settings.SummaryAtEnd)
            {
                _card = card;
                _cardUntilStart = false;
                _cardUntil = DateTime.UtcNow.AddSeconds(60);
            }
            Action saved = MatchSaved;
            if (saved != null)
                saved();
        }

        /// <summary>Las que salieron solas se van al empezar la partida, o si se anula.</summary>
        private bool NotesExpired()
        {
            return _cardUntilStart && (!Session.Playing || (Session.Live && Session.Clock.Seconds >= NotesUntil));
        }

        private void RefreshCard(bool inFront)
        {
            if (_card != null && (DateTime.UtcNow > _cardUntil || NotesExpired()))
                _card = null;
            if (_card != null && (inFront || !Settings.OverlayOnlyInDota))
                _cardWindow.Present(_card, Settings.OverlayScale, Settings.OverlayOpacity);
            else
                _cardWindow.HideCard();
        }

        // ---- Rachas ----

        /// <summary>Como viene el jugador, con lo de OpenDota y lo que guardo el programa.</summary>
        public PlayerForm OwnForm()
        {
            return PlayerForm.Own(Scout.Own, History.Records, Settings.AccountId);
        }

        /// <summary>Los de la partida, o null.</summary>
        public Roster MatchRoster()
        {
            return Scout.Roster == null ? null : Scout.Roster.WithOwn(form => PlayerForm.Own(form, History.Records, Settings.AccountId));
        }

        public void SetStreaks(bool on)
        {
            Settings.Streaks = on;
            SaveSettings();
            if (on)
                Scout.RefreshOwn();
            else
                Scout.Stop();
        }

        private void ToggleStreaks()
        {
            _streaksShown = !_streaksShown;
            _streaksAuto = false;
            if (_streaksShown)
                Scout.RefreshOwn();
            RefreshOverlay();
        }

        private void RefreshStreaks(bool inFront)
        {
            // Los de la partida, solo si son de esta y ya acabo la seleccion. Al cargar el mapa el
            // juego puede callarse un rato, y eso no la quita.
            GsiSnapshot now = Session.Playing ? Session.Last : null;
            string match = now != null && now.PicksOver && Scout.Roster != null && Scout.Roster.MatchId == now.MatchId ? now.MatchId : null;
            bool started = Session.Live && Session.Clock.Seconds >= NotesUntil;
            if (match != null && _streaksSeen != match)
            {
                _streaksSeen = match;
                if (Settings.StreakCard && !started && !_streaksShown)
                    _streaksShown = _streaksAuto = true;
            }
            if (_streaksShown && _streaksAuto && (match == null || started))
            {
                _streaksShown = false;
                // Se salio antes de empezar: si vuelve, sale otra vez.
                if (!started)
                    _streaksSeen = null;
            }
            if (!_streaksShown || (!inFront && Settings.OverlayOnlyInDota))
            {
                _streakWindow.HideCard();
                return;
            }
            string key = Settings.AppKey(AppSettings.PlayersKey);
            _streakWindow.Present(match == null ? Card.Own(OwnForm(), key) : Card.Players(MatchRoster(), key), Settings.OverlayScale, Settings.OverlayOpacity,
                Settings.OverlayEnabled ? Settings.OverlayX : (double?)null, Settings.OverlayY);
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
                if (_wasConnected && !Settings.DotaAnswered)
                {
                    Settings.DotaAnswered = true;
                    SaveSettings();
                }
            }
            if (Session.Live)
            {
                List<ObjectiveAlert> alerts = Session.TakeAlerts(Session.Clock.Seconds);
                if (Session.RoshanOnly)
                    alerts.RemoveAll(a => a.Id != MatchTracker.Roshan);
                if (alerts.Count > 0)
                    Announce(alerts);
                if (_missing.TakeWarning(Session.Clock.Seconds))
                    WarnMissing();
                if (Settings.WatchEnemies)
                    AnnounceEnemies(EnemyTexts.Alerts(Session.Enemies.TakeAlerts(Session.Clock.Seconds)));
            }
            Scout.Follow(Session.Connected ? Session.Last : null);
            RefreshOverlay();
            Action ticked = Ticked;
            if (ticked != null)
                ticked();
        }

        private void WarnMissing()
        {
            string text = Txt.Get("Tu rival lleva " + MissingTimer.WarnAt + " segundos perdido", "Your lane enemy has been missing for " + MissingTimer.WarnAt + " seconds");
            AnnounceEnemies(new List<string> { text });
        }

        private void AnnounceEnemies(List<string> texts)
        {
            if (texts.Count == 0)
                return;
            bool spoken = false;
            foreach (string text in texts)
            {
                AppLog.Add(GameClock.Format(Session.Clock.Seconds) + "  " + text);
                spoken = Settings.Voice && Speaker.Say(text);
            }
            if (!spoken && Settings.Sound && DateTime.UtcNow >= _roshanSoundUntil)
                Speaker.Play("Setting1.wav");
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
            int? missing = Session.RoshanOnly ? null : _missing.Seconds(Session.Clock.Seconds);
            if (missing.HasValue)
            {
                rows.Add(new OverlayRow
                {
                    Id = "missing",
                    Title = Txt.Get("Rival perdido", "Enemy missing"),
                    Value = GameClock.Format(missing.Value),
                    Phase = missing.Value < MissingTimer.WarnAt ? ObjectivePhase.Soon : ObjectivePhase.Maybe,
                    Passing = true
                });
                passing++;
            }
            if (Settings.WatchEnemies)
            {
                foreach (EnemyNotice notice in Session.Enemies.Notices(Session.Clock.Seconds))
                {
                    rows.Add(ToRow(notice));
                    passing++;
                }
            }
            foreach (ObjectiveStatus status in Session.Statuses(Session.Clock.Seconds))
            {
                if (status.OffRole || (Session.RoshanOnly && status.Id != MatchTracker.Roshan))
                    continue;
                bool always = Settings.AlwaysVisible.Contains(status.Id);
                if (!always && (status.Quiet || status.Phase == ObjectivePhase.Waiting))
                    continue;
                OverlayRow row = ToRow(status);
                if (Session.RoshanOnly)
                    row.Detail = "";
                // Las del enemigo y el TP van y vienen: solo hay fila cuando hay algo que decir.
                row.Passing = !always || status.Id == EnemyTracker.Glyph || status.Id == EnemyTracker.Buyback || status.Id == OwnWatch.Teleport;
                if (!row.Passing)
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

        private OverlayRow ToRow(EnemyNotice notice)
        {
            HeroInfo hero = notice.Hero == null ? null : HeroCatalog.Find(notice.Hero);
            return new OverlayRow
            {
                Id = "missing",
                Title = EnemyTexts.Title(notice),
                Detail = EnemyTexts.Detail(notice),
                Value = EnemyTexts.Value(notice),
                Phase = notice.Kind == EnemyNoticeKind.Away ? ObjectivePhase.Soon : ObjectivePhase.Maybe,
                Picture = hero == null ? null : Pictures.Get(hero),
                Passing = true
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
                bool inFront = _dota.IsForeground();
                RefreshCard(inFront);
                RefreshStreaks(inFront);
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
            _cardWindow.Dispose();
            _streakWindow.Dispose();
            Pictures.Dispose();
            Matchups.Dispose();
            Scout.Dispose();
            Current = null;
        }
    }
}
