using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Trainer;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>Pestana INVOKER: practicar los hechizos y los combos con las teclas propias.</summary>
    public sealed class TrainerPage : UserControl
    {
        private readonly AppCore _core = AppCore.Current;
        private readonly InvokerTrainer _trainer;
        private readonly TrainerCanvas _canvas;
        private readonly Label _help;
        private readonly Dictionary<string, Guna2Button> _buttons = new Dictionary<string, Guna2Button>();
        private readonly Dictionary<string, Label> _bests = new Dictionary<string, Label>();

        public TrainerPage()
        {
            BackColor = Ui.Back;
            Size = new Size(1044, 547);
            Stopwatch watch = Stopwatch.StartNew();
            _trainer = new InvokerTrainer(() => watch.Elapsed.TotalSeconds, new Random());

            Ui.Heading(this, Txt.Get("EJERCICIOS", "EXERCISES"), 40, 24);
            Ui.Label(this, Txt.Get("Mejor", "Best"), 276, 24, 8.25f, Ui.Muted, false);
            int y = 50;
            AddExercise(InvokerTrainer.SeriesId, Txt.Get("Diez hechizos al azar", "Ten random spells"), y, _trainer.StartSeries);
            foreach (InvokerCombo item in InvokerCombo.All)
            {
                InvokerCombo combo = item;
                y += 36;
                AddExercise(combo.Id, Txt.Get(combo.Es, combo.En), y, () => _trainer.StartCombo(combo));
            }

            _canvas = new TrainerCanvas(_trainer, _core.Settings) { Location = new Point(350, 24), Size = new Size(654, 490) };
            _canvas.Completed += SaveBest;
            Controls.Add(_canvas);

            Ui.Option(this, Txt.Get("Mostrar los orbes de cada hechizo", "Show the orbs of each spell"), 40, y + 48, true, on =>
            {
                _canvas.ShowOrbs = on;
                _canvas.Focus();
            });
            _help = Ui.Label(this, "", 40, y + 84, 8.25f, Ui.Muted, false);
            _help.MaximumSize = new Size(276, 0);
            RefreshHelp();
            // Las teclas se pueden cambiar con esta pagina abierta.
            _canvas.GotFocus += (s, e) => RefreshHelp();

            Select(InvokerTrainer.SeriesId);
            RefreshBests();
        }

        private void RefreshHelp()
        {
            _help.Text = Txt.Get(
                "Usa las mismas teclas que en Dota: " + _canvas.KeyText(InvokerKey.Quas) + ", " + _canvas.KeyText(InvokerKey.Wex) + " y " + _canvas.KeyText(InvokerKey.Exort)
                    + " para los orbes, " + _canvas.KeyText(InvokerKey.Invoke) + " para invocar, y " + _canvas.KeyText(InvokerKey.Slot1) + " y " + _canvas.KeyText(InvokerKey.Slot2)
                    + " para lanzar. Se cambian en la rueda de arriba.\n\nAquí no hay recargas ni maná: es para que los dedos aprendan. No toca el juego.",
                "Use the same keys as in Dota: " + _canvas.KeyText(InvokerKey.Quas) + ", " + _canvas.KeyText(InvokerKey.Wex) + " and " + _canvas.KeyText(InvokerKey.Exort)
                    + " for the orbs, " + _canvas.KeyText(InvokerKey.Invoke) + " to invoke, and " + _canvas.KeyText(InvokerKey.Slot1) + " and " + _canvas.KeyText(InvokerKey.Slot2)
                    + " to cast. Change them with the cog above.\n\nThere are no cooldowns or mana here: it is finger practice. It never touches the game.");
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _canvas.Focus();
        }

        private void AddExercise(string id, string text, int y, Action start)
        {
            Guna2Button button = Ui.Button(this, text, 40, y, 226, null);
            button.TextAlign = HorizontalAlignment.Left;
            button.Click += (s, e) =>
            {
                start();
                Select(id);
                _canvas.Reset();
                _canvas.Focus();
            };
            _buttons[id] = button;
            _bests[id] = Ui.Label(this, "", 276, y + 5, 9f, Color.White, false);
        }

        private void Select(string id)
        {
            foreach (KeyValuePair<string, Guna2Button> pair in _buttons)
                pair.Value.FillColor = pair.Key == id ? Ui.Accent : Ui.Field;
        }

        private void RefreshBests()
        {
            foreach (KeyValuePair<string, Label> pair in _bests)
            {
                int best;
                pair.Value.Text = _core.Settings.TrainerBest.TryGetValue(pair.Key, out best) ? TrainerCanvas.Time(best / 1000.0) : "";
            }
        }

        private void SaveBest()
        {
            int mine = (int)Math.Round(_trainer.Seconds * 1000), best;
            if (_core.Settings.TrainerBest.TryGetValue(_trainer.ExerciseId, out best) && best <= mine)
                return;
            _core.Settings.TrainerBest[_trainer.ExerciseId] = mine;
            _core.SaveSettings();
            _canvas.NewBest = true;
            RefreshBests();
        }
    }
}
