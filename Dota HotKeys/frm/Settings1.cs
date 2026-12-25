using System.Windows.Forms;

namespace Dota_HotKeys.frm
{
    /// <summary>Teclas basicas: Keys1 a Keys25.</summary>
    public partial class Settings1 : UserControl
    {
        public const int FirstKey = 1, LastKey = 25;

        public Settings1()
        {
            InitializeComponent();
            KeyPage.Attach(this);
        }
    }
}
