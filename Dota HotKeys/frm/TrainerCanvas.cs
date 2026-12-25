using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Trainer;

namespace Dota_HotKeys.frm
{
    /// <summary>La zona de practica: recibe las teclas y pinta que toca, los orbes y las ranuras.</summary>
    internal sealed class TrainerCanvas : Control
    {
        private static readonly InvokerKey[] AllKeys =
        {
            InvokerKey.Quas, InvokerKey.Wex, InvokerKey.Exort, InvokerKey.Slot1, InvokerKey.Slot2, InvokerKey.Invoke
        };
        private const string DefaultKeys = "QWEDFR";

        private readonly InvokerTrainer _trainer;
        private readonly AppSettings _settings;
        private readonly HashSet<Keys> _down = new HashSet<Keys>();
        private readonly Timer _timer = new Timer { Interval = 50 };
        private TrainerStep _last;
        private DateTime _flashUntil;
        private bool _showOrbs = true;

        public TrainerCanvas(InvokerTrainer trainer, AppSettings settings)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true;
            _trainer = trainer;
            _settings = settings;
            _timer.Tick += (s, e) => { if (_trainer.Running || DateTime.UtcNow < _flashUntil.AddMilliseconds(100)) Invalidate(); };
            _timer.Start();
        }

        /// <summary>Se acabo el ejercicio.</summary>
        public event Action Completed;
        public bool NewBest { get; set; }

        public bool ShowOrbs
        {
            get { return _showOrbs; }
            set { _showOrbs = value; Invalidate(); }
        }

        public void Reset()
        {
            NewBest = false;
            _last = TrainerStep.None;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _timer.Dispose();
            base.Dispose(disposing);
        }

        public static string Time(double seconds)
        {
            return seconds.ToString("0.0") + " s";
        }

        // ---- Teclas ----

        /// <summary>La tecla del jugador para esa accion: sus habilidades 1 a 6 en Ajustes.</summary>
        public string KeyText(InvokerKey key)
        {
            int i = Array.IndexOf(AllKeys, key);
            string text = _settings.Key(i + 1);
            Hotkey hotkey;
            // Vacia, o un boton del raton: aqui se usa la de siempre.
            return HotkeyText.TryParse(text, out hotkey) ? text : DefaultKeys[i].ToString();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            // Una tecla mantenida se repite sola: solo cuenta la primera.
            if (!_down.Add(e.KeyCode))
                return;
            string pressed = HotkeyText.FromKeyEvent(e.KeyCode, e.Control, e.Alt, e.Shift);
            if (pressed == null)
                return;
            foreach (InvokerKey key in AllKeys)
            {
                if (!HotkeyText.AreSame(KeyText(key), pressed))
                    continue;
                e.Handled = true;
                Press(key);
                return;
            }
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                _trainer.Restart();
                Reset();
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            _down.Remove(e.KeyCode);
        }

        private void Press(InvokerKey key)
        {
            TrainerStep step = _trainer.Press(key);
            if (step != TrainerStep.None)
            {
                _last = step;
                _flashUntil = DateTime.UtcNow.AddMilliseconds(350);
            }
            if (step == TrainerStep.Done && Completed != null)
                Completed();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _down.Clear();
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        // ---- Dibujo ----

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.FromArgb(24, 25, 28));
            using (Font small = new Font("Segoe UI", 9f))
            using (Font bold = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (Font big = new Font("Segoe UI", 26f, FontStyle.Bold))
            using (Font clock = new Font("Segoe UI", 16f, FontStyle.Bold))
            using (SolidBrush muted = new SolidBrush(Ui.Muted))
            using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (StringFormat right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(Time(_trainer.Seconds), clock, Brushes.White, 18, 12);
                g.DrawString(Txt.Get("Fallos: ", "Mistakes: ") + _trainer.Errors, small, muted, new RectangleF(Width - 178, 14, 160, 26), right);
                DrawTargets(g, small, bold, center);

                RectangleF middle = new RectangleF(0, 130, Width, 60);
                if (_trainer.Finished)
                {
                    g.DrawString(Time(_trainer.Seconds), big, Brushes.White, middle, center);
                    string text = (NewBest ? Txt.Get("¡Tu mejor tiempo! ", "Your best time! ") : "")
                        + Txt.Get("Pulsa Espacio para repetir.", "Press Space to go again.");
                    g.DrawString(text, small, muted, new RectangleF(0, 194, Width, 24), center);
                }
                else
                {
                    using (SolidBrush name = new SolidBrush(FlashColor()))
                        g.DrawString(_trainer.Next.Name, big, name, middle, center);
                    if (ShowOrbs)
                        DrawOrbs(g, _trainer.Next.Orbs, Width / 2, 208, 9, 26);
                    string hint = _trainer.Combo == null
                        ? Txt.Get("Invócalo con ", "Invoke it with ") + KeyText(InvokerKey.Invoke)
                        : Txt.Get("Invócalo y lánzalo", "Invoke it and cast it");
                    g.DrawString(hint, small, muted, new RectangleF(0, 224, Width, 22), center);
                }

                // Los orbes que hay puestos.
                for (int i = 0; i < 3; i++)
                {
                    int x = Width / 2 + (i - 1) * 70;
                    int k = _trainer.Orbs.Count - 3 + i;
                    DrawOrb(g, k < 0 ? ' ' : _trainer.Orbs[k], x, 292, 26);
                }
                DrawSlot(g, InvokerKey.Slot1, _trainer.Slot1, new Rectangle(Width / 2 - 216, 350, 206, 74), small, bold, center);
                DrawSlot(g, InvokerKey.Slot2, _trainer.Slot2, new Rectangle(Width / 2 + 10, 350, 206, 74), small, bold, center);

                string focus = Focused ? "" : Txt.Get("Haz clic aquí para usar el teclado", "Click here to use the keyboard");
                g.DrawString(focus, bold, Brushes.White, new RectangleF(0, Height - 46, Width, 30), center);
            }
            using (Pen edge = new Pen(Focused ? Ui.Accent : Ui.Field, 2))
                g.DrawRectangle(edge, 1, 1, Width - 2, Height - 2);
        }

