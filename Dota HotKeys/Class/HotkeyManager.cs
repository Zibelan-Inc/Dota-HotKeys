using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Atajos globales. Cada uno tiene un nombre, asi que volver a registrarlo
    /// lo sustituye y soltarlo siempre suelta el que toca.
    /// </summary>
    public sealed class HotkeyManager : NativeWindow, IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private sealed class Binding
        {
            public int Id;
            public Hotkey Hotkey;
            public Action Action;
        }

        private readonly Dictionary<string, Binding> _byName = new Dictionary<string, Binding>();
        private int _nextId = 1;

        public HotkeyManager()
        {
            CreateHandle(new CreateParams { Caption = "Dota HotKeys" });
        }

        /// <summary>
        /// Registra el atajo escrito en <paramref name="text"/>. Un texto vacio solo
        /// quita el que hubiera. Devuelve null si todo fue bien o el motivo del fallo.
        /// </summary>
        public string Bind(string name, string text, Action action)
        {
            Unbind(name);
            if (string.IsNullOrWhiteSpace(text))
                return null;

            Hotkey hotkey;
            if (!HotkeyText.TryParse(text, out hotkey))
                return Txt.Get("\"" + text + "\" no se puede usar como atajo global.",
                               "\"" + text + "\" cannot be used as a global hotkey.");

            uint modifiers = MOD_NOREPEAT | (hotkey.Alt ? MOD_ALT : 0) | (hotkey.Ctrl ? MOD_CONTROL : 0) | (hotkey.Shift ? MOD_SHIFT : 0);
            int id = _nextId++;
            try
            {
                if (!RegisterHotKey(Handle, id, modifiers, (uint)hotkey.Key))
                {
                    string reason = new Win32Exception(Marshal.GetLastWin32Error()).Message;
                    return Txt.Get("No se pudo registrar " + text + ": " + reason, "Could not register " + text + ": " + reason);
                }
            }
            catch (TypeLoadException ex)
            {
                return ex.Message;
            }
            _byName[name] = new Binding { Id = id, Hotkey = hotkey, Action = action };
            return null;
        }

        public void Unbind(string name)
        {
            Binding binding;
            if (!_byName.TryGetValue(name, out binding))
                return;
            UnregisterHotKey(Handle, binding.Id);
            _byName.Remove(name);
        }

        /// <summary>Suelta todos los atajos cuyo nombre empieza por el prefijo.</summary>
        public void UnbindGroup(string prefix)
        {
            foreach (string name in new List<string>(_byName.Keys))
            {
                if (name.StartsWith(prefix, StringComparison.Ordinal))
                    Unbind(name);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                foreach (Binding binding in _byName.Values)
                {
                    if (binding.Id == id)
                    {
                        // La accion puede registrar o soltar atajos: salir del bucle antes de llamarla.
                        Action action = binding.Action;
                        try { action(); }
                        catch (Exception ex) { AppLog.Error(binding.Hotkey.ToString(), ex); }
                        break;
                    }
                }
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            UnbindGroup("");
            DestroyHandle();
        }
    }
}
