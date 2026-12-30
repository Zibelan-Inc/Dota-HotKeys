using System;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.frm;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Properties;
using Guna.UI2.WinForms;

namespace Dota_HotKeys
{
    public partial class frmMain : Form
    {
        private AppCore _core;
        private Guna2Button _tab;
        private frmSettings _settings;
        private LogoEmbers _embers;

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
            foreach (Control control in new Control[] { OpenSettings, buttonHeroes, buttonLog, buttonTimers, buttonMatches, buttonTrainer, buttonDraft, buttonPlayers, buttonItems, MiniBox, CloseBox })
                control.Parent = banner;

            _core = new AppCore();
            // Despues de leer los ajustes, que dicen el idioma.
            NameTabs();
            _core.LanguageChanged += Retranslate;
            _core.WindowToggled += ToggleWindow;
            _core.DraftStarted += ShowDraft;
            _core.HeroPicked += ShowPickedHero;
            _embers = new LogoEmbers(banner, new Size(1044, 53), new Rectangle(150, 7, 30, 34), new Rectangle(118, 0, 94, 52), () => !_core.Session.Live);
            OpenTab(buttonHeroes);
        }

        // ---- Pestanas ----

        private void NameTabs()
        {
            buttonHeroes.Text = Txt.Get("HÉROES", "HEROES");
            buttonLog.Text = Txt.Get("REGISTRO", "LOG");
            buttonTimers.Text = Txt.Get("TIEMPOS", "TIMERS");
            buttonMatches.Text = Txt.Get("PARTIDAS", "MATCHES");
            buttonTrainer.Text = Txt.Get("ENTRENADOR", "TRAINER");
            buttonDraft.Text = "DRAFT";
            buttonPlayers.Text = Txt.Get("JUGADORES", "PLAYERS");
            buttonItems.Text = Txt.Get("OBJETOS", "ITEMS");
        }

        /// <summary>Al cambiar de idioma: la pagina que se ve se hace otra vez.</summary>
        private void Retranslate()
        {
            NameTabs();
            ComboManager hero = PanelContainer.Controls.Count == 0 ? null : PanelContainer.Controls[0] as ComboManager;
            if (hero != null)
                ShowPage(new ComboManager(hero.HeroNumber));
            else
                OpenTab(_tab);
        }

        private void Menu_Click(object sender, EventArgs e)
        {
            _core.Speaker.Play("Menu.wav");
            OpenTab((Guna2Button)sender);
        }

        private void OpenTab(Guna2Button tab)
        {
            _tab = tab;
            foreach (Guna2Button button in new[] { buttonHeroes, buttonLog, buttonTimers, buttonMatches, buttonTrainer, buttonDraft, buttonPlayers, buttonItems })
                button.ForeColor = button == tab ? Color.White : Color.Gray;

            if (tab == buttonHeroes)
            {
                banner.Image = Resources.M1;
                ShowPage(new Heroes());
            }
            else if (tab == buttonLog)
            {
                banner.Image = Resources.M2;
                ShowPage(new Log());
            }
            else if (tab == buttonTimers)
            {
                banner.Image = Resources.M3;
                ShowPage(new TimersPage());
            }
            else if (tab == buttonMatches)
            {
                banner.Image = Resources.M4;
                ShowPage(new MatchesPage());
            }
            else if (tab == buttonTrainer)
            {
                banner.Image = Resources.M5;
                ShowPage(new TrainerPage());
            }
            else if (tab == buttonDraft)
            {
                banner.Image = Resources.M6;
                ShowPage(new DraftPage());
            }
            else if (tab == buttonPlayers)
            {
                banner.Image = Resources.M7;
                ShowPage(new PlayersPage());
            }
            else
            {
                banner.Image = Resources.M8;
                ShowPage(new ItemsPage());
            }
        }

        /// <summary>
        /// Se esta usando la ventana o la de ajustes. Los avisos que van encima del juego
        /// tambien son ventanas del programa, y al esconder esta Windows puede activar uno.
        /// </summary>
        private static bool InUse
        {
            get { return ActiveForm != null && !(ActiveForm is LayeredWindow); }
        }

        /// <summary>Al empezar la seleccion de heroes, la pagina que ayuda a elegir.</summary>
        private void ShowDraft()
        {
            if (!InUse)
                OpenTab(buttonDraft);
        }

        /// <summary>
        /// Al elegir heroe en Dota el programa se pone en su pagina, con sus notas. Si se
        /// esta usando la ventana en ese momento, no se le cambia la pagina a nadie.
        /// </summary>
        private void ShowPickedHero(HeroInfo hero)
        {
            if (InUse)
                return;
            OpenTab(buttonHeroes);
            ShowPage(new ComboManager(hero.Number));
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
            // Con duena, la ventana principal no la tapa aunque coja el foco al rehacer su pagina.
            _settings = new frmSettings { Owner = this };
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
            if (_embers != null)
                _embers.Dispose();
            if (_core != null)
                _core.Dispose();
        }
    }
}
