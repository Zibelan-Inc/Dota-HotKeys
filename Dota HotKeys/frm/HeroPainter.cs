using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.frm
{
    internal static class HeroPainter
    {
        /// <summary>Tamano de la carta grande, el mismo que usa Dota al pasar el raton.</summary>
        public static readonly Size Card = new Size(151, 200);

        /// <summary>Pinta la foto llenando el hueco: lo que sobra se corta por igual a los lados.</summary>
        public static void Draw(Graphics g, HeroInfo hero, Image image, Rectangle box)
        {
            if (image == null)
            {
                DrawInitials(g, hero, box);
                return;
            }
            float zoom = Math.Max((float)box.Width / image.Width, (float)box.Height / image.Height);
            float w = box.Width / zoom, h = box.Height / zoom;
            InterpolationMode previous = g.InterpolationMode;
            PixelOffsetMode offset = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(image, box, (image.Width - w) / 2, (image.Height - h) / 2, w, h, GraphicsUnit.Pixel);
            g.InterpolationMode = previous;
            g.PixelOffsetMode = offset;
        }

        /// <summary>Heroe del que no hay foto: su color y sus iniciales.</summary>
        private static void DrawInitials(Graphics g, HeroInfo hero, Rectangle box)
        {
            Color color = AttributeColor(hero.Attribute);
            string text = string.Concat(hero.Name.Split(' ', '-').Where(w => w.Length > 0).Take(2).Select(w => char.ToUpper(w[0])));
            if (text.Length == 1 && hero.Name.Length > 1)
                text += hero.Name[1];
            using (LinearGradientBrush back = new LinearGradientBrush(box, Mix(color, 0.45f), Mix(color, 0.16f), 90f))
            using (Font font = new Font("Segoe UI", box.Width * 0.34f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush white = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
            using (StringFormat center = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.FillRectangle(back, box);
                g.DrawString(text, font, white, box, center);
            }
        }

        public static Color AttributeColor(HeroAttribute attribute)
        {
            switch (attribute)
            {
                case HeroAttribute.Strength: return Color.FromArgb(196, 58, 40);
                case HeroAttribute.Agility: return Color.FromArgb(74, 170, 70);
                case HeroAttribute.Intelligence: return Color.FromArgb(48, 142, 210);
                default: return Color.FromArgb(176, 140, 214);
            }
        }

        private static Color Mix(Color color, float amount)
        {
            Color back = Ui.Back;
            return Color.FromArgb((int)(back.R + (color.R - back.R) * amount), (int)(back.G + (color.G - back.G) * amount), (int)(back.B + (color.B - back.B) * amount));
        }
    }
}
