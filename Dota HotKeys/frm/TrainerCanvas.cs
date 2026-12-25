using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Trainer;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// La zona de practica: recibe las teclas y pinta lo comun a todos los heroes, que son
    /// el reloj, los fallos y el final. Cada tipo de ejercicio pinta el resto.
    /// </summary>
    internal abstract class TrainerCanvas : Control
    {
        private readonly Drill _drill;
        private readonly HashSet<Keys> _down = new HashSet<Keys>();
        private readonly Timer _timer = new Timer { Interval = 50 };
        private TrainerStep _last;
        private DateTime _flashUntil;
        private bool _showHints = true;

        protected TrainerCanvas(Drill drill, AppSettings settings)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true;
            _drill = drill;
            Settings = settings;
            _timer.Tick += (s, e) => { if (_drill.Running || DateTime.UtcNow < _flashUntil.AddMilliseconds(100)) Invalidate(); };
            _timer.Start();
        }

        protected AppSettings Settings { get; private set; }

        /// <summary>Se acabo el ejercicio.</summary>
        public event Action Completed;
        public bool NewBest { get; set; }

        /// <summary>Los orbes de cada hechizo, o la tecla de cada paso.</summary>
        public bool ShowHints
        {
            get { return _showHints; }
            set { _showHints = value; Invalidate(); }
        }

        /// <summary>Que teclas se usan en este heroe.</summary>
        public abstract string Help { get; }

        /// <summary>Lo que hace esa tecla en el ejercicio; null si no es de las del juego.</summary>
        protected abstract TrainerStep? Press(string key);
        protected abstract void DrawExercise(Graphics g, Fonts fonts);
        public virtual void Reset()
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
            bool again = e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter;
            string pressed = HotkeyText.FromKeyEvent(e.KeyCode, e.Control, e.Alt, e.Shift);
            // Al acabar, Espacio repite siempre, aunque tambien sea una tecla del juego.
            TrainerStep? step = pressed == null || again && _drill.Finished ? null : Press(pressed);
            // Hay hechizos que se lanzan con Alt: sin un atajo propio, vale la tecla sola.
            if (step == null && pressed != null && e.Alt)
                step = Press(HotkeyText.FromKeyEvent(e.KeyCode, e.Control, false, e.Shift));
            if (step != null)
            {
                // Sin esto Windows pita con las que llevan Alt.
                e.SuppressKeyPress = true;
                Show(step.Value);
            }
            else if (again)
            {
                _drill.Restart();
                Reset();
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            _down.Remove(e.KeyCode);
        }

        protected void Show(TrainerStep step)
        {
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

        /// <summary>Lo que hace falta para escribir, creado una vez por pintada.</summary>
        protected sealed class Fonts : IDisposable
        {
            public readonly Font Small = new Font("Segoe UI", 9f);
            public readonly Font Bold = new Font("Segoe UI", 9f, FontStyle.Bold);
            public readonly Font Big = new Font("Segoe UI", 26f, FontStyle.Bold);
            public readonly Font Clock = new Font("Segoe UI", 16f, FontStyle.Bold);
            public readonly SolidBrush Muted = new SolidBrush(Ui.Muted);
            public readonly StringFormat Center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            public readonly StringFormat Right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

            public void Dispose()
            {
                foreach (IDisposable item in new IDisposable[] { Small, Bold, Big, Clock, Muted, Center, Right })
                    item.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.FromArgb(24, 25, 28));
            using (Fonts fonts = new Fonts())
            {
                g.DrawString(Time(_drill.Seconds), fonts.Clock, Brushes.White, 18, 8);
                g.DrawString(Txt.Get("Fallos: ", "Mistakes: ") + _drill.Errors, fonts.Small, fonts.Muted, new RectangleF(Width - 178, 10, 160, 26), fonts.Right);
                DrawExercise(g, fonts);
                if (!Focused)
                    g.DrawString(Txt.Get("Haz clic aquí para usar el teclado", "Click here to use the keyboard"), fonts.Bold, Brushes.White,
                        new RectangleF(0, Height - 36, Width, 26), fonts.Center);
            }
            using (Pen edge = new Pen(Focused ? Ui.Accent : Ui.Field, 2))
                g.DrawRectangle(edge, 1, 1, Width - 2, Height - 2);
        }

        /// <summary>El tiempo final y como repetir.</summary>
        protected void DrawResult(Graphics g, Fonts fonts, int y)
        {
            g.DrawString(Time(_drill.Seconds), fonts.Big, Brushes.White, new RectangleF(0, y, Width, 52), fonts.Center);
            string text = (NewBest ? Txt.Get("¡Tu mejor tiempo! ", "Your best time! ") : "")
                + Txt.Get("Pulsa Espacio para repetir.", "Press Space to go again.");
            g.DrawString(text, fonts.Small, fonts.Muted, new RectangleF(0, y + 54, Width, 24), fonts.Center);
        }

        /// <summary>Lo que toca, en grande: se pone verde al acertar y rojo al fallar.</summary>
        protected void DrawNow(Graphics g, Fonts fonts, string text, int y)
        {
            using (SolidBrush brush = new SolidBrush(FlashColor()))
                g.DrawString(text, fonts.Big, brush, new RectangleF(0, y, Width, 52), fonts.Center);
        }

        protected Color FlashColor()
        {
            if (DateTime.UtcNow > _flashUntil)
                return Color.White;
            return _last == TrainerStep.Wrong ? Color.FromArgb(255, 110, 96) : Color.FromArgb(68, 200, 186);
        }

        /// <summary>El fondo de un paso: verde el hecho, morado el que toca y gris el que falta.</summary>
        protected Color StepColor(int step)
        {
            return step < _drill.Progress ? Color.FromArgb(28, 84, 78) : step == _drill.Progress ? Ui.Accent : Ui.Field;
        }

        protected static void FillBox(Graphics g, RectangleF box, float radius, Color color)
        {
            using (GraphicsPath path = Overlay.OverlayRenderer.Rounded(box, radius))
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPath(brush, path);
        }
    }
}
