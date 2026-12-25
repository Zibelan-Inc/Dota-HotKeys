using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace Dota_HotKeys.Overlay
{
    /// <summary>
    /// Ventana del aviso: siempre encima, sin quitar el foco al juego y sin
    /// recibir los clics, que pasan a Dota. Dota tiene que estar en modo
    /// "Ventana sin bordes"; en pantalla completa exclusiva no se ve ninguna ventana.
    /// </summary>
    public sealed class OverlayWindow : Form
    {
        private readonly Image _roshanIcon;
        private readonly DotaWindow _dota = new DotaWindow();
        private string _painted;
        private Rectangle _area;
        private bool _moving;

        public OverlayWindow(Image roshanIcon)
        {
            _roshanIcon = roshanIcon;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Text = "Dota HotKeys";
        }

        /// <summary>El jugador solto el aviso en otro sitio (fracciones de la zona de juego).</summary>
        public event Action<double, double> Moved;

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

        /// <summary>Modo de colocar: el aviso se puede arrastrar con el raton.</summary>
        public bool Moving
        {
            get { return _moving; }
            set
            {
                if (_moving == value)
                    return;
                _moving = value;
                _painted = null;
                if (!IsHandleCreated)
                    return;
                int style = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
                style = value ? style & ~NativeMethods.WS_EX_TRANSPARENT : style | NativeMethods.WS_EX_TRANSPARENT;
                NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, style);
            }
        }

        public bool DotaInFront()
        {
            return _dota.IsForeground();
        }

        /// <summary>Pinta las filas en su sitio, o esconde el aviso si no hay ninguna.</summary>
        public void Present(IList<OverlayRow> rows, double x, double y, double scale, double opacity)
        {
            if (rows.Count == 0)
            {
                HideOverlay();
                return;
            }
            using (new NativeMethods.RealPixels())
            {
                Rectangle area = _dota.Area() ?? Screen.PrimaryScreen.Bounds;
                float zoom = (float)Math.Max(0.6, area.Height / 1080.0 * scale);
                Size size = OverlayRenderer.Measure(rows.Count, zoom);
                // La posicion marca la esquina de abajo a la izquierda: el aviso crece
                // hacia arriba y nunca tapa el minimapa.
                int left = area.X + (int)(x * area.Width);
                int bottom = area.Y + (int)(y * area.Height);
                Point location = new Point(
                    Math.Max(area.Left, Math.Min(area.Right - size.Width, left)),
                    Math.Max(area.Top, Math.Min(area.Bottom - size.Height, bottom - size.Height)));

                StringBuilder key = new StringBuilder();
                key.Append(location).Append(zoom).Append(opacity);
                foreach (OverlayRow row in rows)
                    key.Append('\n').Append(row.Fingerprint);
                string fingerprint = key.ToString();
                if (fingerprint == _painted && Visible)
                    return;

                _area = area;
                if (!Visible)
                    Show();
                using (Bitmap bitmap = OverlayRenderer.Render(rows, zoom, _roshanIcon))
                    NativeMethods.SetLayeredBitmap(Handle, bitmap, location, (byte)Math.Round(opacity * 255));
                // Dota se pone a veces por delante al cambiar de ventana.
                NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
                _painted = fingerprint;
            }
        }

        public void HideOverlay()
        {
            _painted = null;
            if (Visible)
                Hide();
        }

        protected override void WndProc(ref Message m)
        {
            if (_moving && m.Msg == NativeMethods.WM_NCHITTEST)
            {
                m.Result = new IntPtr(NativeMethods.HTCAPTION);
                return;
            }
            base.WndProc(ref m);
            if (_moving && m.Msg == NativeMethods.WM_EXITSIZEMOVE)
                ReportMove();
        }

        private void ReportMove()
        {
            NativeMethods.Rect r;
            using (new NativeMethods.RealPixels())
            {
                if (!NativeMethods.GetWindowRect(Handle, out r) || _area.Width == 0 || _area.Height == 0)
                    return;
            }
            Action<double, double> moved = Moved;
            if (moved != null)
                moved((double)(r.Left - _area.X) / _area.Width, (double)(r.Bottom - _area.Y) / _area.Height);
        }
    }
}
