using System;
using System.Windows.Forms;

namespace Dota_HotKeys.frm
{
    /// <summary>Parrilla de heroes. El numero del boton es el del heroe en HeroCatalog.</summary>
    public partial class Heroes : UserControl
    {
        public Heroes()
        {
            InitializeComponent();
        }

        private void heroes_Click(object sender, EventArgs e)
        {
            string name = ((Control)sender).Name;
            frmMain.Instance.ShowPage(new ComboManager(int.Parse(name.Substring("button".Length))));
        }
    }
}
