using System;
using System.Drawing;
using System.Windows.Forms;

namespace Dota_HotKeys.Overlay
{
    /// <summary>
    /// Ventana encima del juego: siempre delante, sin quitarle el foco y sin recibir los
    /// clics, que pasan a Dota. Dota tiene que estar en modo "Ventana sin bordes"; en
    /// pantalla completa exclusiva no se ve ninguna ventana.
    /// </summary>
    public abstract class LayeredWindow : Form
    {
        protected LayeredWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Text = "Dota HotKeys";
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_TOOLWINDOW
                           | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOPMOST;
                return p;
            }
        }

        /// <summary>Cambia el contenido de la ventana y la deja delante del juego.</summary>
        protected void SetContent(Bitmap bitmap, Point location, double opacity)
        {
            if (!Visible)
                Show();
            NativeMethods.SetLayeredBitmap(Handle, bitmap, location, (byte)Math.Round(opacity * 255));
            // Dota se pone a veces por delante al cambiar de ventana.
            NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }

        /// <summary>Tamano 1 en una pantalla de 1080 lineas.</summary>
        protected static float Zoom(Rectangle area, double scale)
        {
            return (float)Math.Max(0.6, area.Height / 1080.0 * scale);
        }
    }
}
