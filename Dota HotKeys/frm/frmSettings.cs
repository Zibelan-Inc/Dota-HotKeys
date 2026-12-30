using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.frm;
using Dota_HotKeys.Properties;
using Guna.UI2.WinForms;

namespace Dota_HotKeys
{
    /// <summary>Ventana con las teclas que el jugador usa en Dota.</summary>
    public partial class frmSettings : Form
    {
        private readonly AppCore _core = AppCore.Current;
        private bool _dragging;
        private Point _dragFrom;
        private bool _advanced;
        private readonly List<KeyValuePair<string, Guna2Button>> _languages = new List<KeyValuePair<string, Guna2Button>>();
        private Label _language, _voice;

        public frmSettings()
        {
            InitializeComponent();
            BuildLanguage();
            Retranslate();
        }

        private void frmSettings_Load(object sender, EventArgs e)
        {
            ShowKeys(false);
            _core.Ticked += ShowVoice;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _core.Ticked -= ShowVoice;
            base.OnFormClosed(e);
        }

        /// <summary>Al volver de instalar la voz en Windows, se busca otra vez.</summary>
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            _core.Speaker.Prepare(true);
        }

        // ---- Idioma ----

        private void BuildLanguage()
        {
            const int row = 40;
            Height += row;
            guna2Panel1.Height += row;
            _language = Ui.Heading(guna2Panel1, "", 12, 47);
            AddLanguage("", 92, 118);
            AddLanguage("es", 216, 80);
            AddLanguage("en", 302, 80);
            _voice = Ui.Label(guna2Panel1, "", 396, 48, 8.25f, Ui.Muted, false);
            _voice.MaximumSize = new Size(372, 0);
            _voice.Click += (s, e) => OpenVoices();
        }

        private void AddLanguage(string language, int x, int width)
        {
            Guna2Button button = Ui.Button(guna2Panel1, language == "es" ? "Español" : "English", x, 41, width, () =>
            {
                _core.SetLanguage(language);
                _core.Speaker.Prepare();
                Retranslate();
                ShowKeys(_advanced);
                Activate();
            });
            _languages.Add(new KeyValuePair<string, Guna2Button>(language, button));
        }

        private void Retranslate()
        {
            SETTINGS.Text = Txt.Get("AJUSTES", "SETTINGS");
            guna2Panel1.Controls["ResetHotkeys"].Text = Txt.Get("RESTABLECER TECLAS...", "RESET HOTKEYS...");
            NameKeysLink();
            _language.Text = Txt.Get("IDIOMA", "LANGUAGE");
            string chosen = _core.Settings.Language == "es" || _core.Settings.Language == "en" ? _core.Settings.Language : "";
            foreach (KeyValuePair<string, Guna2Button> one in _languages)
            {
                one.Value.FillColor = one.Key == chosen ? Ui.Accent : Ui.Field;
                if (one.Key.Length == 0)
                    one.Value.Text = Txt.Get("El de Windows", "Same as Windows");
            }
            ShowVoice();
        }

        private void NameKeysLink()
        {
            guna2Panel1.Controls["AdvancedHotkeys"].Text = _advanced ? Txt.Get("VER TECLAS BÁSICAS", "TO BASIC HOTKEYS") : Txt.Get("VER TECLAS AVANZADAS", "TO ADVANCED HOTKEYS");
        }

        /// <summary>Con que voz se habla o, si falta, como ponerla.</summary>
        private void ShowVoice()
        {
            bool missing = _core.Speaker.VoiceMissing;
            string name = _core.Speaker.VoiceName;
            string text = missing
                ? Txt.Get("Windows no tiene voz en español y los avisos solo suenan. Pulsa aquí, elige \"Agregar voces\" y busca Español.",
                          "Windows has no English voice, so alerts only play a sound. Click here, choose \"Add voices\" and look for English.")
                : _core.Speaker.VoiceFailed ? Txt.Get("La voz no arrancó: mira el REGISTRO.", "The voice did not start: see the LOG.")
                : name == null ? Txt.Get("Buscando la voz...", "Looking for a voice...") : Txt.Get("Voz: ", "Voice: ") + name;
            if (_voice.Text == text)
                return;
            _voice.Text = text;
            _voice.ForeColor = missing ? Ui.Bad : Ui.Muted;
            _voice.Cursor = missing ? Cursors.Hand : Cursors.Default;
            // Dos lineas, centradas en la misma fila que una.
            _voice.Top = missing ? 41 : 48;
        }

        private void OpenVoices()
        {
            if (!_core.Speaker.VoiceMissing)
                return;
            try { Process.Start(new ProcessStartInfo("ms-settings:speech") { UseShellExecute = true }); }
            catch (Exception ex) { AppLog.Error(Txt.Get("abrir los ajustes de voz de Windows", "opening the Windows speech settings"), ex); }
        }

        // ---- Teclas ----

        private void ShowKeys(bool advanced)
        {
            _advanced = advanced;
            while (PanelContainer.Controls.Count > 0)
                PanelContainer.Controls[0].Dispose();
            UserControl page = advanced ? (UserControl)new frm.Settings2() : new frm.Settings1();
            page.Dock = DockStyle.Fill;
            PanelContainer.Controls.Add(page);
        }

        private void AdvancedHotkeys_Click(object sender, EventArgs e)
        {
            _core.Speaker.Play("Menu.wav");
            ShowKeys(!_advanced);
            NameKeysLink();
        }

        /// <summary>Devuelve a los valores de fabrica las teclas de la pagina que se ve.</summary>
        private void ResetHotkeys_Click(object sender, EventArgs e)
        {
            _core.Speaker.Play("Menu.wav");
            Dictionary<string, string> defaults = AppSettings.DefaultKeys();
            int first = _advanced ? frm.Settings2.FirstKey : frm.Settings1.FirstKey;
            int last = _advanced ? frm.Settings2.LastKey : frm.Settings1.LastKey;
            for (int i = first; i <= last; i++)
                _core.Settings.Keys["Keys" + i] = defaults["Keys" + i];
            _core.SaveSettings();
            ShowKeys(_advanced);
        }

        private void CloseBox_Click(object sender, EventArgs e)
        {
            _core.Speaker.Play("Setting2.wav");
            Transition.HideSync(this);
            Close();
        }

        private void CloseBox_MouseLeave(object sender, EventArgs e)
        {
            CloseBox.Image = Resources.SClose1;
        }

        private void CloseBox_MouseMove(object sender, MouseEventArgs e)
        {
            CloseBox.Image = Resources.SClose2;
        }

        private void Link_MouseLeave(object sender, EventArgs e)
        {
            ((Control)sender).ForeColor = Color.FromArgb(100, 88, 255);
        }

        private void Link_MouseMove(object sender, MouseEventArgs e)
        {
            ((Control)sender).ForeColor = Color.White;
        }

        // ---- Arrastrar la ventana ----

        private void Event_MouseDown(object sender, MouseEventArgs e)
        {
            _dragging = true;
            _dragFrom = e.Location;
        }

        private void Event_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging)
                return;
            Location = new Point(Location.X - _dragFrom.X + e.X, Location.Y - _dragFrom.Y + e.Y);
            Opacity = 0.93;
        }

        private void Event_MouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
            Opacity = 1;
        }
    }
}
