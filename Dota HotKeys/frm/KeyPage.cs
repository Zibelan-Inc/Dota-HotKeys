using System.Windows.Forms;
using Dota_HotKeys.Class;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Une cada boton KeysN de una pagina de ajustes con la tecla N. Los cambios se
    /// guardan al momento.
    /// </summary>
    internal static class KeyPage
    {
        public static void Attach(Control page)
        {
            foreach (Control control in page.Controls)
            {
                Guna2Button button = control as Guna2Button;
                if (button == null || !button.Name.StartsWith("Keys"))
                {
                    Attach(control);
                    continue;
                }
                string name = button.Name;
                AppSettings settings = AppCore.Current.Settings;
                button.Text = settings.Keys[name];
                KeyCapture.Attach(button, name, true, value =>
                {
                    settings.Keys[name] = value;
                    AppCore.Current.SaveSettings();
                });
            }
        }
    }
}
