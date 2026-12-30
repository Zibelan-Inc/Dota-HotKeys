using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Properties;
using Dota_HotKeys.Timers;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>Pestana TIMERS: partida en curso, que avisar y como.</summary>
    public sealed class TimersPage : UserControl
    {
        private readonly AppCore _core = AppCore.Current;
        private readonly Dictionary<string, Label> _times = new Dictionary<string, Label>();
        private readonly Dictionary<string, Label> _names = new Dictionary<string, Label>();
        private readonly Dictionary<string, Guna2Button> _roles = new Dictionary<string, Guna2Button>();
        private readonly ToolTip _tips = new ToolTip();
        private Label _clock, _state, _connection, _byKey, _watchState, _role;
        private Guna2Button _connect, _place, _turbo;
        private string _dota;
        private bool _installed, _oldDota, _answered, _restart;
        private DateTime _lookedAt;
        private readonly List<PictureBox> _icons = new List<PictureBox>();

        public TimersPage()
        {
            BackColor = Ui.Back;
            Size = new Size(1044, 547);
            SuspendLayout();
            BuildMatch();
            BuildEnemies();
            BuildObjectives();
            BuildOptions();
            BuildConnection();
            ResumeLayout(false);

            _core.Ticked += RefreshMatch;
            _core.ItemPictures.Changed += RepaintIcons;
            RefreshConnection();
            RefreshMatch();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _core.Ticked -= RefreshMatch;
                _core.ItemPictures.Changed -= RepaintIcons;
                if (AppCore.Current != null && _core.PlacingOverlay)
                    _core.PlacingOverlay = false;
                _tips.Dispose();
            }
            base.Dispose(disposing);
        }

        /// <summary>Llegaron los iconos del juego.</summary>
        private void RepaintIcons()
        {
            foreach (PictureBox icon in _icons)
                icon.Invalidate();
        }

        // ---- Partida ----

        private void BuildMatch()
        {
            Ui.Heading(this, Txt.Get("PARTIDA", "MATCH"), 40, 24);
            _clock = Ui.Label(this, "--:--", 34, 40, 30f, Color.White, true);
            _state = Ui.Label(this, "", 40, 100, 9f, Ui.Muted, false);

            Ui.Button(this, Txt.Get("Roshan muerto", "Roshan killed"), 40, 132, 140, () => _core.MarkRoshan());
            Ui.Button(this, Txt.Get("Deshacer", "Undo"), 188, 132, 80, () => _core.Session.Tracker.UndoRoshan());
            Ui.Button(this, Txt.Get("Tormentor muerto", "Tormentor killed"), 40, 166, 140, () => _core.MarkTormentor());
            Ui.Button(this, Txt.Get("Deshacer", "Undo"), 188, 166, 80, () => _core.Session.Tracker.UndoTormentor());

            Ui.Heading(this, Txt.Get("SIN CONEXIÓN CON DOTA", "WITHOUT DOTA CONNECTION"), 40, 218);
            Ui.Label(this, Txt.Get("Pulsa el botón cuando suene el cuerno (0:00).", "Press the button when the horn sounds (0:00)."), 40, 238, 8.25f, Ui.Muted, false);
            Ui.Button(this, Txt.Get("Empezar en 0:00", "Start at 0:00"), 40, 260, 140, () => _core.Session.StartManual(0));
            Ui.Button(this, "-5 s", 188, 260, 38, () => Adjust(-5));
            Ui.Button(this, "+5 s", 230, 260, 38, () => Adjust(5));
            Ui.Button(this, "-1 min", 40, 294, 66, () => Adjust(-60));
            Ui.Button(this, "+1 min", 114, 294, 66, () => Adjust(60));
            Ui.Button(this, Txt.Get("Parar", "Stop"), 188, 294, 80, StopManual);
        }

        /// <summary>Las dos formas de saber que falta un enemigo, cada una con su riesgo.</summary>
        private void BuildEnemies()
        {
            Ui.Heading(this, Txt.Get("ENEMIGOS PERDIDOS", "MISSING ENEMIES"), 40, 334);
            _byKey = Ui.Label(this, "", 40, 354, 9f, Color.White, false);
            Guna2ToggleSwitch auto = Ui.Option(this, Txt.Get("Automático", "Automatic"), 40, 377, _core.Settings.WatchEnemies, WatchChanged);
            _tips.SetToolTip(auto, Txt.Get(
                "Dota manda qué enemigos se ven en tu minimapa. Hasta los 12:00 avisa si tu rival o el\nde medio faltan o salen de su carril, y si alguien viene al tuyo. Toda la partida, si no\nse ve a ningún enemigo.",
                "Dota sends which enemies your minimap shows. Until 12:00 it warns when your lane enemy or\nthe mid one goes missing or leaves their lane, and when someone comes to yours. All match\nlong, when no enemy is in sight."));
            _watchState = Ui.Label(this, "", 172, 379, 8.25f, Ui.Muted, false);
            Label risk = Ui.Label(this, Txt.Get(
                "El acuerdo de Steam (4.B) prohíbe programas no autorizados que den ventaja: Valve puede sancionar la cuenta.",
                "The Steam agreement (4.B) forbids unauthorised programs that give an advantage: Valve may penalise the account."), 40, 403, 8.25f, Ui.Muted, false);
            risk.AutoSize = false;
            risk.Size = new Size(262, 48);
        }

        private void WatchChanged(bool on)
        {
            try
            {
                _core.SetWatchEnemies(on);
            }
            catch (Exception ex)
            {
                AppLog.Error(Txt.Get("conectar con Dota", "connecting to Dota"), ex);
                MessageBox.Show(this, ex.Message, "Dota HotKeys", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            RefreshConnection();
            RefreshMatch();
        }

        private void RefreshEnemies()
        {
            string key = _core.Settings.AppKey(AppSettings.MissingKey);
            SetText(_byKey, Txt.Get("Con tecla, sin riesgo: ", "With a key, no risk: ") + (key.Length == 0 ? Txt.Get("sin asignar", "not set") : key));
            Color pending = OverlayRenderer.PhaseColor(ObjectivePhase.Soon);
            if (!_core.Settings.WatchEnemies)
                Say("", Ui.Muted);
            else if (!_installed)
                Say(Txt.Get("Conecta con Dota", "Connect to Dota"), pending);
            else if (_core.Session.SendsMinimap == true)
                Say(Txt.Get("Funciona", "Working"), Ui.Good);
            else if (_core.Session.SendsMinimap == false || DotaIsOlder())
                Say(Txt.Get("Reinicia Dota", "Restart Dota"), pending);
            else
                Say(Txt.Get("Esperando partida", "Waiting for a match"), Ui.Muted);
        }

        /// <summary>Dota estaba abierto antes de cambiar su archivo. Se mira cada pocos segundos.</summary>
        private bool DotaIsOlder()
        {
            if (DateTime.UtcNow - _lookedAt > TimeSpan.FromSeconds(3))
            {
                _lookedAt = DateTime.UtcNow;
                _oldDota = GsiInstaller.NeedsRestart(_dota);
            }
            return _oldDota;
        }

        private void Say(string text, Color color)
        {
            _watchState.ForeColor = color;
            SetText(_watchState, text);
        }

        private void Adjust(int seconds)
        {
            _core.Session.AdjustManual(seconds);
        }

        private void StopManual()
        {
            if (_core.Session.Manual)
                _core.Session.StopManual();
        }

        private void RefreshMatch()
        {
            MatchSession session = _core.Session;
            bool clockKnown = session.Live && !session.RoshanOnly;
            SetText(_clock, clockKnown ? GameClock.Format(session.Clock.Seconds) : "--:--");
            string state;
            if (session.RoshanOnly)
                state = Txt.Get("Contando solo a Roshan", "Counting Roshan only");
            else if (session.Live)
                state = (session.Manual ? Txt.Get("Reloj a mano", "Manual clock") : Txt.Get("Datos del juego", "Live from Dota"))
                    + (session.Tracker.Turbo ? " · Turbo" : "")
                    + (session.Clock.Running ? "" : Txt.Get(" · en pausa", " · paused"));
            else if (session.Connected)
                state = Txt.Get("Dota conectado, sin partida", "Dota connected, no match");
            else
                state = Txt.Get("Esperando a Dota", "Waiting for Dota");
            SetText(_state, state);
            if (_answered != _core.Settings.DotaAnswered || _restart != MustRestart())
                RefreshConnection();
            RefreshEnemies();
            RefreshRole();

            Dictionary<string, ObjectiveStatus> statuses = new Dictionary<string, ObjectiveStatus>();
            if (session.Live)
            {
                foreach (ObjectiveStatus status in session.Statuses(session.Clock.Seconds))
                    statuses[status.Id] = status;
            }
            foreach (KeyValuePair<string, Label> pair in _times)
            {
                ObjectiveStatus status;
                // En gris, lo que hoy no se avisa por no ser de su rol.
                bool off = statuses.TryGetValue(pair.Key, out status) && status.OffRole;
                Color color = off ? Ui.Muted : Color.White;
                if (_names[pair.Key].ForeColor != color)
                    _names[pair.Key].ForeColor = color;
                bool show = status != null && !off && (clockKnown || pair.Key == MatchTracker.Roshan);
                SetText(pair.Value, show ? ObjectiveTexts.Value(status) : "");
                if (show)
                    pair.Value.ForeColor = status.Phase == ObjectivePhase.Waiting || status.Phase == ObjectivePhase.Unknown ? Color.White : OverlayRenderer.PhaseColor(status.Phase);
            }
            string place = _core.PlacingOverlay ? Txt.Get("Listo", "Done") : Txt.Get("Mover el aviso", "Move overlay");
            if (_place.Text != place)
                _place.Text = place;
        }

        /// <summary>Cambiar un texto igual repinta para nada, y parpadea.</summary>
        private static void SetText(Label label, string text)
        {
            if (label.Text != text)
                label.Text = text;
        }

        // ---- Que avisar ----

        private void BuildObjectives()
        {
            const int x = 320;
            Ui.Heading(this, Txt.Get("AVISAR DE", "WARN ABOUT"), x, 24);
            AddRole(AppSettings.AutoRole, "Auto", x, 46, Txt.Get(
                "Lo deduce de tu héroe, de tu carril y de tus last hits.\nMientras no está claro, avisa de todo lo que te podría tocar.",
                "Worked out from your hero, your lane and your last hits.\nUntil it is clear, it warns about anything that might be yours."));
            AddRole("carry", "Carry", x + 50, 48, null);
            AddRole("mid", "Mid", x + 102, 40, null);
            AddRole("offlane", "Offlane", x + 146, 58, null);
            AddRole("support", "Support", x + 208, 60, null);
            AddRole("all", Txt.Get("Todo", "All"), x + 272, 48, Txt.Get("Avisa de todo, juegues de lo que juegues.", "Warns about everything, whatever you play."));
            _role = Ui.Label(this, "", x, 76, 8.25f, Ui.Muted, false);
            Label always = Ui.Label(this, Txt.Get("Siempre a la vista", "Always visible"), x + 226, 76, 8.25f, Ui.Muted, false);
            _tips.SetToolTip(always, Txt.Get("Apagado: solo aparece cuando está a punto de salir.", "Off: only shows up when it is about to spawn."));

            List<string> ids = new List<string> { MatchTracker.Roshan, MatchTracker.Tormentor };
            foreach (ScheduledObjective o in _core.Timings.Objectives)
                ids.Add(o.Id);
            ids.Add(EnemyTracker.Glyph);
            ids.Add(EnemyTracker.Buyback);
            ids.Add(OwnWatch.Buyback);
            ids.Add(OwnWatch.Teleport);

            int y = 92;
            foreach (string item in ids)
            {
                string id = item;
                Ui.Toggle(this, x, y + 2, _core.Settings.Objectives.Contains(id), on => SetMember(_core.Settings.Objectives, id, on));
                PictureBox icon = new PictureBox { Location = new Point(x + 44, y), Size = new Size(24, 24), BackColor = Color.Transparent };
                icon.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    OverlayRenderer.DrawIcon(e.Graphics, id, new RectangleF(0, 0, 24, 24), _core.ItemPictures.Get(TimerIcons.Key(id)));
                };
                Controls.Add(icon);
                _icons.Add(icon);
                _names[id] = Ui.Label(this, ObjectiveTexts.Name(id, _core.Timings), x + 74, y + 3, 9f, Color.White, false);
                _times[id] = Ui.Label(this, "", x + 222, y + 2, 9.75f, Color.White, true);
                // Estos dos solo tienen fila cuando a alguien le falta: no hay nada que elegir.
                if (id != EnemyTracker.Buyback && id != OwnWatch.Teleport)
                    Ui.Toggle(this, x + 288, y + 2, _core.Settings.AlwaysVisible.Contains(id), on => SetMember(_core.Settings.AlwaysVisible, id, on));
                y += 24;
            }
            _tips.SetToolTip(_names[OwnWatch.Buyback], Txt.Get(
                "Desde el 30:00, o el 40:00 si juegas de support: si lo tienes, cuánto oro te falta o cuándo vuelve.\nCuenta también el oro que se pierde al morir. Avisa si una compra te deja sin él.\nEn Turbo, desde el 18:00 y el 24:00.",
                "From 30:00, or 40:00 if you play support: whether you have it, the gold you miss or when it is back.\nIt also counts the gold lost on death. It warns when a purchase leaves you without it.\nIn Turbo, from 18:00 and 24:00."));
            _tips.SetToolTip(_names[OwnWatch.Teleport], Txt.Get(
                "Desde el 10:00 (5:00 en Turbo), cuando llevas un minuto sin TP.",
                "From 10:00 (5:00 in Turbo), when you have been without a TP scroll for a minute."));

            SecondsField(x, y + 4, Txt.Get("Avisar", "Warn"), 5, 120, 5, _core.Settings.WarnSeconds, value => _core.Settings.WarnSeconds = value);
            NumericUpDown stack = SecondsField(x + 168, y + 4, "Stack", 3, 30, 1, _core.Settings.StackWarnSeconds, value => _core.Settings.StackWarnSeconds = value);
            _tips.SetToolTip(stack, Txt.Get("Lo que tardas en llegar al campamento.", "How long you need to reach the camp."));

            Ui.Label(this, "Turbo", x, y + 33, 9f, Color.White, false);
            _turbo = Ui.Button(this, TurboText(), x + 46, y + 30, 104, NextTurbo);
            _turbo.Height = 24;
            Ui.Label(this, Txt.Get("Tiempos del parche ", "Timings for patch ") + _core.Timings.Patch, x + 168, y + 34, 8.25f, Ui.Muted, false);
        }

        private void AddRole(string role, string text, int x, int width, string tip)
        {
            Guna2Button button = Ui.Button(this, text, x, 46, width, () =>
            {
                _core.Settings.Role = role;
                Apply();
                RefreshMatch();
            });
            button.Height = 24;
            button.Font = new Font("Segoe UI", 8.25f);
            _roles[role] = button;
            if (tip != null)
                _tips.SetToolTip(button, tip);
        }

        private void RefreshRole()
        {
            string chosen = _core.Settings.Role;
            foreach (KeyValuePair<string, Guna2Button> pair in _roles)
            {
                Color fill = pair.Key == chosen ? Ui.Accent : Ui.Field;
                if (pair.Value.FillColor != fill)
                    pair.Value.FillColor = fill;
            }
            MatchSession session = _core.Session;
            string text;
            if (chosen == "all")
                text = Txt.Get("Sin filtrar por rol", "Not filtered by role");
            else if (chosen != AppSettings.AutoRole)
                text = Txt.Get("Solo lo de tu rol", "Only what suits your role");
            else if (session.Manual)
                text = Txt.Get("Sin conexión: elige tu rol", "No connection: pick your role");
            else if (!session.Live)
                text = Txt.Get("Tu rol sale en la partida", "Your role shows in the match");
            else
                text = RoleText(session.Role.Now);
            SetText(_role, text);
        }

        private static string RoleText(Position now)
        {
            string name = Positions.Name(now);
            return name == null ? Txt.Get("Rol: aún no está claro", "Role: not clear yet") : Txt.Get("Juegas de ", "You play ") + name;
        }

        /// <summary>"Avisar [30] s antes".</summary>
        private NumericUpDown SecondsField(int x, int y, string text, int min, int max, int step, int value, Action<int> save)
        {
            Ui.Label(this, text, x, y + 3, 9f, Color.White, false);
            NumericUpDown seconds = new NumericUpDown
            {
                Location = new Point(x + 46, y),
                Size = new Size(46, 24),
                Minimum = min,
                Maximum = max,
                Increment = step,
                Value = value,
                BackColor = Ui.Field,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f)
            };
            seconds.ValueChanged += (s, e) => { save((int)seconds.Value); Apply(); };
            Controls.Add(seconds);
            Ui.Label(this, Txt.Get("s antes", "s before"), x + 95, y + 3, 9f, Color.White, false);
            return seconds;
        }

        private void SetMember(List<string> list, string id, bool on)
        {
            list.Remove(id);
            if (on)
                list.Add(id);
            Apply();
        }

        private void Apply()
        {
            _core.ApplyTimerSettings();
            _core.SaveSettings();
        }

        private string TurboText()
        {
            switch (_core.Settings.Turbo)
            {
                case "on": return Txt.Get("Sí", "On");
                case "off": return "No";
                default: return Txt.Get("Automático", "Automatic");
            }
        }

        private void NextTurbo()
        {
            string now = _core.Settings.Turbo;
            _core.Settings.Turbo = now == "auto" ? "on" : now == "on" ? "off" : "auto";
            _turbo.Text = TurboText();
            Apply();
        }

        // ---- Como avisar ----

        private void BuildOptions()
        {
            const int x = 700;
            AppSettings s = _core.Settings;
            Ui.Heading(this, Txt.Get("EN PANTALLA", "ON SCREEN"), x, 24);
            Ui.Option(this, Txt.Get("Mostrar el aviso", "Show overlay"), x, 50, s.OverlayEnabled, on => { s.OverlayEnabled = on; _core.SaveSettings(); });
            Ui.Option(this, Txt.Get("Solo con Dota delante", "Only while Dota is in front"), x, 78, s.OverlayOnlyInDota, on => { s.OverlayOnlyInDota = on; _core.SaveSettings(); });
            Ui.Option(this, Txt.Get("Voz", "Voice"), x, 106, s.Voice, on => { s.Voice = on; _core.SaveSettings(); });
            Ui.Option(this, Txt.Get("Sonido", "Sound"), x + 110, 106, s.Sound, on => { s.Sound = on; _core.SaveSettings(); });

            _place = Ui.Button(this, Txt.Get("Mover el aviso", "Move overlay"), x, 140, 140, () => _core.PlacingOverlay = !_core.PlacingOverlay);
            _tips.SetToolTip(_place, Txt.Get("Arrastra el aviso con el ratón y pulsa Listo.", "Drag the overlay with the mouse, then press Done."));
            Ui.Button(this, "A-", x + 148, 140, 38, () => Resize(-0.1));
            Ui.Button(this, "A+", x + 190, 140, 38, () => Resize(0.1));

            Ui.Heading(this, Txt.Get("ATAJOS", "HOTKEYS"), x, 192);
            int y = 214;
            KeyRow(x, y, Txt.Get("Roshan muerto", "Roshan killed"), AppSettings.RoshanKey);
            KeyRow(x, y + 26, Txt.Get("Tormentor muerto", "Tormentor killed"), AppSettings.TormentorKey);
            KeyRow(x, y + 52, Txt.Get("Glifo enemigo usado", "Enemy glyph used"), AppSettings.GlyphKey);
            KeyRow(x, y + 78, Txt.Get("Buyback de un enemigo", "Enemy buyback"), AppSettings.BuybackKey);
            KeyRow(x, y + 104, Txt.Get("Rival perdido o encontrado", "Lane enemy missing or back"), AppSettings.MissingKey);
            KeyRow(x, y + 130, Txt.Get("Ver u ocultar el aviso", "Show or hide overlay"), AppSettings.OverlayKey);
            KeyRow(x, y + 156, Txt.Get("Notas del héroe en el juego", "Hero notes in game"), AppSettings.CardKey);
            KeyRow(x, y + 182, Txt.Get("Reloj a 0:00", "Clock to 0:00"), AppSettings.ClockKey);
            KeyRow(x, y + 208, Txt.Get("Ver u ocultar el programa", "Show or hide this window"), AppSettings.WindowKey);
        }

        private new void Resize(double step)
        {
            _core.Settings.OverlayScale = Math.Round(Math.Max(0.7, Math.Min(2, _core.Settings.OverlayScale + step)), 1);
            _core.SaveSettings();
            if (_core.PlacingOverlay)
                _core.PlacingOverlay = true;
        }

        private void KeyRow(int x, int y, string text, string name)
        {
            Ui.Label(this, text, x, y + 3, 9f, Color.White, false);
            Guna2Button key = Ui.Button(this, _core.Settings.AppKey(name), x + 186, y, 110, null);
            key.Height = 24;
            _tips.SetToolTip(key, Txt.Get("Clic y pulsa la tecla. Supr la quita.", "Click and press the key. Delete clears it."));
            KeyCapture.Attach(key, name, false, value =>
            {
                _core.Settings.AppKeys[name] = value;
                _core.SaveSettings();
            });
        }

        // ---- Conexion ----

        private void BuildConnection()
        {
            Ui.Heading(this, Txt.Get("CONEXIÓN CON DOTA", "DOTA CONNECTION"), 40, 458);
            _connect = Ui.Button(this, "", 40, 482, 228, Connect);
            _connection = Ui.Label(this, "", 320, 462, 9f, Ui.Muted, false);
            _connection.AutoSize = false;
            _connection.Size = new Size(556, 64);
            Ui.Button(this, Txt.Get("Copiar opción", "Copy option"), 886, 482, 110, CopyOption);
        }

        private void RefreshConnection()
        {
            string dota = _dota = _core.DotaFolder;
            _lookedAt = DateTime.MinValue;
            _installed = dota != null && GsiInstaller.IsInstalled(dota, _core.Settings.GsiPort, _core.Settings.GsiToken, _core.Settings.WatchEnemies);
            _connect.Text = _installed ? Txt.Get("Desconectar", "Disconnect") : Txt.Get("Conectar con Dota", "Connect to Dota");

            _answered = _core.Settings.DotaAnswered;
            _restart = MustRestart();
            string text;
            if (_core.GsiError != null)
                text = Txt.Get("No se puede escuchar en el puerto ", "Cannot listen on port ") + _core.Settings.GsiPort + ": " + _core.GsiError;
            else if (_restart)
                text = Txt.Get(
                    "Reinicia Dota una vez: se abrió antes de cambiar su archivo de conexión y aún no manda todos los datos, como si llevas TP. Lo demás ya funciona.",
                    "Restart Dota once: it was opened before its connection file changed and does not send everything yet, such as whether you carry a TP scroll. The rest already works.");
            else if (_installed && _answered)
                text = Txt.Get(
                    "Todo listo: el reloj y la muerte de Roshan llegan solos del juego. Para ver el aviso, en Vídeo usa \"Ventana sin bordes\".",
                    "All set: the clock and Roshan kills come from the game. To see the overlay, in Video use \"Borderless window\".");
            else if (_installed)
                text = Txt.Get(
                    "Archivo creado en la carpeta de Dota. Falta un paso, una sola vez: en Steam, clic derecho en Dota 2 > Propiedades > Parámetros de lanzamiento, pega " + GsiInstaller.LaunchOption + " y reinicia Dota. En Vídeo, usa \"Ventana sin bordes\".",
                    "File created in the Dota folder. One step left, only once: in Steam, right-click Dota 2 > Properties > Launch options, paste " + GsiInstaller.LaunchOption + " and restart Dota. In Video, use \"Borderless window\".");
            else if (dota == null)
                text = Txt.Get("No encuentro Dota 2. Pulsa el botón y elige la carpeta \"dota 2 beta\".", "Dota 2 not found. Press the button and pick the \"dota 2 beta\" folder.");
            else
                text = Txt.Get(
                    "El reloj y la muerte de Roshan llegarán solos del juego, por la vía que ofrece Valve (Game State Integration). No se lee la memoria del juego.",
                    "The clock and Roshan kills will come from the game itself, through Valve's Game State Integration. Game memory is never read.");
            _connection.Text = text;
        }

        /// <summary>Dota contesta, pero sigue con el archivo de conexion de antes.</summary>
        private bool MustRestart()
        {
            if (!_installed || !_core.Settings.DotaAnswered)
                return false;
            // Fuera de la partida no se sabe que manda: se miran las fechas.
            bool? sends = _core.Session.SendsItems;
            return sends == false || (sends == null && DotaIsOlder());
        }

        private void Connect()
        {
            AppSettings s = _core.Settings;
            try
            {
                string dota = _core.DotaFolder;
                if (dota == null)
                {
                    dota = AskFolder();
                    if (dota == null)
                        return;
                    s.DotaFolder = dota;
                    _core.RefreshPictures();
                }
                if (GsiInstaller.IsInstalled(dota, s.GsiPort, s.GsiToken, s.WatchEnemies))
                {
                    GsiInstaller.Uninstall(dota);
                    s.DotaAnswered = false;
                    AppLog.Add(Txt.Get("Conexión con Dota quitada", "Dota connection removed"));
                }
                else
                {
                    AppLog.Add(Txt.Get("Creado ", "Created ") + GsiInstaller.Install(dota, s.GsiPort, s.GsiToken, s.WatchEnemies));
                }
                _core.SaveSettings();
            }
            catch (Exception ex)
            {
                AppLog.Error(Txt.Get("conectar con Dota", "connecting to Dota"), ex);
                MessageBox.Show(this, ex.Message, "Dota HotKeys", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            RefreshConnection();
        }

        private string AskFolder()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = Txt.Get("Elige la carpeta \"dota 2 beta\" (dentro de steamapps\\common).", "Pick the \"dota 2 beta\" folder (inside steamapps\\common).");
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return null;
                if (GsiInstaller.IsDota(dialog.SelectedPath))
                    return dialog.SelectedPath;
            }
            MessageBox.Show(this, Txt.Get("Ahí no está Dota 2.", "Dota 2 is not there."), "Dota HotKeys", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }

        private void CopyOption()
        {
            try
            {
                Clipboard.SetText(GsiInstaller.LaunchOption);
            }
            catch (Exception ex)
            {
                // Otro programa tiene el portapapeles ocupado.
                AppLog.Error(Txt.Get("portapapeles", "clipboard"), ex);
            }
        }
    }
}
