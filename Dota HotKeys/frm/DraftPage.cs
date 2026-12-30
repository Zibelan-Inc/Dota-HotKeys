using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Draft;
using Dota_HotKeys.Timers;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Pestana DRAFT: se marcan los heroes del rival y salen los mejores contra ellos.
    /// </summary>
    public sealed class DraftPage : UserControl
    {
        private const int ListX = 648;
        private static Position _role = Position.None;

        private readonly AppCore _core = AppCore.Current;
        private readonly DraftGrid _grid = new DraftGrid();
        private readonly DraftList _list;
        private readonly Dictionary<DraftMark, Guna2Button> _marks = new Dictionary<DraftMark, Guna2Button>();
        private readonly Dictionary<Position, Guna2Button> _roles = new Dictionary<Position, Guna2Button>();
        private readonly Label _hint;
        private readonly Label _state;
        private readonly Guna2Button _download;
        private readonly ToolTip _tips = new ToolTip();

        public DraftPage()
        {
            BackColor = Ui.Back;
            Size = new Size(1044, 547);

            AddMark(DraftMark.Enemy, Txt.Get("Rival", "Enemy"), 30, 76, Txt.Get("Los que ya eligió el otro equipo.", "Heroes the other team already picked."));
            AddMark(DraftMark.Gone, Txt.Get("No disponible", "Unavailable"), 110, 106, Txt.Get("Los de tu equipo y los baneados. También con el botón derecho.", "Your team's heroes and the banned ones. Right click does it too."));
            AddMark(DraftMark.Mine, Txt.Get("Mis héroes", "My heroes"), 220, 94, Txt.Get("Los que tú juegas: salen los primeros de la lista.", "The ones you play: they come first in the list."));
            Ui.Button(this, Txt.Get("Limpiar", "Clear"), 548, 14, 74, () => { _core.Draft.Clear(); _grid.Focus(); });
            _grid.Location = new Point(30, 54);
            Controls.Add(_grid);
            _hint = Ui.Label(this, "", 28, 516, 9f, Ui.Muted, false);

            AddRole(Position.None, Txt.Get("Todos", "All"), ListX, 56);
            AddRole(Position.Carry, "Carry", ListX + 60, 54);
            AddRole(Position.Mid, "Mid", ListX + 118, 46);
            AddRole(Position.Offlane, "Offlane", ListX + 168, 66);
            AddRole(Position.Support4, "Sup. 4", ListX + 238, 62);
            AddRole(Position.Support5, "Sup. 5", ListX + 304, 62);
            _list = new DraftList(_core.Pictures) { Location = new Point(ListX, 50), Size = new Size(366, 448) };
            Controls.Add(_list);
            _tips.SetToolTip(_list, Txt.Get("Cada número son los puntos de victoria que gana o pierde contra ese rival.\nEl total suma además lo que el héroe gana en general por encima del 50 %.",
                                            "Each number is how many win points it gains or loses against that enemy.\nThe total also adds how far above 50 % the hero wins overall."));
            _state = Ui.Label(this, "", ListX, 508, 8.25f, Ui.Muted, false);
            _state.MaximumSize = new Size(258, 0);
            _download = Ui.Button(this, "", 910, 508, 104, () => { _grid.Focus(); _core.Matchups.Download(); });

            _grid.MineChanged += RefreshList;
            _grid.HintChanged += RefreshHint;
            _core.Draft.Changed += BoardChanged;
            _core.Matchups.Changed += RefreshAll;
            _core.MatchSaved += RefreshList;
            _core.Scout.Changed += RefreshList;
            Mark(DraftMark.Enemy);
            RefreshHint();
            RefreshAll();
            _core.Matchups.RefreshIfOld();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _core.Draft.Changed -= BoardChanged;
                _core.Matchups.Changed -= RefreshAll;
                _core.MatchSaved -= RefreshList;
                _core.Scout.Changed -= RefreshList;
                _tips.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Para escribir sin pulsar antes. Con otra ventana delante no le quita el foco: queda
            // apuntado para cuando se vuelva a esta.
            _grid.Select();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            // Llega aqui aunque el foco lo tenga la parrilla.
            _list.ScrollBy(e.Delta);
        }

        private void AddMark(DraftMark mark, string text, int x, int width, string tip)
        {
            _marks[mark] = Ui.Button(this, text, x, 14, width, () => Mark(mark));
            _tips.SetToolTip(_marks[mark], tip);
        }

        private void AddRole(Position role, string text, int x, int width)
        {
            _roles[role] = Ui.Button(this, text, x, 14, width, () =>
            {
                _role = role;
                _list.ToTop();
                RefreshList();
                _grid.Focus();
            });
        }

        private void Mark(DraftMark mark)
        {
            _grid.Mark = mark;
            foreach (KeyValuePair<DraftMark, Guna2Button> pair in _marks)
                pair.Value.FillColor = pair.Key == mark ? Ui.Accent : Ui.Field;
            RefreshHint();
            _grid.Focus();
        }

        private void RefreshHint()
        {
            string hint = _grid.Hint;
            if (hint.Length == 0)
            {
                hint = _grid.Mark == DraftMark.Mine ? Txt.Get("Pulsa los héroes que tú juegas.", "Click the heroes you play.")
                    : _grid.Mark == DraftMark.Gone ? Txt.Get("Pulsa los héroes que ya no se pueden elegir.", "Click the heroes that can no longer be picked.")
                    : Txt.Get("Pulsa los héroes del rival, o escribe su nombre y pulsa Intro. Clic derecho: ya no disponible.",
                              "Click the enemy heroes, or type a name and press Enter. Right click: no longer available.");
            }
            _hint.Text = hint;
        }

        private void BoardChanged()
        {
            _list.ToTop();
            RefreshList();
        }

        private void RefreshAll()
        {
            MatchupStore store = _core.Matchups;
            _download.Enabled = !store.Busy;
            _download.Text = store.Busy ? Txt.Get("Descargando", "Downloading") : store.Table == null ? Txt.Get("Descargar", "Download") : Txt.Get("Actualizar", "Update");
            string state = store.Table == null ? "" : Txt.Get(
                store.Table.Matches.ToString("N0") + " partidas de OpenDota\nhasta el " + store.Table.TakenAt.ToLocalTime().ToString("dd/MM/yyyy"),
                store.Table.Matches.ToString("N0") + " OpenDota matches\nup to " + store.Table.TakenAt.ToLocalTime().ToString("yyyy-MM-dd"));
            if (store.Busy)
                state = Txt.Get("Contando partidas en OpenDota: ", "Counting matches at OpenDota: ") + store.Counted.ToString("N0");
            else if (store.Problem != null)
                state = store.Problem + (store.Table == null ? "" : Txt.Get(". Hay ", ". There are ") + store.Table.Matches.ToString("N0") + Txt.Get(" partidas.", " matches."));
            _state.Text = state;
            RefreshList();
        }

        private void RefreshList()
        {
            foreach (KeyValuePair<Position, Guna2Button> pair in _roles)
                pair.Value.FillColor = pair.Key == _role ? Ui.Accent : Ui.Field;
            MatchupTable table = _core.Matchups.Table;
            if (table == null)
            {
                _list.Say(_core.Matchups.Busy
                    ? Txt.Get("Los primeros resultados salen en unos segundos.", "The first results will show up in a few seconds.")
                    : Txt.Get("Para saber qué héroe gana a cuál hacen falta datos de partidas. Pulsa Descargar: se cuentan en opendota.com las clasificatorias del último mes. Tarda unos minutos, se guardan en tu PC y se renuevan solas cada semana.\n\nNo se envía tu cuenta ni la de ningún jugador.",
                              "Knowing which hero beats which takes match data. Press Download: last month's ranked matches are counted at opendota.com. It takes a few minutes, the result is kept on your PC and renews itself every week.\n\nNeither your account nor any other player's is sent."));
                return;
            }
            _list.Show(_core.Draft.Enemies, DraftAdvisor.Rank(table, _core.Draft, _role), _core.MyHeroes(), _core.OwnForm());
        }
    }
}
