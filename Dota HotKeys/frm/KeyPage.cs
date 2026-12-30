using System.Collections.Generic;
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
        /// <summary>Los nombres de las teclas, que en el disenador estan en ingles.</summary>
        private static readonly Dictionary<string, string> Spanish = new Dictionary<string, string>
        {
            { "ABILITIES", "HABILIDADES" }, { "ITEMS", "OBJETOS" }, { "UNIT ACTIONS", "ACCIONES DE UNIDAD" },
            { "SHOP ACTIONS", "TIENDA" }, { "CONTROL GROUPS", "GRUPOS DE CONTROL" }, { "ADVANCED HOTKEYS", "TECLAS AVANZADAS" },
            { "Group 1", "Grupo 1" }, { "Group 2", "Grupo 2" }, { "Group 3", "Grupo 3" }, { "Group 4", "Grupo 4" },
            { "Prev Unit", "Anterior" }, { "Next Unit", "Siguiente" },
            { "Purchase Quickbuy", "Comprar compra rápida" }, { "Courier Deliver Items", "Mensajero: entregar objetos" },
            { "Select Courier", "Elegir mensajero" }, { "Hold Position", "Mantener posición" },
            { "Attack Move / Force Attack", "Atacar al mover / forzar ataque" }, { "Select All Controlled Units", "Elegir todas tus unidades" },
            { "Select Hero", "Elegir héroe" }, { "Open Shop", "Abrir la tienda" }, { "Take Stash Items", "Sacar objetos del alijo" },
            { "Purshase Sticky", "Comprar objeto fijado" }, { "Courier Shield", "Mensajero: escudo" }, { "Courier Burst", "Mensajero: acelerar" },
            { "Toggle Autoattack", "Ataque automático" }, { "Taunt Item", "Burla" }, { "Activate Scan", "Usar el escáner" },
            { "Activate Glyph", "Usar el glifo" }, { "Select All Other Units", "Elegir las demás unidades" },
            { "Cancel Current Action", "Cancelar la acción" }, { "Patrol", "Patrullar" }, { "Directional Move", "Mover en una dirección" },
            { "Move", "Mover" }, { "Upgrade Talents", "Subir talentos" }, { "Learn Ability", "Aprender habilidad" }
        };

        public static void Attach(Control page)
        {
            foreach (Control control in page.Controls)
            {
                string spanish;
                if (control is Label && Spanish.TryGetValue(control.Text, out spanish))
                    control.Text = Txt.Get(spanish, control.Text == "Purshase Sticky" ? "Purchase Sticky" : control.Text);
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
