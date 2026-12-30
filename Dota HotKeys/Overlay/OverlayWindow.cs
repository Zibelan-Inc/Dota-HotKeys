using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Ventana con las cuentas atras.</summary>
    public sealed class OverlayWindow : LayeredWindow
    {
        private readonly Func<string, Image> _icons;
        private readonly DotaWindow _dota;
        private string _painted;
        private Rectangle _area;
        private bool _moving;

        internal OverlayWindow(DotaWindow dota, Func<string, Image> icons)
        {
            _dota = dota;
            _icons = icons;
        }

        /// <summary>El jugador solto el aviso en otro sitio (fracciones de la zona de juego).</summary>
        public event Action<double, double> Moved;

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
                Rectangle area = _dota.AreaOrScreen();
                float zoom = Zoom(area, scale);
                Point location = OverlayRenderer.Place(ref rows, area, x, y, zoom);

                StringBuilder key = new StringBuilder();
                key.Append(location).Append(zoom).Append(opacity);
                foreach (OverlayRow row in rows)
                    key.Append('\n').Append(row.Fingerprint);
                string fingerprint = key.ToString();
                if (fingerprint == _painted && Visible)
                    return;

                _area = area;
                using (Bitmap bitmap = OverlayRenderer.Render(rows, zoom, _icons))
                    SetContent(bitmap, location, opacity);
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
