using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.frm
{
    /// <summary>La foto grande de la pagina de un heroe, en movimiento.</summary>
    internal sealed class HeroPortrait : Control
    {
        private readonly HeroPictures _pictures;
        private readonly HeroMovie _movie;
        private HeroInfo _hero;

        public HeroPortrait(HeroPictures pictures)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
            Size = HeroPainter.Card;
            _pictures = pictures;
            _pictures.Changed += Restart;
            _movie = new HeroMovie(this, pictures);
        }

        public void ShowHero(HeroInfo hero)
        {
            _hero = hero;
            Restart();
        }

        private void Restart()
        {
            if (_hero == null)
                return;
            Invalidate();
            _movie.Play(_hero, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_hero != null)
                HeroPainter.Draw(e.Graphics, _hero, _pictures.Get(_hero), ClientRectangle);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _pictures.Changed -= Restart;
                _movie.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
