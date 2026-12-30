using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Dota_HotKeys.Overlay
{
    internal static class NativeMethods
    {
        public const int WS_EX_TOPMOST = 0x8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80;
        public const int WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x8000000;
        public const int GWL_EXSTYLE = -20;
        public const int WM_NCHITTEST = 0x84, WM_EXITSIZEMOVE = 0x232, HTCAPTION = 2;
        public const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOACTIVATE = 0x10;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct NativePoint { public int X, Y; }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BlendFunction { public byte Op, Flags, Alpha, Format; }

        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hWnd, out Rect rect);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hWnd, ref NativePoint point);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int index);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hWnd, int index, int value);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr hWnd, IntPtr screen, ref NativePoint location, ref Size size,
            IntPtr source, ref NativePoint sourcePoint, int colorKey, ref BlendFunction blend, int flags);

        /// <summary>Pone la imagen, con su transparencia, como contenido de la ventana.</summary>
        public static bool SetLayeredBitmap(IntPtr hWnd, Bitmap bitmap, Point location, byte opacity)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr memory = CreateCompatibleDC(screen);
            IntPtr handle = IntPtr.Zero, previous = IntPtr.Zero;
            try
            {
                handle = bitmap.GetHbitmap(Color.FromArgb(0));
                previous = SelectObject(memory, handle);
                NativePoint at = new NativePoint { X = location.X, Y = location.Y };
                NativePoint origin = new NativePoint();
                Size size = bitmap.Size;
                BlendFunction blend = new BlendFunction { Alpha = opacity, Format = 1 };
                return UpdateLayeredWindow(hWnd, screen, ref at, ref size, memory, ref origin, 0, ref blend, 2);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screen);
                if (handle != IntPtr.Zero)
                {
                    SelectObject(memory, previous);
                    DeleteObject(handle);
                }
                DeleteDC(memory);
            }
        }

        /// <summary>
        /// Mientras dura, el hilo trabaja en pixeles reales. Asi el aviso se ve nitido
        /// y en su sitio aunque Windows amplie la pantalla al 125 % o al 150 %.
        /// </summary>
        public sealed class RealPixels : IDisposable
        {
            private static bool _supported = true;
            private readonly IntPtr _previous;

            public RealPixels()
            {
                if (!_supported)
                    return;
                try
                {
                    _previous = SetThreadDpiAwarenessContext(new IntPtr(-4));
                    if (_previous == IntPtr.Zero)
                        _previous = SetThreadDpiAwarenessContext(new IntPtr(-3));
                }
                catch (EntryPointNotFoundException)
                {
                    // Anterior a Windows 10 1607.
                    _supported = false;
                }
            }

            public void Dispose()
            {
                if (_supported && _previous != IntPtr.Zero)
                    SetThreadDpiAwarenessContext(_previous);
            }
        }
    }
}
