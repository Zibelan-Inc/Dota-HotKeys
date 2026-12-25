using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Sabe si Dota esta en primer plano y que trozo de pantalla ocupa.</summary>
    internal sealed class DotaWindow
    {
        private IntPtr _checked;
        private bool _checkedIsDota;
        private IntPtr _dota;

        /// <summary>Dota es la ventana activa ahora mismo.</summary>
        public bool IsForeground()
        {
            IntPtr window = NativeMethods.GetForegroundWindow();
            if (window != _checked)
            {
                _checked = window;
                _checkedIsDota = window != IntPtr.Zero && IsDotaProcess(window);
            }
            if (_checkedIsDota)
                _dota = window;
            return _checkedIsDota;
        }

        /// <summary>Zona de juego o, si no se ve Dota, la pantalla principal.</summary>
        public Rectangle AreaOrScreen()
        {
            return Area() ?? Screen.PrimaryScreen.Bounds;
        }

        /// <summary>Zona de juego en pixeles, o null si no hay ventana de Dota a la vista.</summary>
        private Rectangle? Area()
        {
            if (_dota == IntPtr.Zero || !NativeMethods.IsWindow(_dota) || NativeMethods.IsIconic(_dota))
                return null;
            NativeMethods.Rect client;
            NativeMethods.NativePoint origin = new NativeMethods.NativePoint();
            if (!NativeMethods.GetClientRect(_dota, out client) || !NativeMethods.ClientToScreen(_dota, ref origin))
                return null;
            if (client.Right < 640 || client.Bottom < 400)
                return null;
            return new Rectangle(origin.X, origin.Y, client.Right, client.Bottom);
        }

        private static bool IsDotaProcess(IntPtr window)
        {
            uint id;
            NativeMethods.GetWindowThreadProcessId(window, out id);
            try
            {
                using (Process process = Process.GetProcessById((int)id))
                    return string.Equals(process.ProcessName, "dota2", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                // El proceso acaba de cerrarse, o es del sistema.
                return false;
            }
        }
    }
}
