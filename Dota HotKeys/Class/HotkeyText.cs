using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Dota_HotKeys.Class
{
    /// <summary>Tecla con sus modificadores, tal como la entiende Windows.</summary>
    public struct Hotkey : IEquatable<Hotkey>
    {
        public readonly bool Ctrl;
        public readonly bool Alt;
        public readonly bool Shift;
        public readonly Keys Key;

        public Hotkey(bool ctrl, bool alt, bool shift, Keys key)
        {
            Ctrl = ctrl;
            Alt = alt;
            Shift = shift;
            Key = key;
        }

        public bool IsEmpty { get { return Key == Keys.None; } }

        public bool Equals(Hotkey other)
        {
            return Ctrl == other.Ctrl && Alt == other.Alt && Shift == other.Shift && Key == other.Key;
        }

        public override bool Equals(object obj)
        {
            return obj is Hotkey && Equals((Hotkey)obj);
        }

        public override int GetHashCode()
        {
            return ((int)Key << 3) ^ (Ctrl ? 1 : 0) ^ (Alt ? 2 : 0) ^ (Shift ? 4 : 0);
        }

        public override string ToString()
        {
            return HotkeyText.Format(this);
        }
    }

    /// <summary>
    /// Pasa entre lo que se ve en los botones ("Alt+Q", "Ctrl + 1", "MOUSE4") y
    /// teclas de Windows. Es la unica parte del programa que conoce ese formato.
    /// </summary>
    public static class HotkeyText
    {
        private static readonly Dictionary<string, Keys> Names = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase)
        {
            { "Space", Keys.Space }, { "Tab", Keys.Tab }, { "Enter", Keys.Enter }, { "Esc", Keys.Escape },
            { "Backspace", Keys.Back }, { "Home", Keys.Home }, { "End", Keys.End }, { "PageUp", Keys.PageUp },
            { "PageDown", Keys.PageDown }, { "Insert", Keys.Insert }, { "Delete", Keys.Delete },
            { "CapsLock", Keys.CapsLock }, { "+", Keys.Oemplus }, { "-", Keys.OemMinus },
            { ",", Keys.Oemcomma }, { ".", Keys.OemPeriod }
        };

        /// <summary>Devuelve false para textos vacios, botones del raton o nombres desconocidos.</summary>
        public static bool TryParse(string text, out Hotkey hotkey)
        {
            hotkey = new Hotkey();
            if (string.IsNullOrWhiteSpace(text))
                return false;

            bool ctrl = false, alt = false, shift = false;
            string rest = text.Trim();
            while (true)
            {
                int plus = rest.IndexOf('+');
                if (plus <= 0)
                    break;
                string modifier = rest.Substring(0, plus).Trim();
                if (Same(modifier, "Ctrl") || Same(modifier, "Control")) ctrl = true;
                else if (Same(modifier, "Alt")) alt = true;
                else if (Same(modifier, "Shift")) shift = true;
                else return false;
                rest = rest.Substring(plus + 1).Trim();
            }

            Keys key;
            if (!TryParseKey(rest, out key))
                return false;
            hotkey = new Hotkey(ctrl, alt, shift, key);
            return true;
        }

        private static bool TryParseKey(string name, out Keys key)
        {
            key = Keys.None;
            if (name.Length == 0 || name.StartsWith("MOUSE", StringComparison.OrdinalIgnoreCase))
                return false;
            if (name.Length == 1 && name[0] >= '0' && name[0] <= '9')
            {
                key = Keys.D0 + (name[0] - '0');
                return true;
            }
            if (Names.TryGetValue(name, out key))
                return true;
            // Enum.TryParse acepta numeros sueltos ("77"): esos no son nombres de tecla.
            return !char.IsDigit(name[0]) && Enum.TryParse(name, true, out key) && key != Keys.None;
        }

        public static string Format(Hotkey hotkey)
        {
            if (hotkey.IsEmpty)
                return "";
            return (hotkey.Ctrl ? "Ctrl+" : "") + (hotkey.Alt ? "Alt+" : "") + (hotkey.Shift ? "Shift+" : "") + KeyName(hotkey.Key);
        }

        public static string KeyName(Keys key)
        {
            if (key >= Keys.D0 && key <= Keys.D9)
                return ((char)('0' + (key - Keys.D0))).ToString();
            foreach (KeyValuePair<string, Keys> pair in Names)
            {
                if (pair.Value == key)
                    return pair.Key;
            }
            return key.ToString();
        }

        public static bool IsModifier(Keys key)
        {
            return key == Keys.ControlKey || key == Keys.Menu || key == Keys.ShiftKey
                || key == Keys.LWin || key == Keys.RWin;
        }

        /// <summary>
        /// Texto para una pulsacion. Null mientras solo haya modificadores. El
        /// teclado numerico se guarda como numero normal, igual que siempre.
        /// </summary>
        public static string FromKeyEvent(Keys key, bool ctrl, bool alt, bool shift)
        {
            if (IsModifier(key))
                return null;
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                key = Keys.D0 + (key - Keys.NumPad0);
            return Format(new Hotkey(ctrl, alt, shift, key));
        }

        /// <summary>MOUSE3, MOUSE4 y MOUSE5; null para los botones izquierdo y derecho.</summary>
        public static string FromMouse(MouseButtons button)
        {
            switch (button)
            {
                case MouseButtons.Middle: return "MOUSE3";
                case MouseButtons.XButton1: return "MOUSE4";
                case MouseButtons.XButton2: return "MOUSE5";
                default: return null;
            }
        }

        /// <summary>Compara dos textos sin que importen espacios ni mayusculas.</summary>
        public static bool AreSame(string a, string b)
        {
            Hotkey x, y;
            if (TryParse(a, out x) && TryParse(b, out y))
                return x.Equals(y);
            return !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b) && Same(a.Trim(), b.Trim());
        }

        private static bool Same(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}
