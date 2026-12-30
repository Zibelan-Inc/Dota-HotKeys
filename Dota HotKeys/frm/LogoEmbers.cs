using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Ascuas y resplandor en el logo de Dota de la cabecera. Solo se mueven con la
    /// ventana a la vista y sin partida en marcha: jugando no gastan nada.
    /// </summary>
    internal sealed class LogoEmbers : IDisposable
    {
        private struct Ember
        {
            public float X, Y, SpeedX, SpeedY, Age, Life, Size, Sway;
        }

        private const int Most = 34, Heats = 4, Fades = 8, SpriteSize = 16;
        private static readonly Color[] Colors =
        {
            Color.FromArgb(255, 244, 196), Color.FromArgb(255, 186, 74), Color.FromArgb(255, 110, 30), Color.FromArgb(214, 44, 14)
        };

        private readonly Control _surface;
        private readonly Size _drawn;
        private readonly Rectangle _logo, _area;
        private readonly Func<bool> _allowed;
        private readonly Timer _timer = new Timer { Interval = 33 };
        private readonly Random _random = new Random();
        private readonly List<Ember> _embers = new List<Ember>();
        private readonly Bitmap[,] _sprites = new Bitmap[Heats, Fades];
        private readonly Bitmap _glow;
        private DateTime _last = DateTime.UtcNow;
        private float _time;

        /// <param name="drawn">Tamano para el que valen las otras medidas: la cabecera se estira con la ventana.</param>
        /// <param name="logo">Donde esta el logo dentro del control.</param>
        /// <param name="area">Hasta donde pueden llegar las ascuas.</param>
        public LogoEmbers(Control surface, Size drawn, Rectangle logo, Rectangle area, Func<bool> allowed)
        {
            _surface = surface;
            _drawn = drawn;
            _logo = logo;
            _area = area;
            _allowed = allowed;
            for (int heat = 0; heat < Heats; heat++)
            {
                for (int fade = 0; fade < Fades; fade++)
                    _sprites[heat, fade] = Spot(SpriteSize, Colors[heat], 255 * (fade + 1) / Fades, 0.3f);
            }
            _glow = Spot(96, Color.FromArgb(255, 84, 20), 120, 0f);
            _surface.Paint += Paint;
            _timer.Tick += (s, e) => Step();
            _timer.Start();
        }

        /// <summary>Mancha de luz: fuerte en el centro y transparente en el borde.</summary>
        private static Bitmap Spot(int size, Color color, int alpha, float core)
        {
            Bitmap bitmap = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bitmap))
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(0, 0, size, size);
                using (PathGradientBrush light = new PathGradientBrush(path))
                {
                    light.CenterColor = Color.FromArgb(alpha, color);
                    light.SurroundColors = new[] { Color.FromArgb(0, color) };
                    light.FocusScales = new PointF(core, core);
                    g.FillPath(light, path);
                }
            }
            return bitmap;
        }

        private void Step()
        {
            DateTime now = DateTime.UtcNow;
            float dt = (float)Math.Min(0.1, (now - _last).TotalSeconds);
            _last = now;
            Form form = _surface.FindForm();
            if (!_surface.Visible || form == null || form.WindowState == FormWindowState.Minimized)
                return;
            bool allowed = _allowed();
            if (!allowed && _embers.Count == 0)
                return;
            _time += dt;
            // Al empezar una partida se apagan solas, sin desaparecer de golpe.
            if (allowed && _embers.Count < Most && _random.NextDouble() < dt * 20)
                _embers.Add(NewEmber());
            for (int i = _embers.Count - 1; i >= 0; i--)
            {
                Ember ember = _embers[i];
                ember.Age += dt;
                ember.X += (ember.SpeedX + (float)Math.Sin(_time * 3 + ember.Sway) * 5) * dt;
                ember.Y += ember.SpeedY * dt;
                ember.SpeedY *= 1 - 0.25f * dt;
                if (ember.Age >= ember.Life)
                    _embers.RemoveAt(i);
                else
                    _embers[i] = ember;
            }
            float x = ScaleX, y = ScaleY;
            _surface.Invalidate(Rectangle.Ceiling(new RectangleF(_area.X * x - 1, _area.Y * y, _area.Width * x + 2, _area.Height * y + 1)));
        }

        private float ScaleX { get { return (float)_surface.Width / _drawn.Width; } }
        private float ScaleY { get { return (float)_surface.Height / _drawn.Height; } }

        private Ember NewEmber()
        {
            // Nacen por todo el logo, mas en la mitad de abajo, y suben.
            bool spark = _random.Next(6) == 0;
            return new Ember
            {
                X = _logo.X + (float)_random.NextDouble() * _logo.Width,
                Y = _logo.Y + _logo.Height * (0.35f + 0.6f * (float)_random.NextDouble()),
                SpeedX = ((float)_random.NextDouble() - 0.5f) * (spark ? 42 : 16),
                SpeedY = -(spark ? 30 : 12) - (float)_random.NextDouble() * 14,
                Life = (spark ? 0.7f : 1.3f) + (float)_random.NextDouble() * 1.1f,
                Size = spark ? 1.8f : 1.8f + (float)_random.NextDouble() * 2.4f,
                Sway = (float)_random.NextDouble() * 6.28f
            };
        }

        private void Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            GraphicsState state = g.Save();
            g.ScaleTransform(ScaleX, ScaleY);
            g.SetClip(_area, CombineMode.Intersect);
            // El resplandor late despacio, como un fuego.
            float beat = 0.82f + 0.1f * (float)Math.Sin(_time * 2.1) + 0.05f * (float)Math.Sin(_time * 5.3);
            float size = _logo.Width * 2.5f * beat;
            float cx = _logo.X + _logo.Width / 2f, cy = _logo.Y + _logo.Height / 2f;
            g.DrawImage(_glow, cx - size / 2, cy - size / 2, size, size);
            foreach (Ember ember in _embers)
            {
                float age = ember.Age / ember.Life;
                // Se encienden deprisa y se apagan despacio, de blanco a rojo.
                float light = age < 0.12f ? age / 0.12f : 1 - (age - 0.12f) / 0.88f;
                int fade = Math.Max(0, Math.Min(Fades - 1, (int)(light * Fades)));
                int heat = Math.Min(Heats - 1, (int)(age * Heats));
                float s = ember.Size * (1.1f - 0.5f * age);
                g.DrawImage(_sprites[heat, fade], ember.X - s, ember.Y - s, s * 2, s * 2);
            }
            g.Restore(state);
        }

        public void Dispose()
        {
            _timer.Dispose();
            _surface.Paint -= Paint;
            foreach (Bitmap sprite in _sprites)
                sprite.Dispose();
            _glow.Dispose();
        }
    }
}
