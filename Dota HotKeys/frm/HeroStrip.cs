using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.frm
{
    /// <summary>Una fila de fotos de heroes para elegir uno.</summary>
    internal sealed class HeroStrip : Control
    {
        private const int CardWidth = 52, CardHeight = 62;
        private readonly HeroPictures _pictures;
        private readonly IList<HeroInfo> _heroes;
        private int _hover = -1;
        private int _selected;

        public HeroStrip(HeroPictures pictures, IList<HeroInfo> heroes, int selected)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            // El teclado se queda en la zona de practica.
            SetStyle(ControlStyles.Selectable, false);
            _heroes = heroes;
            _selected = selected;
            _pictures = pictures;
            _pictures.Changed += Invalidate;
        }

        /// <summary>Se ha elegido otro heroe.</summary>
        public event Action<HeroInfo> Picked;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _pictures.Changed -= Invalidate;
            base.Dispose(disposing);
        }

        private float Step { get { return (float)Width / _heroes.Count; } }

        private int At(Point point)
        {
            int i = (int)(point.X / Step);
            return ClientRectangle.Contains(point) && i < _heroes.Count ? i : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SetHover(At(e.Location));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHover(-1);
        }

        private void SetHover(int hero)
        {
            if (hero == _hover)
                return;
            _hover = hero;
            Cursor = hero < 0 ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int hero = At(e.Location);
            if (e.Button != MouseButtons.Left || hero < 0 || hero == _selected)
                return;
            _selected = hero;
            Invalidate();
            if (Picked != null)
                Picked(_heroes[hero]);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Ui.Back);
            using (Font font = new Font("Segoe UI", 7f))
            using (SolidBrush muted = new SolidBrush(Ui.Muted))
            using (SolidBrush shade = new SolidBrush(Color.FromArgb(120, Ui.Back)))
            using (Pen edge = new Pen(Ui.Accent, 3))
            using (StringFormat center = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < _heroes.Count; i++)
                {
                    Rectangle card = new Rectangle((int)(i * Step + (Step - CardWidth) / 2), 2, CardWidth, CardHeight);
                    HeroPainter.Draw(g, _heroes[i], _pictures.Get(_heroes[i]), card);
                    bool lit = i == _selected || i == _hover;
                    if (!lit)
                        g.FillRectangle(shade, card);
                    if (i == _selected)
                        g.DrawRectangle(edge, card);
                    g.DrawString(_heroes[i].Name, font, lit ? Brushes.White : muted, new RectangleF(i * Step - 4, CardHeight + 5, Step + 8, 14), center);
                }
            }
        }
    }
}
