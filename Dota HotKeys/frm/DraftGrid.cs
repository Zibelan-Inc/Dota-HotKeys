using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Draft;

namespace Dota_HotKeys.frm
{
    /// <summary>Lo que hace un clic en la parrilla. Choose es de OBJETOS: el heroe que se mira.</summary>
    internal enum DraftMark { Enemy, Gone, Mine, Choose }

    /// <summary>
    /// Todos los heroes en pequeno, para marcarlos con el raton o escribiendo su nombre.
    /// </summary>
    internal sealed class DraftGrid : Control
    {
        private const int Columns = 18, StepX = 33, StepY = 53, RowGap = 8;
        private static readonly Size Cell = new Size(30, 50);
        internal static readonly Color StarColor = Color.FromArgb(255, 205, 70);

        private readonly AppCore _core = AppCore.Current;
        private readonly List<KeyValuePair<Rectangle, HeroInfo>> _cells = new List<KeyValuePair<Rectangle, HeroInfo>>();
        private HashSet<HeroInfo> _mine;
        private HeroInfo _hover;
        private string _typed = "";
        // Las fotos ya encogidas: hacerlo en cada pintada se nota.
        private Bitmap _sheet;

        public DraftGrid()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true;
            int y = 0;
            foreach (IGrouping<HeroAttribute, HeroInfo> group in HeroCatalog.All.GroupBy(h => h.Attribute))
            {
                int n = 0;
                foreach (HeroInfo hero in group)
                {
                    _cells.Add(new KeyValuePair<Rectangle, HeroInfo>(new Rectangle(new Point(n % Columns * StepX, y + n / Columns * StepY), Cell), hero));
                    n++;
                }
                y += (n + Columns - 1) / Columns * StepY + RowGap;
            }
            Size = new Size(Columns * StepX, y - RowGap);
            Mark = DraftMark.Enemy;
            RightMark = DraftMark.Gone;
            _mine = _core.MyHeroes();
            _core.Draft.Changed += Invalidate;
            _core.Pictures.Changed += PicturesChanged;
        }

        /// <summary>Lo que marca el boton izquierdo.</summary>
        public DraftMark Mark { get; set; }

        /// <summary>Lo que marca el derecho.</summary>
        public DraftMark RightMark { get; set; }
        /// <summary>El heroe que se mira en OBJETOS, o null.</summary>
        public HeroInfo Chosen { get; private set; }

        public void Choose(HeroInfo hero)
        {
            Chosen = hero;
            Invalidate();
        }

        /// <summary>Se eligio otro heroe con el raton o el teclado.</summary>
        public event Action ChosenChanged;
        /// <summary>El jugador marco o quito un heroe suyo.</summary>
        public event Action MineChanged;
        /// <summary>Hay otro texto que ensenar debajo.</summary>
        public event Action HintChanged;

        /// <summary>Lo que se esta escribiendo o, si nada, el heroe que hay bajo el raton.</summary>
        public string Hint
        {
            get
            {
                if (_typed.Length == 0)
                    return _hover == null ? "" : _hover.Name;
                HeroInfo found = Found();
                return Txt.Get("Buscar: ", "Search: ") + _typed + (found == null ? Txt.Get("  (ninguno)", "  (none)") : "  →  " + found.Name + Txt.Get("  (Intro lo marca)", "  (Enter marks it)"));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _core.Draft.Changed -= Invalidate;
                _core.Pictures.Changed -= PicturesChanged;
                DropSheet();
            }
            base.Dispose(disposing);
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
        }

        // ---- Marcar ----

        private void Apply(HeroInfo hero, DraftMark mark)
        {
            if (mark == DraftMark.Gone)
            {
                _core.Draft.ToggleGone(hero);
            }
            else if (mark == DraftMark.Enemy)
            {
                if (!_core.Draft.ToggleEnemy(hero))
                    System.Media.SystemSounds.Beep.Play();
            }
            else if (mark == DraftMark.Choose)
            {
                Choose(hero);
                if (ChosenChanged != null)
                    ChosenChanged();
            }
            else
            {
                _core.ToggleMyHero(hero);
                _mine = _core.MyHeroes();
                Invalidate();
                if (MineChanged != null)
                    MineChanged();
            }
        }

        private HeroInfo At(Point p)
        {
            return _cells.Where(c => c.Key.Contains(p)).Select(c => c.Value).FirstOrDefault();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            HeroInfo hero = At(e.Location);
            if (hero == null || (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right))
                return;
            Type("");
            Apply(hero, e.Button == MouseButtons.Left ? Mark : RightMark);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SetHover(At(e.Location));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHover(null);
        }

        private void SetHover(HeroInfo hero)
        {
            if (hero == _hover)
                return;
            _hover = hero;
            Cursor = hero == null ? Cursors.Default : Cursors.Hand;
            Invalidate();
            ShowHint();
        }

