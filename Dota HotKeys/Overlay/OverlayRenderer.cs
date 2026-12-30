using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Overlay
{
    public sealed class OverlayRow
    {
        public string Id;
        public string Title;
        public string Detail;
        public string Value;
        public ObjectivePhase Phase;
        /// <summary>Foto del heroe o del objeto, en vez del icono. Solo vale mientras se pinta.</summary>
        public Image Picture;
        /// <summary>Solo se ve un rato; las demas estan siempre.</summary>
        public bool Passing;

        /// <summary>Dos filas con la misma huella se pintan igual.</summary>
        public string Fingerprint
        {
            get { return Id + "|" + Title + "|" + Detail + "|" + Value + "|" + Phase + (Picture == null ? "" : "|foto"); }
        }
    }

    /// <summary>Pinta las filas del aviso en una imagen transparente.</summary>
    public static class OverlayRenderer
    {
        private const float RowWidth = 218, RowHeight = 38, Gap = 4, Radius = 7;

        internal static readonly Color Back = Color.FromArgb(222, 31, 32, 35);
        internal static readonly Color Muted = Color.FromArgb(175, 180, 186);

        public static Color PhaseColor(ObjectivePhase phase)
        {
            switch (phase)
            {
                case ObjectivePhase.Soon: return Color.FromArgb(255, 193, 64);
                case ObjectivePhase.Maybe: return Color.FromArgb(255, 122, 69);
                case ObjectivePhase.Up:
                case ObjectivePhase.Chance:
                case ObjectivePhase.Now: return Color.FromArgb(42, 171, 160);
                default: return Color.FromArgb(100, 88, 255);
            }
        }

        public static Size Measure(int rows, float scale)
        {
            int count = Math.Max(1, rows);
            return new Size((int)Math.Ceiling(RowWidth * scale),
                            (int)Math.Ceiling((count * RowHeight + (count - 1) * Gap) * scale));
        }

        /// <summary>
        /// Donde va la esquina de arriba. La posicion guardada marca la de abajo: el aviso
        /// crece hacia arriba y nunca tapa el minimapa. Si esta tan arriba que no cabe, las
        /// filas de paso pasan debajo, para que las fijas no se muevan.
        /// </summary>
        public static Point Place(ref IList<OverlayRow> rows, Rectangle area, double x, double y, float zoom)
        {
            Size size = Measure(rows.Count, zoom);
            int left = area.X + (int)(x * area.Width);
            int bottom = area.Y + (int)(y * area.Height);
            int top = bottom - size.Height;
            int always = rows.Count(r => !r.Passing);
            if (top < area.Top && always > 0 && always < rows.Count)
            {
                rows = rows.OrderBy(r => r.Passing).ToList();
                top = bottom - Measure(always, zoom).Height;
            }
            return new Point(
                Math.Max(area.Left, Math.Min(area.Right - size.Width, left)),
                Math.Max(area.Top, Math.Min(area.Bottom - size.Height, top)));
        }

        public static Bitmap Render(IList<OverlayRow> rows, float scale, Func<string, Image> icons)
        {
            Size size = Measure(rows.Count, scale);
            Bitmap bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                // ClearType no sirve sobre fondo transparente: deja bordes de color.
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(scale, scale);
                for (int i = 0; i < rows.Count; i++)
                {
                    DrawRow(g, rows[i], icons);
                    g.TranslateTransform(0, RowHeight + Gap);
                }
            }
            return bitmap;
        }

        private static void DrawRow(Graphics g, OverlayRow row, Func<string, Image> icons)
        {
            Color accent = PhaseColor(row.Phase);
            using (GraphicsPath box = Rounded(new RectangleF(0, 0, RowWidth, RowHeight), Radius))
            using (SolidBrush back = new SolidBrush(Back))
            {
                g.FillPath(back, box);
                Region previous = g.Clip;
                g.SetClip(box, CombineMode.Intersect);
                using (SolidBrush stripe = new SolidBrush(accent))
                    g.FillRectangle(stripe, 0, 0, 4, RowHeight);
                g.Clip = previous;
            }

            if (row.Picture != null && row.Id == ItemTexts.ItemRow)
                DrawItem(g, row.Picture, new RectangleF(7, 8, 32, 32 * 64 / 88f));
            else if (row.Picture != null)
                DrawFace(g, row.Picture, new RectangleF(9, 5, 28, 28));
            else
                DrawIcon(g, row.Id, new RectangleF(7, 3, 32, 32), icons(TimerIcons.Key(row.Id)));

            bool hasDetail = !string.IsNullOrEmpty(row.Detail);
            using (Font title = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font detail = new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font value = new Font("Segoe UI", 17f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush white = new SolidBrush(Color.White))
            using (SolidBrush muted = new SolidBrush(Muted))
            using (SolidBrush strong = new SolidBrush(row.Phase == ObjectivePhase.Waiting ? Color.White : accent))
            using (StringFormat left = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center })
            using (StringFormat right = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                float valueWidth = g.MeasureString(row.Value, value).Width;
                RectangleF area = new RectangleF(41, 0, RowWidth - 41 - 6 - valueWidth, RowHeight);
                if (hasDetail)
                {
                    g.DrawString(row.Title, title, white, new RectangleF(area.X, 3, area.Width, 17), left);
                    g.DrawString(row.Detail, detail, muted, new RectangleF(area.X, 19, area.Width, 15), left);
                }
                else
                {
                    g.DrawString(row.Title, title, white, area, left);
                }
                g.DrawString(row.Value, value, strong, new RectangleF(0, 0, RowWidth - 6, RowHeight), right);
            }
        }

        /// <summary>La cara del heroe: su foto es mas alta que ancha, y la cara queda arriba.</summary>
        private static void DrawFace(Graphics g, Image picture, RectangleF r)
        {
            using (GraphicsPath box = Rounded(r, 5))
            {
                Region previous = g.Clip;
                g.SetClip(box, CombineMode.Intersect);
                float side = Math.Min(picture.Width, picture.Height);
                g.DrawImage(picture, r, new RectangleF((picture.Width - side) / 2, (picture.Height - side) * 0.3f, side, side), GraphicsUnit.Pixel);
                g.Clip = previous;
            }
        }

        /// <summary>El icono de un objeto, entero.</summary>
        public static void DrawItem(Graphics g, Image picture, RectangleF r)
        {
            using (GraphicsPath box = Rounded(r, 3))
            {
                Region previous = g.Clip;
                g.SetClip(box, CombineMode.Intersect);
                g.DrawImage(picture, r);
                g.Clip = previous;
            }
        }

        /// <summary>El icono del juego que le toca a una fila.</summary>
        /// <param name="picture">null si falta: sale un punto o, si es un objeto, una bolsa.</param>
        public static void DrawIcon(Graphics g, string id, RectangleF r, Image picture)
        {
            if (picture != null)
            {
                float side = Math.Min(picture.Width, picture.Height);
                // La runa de agua es una tira de fotogramas: vale el primero.
                float left = id == "water" ? 0 : (picture.Width - side) / 2;
                RectangleF from = id == OwnWatch.Teleport ? new RectangleF(0, 0, picture.Width, picture.Height)
                    : new RectangleF(left, (picture.Height - side) / 2, side, side);
                float height = r.Width * from.Height / from.Width;
                g.DrawImage(picture, new RectangleF(r.X, r.Y + (r.Height - height) / 2, r.Width, height), from, GraphicsUnit.Pixel);
            }
            else if (id == ItemTexts.ItemRow)
            {
                using (SolidBrush bag = new SolidBrush(Color.FromArgb(196, 138, 72)))
                using (Pen tie = new Pen(Color.FromArgb(255, 214, 120), r.Width * 0.1f))
                {
                    g.FillEllipse(bag, r.X + r.Width * 0.08f, r.Y + r.Height * 0.3f, r.Width * 0.84f, r.Height * 0.68f);
                    Fill(g, new[] { new PointF(r.X + r.Width * 0.26f, r.Y), new PointF(r.X + r.Width * 0.74f, r.Y),
                        new PointF(r.X + r.Width * 0.62f, r.Y + r.Height * 0.4f), new PointF(r.X + r.Width * 0.38f, r.Y + r.Height * 0.4f) }, Color.FromArgb(196, 138, 72));
                    g.DrawLine(tie, r.X + r.Width * 0.32f, r.Y + r.Height * 0.3f, r.X + r.Width * 0.68f, r.Y + r.Height * 0.3f);
                }
            }
            else
            {
                using (SolidBrush dot = new SolidBrush(Muted))
                    g.FillEllipse(dot, r.X + r.Width / 3, r.Y + r.Height / 3, r.Width / 3, r.Height / 3);
            }
        }

        private static void Fill(Graphics g, PointF[] points, Color color)
        {
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPolygon(brush, points);
        }

        internal static GraphicsPath Rounded(RectangleF r, float radius)
        {
            float d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
