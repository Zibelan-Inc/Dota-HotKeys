using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Trainer;

namespace Dota_HotKeys.frm
{
    /// <summary>Practica de un combo: una casilla por paso, con su tecla y lo que hace.</summary>
    internal sealed class ComboCanvas : TrainerCanvas
    {
        private const int PerRow = 5;
        private readonly ComboTrainer _trainer;
        /// <summary>El ultimo paso en el que se fallo: ahi se ensena la tecla aunque esten ocultas.</summary>
        private int _failed = -1;
        private int _focusedAt;

        public ComboCanvas(ComboTrainer trainer, AppSettings settings) : base(trainer, settings)
        {
            _trainer = trainer;
        }

        private string KeyText(GameKey key)
        {
            return PlayerKeys.Text(Settings, key);
        }

        public override string Help
        {
            get
            {
                string text = Txt.Get("Los objetos van en ", "Items go on ") + KeyText(GameKey.Item1) + Txt.Get(" y ", " and ") + KeyText(GameKey.Item2)
                    + Txt.Get(". Para atacar vale ", ". To attack use ") + KeyText(GameKey.Attack) + Txt.Get(" o el clic derecho.", " or right click.");
                if (Uses(GameKey.Others))
                    text += Txt.Get(" En Dota, pon tus otras unidades en el grupo de control " + KeyText(GameKey.Others) + ".",
                        " In Dota, put your other units in control group " + KeyText(GameKey.Others) + ".");
                return text;
            }
        }

        private bool Uses(GameKey key)
        {
            foreach (HeroCombo combo in _trainer.Hero.Combos)
            {
                foreach (ComboStep step in combo.Steps)
                {
                    if (step.Key == key)
                        return true;
                }
            }
            return false;
        }

        protected override TrainerStep? Press(string pressed)
        {
            GameKey[] keys = PlayerKeys.Find(Settings, pressed);
            return keys.Length == 0 ? (TrainerStep?)null : Press(keys);
        }

        private TrainerStep Press(GameKey[] keys)
        {
            TrainerStep step = _trainer.Press(keys);
            _failed = step == TrainerStep.Wrong ? _trainer.Progress : -1;
            return step;
        }

        public override void Reset()
        {
            _failed = -1;
            base.Reset();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _focusedAt = Environment.TickCount;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            // El clic que activa la zona, o que trae la ventana delante, no cuenta.
            bool ready = Focused && unchecked(Environment.TickCount - _focusedAt) > 150;
            base.OnMouseDown(e);
            // Como en Dota.
            if (ready && e.Button == MouseButtons.Right)
                Show(Press(new[] { GameKey.Attack }));
        }

        protected override void DrawExercise(Graphics g, Fonts fonts)
        {
            int rows = (_trainer.Count + PerRow - 1) / PerRow;
            for (int i = 0; i < _trainer.Count; i++)
                DrawStep(g, fonts, i, rows);

            if (_trainer.Finished)
                DrawResult(g, fonts, 238);
            else
            {
                DrawNow(g, fonts, _trainer.Next.Name, 238);
                string hint = KeyIsVisible(_trainer.Progress)
                    ? Txt.Get("Pulsa ", "Press ") + KeyText(_trainer.Next.Key)
                    : Txt.Get("¿Qué tecla es?", "Which key is it?");
                g.DrawString(hint, fonts.Small, fonts.Muted, new RectangleF(0, 292, Width, 24), fonts.Center);
            }
            if (_trainer.Combo != null)
                g.DrawString(_trainer.Combo.When, fonts.Small, Brushes.Gainsboro, new RectangleF(60, 326, Width - 120, 54), fonts.Center);
        }

        private bool KeyIsVisible(int step)
        {
            return ShowHints || step < _trainer.Progress || step == _failed;
        }

        private void DrawStep(Graphics g, Fonts fonts, int step, int rows)
        {
            const int RowHeight = 92;
            float width = (Width - 36f) / PerRow;
            int row = step / PerRow, inRow = Math.Min(PerRow, _trainer.Count - row * PerRow);
            float top = rows == 1 ? 92 : 44 + row * RowHeight;
            RectangleF box = new RectangleF((Width - inRow * width) / 2 + step % PerRow * width + 3, top, width - 6, RowHeight - 6);
            bool pending = step > _trainer.Progress;
            FillBox(g, box, 7, StepColor(step));

            RectangleF cap = new RectangleF(box.X + box.Width / 2 - 26, box.Y + 9, 52, 32);
            FillBox(g, cap, 6, Color.FromArgb(pending ? 70 : 110, 0, 0, 0));
            g.DrawString(KeyIsVisible(step) ? KeyText(_trainer.Steps[step].Key) : "?", fonts.Bold, Brushes.White, cap, fonts.Center);
            g.DrawString(_trainer.NameOf(step), step == _trainer.Progress ? fonts.Bold : fonts.Small, pending ? fonts.Muted : Brushes.White,
                new RectangleF(box.X + 2, box.Y + 43, box.Width - 4, box.Height - 45), fonts.Center);
        }
    }
}
