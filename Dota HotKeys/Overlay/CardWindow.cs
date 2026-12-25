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

        public void Present(Card card, double scale, double opacity)
        {
            using (new NativeMethods.RealPixels())
            {
                Rectangle area = _dota.AreaOrScreen();
                float zoom = Zoom(area, scale);
                string fingerprint = area + "|" + zoom + "|" + opacity + "|" + card.Fingerprint;
                if (fingerprint == _painted && Visible)
                    return;
                using (Bitmap bitmap = CardRenderer.Render(card, zoom, (int)(area.Height * 0.6)))
                {
                    int margin = (int)(area.Width * 0.01);
                    SetContent(bitmap, new Point(_left ? area.Left + margin : area.Right - bitmap.Width - margin, area.Top + (int)(area.Height * 0.1)), opacity);
                }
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