        private void ShowHint()
        {
            if (HintChanged != null)
                HintChanged();
        }

        // ---- Escribir el nombre ----

        private void Type(string text)
        {
            if (text == _typed)
                return;
            _typed = text;
            Invalidate();
            ShowHint();
        }

        /// <summary>Vale el principio de cualquier palabra del nombre, o sus iniciales.</summary>
        internal static bool Matches(HeroInfo hero, string typed)
        {
            string[] words = hero.Name.Split(' ', '-');
            return hero.Name.StartsWith(typed, StringComparison.OrdinalIgnoreCase)
                || words.Any(w => w.StartsWith(typed, StringComparison.OrdinalIgnoreCase))
                || string.Concat(words.Where(w => w.Length > 0).Select(w => w[0])).Equals(typed, StringComparison.OrdinalIgnoreCase);
        }

        private HeroInfo Found()
        {
            return _typed.Length == 0 ? null
                : HeroCatalog.All.Where(h => Matches(h, _typed)).OrderByDescending(h => h.Name.StartsWith(_typed, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Enter || keyData == Keys.Escape || base.IsInputKey(keyData);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            e.Handled = true;
            if (e.KeyChar == (char)Keys.Enter)
            {
                HeroInfo found = Found();
                Type("");
                if (found != null)
                    Apply(found, Mark);
            }
            else if (e.KeyChar == (char)Keys.Escape)
                Type("");
            else if (e.KeyChar == (char)Keys.Back)
                Type(_typed.Length == 0 ? "" : _typed.Substring(0, _typed.Length - 1));
            else if (char.IsLetter(e.KeyChar) || e.KeyChar == '\'' || e.KeyChar == '-' || (e.KeyChar == ' ' && _typed.Length > 0))
                Type(_typed + e.KeyChar);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        // ---- Pintar ----

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (_sheet == null)
            {
                _sheet = new Bitmap(Width, Height);
                using (Graphics sheet = Graphics.FromImage(_sheet))
                {
                    sheet.Clear(Ui.Back);
                    foreach (KeyValuePair<Rectangle, HeroInfo> cell in _cells)
                        HeroPainter.Draw(sheet, cell.Value, _core.Pictures.Get(cell.Value), cell.Key);
                }
            }
            g.DrawImage(_sheet, new Rectangle(Point.Empty, _sheet.Size), new Rectangle(Point.Empty, _sheet.Size), GraphicsUnit.Pixel);

            HeroInfo found = Found();
            using (SolidBrush shade = new SolidBrush(Color.FromArgb(190, Ui.Back)))
            using (SolidBrush star = new SolidBrush(StarColor))
            using (SolidBrush red = new SolidBrush(Ui.Bad))
            using (Pen enemy = new Pen(Ui.Bad, 3))
            using (Pen own = new Pen(Ui.Accent, 3))
            using (Pen cross = new Pen(Color.FromArgb(150, 156, 160), 2))
            using (Pen light = new Pen(Color.White, 2))
            using (Font font = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                foreach (KeyValuePair<Rectangle, HeroInfo> cell in _cells)
                {
                    Rectangle r = cell.Key;
                    HeroInfo hero = cell.Value;
                    int order = _core.Draft.Enemies.IndexOf(hero);
                    bool gone = _core.Draft.IsGone(hero);
                    if (gone || (_typed.Length > 0 && !Matches(hero, _typed)))
                        g.FillRectangle(shade, r);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    if (gone)
                    {
                        g.DrawLine(cross, r.X + 7, r.Y + 17, r.Right - 7, r.Bottom - 17);
                        g.DrawLine(cross, r.Right - 7, r.Y + 17, r.X + 7, r.Bottom - 17);
                    }
                    if (_mine.Contains(hero))
                        g.FillPolygon(star, Star(r.Right - 7, r.Y + 7, 6));
                    g.SmoothingMode = SmoothingMode.Default;
                    if (order >= 0)
                    {
                        g.DrawRectangle(enemy, r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
                        Rectangle tag = new Rectangle(r.X, r.Bottom - 14, 13, 14);
                        g.FillRectangle(red, tag);
                        g.DrawString((order + 1).ToString(), font, Brushes.White, new RectangleF(tag.X, tag.Y, tag.Width + 1, tag.Height), center);
                    }
                    if (hero == Chosen)
                        g.DrawRectangle(own, r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
                    if (hero == found || (found == null && hero == _hover))
                        g.DrawRectangle(light, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
                }
            }
        }

        internal static PointF[] Star(float x, float y, float radius)
        {
            PointF[] points = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double angle = Math.PI * (i * 36 - 90) / 180;
                float length = i % 2 == 0 ? radius : radius * 0.45f;
                points[i] = new PointF(x + (float)Math.Cos(angle) * length, y + (float)Math.Sin(angle) * length);
            }
            return points;
        }
    }
}
