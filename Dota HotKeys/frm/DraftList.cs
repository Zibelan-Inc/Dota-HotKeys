using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Draft;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Players;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Los mejores heroes contra los marcados: primero los del jugador y luego los demas.
    /// Se mueve con la rueda del raton.
    /// </summary>
    internal sealed class DraftList : Control
    {
        private const int HeadHeight = 34, RowHeight = 34, TitleHeight = 24, MineShown = 5;
        private const int EnemyAt = 146, EnemyWidth = 32;

        /// <summary>Una fila: un heroe o, si no lo hay, un titulo.</summary>
        private sealed class Row
        {
            public string Title;
            public Suggestion Pick;
            public bool Mine;
            public int Height { get { return Pick == null ? TitleHeight : RowHeight; } }
        }

        private readonly HeroPictures _pictures;
        private IList<HeroInfo> _enemies = new HeroInfo[0];
        private PlayerForm _own;
        private List<Row> _rows = new List<Row>();
        private string _message = "";
        private int _first, _wheel;

        public DraftList(HeroPictures pictures)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            // El teclado se queda en la parrilla, que es donde se escribe.
            SetStyle(ControlStyles.Selectable, false);
            _pictures = pictures;
            _pictures.Changed += Invalidate;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _pictures.Changed -= Invalidate;
            base.Dispose(disposing);
        }

        /// <summary>En vez de la lista, un texto.</summary>
        public void Say(string message)
        {
            _message = message;
            _rows = new List<Row>();
            Invalidate();
        }

        /// <param name="form">Como le va al jugador con cada heroe.</param>
        public void Show(IList<HeroInfo> enemies, List<Suggestion> picks, ICollection<HeroInfo> mine, PlayerForm form)
        {
            _own = form;
            _message = "";
            _enemies = enemies.ToList();
            _rows = new List<Row>();
            // Los suyos que no caben arriba salen con los demas, con su estrella.
            List<Suggestion> own = picks.Where(p => mine.Contains(p.Hero)).Take(MineShown).ToList();
            if (own.Count > 0)
            {
                _rows.Add(new Row { Title = Txt.Get("TUS HÉROES", "YOUR HEROES") });
                _rows.AddRange(own.Select(p => new Row { Pick = p, Mine = true }));
                _rows.Add(new Row { Title = Txt.Get("LOS DEMÁS", "THE REST") });
            }
            _rows.AddRange(picks.Except(own).Select(p => new Row { Pick = p, Mine = mine.Contains(p.Hero) }));
            _first = Math.Min(_first, Last);
            Invalidate();
        }

        /// <summary>Hasta donde se puede bajar.</summary>
        private int Last
        {
            get
            {
                int room = Height - HeadHeight, i = _rows.Count;
                while (i > 0 && (room -= _rows[i - 1].Height) >= 0)
                    i--;
                return i;
            }
        }

        public void ToTop()
        {
            _first = _wheel = 0;
            Invalidate();
        }

        public void ScrollBy(int delta)
        {
            // Tres filas por muesca de la rueda, que son 120; un panel tactil manda trozos.
            _wheel += delta;
            int rows = _wheel / 40;
            _wheel -= rows * 40;
            _first = Math.Max(0, Math.Min(Last, _first - rows));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Ui.Back);
            using (Font small = new Font("Segoe UI", 8.25f))
            using (Font text = new Font("Segoe UI", 9f))
            using (Font bold = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (SolidBrush muted = new SolidBrush(Ui.Muted))
            using (SolidBrush accent = new SolidBrush(Ui.Accent))
            using (SolidBrush good = new SolidBrush(Color.FromArgb(92, 210, 150)))
            using (SolidBrush bad = new SolidBrush(Color.FromArgb(255, 110, 96)))
            using (SolidBrush star = new SolidBrush(DraftGrid.StarColor))
            using (SolidBrush stripe = new SolidBrush(Color.FromArgb(37, 39, 42)))
            using (SolidBrush bar = new SolidBrush(Color.FromArgb(70, 74, 78)))
            using (StringFormat middle = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            using (StringFormat center = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                if (_message.Length > 0)
                {
                    g.DrawString(_message, text, muted, new RectangleF(0, 4, Width, Height));
                    return;
                }
                int totalAt = EnemyAt + DraftBoard.TeamSize * EnemyWidth;
                for (int i = 0; i < _enemies.Count; i++)
                    HeroPainter.Draw(g, _enemies[i], _pictures.Get(_enemies[i]), new Rectangle(EnemyAt + i * EnemyWidth + 5, 1, 22, 29));
                if (_enemies.Count > 0)
                    g.DrawString(Txt.Get("Ventaja contra", "Edge against"), small, muted, new RectangleF(30, 0, EnemyAt - 30, HeadHeight), middle);
                g.DrawString("Total", small, muted, new RectangleF(totalAt, 0, Width - totalAt - 8, HeadHeight), center);

                int y = HeadHeight, last = _first;
                for (int i = _first; i < _rows.Count && y + _rows[i].Height <= Height; i++, last = i)
                {
                    Row row = _rows[i];
                    if (row.Pick == null)
                    {
                        g.DrawString(row.Title, small, accent, new RectangleF(0, y, Width, row.Height), middle);
                        y += row.Height;
                        continue;
                    }
                    Suggestion pick = row.Pick;
                    if (i % 2 == 0)
                        g.FillRectangle(stripe, 0, y, Width - 8, RowHeight);
                    HeroPainter.Draw(g, pick.Hero, _pictures.Get(pick.Hero), new Rectangle(4, y + 2, 23, 30));
                    if (row.Mine)
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.FillPolygon(star, DraftGrid.Star(22, y + 7, 5));
                        g.SmoothingMode = SmoothingMode.Default;
                    }
                    g.DrawString(pick.Hero.Name, bold, Brushes.White, new RectangleF(30, y + 1, EnemyAt - 30, 18), middle);
                    HeroForm yours = row.Mine ? _own.With(pick.Hero.Id) : null;
                    g.DrawString(yours != null ? Txt.Get("tú, ", "you, ") + PlayerTexts.Percent(yours) + Txt.Get(" en ", " in ") + yours.Games
                        : Txt.Get("gana el ", "wins ") + pick.WinRate.ToString("0.0") + " %", small, muted, new RectangleF(30, y + 16, EnemyAt - 30, 16), middle);
                    for (int n = 0; n < pick.Against.Length; n++)
                        g.DrawString(Points(pick.Against[n]), small, Tint(pick.Against[n], good, bad, muted), new RectangleF(EnemyAt + n * EnemyWidth - 2, y, EnemyWidth + 4, RowHeight), center);
                    g.DrawString(Points(pick.Score), bold, Tint(pick.Score, good, bad, muted), new RectangleF(totalAt, y, Width - totalAt - 8, RowHeight), center);
                    y += RowHeight;
                }

                if (Last > 0)
                {
                    float track = Height - HeadHeight, size = Math.Max(24, track * (last - _first) / _rows.Count);
                    g.FillRectangle(bar, Width - 5, HeadHeight + (track - size) * _first / Last, 4, size);
                }
            }
        }

        private static string Points(double value)
        {
            return (value >= 0.05 ? "+" : "") + value.ToString("0.0").Replace("-0.0", "0.0").Replace("-0,0", "0,0");
        }

        private static Brush Tint(double value, Brush good, Brush bad, Brush even)
        {
            return value >= 0.5 ? good : value <= -0.5 ? bad : even;
        }
    }
}
