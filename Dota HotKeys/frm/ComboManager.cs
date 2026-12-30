using System;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Properties;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>Pagina de un heroe: sus notas y los macros.</summary>
    public partial class ComboManager : UserControl
    {
        private readonly AppCore _core = AppCore.Current;
        private HeroInfo _hero;
        private TextBox _notes;
        private Label _message, _script;
        private Guna2ToggleSwitch _macros;
        private readonly HeroPortrait _portrait;
        private bool _loading;
        private bool _notesChanged;

        public ComboManager(int heroNumber)
        {
            InitializeComponent();
            _portrait = new HeroPortrait(_core.Pictures) { Location = new Point(446, 32) };
            guna2Panel3.Controls.Add(_portrait);
            BuildCenter();
            ShowHero(HeroCatalog.Get(heroNumber) ?? HeroCatalog.Get(1));
        }

        /// <summary>El heroe que se ve.</summary>
        public int HeroNumber { get { return _hero.Number; } }

        private void BuildCenter()
        {
            uI_LabelMaterial3.Text = Txt.Get("Entrega automática", "Auto Delivery");
            Ui.Heading(guna2Panel3, Txt.Get("NOTAS", "NOTES"), 40, 30);
            _notes = new TextBox
            {
                Multiline = true,
                AcceptsReturn = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                BackColor = Ui.Field,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.75f),
                Location = new Point(40, 56),
                Size = new Size(350, 190)
            };
            _notes.Leave += (s, e) => SaveNotes();
            _notes.TextChanged += (s, e) => KeepNotes();
            guna2Panel3.Controls.Add(_notes);
            Ui.Option(guna2Panel3, Txt.Get("Mostrarlas en el juego al elegir héroe", "Show them in game when I pick a hero"), 40, 258, _core.Settings.NotesOnPick, on =>
            {
                _core.Settings.NotesOnPick = on;
                _core.SaveSettings();
            });
            string key = _core.Settings.AppKey(AppSettings.CardKey);
            if (key.Length > 0)
                Ui.Label(guna2Panel3, Txt.Get(key + " las abre y las cierra jugando.", key + " opens and closes them while playing."), 82, 280, 8.25f, Ui.Muted, false);

            const int x = 654;
            AutoDeliveryToggle.Left = x;
            uI_LabelMaterial3.Left = x + 42;
            Ui.Heading(guna2Panel3, "MACROS", x, 30);
            _macros = Ui.Option(guna2Panel3, Txt.Get("Macros activados", "Macros enabled"), x, 56, _core.Settings.MacrosEnabled, MacrosChanged);
            Label risk = Ui.Label(guna2Panel3, Txt.Get(
                "El acuerdo de Steam (4.C) prohíbe los macros: Valve puede sancionar la cuenta.",
                "The Steam agreement (4.C) forbids macros: Valve may penalise the account."), x, 82, 8.25f, Ui.Muted, false);
            risk.MaximumSize = new Size(350, 0);
            _script = Ui.Label(guna2Panel3, "", x, 158, 8.25f, Ui.Muted, false);
            _script.MaximumSize = new Size(350, 0);

            _message = Ui.Label(guna2Panel3, "", 0, 0, 9f, Ui.Bad, false);
            _message.AutoSize = false;
            _message.TextAlign = ContentAlignment.TopCenter;
            _message.SetBounds(200, 348, 638, 36);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SaveNotes();
                if (components != null)
                    components.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---- Heroe ----

        private void ShowHero(HeroInfo hero)
        {
            SaveNotes();
            _hero = hero;
            nameHero.Text = hero.Name;
            typeHero.Text = hero.AttributeText;
            rangeHero.Text = hero.RangeText;

            HeroInfo previous = HeroCatalog.Get(hero.Number - 1);
            HeroInfo next = HeroCatalog.Get(hero.Number + 1);
            previusHero.Visible = nameHeroprev.Visible = previous != null;
            nextHero.Visible = nameHeronext.Visible = next != null;
            nameHeroprev.Text = previous == null ? "" : previous.Name;
            nameHeronext.Text = next == null ? "" : next.Name;

            string notes;
            _loading = true;
            _notes.Text = _core.Settings.HeroNotes.TryGetValue(hero.Name, out notes) ? notes : "";
            _loading = false;
            _message.Text = "";
            RefreshMacros();
            _portrait.ShowHero(hero);
        }

        /// <summary>Lo escrito vale ya para la tarjeta del juego; el archivo se guarda al salir de la caja.</summary>
        private void KeepNotes()
        {
            if (_loading || _hero == null)
                return;
            _notesChanged = true;
            if (_notes.Text.Trim().Length == 0)
                _core.Settings.HeroNotes.Remove(_hero.Name);
            else
                _core.Settings.HeroNotes[_hero.Name] = _notes.Text;
        }

        private void SaveNotes()
        {
            if (!_notesChanged)
                return;
            _notesChanged = false;
            _core.SaveSettings();
        }

        private void previusHero_Click(object sender, EventArgs e)
        {
            ShowHero(HeroCatalog.Get(_hero.Number - 1) ?? _hero);
        }

        private void nextHero_Click(object sender, EventArgs e)
        {
            ShowHero(HeroCatalog.Get(_hero.Number + 1) ?? _hero);
        }

        private void previusHero_MouseLeave(object sender, EventArgs e)
        {
            previusHero.Image = Resources.Left1;
            nameHeroprev.ForeColor = Color.FromArgb(115, 122, 124);
        }

        private void previusHero_MouseMove(object sender, MouseEventArgs e)
        {
            previusHero.Image = Resources.Left2;
            nameHeroprev.ForeColor = Color.White;
        }

        private void nextHero_MouseLeave(object sender, EventArgs e)
        {
            nextHero.Image = Resources.Rigth1;
            nameHeronext.ForeColor = Color.FromArgb(115, 122, 124);
        }

        private void nextHero_MouseMove(object sender, MouseEventArgs e)
        {
            nextHero.Image = Resources.Rigth2;
            nameHeronext.ForeColor = Color.White;
        }

        // ---- Macros ----

        private void RefreshMacros()
        {
            _loading = true;
            bool on = _core.Settings.MacrosEnabled;
            _macros.Checked = on;
            AutoDeliveryToggle.Checked = _core.Settings.AutoDelivery;
            AutoDeliveryToggle.Enabled = on;
            uI_LabelMaterial3.Text = "Auto Delivery (Ctrl + " + _core.Settings.Key(19) + ")";
            if (_core.Macros.HasScript(_hero))
                _script.Text = Txt.Get(
                    "Invoker_Script arranca con Empezar. Alt+Q, Alt+W y Alt+E ponen tres orbes; Ctrl y una letra lanza un hechizo; Ctrl+1 es el combo; F12 lo cierra.",
                    "Invoker_Script runs with Start. Alt+Q, Alt+W and Alt+E set three orbs; Ctrl and a letter casts a spell; Ctrl+1 is the combo; F12 closes it.");
            else if (_hero.Name == "Invoker")
                _script.Text = Txt.Get("Falta Invoker_Script.exe en la carpeta Macros\\Invoker.", "Invoker_Script.exe is missing from Macros\\Invoker.");
            else
                _script.Text = "";
            Start.Enabled = on;
            Start.Text = _core.Macros.Running ? Txt.Get("Parar", "Stop") : Txt.Get("Empezar", "Start");
            _loading = false;
        }

        private void MacrosChanged(bool on)
        {
            if (_loading)
                return;
            _core.Settings.MacrosEnabled = on;
            _core.SaveSettings();
            if (!on)
                _core.Macros.Stop();
            _message.Text = "";
            RefreshMacros();
        }

        private void AutoDeliveryToggle_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading)
                return;
            _core.Settings.AutoDelivery = AutoDeliveryToggle.Checked;
            _core.SaveSettings();
            // Con los macros en marcha, el cambio vale desde ya.
            if (_core.Macros.Running)
                StartMacros();
        }

        private void Start_Click(object sender, EventArgs e)
        {
            if (_core.Macros.Running)
            {
                _core.Macros.Stop();
                _message.Text = "";
                AppLog.Add(Txt.Get("Macros parados", "Macros stopped"));
                RefreshMacros();
                return;
            }
            StartMacros();
        }

        private void StartMacros()
        {
            string error = _core.Macros.Start(_hero);
            _message.Text = error ?? "";
            AppLog.Add(error ?? Txt.Get("Macros en marcha: ", "Macros running: ") + _hero.Name);
            RefreshMacros();
        }
    }
}
