using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Items;
using Dota_HotKeys.Overlay;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// El plan de compras de un heroe: con que empieza, lo que sigue y lo que sirve contra los
    /// rivales. Se mueve con la rueda del raton.
    /// </summary>
    internal sealed class ItemList : Control
    {
        private const int RowHeight = 34, TitleHeight = 24, IconWidth = 40, IconHeight = 29;

        /// <summary>Un titulo (sin objeto) o un objeto.</summary>
        private sealed class Row
        {
            public GameItem Item;
            public string Text, Under, Right;
            public bool Strong;
            public int Height { get { return Item == null ? TitleHeight : RowHeight; } }
        }

        private readonly ItemPictures _pictures;
        private List<Row> _rows = new List<Row>();
        private string _message = "";
        private int _first, _wheel;

        public ItemList(ItemPictures pictures)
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

        /// <param name="watch">Lo que lleva el jugador, si es la partida en curso; si no, null.</param>
        public void Show(ItemGuide guide, ItemWatch watch)
        {
            _message = "";
            _rows = new List<Row>();
            bool begun = watch != null;
            if (guide.Start.Count > 0 && !begun)
            {
                Title(Txt.Get("COMPRA INICIAL", "STARTING ITEMS") + " · " + guide.Start.Sum(i => i.Cost) + Txt.Get(" de oro", " gold"));
                foreach (IGrouping<string, GameItem> same in guide.Start.GroupBy(i => i.Key))
                    _rows.Add(new Row { Item = same.First(), Text = ItemTexts.Several(same.ToList()), Right = same.Sum(i => i.Cost).ToString() });
            }
            Title(guide.Steps.Count == 0 ? Txt.Get("YA TIENES TODO LO HABITUAL", "YOU HAVE ALL THE USUAL ITEMS") : Txt.Get("LO SIGUIENTE, EN ORDEN", "NEXT, IN ORDER"));
            foreach (PlanStep step in guide.Steps)
            {
                bool now = begun && step == guide.Next;
                int missing = now ? guide.CostLeft - watch.Gold : 0;
                string when = ItemTexts.When(step, guide);
                _rows.Add(new Row
                {
                    Item = step.Item,
                    Text = step.Item.Name,
                    Under = step.Against != null ? ItemTexts.Why(step.Against) : when.Length > 0 ? when : null,
                    Right = !now ? step.Item.Cost.ToString("N0") : missing <= 0 ? Txt.Get("¡Ya!", "Now!") : Txt.Get("faltan ", "") + missing.ToString("N0") + Txt.Get("", " to go"),
                    Strong = now
                });
            }
            List<Answer> answers = guide.Against(watch == null ? new string[0] : watch.Done, 5);
            if (answers.Count > 0)
                Title(Txt.Get("CONTRA TUS RIVALES", "AGAINST YOUR ENEMIES"));
            _rows.AddRange(answers.Select(a => new Row { Item = a.Item, Text = a.Item.Name, Under = ItemTexts.Why(a), Right = a.Item.Cost.ToString("N0") }));
            _first = Math.Min(_first, Last);
            Invalidate();
        }

        private void Title(string text)
        {
            _rows.Add(new Row { Text = text });
        }

        /// <summary>Hasta donde se puede bajar.</summary>
        private int Last
        {
            get
            {
                int room = Height, i = _rows.Count;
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
            using (SolidBrush stripe = new SolidBrush(Color.FromArgb(37, 39, 42)))
            using (SolidBrush bar = new SolidBrush(Color.FromArgb(70, 74, 78)))
            using (StringFormat middle = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            using (StringFormat right = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                if (_message.Length > 0)
                {
                    g.DrawString(_message, text, muted, new RectangleF(0, 4, Width, Height));
                    return;
                }
                int y = 0, last = _first;
                for (int i = _first; i < _rows.Count && y + _rows[i].Height <= Height; i++, last = i)
                {
                    Row row = _rows[i];
                    if (row.Item == null)
                    {
                        g.DrawString(row.Text, small, accent, new RectangleF(0, y, Width, row.Height), middle);
                        y += row.Height;
                        continue;
                    }
                    if (i % 2 == 0)
                        g.FillRectangle(stripe, 0, y, Width - 8, RowHeight);
                    DrawIcon(g, row.Item, new Rectangle(4, y + 2, IconWidth, IconHeight));
                    float after = g.MeasureString(row.Right, row.Strong ? bold : text).Width + 14, x = IconWidth + 10, width = Width - 8 - x - after;
                    g.DrawString(row.Text, bold, Brushes.White, new RectangleF(x, row.Under == null ? y : y + 1, width, row.Under == null ? RowHeight : 18), middle);
                    if (row.Under != null)
                        g.DrawString(row.Under, small, muted, new RectangleF(x, y + 16, width, 16), middle);
                    g.DrawString(row.Right, row.Strong ? bold : text, row.Strong ? good : muted, new RectangleF(0, y, Width - 14, RowHeight), right);
                    y += RowHeight;
                }
                if (Last > 0)
                {
                    float size = Math.Max(24, (float)Height * (last - _first) / _rows.Count);
                    g.FillRectangle(bar, Width - 5, (Height - size) * _first / Last, 4, size);
                }
            }
        }

        private void DrawIcon(Graphics g, GameItem item, Rectangle box)
        {
            Image image = _pictures.Get(item.Key);
            if (image != null)
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(image, box);
                return;
            }
            string initials = string.Concat(item.Name.Split(' ', '-').Where(w => w.Length > 0 && char.IsLetterOrDigit(w[0])).Take(3).Select(w => char.ToUpper(w[0])));
            using (SolidBrush back = new SolidBrush(Color.FromArgb(62, 66, 72)))
            using (Font font = new Font("Segoe UI", 8.25f, FontStyle.Bold))
            using (StringFormat center = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.FillRectangle(back, box);
                g.DrawString(initials, font, Brushes.White, box, center);
            }
        }
    }
}
