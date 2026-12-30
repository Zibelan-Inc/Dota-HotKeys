using System;
using System.Drawing;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Ensena una tarjeta a un lado del juego, por debajo de la barra de arriba.</summary>
    public sealed class CardWindow : LayeredWindow
    {
        private readonly DotaWindow _dota;
        private readonly bool _left;
        private string _painted;

        internal CardWindow(DotaWindow dota, bool left)
        {
            _dota = dota;
            _left = left;
        }

        /// <summary>De donde salen los iconos de los objetos; null si no se usan.</summary>
        public Func<string, Image> Pictures;

        /// <param name="rowsX">Donde esta el aviso de los tiempos, para no taparse; null si no hay.</param>
        public void Present(Card card, double scale, double opacity, double? rowsX = null, double rowsY = 0)
        {
            using (new NativeMethods.RealPixels())
            {
                Rectangle area = _dota.AreaOrScreen();
                float zoom = Zoom(area, scale);
                string fingerprint = area + "|" + zoom + "|" + opacity + "|" + rowsX + "|" + rowsY + "|" + card.Fingerprint;
                if (fingerprint == _painted && Visible)
                    return;
                int margin = (int)(area.Width * 0.01), left = area.Left + margin, top = area.Top + (int)(area.Height * 0.1), most = (int)(area.Height * 0.6);
                if (_left && rowsX.HasValue)
                    CardRenderer.Avoid(area, rowsX.Value, rowsY, zoom, top, ref left, ref most);
                using (Bitmap bitmap = CardRenderer.Render(card, zoom, most, Pictures))
                    SetContent(bitmap, new Point(_left ? left : area.Right - bitmap.Width - margin, top), opacity);
                _painted = fingerprint;
            }
        }

        public void HideCard()
        {
            _painted = null;
            if (Visible)
                Hide();
        }
    }
}
