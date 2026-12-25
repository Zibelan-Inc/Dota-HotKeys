using System;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Convierte un boton en un campo de tecla: clic, y la siguiente tecla (o boton
    /// del raton) que se pulse queda asignada. Esc cancela y Supr la deja vacia.
    /// En rojo: esa tecla ya la usa otra accion.
    /// </summary>
    internal sealed class KeyCapture
    {
        private readonly Guna2Button _button;
        private readonly string _name;
        private readonly bool _allowMouse;
        private readonly Action<string> _assign;
        private bool _armed;

        /// <param name="name">Nombre del ajuste: Keys1, Roshan...</param>
        public static void Attach(Guna2Button button, string name, bool allowMouse, Action<string> assign)
        {
            new KeyCapture(button, name, allowMouse, assign);
        }

        private KeyCapture(Guna2Button button, string name, bool allowMouse, Action<string> assign)
        {
            _button = button;
            _name = name;
            _allowMouse = allowMouse;
            _assign = assign;
            button.MouseUp += MouseUp;
            button.PreviewKeyDown += PreviewKeyDown;
            button.LostFocus += (s, e) => Disarm(Ui.Field);
            button.Disposed += (s, e) => Disarm(Ui.Field);
        }

        private void MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (!_armed)
                {
                    _armed = true;
                    // Si no se sueltan, Windows se queda con Alt+H y aqui no llega.
                    AppCore.Current.Hotkeys.UnbindGroup("App.");
                    _button.Focus();
                    _button.FillColor = Ui.Accent;
                }
                return;
            }
            string text = HotkeyText.FromMouse(e.Button);
            if (_armed && _allowMouse && text != null)
                Assign(text);
        }

        private void PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            if (!_armed)
                return;
            e.IsInputKey = true;
            if (e.KeyCode == Keys.Escape)
            {
                Disarm(Ui.Field);
                return;
            }
            if (e.KeyCode == Keys.Delete && !e.Control && !e.Alt && !e.Shift)
            {
                Assign("");
                return;
            }
            string text = HotkeyText.FromKeyEvent(e.KeyCode, e.Control, e.Alt, e.Shift);
            if (text != null)
                Assign(text);
        }

        private void Assign(string text)
        {
            if (text.Length > 0 && AppCore.Current.Settings.FindConflict(_name, text) != null)
            {
                Disarm(Ui.Bad);
                return;
            }
            _button.Text = text;
            _assign(text);
            Disarm(Ui.Field);
        }

        private void Disarm(Color color)
        {
            if (!_armed)
                return;
            _armed = false;
            if (!_button.IsDisposed)
                _button.FillColor = color;
            if (AppCore.Current != null)
                AppCore.Current.BindAppKeys();
        }
    }
}
