using System;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Properties;
using Guna.UI2.WinForms;

namespace Dota_HotKeys
{
    public partial class frmMain : Form
    {
        private AppCore _core;
        private Guna2Button _tab;
        private frmSettings _settings;

        /// <summary>La ventana principal, para que las paginas puedan abrir otra.</summary>
        public static frmMain Instance { get; private set; }

        public frmMain()
        {
            InitializeComponent();
            Instance = this;
        }

        private void frmMain_Load(object sender, EventArgs e)
        {
            // Los botones van sobre la imagen: asi su fondo transparente la deja ver.
            foreach (Control control in new Control[] { OpenSettings, buttonHeroes, buttonLog, buttonTimers, MiniBox, CloseBox })
                control.Parent = banner;

            _core = new AppCore();
            _core.WindowToggled += ToggleWindow;
            OpenTab(buttonHeroes);
        }

        // ---- Pestanas ----

        private void Menu_Click(object sender, EventArgs e)
        {
            _core.Speaker.Play("Menu.wav");
            OpenTab((Guna2Button)sender);
        }

        private void OpenTab(Guna2Button tab)
        {
            _tab = tab;
            foreach (Guna2Button button in new[] { buttonHeroes, buttonLog, buttonTimers })
                button.ForeColor = button == tab ? Color.White : Color.Gray;

            if (tab == buttonHeroes)
            {
                banner.Image = Resources.M1;
                ShowPage(new frm.Heroes());
            }
            else if (tab == buttonLog)
            {
                banner.Image = Resources.M2;
                ShowPage(new frm.Log());
            }
            else
            {
                banner.Image = Resources.M3;
                ShowPage(new frm.TimersPage());
            }
        }

        /// <summary>Cambia la pagina y libera la anterior.</summary>
        public void ShowPage(UserControl page)
        {
            Control[] old = new Control[PanelContainer.Controls.Count];
            PanelContainer.Controls.CopyTo(old, 0);
            page.Dock = DockStyle.Fill;
            PanelContainer.SuspendLayout();
            PanelContainer.Controls.Clear();
            PanelContainer.Controls.Add(page);
            PanelContainer.ResumeLayout();
            // Puede que nos haya llamado un boton de la pagina vieja: se libera cuando termine.
            foreach (Control control in old)
                BeginInvoke(new Action(control.Dispose));
        }

        private void Menu_MouseLeave(object sender, EventArgs e)
        {
            if (sender != _tab)
                ((Guna2Button)sender).ForeColor = Color.Gray;
        }

        private void Menu_MouseMove(object sender, MouseEventArgs e)
        {
            ((Guna2Button)sender).ForeColor = Color.White;
        }

        // ---- Ajustes de teclas ----

        private void OpenSettings_Click(object sender, EventArgs e)
        {
            if (_settings != null && !_settings.IsDisposed)
            {
                _settings.Activate();
                return;
            }
            _core.Speaker.Play("Setting1.wav");
            _settings = new frmSettings();
            Transition.ShowSync(_settings);
        }

        private void OpenSettings_MouseLeave(object sender, EventArgs e)
        {
            OpenSettings.Image = Resources.Settings1;
        }

        private void OpenSettings_MouseMove(object sender, MouseEventArgs e)
        {
            OpenSettings.Image = Resources.Settings2;
        }

        // ---- Mostrar, ocultar y cerrar ----

        private void ToggleWindow()
        {
            if (Visible && WindowState != FormWindowState.Minimized)
                HideToTray();
            else
                ShowFromTray();
        }

        private void HideToTray()
        {
            notifyIcon1.Visible = true;
            Hide();
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            notifyIcon1.Visible = false;
        }

        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            ShowFromTray();
        }

        private void MiniBox_Click(object sender, EventArgs e)
        {
            HideToTray();
        }

        private void CloseBox_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void frmMain_FormClosed(object sender, FormClosedEventArgs e)
        {
            notifyIcon1.Visible = false;
            if (_core != null)
                _core.Dispose();
        }
    }
}
