using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Properties;

namespace Dota_HotKeys
{
    /// <summary>Ventana con las teclas que el jugador usa en Dota.</summary>
    public partial class frmSettings : Form
    {
        private readonly AppCore _core = AppCore.Current;
        private bool _dragging;
        private Point _dragFrom;
        private bool _advanced;

        public frmSettings()
        {
            InitializeComponent();
        }

        private void frmSettings_Load(object sender, EventArgs e)
        {
            ShowKeys(false);
        }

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
            ((Control)sender).Text = _advanced ? "TO BASIC HOTKEYS" : "TO ADVANCED HOTKEYS";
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
