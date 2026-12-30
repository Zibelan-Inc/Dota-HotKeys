using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Items;
using Dota_HotKeys.Timers;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Pestana OBJETOS: que comprar con un heroe, segun el rol y los rivales marcados.
    /// </summary>
    public sealed class ItemsPage : UserControl
    {
        private const int ListX = 648;
        private static HeroInfo _last;
        private static Position _role = Position.None;

        private readonly AppCore _core = AppCore.Current;
        private readonly DraftGrid _grid = new DraftGrid();
        private readonly ItemList _list;
        private readonly ItemGuide _guide;
        private readonly Dictionary<DraftMark, Guna2Button> _marks = new Dictionary<DraftMark, Guna2Button>();
        private readonly Dictionary<Position, Guna2Button> _roles = new Dictionary<Position, Guna2Button>();
        private readonly Label _hint, _state;
        private readonly ToolTip _tips = new ToolTip();
        private string _shown;

        public ItemsPage()
        {
            BackColor = Ui.Back;
            Size = new Size(1044, 547);
            AppSettings s = _core.Settings;
            _guide = new ItemGuide(_core.Items.Table);

            AddMark(DraftMark.Choose, Txt.Get("Tu héroe", "Your hero"), 30, 84, Txt.Get("El héroe del que quieres ver las compras.", "The hero whose items you want to see."));
            AddMark(DraftMark.Enemy, Txt.Get("Rival", "Enemy"), 118, 76, Txt.Get("Contra quién juegas. También con el botón derecho.\nSon los mismos que en DRAFT.", "Who you play against. Right click does it too.\nThe same ones as in DRAFT."));
            Ui.Button(this, Txt.Get("Limpiar", "Clear"), 548, 14, 74, () => { _core.Draft.Clear(); _grid.Focus(); });
            _grid.RightMark = DraftMark.Enemy;
            _grid.Location = new Point(30, 54);
            Controls.Add(_grid);
            _hint = Ui.Label(this, "", 28, 516, 9f, Ui.Muted, false);

            AddRole(Position.None, "Auto", ListX, 56);
            AddRole(Position.Carry, "Carry", ListX + 62, 62);
            AddRole(Position.Mid, "Mid", ListX + 130, 56);
            AddRole(Position.Offlane, "Offlane", ListX + 192, 78);
            AddRole(Position.Support, "Support", ListX + 276, 90);
            _tips.SetToolTip(_roles[Position.None], Txt.Get("En la partida, el rol que estés jugando. Si no, el más habitual del héroe.", "In a match, the role you are playing. Otherwise, the hero's most common one."));
            _state = Ui.Label(this, "", ListX, 47, 8.25f, Ui.Muted, false);
            _state.AutoSize = false;
            _state.AutoEllipsis = true;
            _state.Size = new Size(366, 16);
            _list = new ItemList(_core.ItemPictures) { Location = new Point(ListX, 66), Size = new Size(366, 372) };
            Controls.Add(_list);

            Ui.Option(this, Txt.Get("Siguiente objeto en el juego", "Next item in game"), ListX, 446, s.ItemRow, on => { s.ItemRow = on; _core.SaveSettings(); });
            Ui.Option(this, Txt.Get("Decir \"ya tienes oro\"", "Say \"you have gold\""), ListX + 212, 446, s.ItemVoice, on => { s.ItemVoice = on; _core.SaveSettings(); });
            Ui.Option(this, Txt.Get("Compra inicial al elegir héroe", "Starting items on pick"), ListX, 474, s.ItemStart, on => { s.ItemStart = on; _core.SaveSettings(); });
            Guna2ToggleSwitch online = Ui.Option(this, Txt.Get("Mirar en OpenDota", "Look up at OpenDota"), ListX + 212, 474, s.ItemsOnline, on =>
            {
                s.ItemsOnline = _core.Items.Store.Online = on;
                _core.SaveSettings();
                _core.Items.Store.Retry();
                RefreshList();
            });
            _tips.SetToolTip(online, Txt.Get("Busca en opendota.com qué compran los profesionales en este parche.\nSolo se manda el número del héroe, nunca tu cuenta. Se guarda una semana en tu PC.",
                "Looks up at opendota.com what pros buy in this patch.\nOnly the hero number is sent, never your account. It is kept on your PC for a week."));
            Ui.Label(this, Txt.Get("Ver el plan en el juego", "Show the plan in game"), ListX, 512, 9f, Color.White, false);
            Guna2Button hotkey = Ui.Button(this, s.AppKey(AppSettings.ItemsKey), ListX + 212, 508, 154, null);
            hotkey.Height = 24;
            _tips.SetToolTip(hotkey, Txt.Get("Clic y pulsa la tecla. Supr la quita.", "Click and press the key. Delete clears it."));
            KeyCapture.Attach(hotkey, AppSettings.ItemsKey, false, value => { s.AppKeys[AppSettings.ItemsKey] = value; _core.SaveSettings(); });

            // En la partida, el que se juega; si no, el ultimo que se miro o el ultimo que se jugo.
            _grid.Choose(_core.Hero ?? _last ?? _core.History.Records.Select(r => HeroCatalog.Find(r.Hero)).FirstOrDefault(h => h != null));
            _grid.ChosenChanged += ChosenChanged;
            _grid.HintChanged += RefreshHint;
            _core.Draft.Changed += RefreshList;
            _core.Items.Store.Changed += RefreshList;
            _core.Ticked += Look;
            Mark(DraftMark.Choose);
            RefreshList();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _core.Draft.Changed -= RefreshList;
                _core.Items.Store.Changed -= RefreshList;
                _core.Ticked -= Look;
                _tips.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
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
            _hint.Text = _grid.Hint.Length > 0 ? _grid.Hint
                : _grid.Mark == DraftMark.Choose
                ? Txt.Get("Pulsa tu héroe, o escribe su nombre y pulsa Intro. Clic derecho: marca un rival.", "Click your hero, or type a name and press Enter. Right click: marks an enemy.")
                : Txt.Get("Pulsa los héroes del rival.", "Click the enemy heroes.");
        }

        private void ChosenChanged()
        {
            _last = _grid.Chosen;
            // Al elegir otro, lo que falta por marcar son los rivales; el rol vuelve a ser el suyo.
            _role = Position.None;
            _list.ToTop();
            RefreshList();
        }

        /// <summary>Durante la partida cambian el oro y lo que se lleva.</summary>
        private void Look()
        {
            ItemWatch watch = Playing;
            string now = watch == null ? "" : watch.Mark + "|" + watch.Gold + "|" + _core.Session.Role.Now + "|" + string.Join(",", _core.Rivals().Select(r => r.Key));
            if (now != _shown)
                RefreshList();
        }

        /// <summary>Lo que lleva el jugador, si se mira el heroe que esta jugando.</summary>
        private ItemWatch Playing
        {
            get { return _grid.Chosen != null && _grid.Chosen == _core.Hero ? _core.Items.Watch : null; }
        }

        private void RefreshList()
        {
            foreach (KeyValuePair<Position, Guna2Button> pair in _roles)
                pair.Value.FillColor = pair.Key == _role ? Ui.Accent : Ui.Field;
            HeroInfo hero = _grid.Chosen;
            ItemWatch watch = Playing;
            List<HeroInfo> rivals = _core.Rivals();
            _shown = watch == null ? "" : watch.Mark + "|" + watch.Gold + "|" + _core.Session.Role.Now + "|" + string.Join(",", rivals.Select(r => r.Key));
            if (hero == null)
            {
                _state.Text = "";
                _list.Say(Txt.Get("Elige a la izquierda el héroe que vas a jugar y marca a los rivales con el botón derecho.", "Pick the hero you are going to play on the left and mark the enemies with the right button."));
                return;
            }
            HeroBuild build = _core.Items.Store.Get(hero);
            Position role = _role != Position.None ? _role : watch != null && _core.Session.Role.Now != Position.Any ? _core.Session.Role.Now : hero.Positions;
            _guide.Update(hero, build, role, rivals, watch);
            if (build == null)
            {
                _state.Text = hero.Name;
                _list.Say(_core.Items.Note(hero) ?? "");
                return;
            }
            _state.Text = hero.Name + " · " + Dota_HotKeys.Overlay.ItemTexts.Source(_guide)
                + (_core.Items.Store.Searching(hero) ? Txt.Get(" · buscando...", " · searching...") : !build.FromMatches && _core.Items.Store.Problem != null ? " · " + _core.Items.Store.Problem : "");
            _list.Show(_guide, watch);
        }
    }
}
