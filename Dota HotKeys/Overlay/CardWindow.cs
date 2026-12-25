using System;
using System.Drawing;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Ensena una tarjeta a la derecha del juego, por debajo de la barra de arriba.</summary>
    public sealed class CardWindow : LayeredWindow
    {
        private readonly DotaWindow _dota;
        private string _painted;

        internal CardWindow(DotaWindow dota)
        {
            _dota = dota;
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
                    SetContent(bitmap, new Point(area.Right - bitmap.Width - (int)(area.Width * 0.01), area.Top + (int)(area.Height * 0.1)), opacity);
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
