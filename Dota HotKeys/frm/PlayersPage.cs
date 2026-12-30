using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Players;
using Dota_HotKeys.Timers;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Pestana JUGADORES: la racha del jugador y, cuando acaba la seleccion de heroes, la de
    /// los diez de la partida.
    /// </summary>
    public sealed class PlayersPage : UserControl
    {
        private const int OptionsX = 604, TeamsY = 204, TeamWidth = 474;

        private readonly AppCore _core = AppCore.Current;
        private readonly OwnFormView _own;
        private readonly Label _ownNote, _keyNote, _problem;
        private readonly TextBox _key;
        private readonly Guna2Button _save, _get;
        private readonly Label[] _heads = new Label[2];
        private readonly TeamView[] _teams = new TeamView[2];
        private readonly ToolTip _tips = new ToolTip();
        private string _keySays;
        private bool _picking;

        public PlayersPage()
        {
            BackColor = Ui.Back;
            Size = new Size(1044, 547);
            AppSettings s = _core.Settings;

            Label head = Ui.Heading(this, Txt.Get("TU RACHA", "YOUR STREAK"), 40, 20);
            _ownNote = Note(head.Left + head.PreferredWidth + 4, 20, OptionsX - 12);
            _own = new OwnFormView { Location = new Point(40 - OwnFormView.Inset, 42), Size = new Size(OptionsX - 60, 90) };
            Controls.Add(_own);

            Ui.Heading(this, Txt.Get("RACHAS DE LA PARTIDA", "MATCH STREAKS"), OptionsX, 20);
            Ui.Option(this, Txt.Get("Buscar rachas", "Look streaks up"), OptionsX, 42, s.Streaks, on => { _core.SetStreaks(on); RefreshAll(); });
            Ui.Option(this, Txt.Get("Verlas en el juego al empezar", "Show them in game at the start"), OptionsX + 160, 42, s.StreakCard, on => { s.StreakCard = on; _core.SaveSettings(); });

            Ui.Label(this, Txt.Get("Clave de Steam", "Steam key"), OptionsX, 75, 9f, Color.White, false);
            _key = new TextBox
            {
                Location = new Point(OptionsX + 96, 74),
                Size = new Size(118, 22),
                BackColor = Ui.Field,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f),
                MaxLength = 64,
                UseSystemPasswordChar = true
            };
            Controls.Add(_key);
            _save = Ui.Button(this, "", OptionsX + 222, 73, 78, SaveKey);
            _get = Ui.Button(this, Txt.Get("Conseguirla", "Get one"), OptionsX + 306, 73, 94, OpenKeyPage);
            _save.Height = _get.Height = 24;
            _tips.SetToolTip(_get, Txt.Get("Abre la página de Steam que la da. Es gratis; en \"dominio\" vale cualquier cosa.\nSteam pide haber gastado 5 dólares en la tienda.",
                "Opens the Steam page that gives it. It is free; any \"domain\" will do.\nSteam asks for 5 dollars spent in the store."));
            _keyNote = Note(OptionsX, 102, Width - 4);
            Ui.Label(this, Txt.Get("Ver u ocultar en el juego", "Show or hide in game"), OptionsX, 126, 9f, Color.White, false);
            Guna2Button hotkey = Ui.Button(this, s.AppKey(AppSettings.PlayersKey), OptionsX + 222, 122, 178, null);
            hotkey.Height = 24;
            _tips.SetToolTip(hotkey, Txt.Get("Clic y pulsa la tecla. Supr la quita.", "Click and press the key. Delete clears it."));
            KeyCapture.Attach(hotkey, AppSettings.PlayersKey, false, value => { s.AppKeys[AppSettings.PlayersKey] = value; _core.SaveSettings(); });

            Label sent = Ui.Label(this, Txt.Get(
                "Al buscarlas se mandan números de cuenta a opendota.com: el tuyo y, al acabar la selección, los de la partida, que da Steam con tu clave. No se guarda nada de los demás. Durante la selección no se busca a nadie más: Valve lo esconde y ha sancionado por enseñarlo.",
                "Looking them up sends account numbers to opendota.com: yours and, once picks are over, the ones in the match, which Steam gives with your key. Nothing about others is kept. During picks nobody else is looked up: Valve hides it and has penalised showing it."),
                40, 152, 8.25f, Ui.Muted, false);
            sent.AutoSize = false;
            sent.Size = new Size(964, 30);

            for (int i = 0; i < 2; i++)
            {
                int x = i == 0 ? 40 : 40 + 964 - TeamWidth;
                _heads[i] = Ui.Heading(this, "", x, TeamsY - 14);
                _teams[i] = new TeamView(_core.Pictures) { Location = new Point(x, TeamsY + 8), Size = new Size(TeamWidth, TeamView.RowHeight * 5) };
                Controls.Add(_teams[i]);
            }

            _problem = Note(40, TeamsY + 8 + TeamView.RowHeight * 5 + 3, 40 + 964);

            _core.Scout.Changed += RefreshAll;
            _core.MatchSaved += RefreshAll;
            _core.Ticked += Look;
            _core.Scout.RefreshOwn();
            RefreshAll();
        }

        /// <summary>Una linea que acaba en puntos si no cabe hasta "right".</summary>
        private Label Note(int x, int y, int right)
        {
            Label note = Ui.Label(this, "", x, y, 8.25f, Ui.Muted, false);
            note.AutoSize = false;
            note.AutoEllipsis = true;
            note.Size = new Size(right - x, 16);
            return note;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _core.Scout.Changed -= RefreshAll;
                _core.MatchSaved -= RefreshAll;
                _core.Ticked -= Look;
                _tips.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---- Clave de Steam ----

        private void SaveKey()
        {
            string key = _key.Text.Trim();
            if (key.Length == 0)
            {
                // Con el campo vacio, el boton quita la que haya.
                _core.Settings.WriteSteamKey("");
                _core.SaveSettings();
                _core.Scout.Retry();
                Say(null);
                return;
            }
            if (!Regex.IsMatch(key, "^[0-9A-Fa-f]{32}$"))
            {
                Say(Txt.Get("Eso no parece una clave: son 32 letras y números", "That does not look like a key: it is 32 letters and digits"));
                return;
            }
            Say(Txt.Get("Probando la clave...", "Trying the key..."));
            _save.Enabled = false;
            _core.Scout.CheckKey(key, (rejected, text) =>
            {
                // Aunque ya se haya cambiado de pestana, la clave buena se guarda.
                if (!rejected)
                {
                    _core.Settings.WriteSteamKey(key);
                    _core.SaveSettings();
                    _core.Scout.Retry();
                }
                if (IsDisposed)
                    return;
                _save.Enabled = true;
                if (!rejected)
                    _key.Text = "";
                Say(text);
            });
        }

        private void Say(string text)
        {
            _keySays = text;
            RefreshAll();
        }

        private void OpenKeyPage()
        {
            try
            {
                Process.Start(PlayerScout.KeyPage);
            }
            catch (Exception ex)
            {
                AppLog.Error(PlayerScout.KeyPage, ex);
                Say(PlayerScout.KeyPage);
            }
        }

        // ---- Lo que se ve ----

        /// <summary>Al empezar y al acabar la seleccion cambia lo que se explica.</summary>
        private void Look()
        {
            bool picking = Picking();
            if (picking == _picking)
                return;
            _picking = picking;
            RefreshAll();
        }

        private bool Picking()
        {
            GsiSnapshot now = _core.Session.Connected ? _core.Session.Last : null;
            return now != null && now.HasMatch && !now.Finished && !now.PicksOver;
        }

        private void RefreshAll()
        {
            AppSettings s = _core.Settings;
            PlayerScout scout = _core.Scout;
            _own.Show(_core.OwnForm());
            _ownNote.Text = !s.Streaks ? Txt.Get("Con las partidas que guardó el programa", "From the matches this program saved")
                : scout.OwnProblem != null ? scout.OwnProblem
                : s.AccountId <= 0 && !s.DotaAnswered ? Txt.Get("Conecta Dota en la pestaña TIEMPOS para saber cuál es tu cuenta", "Connect Dota in the TIMERS tab so your account is known")
                : s.AccountId <= 0 ? Txt.Get("Entra una vez en una partida para saber cuál es tu cuenta", "Enter a match once so your account is known")
                : scout.Own != null && scout.Own.Empty ? Txt.Get("En OpenDota no salen tus partidas: activa \"Exponer datos públicos de partidas\" en Dota", "OpenDota has none of your matches: turn on \"Expose Public Match Data\" in Dota")
                : "";

            bool hasKey = s.ReadSteamKey().Length > 0;
            _save.Text = hasKey ? Txt.Get("Cambiar", "Change") : Txt.Get("Guardar", "Save");
            _keyNote.Text = _keySays ?? (hasKey
                ? Txt.Get("Guardada y cifrada en este PC. Para quitarla, pulsa Cambiar con el campo vacío.", "Saved and encrypted on this PC. To remove it, press Change with the field empty.")
                : Txt.Get("Hace falta para saber quién juega tu partida. No se la des a nadie.", "Needed to know who plays your match. Do not give it to anyone."));

            Roster roster = _core.MatchRoster();
            // Con los jugadores ya a la vista, el motivo de que falten datos va debajo.
            _problem.Text = roster == null ? "" : scout.Problem ?? "";
            for (int i = 0; i < 2; i++)
            {
                bool own = i == 0;
                double? rate = roster == null ? null : roster.WinRate(own);
                _heads[i].Text = (own ? Txt.Get("TU EQUIPO", "YOUR TEAM") : Txt.Get("RIVALES", "ENEMIES"))
                    + (rate == null ? "" : Txt.Get(": gana el ", ": wins ") + rate.Value.ToString("0") + Txt.Get(" % de sus últimas partidas", " % of their last matches"));
                _teams[i].Show(roster == null ? new List<ScoutedPlayer>() : roster.Side(own), own ? Waiting(hasKey) : "");
            }
        }

        private string Waiting(bool hasKey)
        {
            if (!_core.Settings.Streaks)
                return Txt.Get("Enciende \"Buscar rachas\" para ver aquí a los diez de tu partida.", "Turn \"Look streaks up\" on to see the ten players of your match here.");
            if (!_core.Settings.DotaAnswered)
                return Txt.Get("Primero conecta Dota en la pestaña TIEMPOS.", "First connect Dota in the TIMERS tab.");
            if (!hasKey)
                return Txt.Get("Falta tu clave de Steam. Consíguela, pégala arriba y pulsa Guardar.", "Your Steam key is missing. Get one, paste it above and press Save.");
            if (_core.Scout.Problem != null)
                return _core.Scout.Problem;
            if (_picking)
                return Txt.Get("Saldrán al acabar la selección de héroes.", "They will show up when hero picks are over.");
            return _core.Scout.Busy ? Txt.Get("Buscando quién juega esta partida...", "Finding out who plays this match...")
                : Txt.Get("Saldrán solas en tu próxima partida, al acabar la selección de héroes.", "They will show up in your next match, once hero picks are over.");
        }
    }
}
