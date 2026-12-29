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

        public static Bitmap Render(IList<OverlayRow> rows, float scale, Image roshanIcon)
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
                    DrawRow(g, rows[i], roshanIcon);
                    g.TranslateTransform(0, RowHeight + Gap);
                }
            }
            return bitmap;
        }

        private static void DrawRow(Graphics g, OverlayRow row, Image roshanIcon)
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
                DrawIcon(g, row.Id, new RectangleF(11, 7, 24, 24), roshanIcon);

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

        /// <summary>Iconos dibujados aqui mismo: no hace falta ninguna imagen de Valve.</summary>
        public static void DrawIcon(Graphics g, string id, RectangleF r, Image roshanIcon)
        {
            switch (id)
            {
                case MatchTracker.Roshan:
                    // La cara es gris oscuro: sin un fondo no se distingue.
                    using (SolidBrush disc = new SolidBrush(Color.FromArgb(176, 62, 30)))
                        g.FillEllipse(disc, r);
                    if (roshanIcon != null)
                        g.DrawImage(roshanIcon, r);
                    break;
                case MatchTracker.Tormentor:
                    // Un cubo, como el del mapa.
                    PointF c = new PointF(r.X + r.Width / 2, r.Y + r.Height / 2);
                    PointF[] hex = Polygon(c, r.Width / 2, 6, -90);
                    Fill(g, new[] { c, hex[5], hex[0], hex[1] }, Color.FromArgb(150, 214, 255));
                    Fill(g, new[] { c, hex[1], hex[2], hex[3] }, Color.FromArgb(58, 124, 200));
                    Fill(g, new[] { c, hex[3], hex[4], hex[5] }, Color.FromArgb(92, 166, 236));
                    break;
                case "missing":
                    using (SolidBrush disc = new SolidBrush(Color.FromArgb(214, 60, 52)))
                    using (Font font = new Font("Segoe UI", r.Width * 0.72f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (StringFormat middle = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.FillEllipse(disc, r);
                        g.DrawString("?", font, Brushes.White, r, middle);
                    }
                    break;
                case "bounty":
                    Rune(g, r, Color.FromArgb(255, 196, 60));
                    break;
                case "water":
                    Rune(g, r, Color.FromArgb(70, 160, 255));
                    break;
                case "power":
                    Rune(g, r, Color.FromArgb(235, 72, 72));
                    break;
                case "wisdom":
                    PointF center = new PointF(r.X + r.Width / 2, r.Y + r.Height / 2);
                    PointF[] outer = Polygon(center, r.Width / 2, 5, -90);
                    PointF[] inner = Polygon(center, r.Width / 5, 5, -54);
                    PointF[] star = new PointF[10];
                    for (int i = 0; i < 5; i++)
                    {
                        star[i * 2] = outer[i];
                        star[i * 2 + 1] = inner[i];
                    }
                    Fill(g, star, Color.FromArgb(190, 120, 255));
                    break;
                case "lotus":
                    using (SolidBrush petal = new SolidBrush(Color.FromArgb(255, 130, 180)))
                    using (SolidBrush heart = new SolidBrush(Color.FromArgb(255, 226, 140)))
                    {
                        float p = r.Width * 0.42f;
                        foreach (PointF v in Polygon(new PointF(r.X + r.Width / 2, r.Y + r.Height / 2), r.Width * 0.29f, 5, -90))
                            g.FillEllipse(petal, v.X - p / 2, v.Y - p / 2, p, p);
                        g.FillEllipse(heart, r.X + r.Width * 0.36f, r.Y + r.Height * 0.36f, r.Width * 0.28f, r.Height * 0.28f);
                    }
                    break;
                case "siege":
                    // Una catapulta: carro con dos ruedas, brazo y piedra.
                    using (Pen arm = new Pen(Color.FromArgb(214, 160, 98), r.Width * 0.11f))
                    using (SolidBrush wood = new SolidBrush(Color.FromArgb(176, 116, 62)))
                    using (SolidBrush wheel = new SolidBrush(Color.FromArgb(226, 178, 118)))
                    using (SolidBrush stone = new SolidBrush(Color.FromArgb(205, 210, 216)))
                    {
                        g.DrawLine(arm, r.X + r.Width * 0.62f, r.Y + r.Height * 0.62f, r.X + r.Width * 0.26f, r.Y + r.Height * 0.24f);
                        g.FillEllipse(stone, r.X + r.Width * 0.06f, r.Y + r.Height * 0.03f, r.Width * 0.32f, r.Height * 0.32f);
                        g.FillRectangle(wood, r.X + r.Width * 0.08f, r.Y + r.Height * 0.56f, r.Width * 0.84f, r.Height * 0.16f);
                        g.FillEllipse(wheel, r.X + r.Width * 0.08f, r.Y + r.Height * 0.64f, r.Width * 0.33f, r.Height * 0.33f);
                        g.FillEllipse(wheel, r.X + r.Width * 0.59f, r.Y + r.Height * 0.64f, r.Width * 0.33f, r.Height * 0.33f);
                    }
                    break;
                case MatchTracker.Stack:
                    // Tres capas, una encima de otra.
                    for (int i = 2; i >= 0; i--)
                    {
                        float x = r.X + r.Width / 2, y = r.Y + r.Height * (0.28f + 0.22f * i);
                        float w = r.Width * 0.48f, h = r.Height * 0.25f;
                        Fill(g, new[] { new PointF(x, y - h), new PointF(x + w, y), new PointF(x, y + h), new PointF(x - w, y) },
                            Color.FromArgb(132 - 32 * i, 214 - 38 * i, 110 - 22 * i));
                    }
                    break;
                case EnemyTracker.Glyph:
                    // Un escudo con una torre dentro.
                    using (SolidBrush shield = new SolidBrush(Color.FromArgb(88, 176, 214)))
                    using (SolidBrush tower = new SolidBrush(Color.FromArgb(24, 46, 62)))
                    using (GraphicsPath shape = new GraphicsPath())
                    {
                        float cx = r.X + r.Width / 2;
                        shape.AddLine(r.X + r.Width * 0.1f, r.Y + r.Height * 0.08f, r.Right - r.Width * 0.1f, r.Y + r.Height * 0.08f);
                        shape.AddBezier(r.Right - r.Width * 0.1f, r.Y + r.Height * 0.08f, r.Right - r.Width * 0.08f, r.Y + r.Height * 0.62f,
                            cx + r.Width * 0.2f, r.Bottom - r.Height * 0.12f, cx, r.Bottom);
                        shape.AddBezier(cx, r.Bottom, cx - r.Width * 0.2f, r.Bottom - r.Height * 0.12f,
                            r.X + r.Width * 0.08f, r.Y + r.Height * 0.62f, r.X + r.Width * 0.1f, r.Y + r.Height * 0.08f);
                        shape.CloseFigure();
                        g.FillPath(shield, shape);
                        g.FillRectangle(tower, r.X + r.Width * 0.38f, r.Y + r.Height * 0.36f, r.Width * 0.24f, r.Height * 0.4f);
                        for (int i = 0; i < 3; i++)
                            g.FillRectangle(tower, r.X + r.Width * (0.3f + 0.155f * i), r.Y + r.Height * 0.22f, r.Width * 0.09f, r.Height * 0.16f);
                    }
                    break;
                case "item":
                    // Una bolsa cerrada.
                    using (SolidBrush bag = new SolidBrush(Color.FromArgb(196, 138, 72)))
                    using (Pen tie = new Pen(Color.FromArgb(255, 214, 120), r.Width * 0.1f))
                    {
                        g.FillEllipse(bag, r.X + r.Width * 0.08f, r.Y + r.Height * 0.3f, r.Width * 0.84f, r.Height * 0.68f);
                        Fill(g, new[] { new PointF(r.X + r.Width * 0.26f, r.Y), new PointF(r.X + r.Width * 0.74f, r.Y),
                            new PointF(r.X + r.Width * 0.62f, r.Y + r.Height * 0.4f), new PointF(r.X + r.Width * 0.38f, r.Y + r.Height * 0.4f) }, Color.FromArgb(196, 138, 72));
                        g.DrawLine(tie, r.X + r.Width * 0.32f, r.Y + r.Height * 0.3f, r.X + r.Width * 0.68f, r.Y + r.Height * 0.3f);
                    }
                    break;
                case OwnWatch.Teleport:
                    // Un pergamino enrollado.
                    using (SolidBrush paper = new SolidBrush(Color.FromArgb(120, 190, 255)))
                    using (SolidBrush roll = new SolidBrush(Color.FromArgb(206, 230, 255)))
                    using (Pen ink = new Pen(Color.FromArgb(30, 74, 124), r.Width * 0.08f))
                    {
                        g.FillRectangle(paper, r.X + r.Width * 0.18f, r.Y + r.Height * 0.14f, r.Width * 0.64f, r.Height * 0.72f);
                        g.FillEllipse(roll, r.X + r.Width * 0.06f, r.Y + r.Height * 0.02f, r.Width * 0.88f, r.Height * 0.24f);
                        g.FillEllipse(roll, r.X + r.Width * 0.06f, r.Y + r.Height * 0.74f, r.Width * 0.88f, r.Height * 0.24f);
                        g.DrawLine(ink, r.X + r.Width * 0.32f, r.Y + r.Height * 0.42f, r.X + r.Width * 0.68f, r.Y + r.Height * 0.42f);
                        g.DrawLine(ink, r.X + r.Width * 0.32f, r.Y + r.Height * 0.59f, r.X + r.Width * 0.6f, r.Y + r.Height * 0.59f);
                    }
                    break;
                case OwnWatch.Buyback:
                case EnemyTracker.Buyback:
                    // Una moneda con una flecha de vuelta.
                    using (SolidBrush coin = new SolidBrush(id == OwnWatch.Buyback ? Color.FromArgb(104, 214, 142) : Color.FromArgb(240, 190, 72)))
                    using (Pen arrow = new Pen(Color.FromArgb(84, 56, 12), r.Width * 0.1f))
                    {
                        g.FillEllipse(coin, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
                        RectangleF turn = new RectangleF(r.X + r.Width * 0.28f, r.Y + r.Height * 0.28f, r.Width * 0.44f, r.Height * 0.44f);
                        g.DrawArc(arrow, turn, -20, 270);
                        float tx = turn.X + turn.Width * 0.08f, ty = turn.Y + turn.Height * 0.1f;
                        Fill(g, new[] { new PointF(tx - r.Width * 0.06f, ty - r.Height * 0.1f), new PointF(tx + r.Width * 0.26f, ty - r.Height * 0.1f),
                            new PointF(tx + r.Width * 0.06f, ty + r.Height * 0.2f) }, Color.FromArgb(84, 56, 12));
                    }
                    break;
                default:
                    using (SolidBrush dot = new SolidBrush(Muted))
                        g.FillEllipse(dot, r.X + 6, r.Y + 6, r.Width - 12, r.Height - 12);
                    break;
            }
        }

        private static void Rune(Graphics g, RectangleF r, Color color)
        {
            float x = r.X + r.Width / 2, y = r.Y + r.Height / 2;
            float w = r.Width * 0.38f, h = r.Height / 2;
            Fill(g, new[] { new PointF(x, y - h), new PointF(x + w, y), new PointF(x, y + h), new PointF(x - w, y) }, color);
            Fill(g, new[] { new PointF(x, y - h), new PointF(x + w, y), new PointF(x, y) }, Color.FromArgb(90, 255, 255, 255));
            Fill(g, new[] { new PointF(x, y + h), new PointF(x - w, y), new PointF(x, y) }, Color.FromArgb(70, 0, 0, 0));
        }

        private static void Fill(Graphics g, PointF[] points, Color color)
        {
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPolygon(brush, points);
        }

        private static PointF[] Polygon(PointF center, float radius, int sides, float startDegrees)
        {
            PointF[] points = new PointF[sides];
            for (int i = 0; i < sides; i++)
            {
                double angle = (startDegrees + 360.0 * i / sides) * Math.PI / 180;
                points[i] = new PointF(center.X + radius * (float)Math.Cos(angle), center.Y + radius * (float)Math.Sin(angle));
            }
            return points;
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
