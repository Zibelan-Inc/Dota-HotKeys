using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Dota_HotKeys.Class;
using Dota_HotKeys.Trainer;

namespace Dota_HotKeys.frm
{
    /// <summary>Practica de Invoker: los hechizos que tocan, los orbes puestos y las dos ranuras.</summary>
    internal sealed class InvokerCanvas : TrainerCanvas
    {
        private readonly InvokerTrainer _trainer;

        public InvokerCanvas(InvokerTrainer trainer, AppSettings settings) : base(trainer, settings)
        {
            _trainer = trainer;
        }

        /// <summary>Quas, Wex, Exort, invocar y las dos ranuras: sus habilidades 1, 2, 3, 6, 4 y 5.</summary>
        private static readonly GameKey[] Keys =
        {
            GameKey.Ability1, GameKey.Ability2, GameKey.Ability3, GameKey.Ability6, GameKey.Ability4, GameKey.Ability5
        };

        private string KeyText(InvokerKey key)
        {
            return PlayerKeys.Text(Settings, Keys[(int)key]);
        }

        public override string Help
        {
            get
            {
                return Txt.Get(
                    KeyText(InvokerKey.Quas) + ", " + KeyText(InvokerKey.Wex) + " y " + KeyText(InvokerKey.Exort) + " son los orbes, " + KeyText(InvokerKey.Invoke)
                        + " invoca, y " + KeyText(InvokerKey.Slot1) + " y " + KeyText(InvokerKey.Slot2) + " lanzan lo invocado.",
                    KeyText(InvokerKey.Quas) + ", " + KeyText(InvokerKey.Wex) + " and " + KeyText(InvokerKey.Exort) + " are the orbs, " + KeyText(InvokerKey.Invoke)
                        + " invokes, and " + KeyText(InvokerKey.Slot1) + " and " + KeyText(InvokerKey.Slot2) + " cast what you invoked.");
            }
        }

        protected override TrainerStep? Press(string pressed)
        {
            foreach (InvokerKey key in Enum.GetValues(typeof(InvokerKey)))
            {
                if (HotkeyText.AreSame(KeyText(key), pressed))
                    return _trainer.Press(key);
            }
            return null;
        }

        protected override void DrawExercise(Graphics g, Fonts fonts)
        {
            DrawTargets(g, fonts);
            if (_trainer.Finished)
                DrawResult(g, fonts, 114);
            else
            {
                DrawNow(g, fonts, _trainer.Next.Name, 112);
                if (ShowHints)
                    DrawOrbs(g, _trainer.Next.Orbs, Width / 2, 180, 9, 26);
                string hint = _trainer.Combo == null
                    ? Txt.Get("Invócalo con ", "Invoke it with ") + KeyText(InvokerKey.Invoke)
                    : Txt.Get("Invócalo y lánzalo", "Invoke it and cast it");
                g.DrawString(hint, fonts.Small, fonts.Muted, new RectangleF(0, 194, Width, 22), fonts.Center);
            }

            // Los orbes que hay puestos.
            for (int i = 0; i < 3; i++)
            {
                int k = _trainer.Orbs.Count - 3 + i;
                DrawOrb(g, k < 0 ? ' ' : _trainer.Orbs[k], Width / 2 + (i - 1) * 70, 254, 26);
            }
            DrawSlot(g, InvokerKey.Slot1, _trainer.Slot1, new Rectangle(Width / 2 - 216, 304, 206, 66), fonts);
            DrawSlot(g, InvokerKey.Slot2, _trainer.Slot2, new Rectangle(Width / 2 + 10, 304, 206, 66), fonts);
        }

        /// <summary>La lista de lo que hay que hacer.</summary>
        private void DrawTargets(Graphics g, Fonts fonts)
        {
            const int PerRow = 5;
            float width = (Width - 36f) / PerRow;
            for (int i = 0; i < _trainer.Count; i++)
            {
                int row = i / PerRow, inRow = Math.Min(PerRow, _trainer.Count - row * PerRow);
                RectangleF box = new RectangleF((Width - inRow * width) / 2 + i % PerRow * width + 3, 44 + row * 32, width - 6, 26);
                FillBox(g, box, 5, StepColor(i));
                g.DrawString(_trainer.NameOf(i), i == _trainer.Progress ? fonts.Bold : fonts.Small, i <= _trainer.Progress ? Brushes.White : fonts.Muted, box, fonts.Center);
            }
        }

        private void DrawSlot(Graphics g, InvokerKey key, InvokerSpell spell, Rectangle box, Fonts fonts)
        {
            FillBox(g, box, 7, Ui.Field);
            g.DrawString(KeyText(key), fonts.Bold, fonts.Muted, box.X + 10, box.Y + 7);
            if (spell == null)
            {
                g.DrawString(Txt.Get("vacía", "empty"), fonts.Small, fonts.Muted, box, fonts.Center);
                return;
            }
            g.DrawString(spell.Name, fonts.Bold, Brushes.White, new RectangleF(box.X, box.Y + 9, box.Width, 26), fonts.Center);
            DrawOrbs(g, spell.Orbs, box.X + box.Width / 2, box.Y + 46, 6, 18);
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
