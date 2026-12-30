using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Properties;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Parrilla de heroes, por atributo. Al pasar el raton la foto crece y se mueve, como
    /// en el juego. Se pinta entera aqui: son 128 fotos, y un control para cada una es lento.
    /// </summary>
    public sealed class Heroes : UserControl
    {
        private const int Columns = 12;
        private static readonly Size Cell = new Size(37, 62);
        private static readonly Size Step = new Size(40, 66);

        private readonly HeroPictures _pictures = AppCore.Current.Pictures;
        private readonly List<KeyValuePair<Rectangle, HeroInfo>> _cells = new List<KeyValuePair<Rectangle, HeroInfo>>();
        private readonly HeroMovie _movie;
        // El video empieza cuando el raton se para: cruzar la parrilla no arranca veinte.
        private readonly Timer _delay = new Timer { Interval = 140 };
        private HeroInfo _hover;
        private Rectangle _card;
        // Todo lo que no cambia, ya pintado: encoger 128 fotos en cada movimiento del raton se nota.
        private Bitmap _sheet;

        public Heroes()
        {
            BackColor = Ui.Back;
            Size = new Size(1044, 547);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BuildCells();
            _movie = new HeroMovie(this, _pictures);
            _delay.Tick += (s, e) => PlayHover();
            _pictures.Changed += PicturesChanged;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _pictures.Changed -= PicturesChanged;
                _delay.Dispose();
                _movie.Dispose();
                DropSheet();
            }
            base.Dispose(disposing);
        }

        private static Point Corner(HeroAttribute attribute)
        {
            return new Point((int)attribute % 2 == 0 ? 30 : 536, (int)attribute < 2 ? 16 : 282);
        }

        private void BuildCells()
        {
            Dictionary<HeroAttribute, int> counts = new Dictionary<HeroAttribute, int>();
            foreach (HeroInfo hero in HeroCatalog.All)
            {
                int n;
                counts.TryGetValue(hero.Attribute, out n);
                counts[hero.Attribute] = n + 1;
                Point corner = Corner(hero.Attribute);
                Point at = new Point(corner.X + n % Columns * Step.Width, corner.Y + 28 + n / Columns * Step.Height);
                _cells.Add(new KeyValuePair<Rectangle, HeroInfo>(new Rectangle(at, Cell), hero));
            }
        }

        private void DropSheet()
        {
            if (_sheet != null)
                _sheet.Dispose();
            _sheet = null;
        }

        private void PicturesChanged()
        {
            DropSheet();
            Invalidate();
            if (_hover != null)
                _delay.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_sheet == null)
            {
                _sheet = new Bitmap(1044, 547);
                using (Graphics g = Graphics.FromImage(_sheet))
                {
                    g.Clear(BackColor);
                    DrawSheet(g);
                }
            }
            e.Graphics.DrawImage(_sheet, new Rectangle(Point.Empty, _sheet.Size), new Rectangle(Point.Empty, _sheet.Size), GraphicsUnit.Pixel);
            if (_hover != null)
                DrawCard(e.Graphics);
        }

        private void DrawSheet(Graphics g)
        {
            using (Font title = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (SolidBrush text = new SolidBrush(Ui.Muted))
            {
                foreach (HeroAttribute attribute in new[] { HeroAttribute.Strength, HeroAttribute.Agility, HeroAttribute.Intelligence, HeroAttribute.Universal })
                {
                    Point corner = Corner(attribute);
                    DrawAttribute(g, attribute, new Rectangle(corner.X, corner.Y + 4, 13, 13));
                    g.DrawString(HeroCatalog.AttributeText(attribute).ToUpper(), title, text, corner.X + 18, corner.Y + 2);
                }
            }
            foreach (KeyValuePair<Rectangle, HeroInfo> cell in _cells)
                HeroPainter.Draw(g, cell.Value, _pictures.Get(cell.Value), cell.Key);
            if (_pictures.DotaMissing)
            {
                using (Font small = new Font("Segoe UI", 8.25f))
                using (SolidBrush muted = new SolidBrush(Ui.Muted))
                    g.DrawString(Txt.Get("Para ver las fotos en movimiento, elige la carpeta de Dota 2 en TIEMPOS.", "To see moving pictures, pick your Dota 2 folder in TIMERS."), small, muted, 30, 518);
            }
        }

        private static void DrawAttribute(Graphics g, HeroAttribute attribute, Rectangle r)
        {
            switch (attribute)
            {
                case HeroAttribute.Strength: g.DrawImage(Resources.Strength, r); break;
                case HeroAttribute.Agility: g.DrawImage(Resources.Agility, r); break;
                case HeroAttribute.Intelligence: g.DrawImage(Resources.Inteligence, r); break;
                default:
                    // El de los universales junta los tres colores.
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    HeroAttribute[] three = { HeroAttribute.Strength, HeroAttribute.Agility, HeroAttribute.Intelligence };
                    for (int i = 0; i < 3; i++)
                    {
                        using (SolidBrush brush = new SolidBrush(HeroPainter.AttributeColor(three[i])))
                            g.FillPie(brush, r, -90 + 120 * i, 120);
                    }
                    g.SmoothingMode = SmoothingMode.Default;
                    break;
            }
        }

        // ---- Carta grande ----

        /// <summary>Marco de la carta con su nombre debajo.</summary>
        private Rectangle Frame
        {
            get { return new Rectangle(_card.X - 3, _card.Y - 3, _card.Width + 6, _card.Height + 32); }
        }

        private void DrawCard(Graphics g)
        {
            using (SolidBrush back = new SolidBrush(Color.FromArgb(18, 19, 21)))
            using (Pen edge = new Pen(HeroPainter.AttributeColor(_hover.Attribute), 2))
            using (Font font = new Font("Segoe UI", 9.75f, FontStyle.Bold))
            using (StringFormat center = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            {
                Rectangle frame = Frame;
                g.FillRectangle(back, frame);
                g.DrawRectangle(edge, frame.X + 1, frame.Y + 1, frame.Width - 2, frame.Height - 2);
                HeroPainter.Draw(g, _hover, _pictures.Get(_hover), _card);
                g.DrawString(_hover.Name, font, Brushes.White, new RectangleF(frame.X, _card.Bottom, frame.Width, frame.Bottom - _card.Bottom), center);
            }
        }

        private void Hover(HeroInfo hero, Rectangle cell)
        {
            if (hero == _hover)
                return;
            if (_hover != null)
                Invalidate(Frame);
            _delay.Stop();
            _movie.Stop();
            _hover = hero;
            Cursor = hero == null ? Cursors.Default : Cursors.Hand;
            if (hero == null)
                return;
            Size size = HeroPainter.Card;
            _card = new Rectangle(
                Math.Max(6, Math.Min(Width - size.Width - 6, cell.X + (cell.Width - size.Width) / 2)),
                Math.Max(6, Math.Min(Height - size.Height - 34, cell.Y + (cell.Height - size.Height) / 2)), size.Width, size.Height);
            Invalidate(Frame);
            _delay.Start();
        }

        private void PlayHover()
        {
            _delay.Stop();
            if (_hover != null)
                _movie.Play(_hover, _card);
        }

        // Manda la casilla que hay debajo del raton, aunque la carta grande la tape: asi se
        // puede pasar de un heroe al de al lado, como en Dota.
        private int CellAt(Point p)
        {
            return _cells.FindIndex(c => c.Key.Contains(p));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = CellAt(e.Location);
            // El hueco de 3 pixeles entre dos fotos no apaga la carta.
            if (i < 0 && _hover != null && _card.Contains(e.Location) && _cells.Exists(c => Rectangle.Inflate(c.Key, 2, 2).Contains(e.Location)))
                return;
            Hover(i < 0 ? null : _cells[i].Value, i < 0 ? Rectangle.Empty : _cells[i].Key);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Hover(null, Rectangle.Empty);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int i = CellAt(e.Location);
            if (i >= 0 && e.Button == MouseButtons.Left)
                frmMain.Instance.ShowPage(new ComboManager(_cells[i].Value.Number));
        }
    }
}