        private Color FlashColor()
        {
            if (DateTime.UtcNow > _flashUntil)
                return Color.White;
            return _last == TrainerStep.Wrong ? Color.FromArgb(255, 110, 96) : Color.FromArgb(68, 200, 186);
        }

        /// <summary>La lista de lo que hay que hacer, con lo hecho tachado en verde.</summary>
        private void DrawTargets(Graphics g, Font small, Font bold, StringFormat center)
        {
            int count = _trainer.Targets.Count, perRow = 5;
            float width = (Width - 36f) / perRow;
            for (int i = 0; i < count; i++)
            {
                int row = i / perRow, inRow = Math.Min(perRow, count - row * perRow);
                float left = (Width - inRow * width) / 2;
                RectangleF box = new RectangleF(left + i % perRow * width + 3, 52 + row * 32, width - 6, 26);
                bool done = i < _trainer.Progress, now = i == _trainer.Progress;
                using (GraphicsPath path = Overlay.OverlayRenderer.Rounded(box, 5))
                using (SolidBrush back = new SolidBrush(done ? Color.FromArgb(28, 84, 78) : now ? Ui.Accent : Ui.Field))
                using (SolidBrush text = new SolidBrush(done || now ? Color.White : Ui.Muted))
                {
                    g.FillPath(back, path);
                    g.DrawString(_trainer.Targets[i].Name, now ? bold : small, text, box, center);
                }
            }
        }

        private void DrawSlot(Graphics g, InvokerKey key, InvokerSpell spell, Rectangle box, Font small, Font bold, StringFormat center)
        {
            using (GraphicsPath path = Overlay.OverlayRenderer.Rounded(box, 7))
            using (SolidBrush back = new SolidBrush(Ui.Field))
            using (SolidBrush muted = new SolidBrush(Ui.Muted))
            {
                g.FillPath(back, path);
                g.DrawString(KeyText(key), bold, muted, box.X + 10, box.Y + 8);
                if (spell == null)
                {
                    g.DrawString(Txt.Get("vacía", "empty"), small, muted, box, center);
                    return;
                }
                g.DrawString(spell.Name, bold, Brushes.White, new RectangleF(box.X, box.Y + 12, box.Width, 26), center);
                DrawOrbs(g, spell.Orbs, box.X + box.Width / 2, box.Y + 52, 6, 18);
            }
        }

        private static void DrawOrbs(Graphics g, string orbs, int x, int y, int radius, int step)
        {
            for (int i = 0; i < orbs.Length; i++)
                DrawOrb(g, orbs[i], x + (i - 1) * step, y, radius);
        }

        private static void DrawOrb(Graphics g, char orb, int x, int y, int radius)
        {
            Rectangle r = new Rectangle(x - radius, y - radius, radius * 2, radius * 2);
            if (orb == ' ')
            {
                using (Pen empty = new Pen(Color.FromArgb(70, 74, 78), 2) { DashStyle = DashStyle.Dot })
                    g.DrawEllipse(empty, r);
                return;
            }
            Color color = orb == 'Q' ? Color.FromArgb(96, 186, 255) : orb == 'W' ? Color.FromArgb(206, 104, 240) : Color.FromArgb(255, 146, 44);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(r);
                using (PathGradientBrush light = new PathGradientBrush(path))
                {
                    light.CenterPoint = new PointF(x - radius * 0.3f, y - radius * 0.35f);
                    light.CenterColor = Color.White;
                    light.SurroundColors = new[] { color };
                    light.FocusScales = new PointF(0.1f, 0.1f);
                    g.FillPath(light, path);
                }
            }
            if (radius < 20)
                return;
            using (Font letter = new Font("Segoe UI", 13f, FontStyle.Bold))
            using (SolidBrush dark = new SolidBrush(Color.FromArgb(200, 20, 22, 26)))
            using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(orb.ToString(), letter, dark, r, center);
        }
    }
}
