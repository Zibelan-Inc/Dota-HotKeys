using System.Windows.Forms;

namespace Dota_HotKeys.frm
{
    /// <summary>Teclas avanzadas: Keys26 a Keys41.</summary>
    public partial class Settings2 : UserControl
    {
        public const int FirstKey = 26, LastKey = 41;

        public Settings2()
        {
            InitializeComponent();
            KeyPage.Attach(this);
        }
    }
}
