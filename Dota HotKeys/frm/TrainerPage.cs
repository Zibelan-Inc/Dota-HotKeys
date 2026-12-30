using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Trainer;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Pestana ENTRENADOR: practicar los heroes dificiles con las teclas propias. Invoker
    /// tiene su propia practica, por los orbes; los demas, sus combos tecla a tecla.
    /// </summary>
    public sealed class TrainerPage : UserControl
    {
        private const string Invoker = "invoker";

        private readonly AppCore _core = AppCore.Current;
        private readonly Stopwatch _watch = Stopwatch.StartNew();
        private readonly Random _random = new Random();
        private readonly IList<HeroDrill> _drills = HeroDrill.All();
        /// <summary>Lo que cambia con el heroe elegido.</summary>
        private Panel _exercises;
        private TrainerCanvas _canvas;
        private Drill _drill;
        private bool _showHints = true;
        private readonly Dictionary<string, Guna2Button> _buttons = new Dictionary<string, Guna2Button>();
        private readonly Dictionary<string, Label> _bests = new Dictionary<string, Label>();

        public TrainerPage()
        {
            BackColor = Ui.Back;
            Size = new Size(1044, 547);

            List<HeroInfo> heroes = new[] { Invoker }.Concat(_drills.Select(d => d.HeroKey)).Select(HeroCatalog.FindKey).ToList();
            int selected = Math.Max(0, heroes.FindIndex(h => h.Key == _core.Settings.TrainerHero));
            HeroStrip strip = new HeroStrip(_core.Pictures, heroes, selected) { Location = new Point(36, 10), Size = new Size(972, 84) };
            strip.Picked += hero =>
            {
                _core.Settings.TrainerHero = hero.Key;
                _core.SaveSettings();
                ShowHero(hero);
                _canvas.Focus();
            };
            Controls.Add(strip);
            ShowHero(heroes[selected]);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _canvas.Focus();
        }

        private void ShowHero(HeroInfo hero)
        {
            SuspendLayout();
            if (_canvas != null)
            {
                _canvas.Dispose();
                _exercises.Dispose();
            }
            _buttons.Clear();
            _bests.Clear();
            _exercises = new Panel { Location = new Point(0, 100), Size = new Size(350, 447), BackColor = Ui.Back };

            Ui.Heading(_exercises, hero.Name.ToUpper(), 40, 4);
            Ui.Label(_exercises, Txt.Get("Mejor", "Best"), 276, 4, 8.25f, Ui.Muted, false);
            int y = 30;
            Func<double> clock = () => _watch.Elapsed.TotalSeconds;
            if (hero.Key == Invoker)
            {
                InvokerTrainer trainer = new InvokerTrainer(clock, _random);
                AddExercise(InvokerTrainer.SeriesId, Txt.Get("Diez hechizos al azar", "Ten random spells"), y, trainer.StartSeries);
                foreach (InvokerCombo item in InvokerCombo.All)
                {
                    InvokerCombo combo = item;
                    AddExercise(combo.Id, Txt.Get(combo.Es, combo.En), y += 36, () => trainer.StartCombo(combo));
                }
                _drill = trainer;
                _canvas = new InvokerCanvas(trainer, _core.Settings);
            }
            else
            {
                HeroDrill drill = _drills.First(d => d.HeroKey == hero.Key);
                ComboTrainer trainer = new ComboTrainer(clock, _random, drill);
                foreach (HeroCombo item in drill.Combos)
                {
                    HeroCombo combo = item;
                    AddExercise(combo.Id, combo.Name, y, () => trainer.StartCombo(combo));
                    y += 36;
                }
                AddExercise(drill.SeriesId, Txt.Get("Diez teclas al azar", "Ten random keys"), y, trainer.StartSeries);
                trainer.StartCombo(drill.Combos[0]);
                _drill = trainer;
                _canvas = new ComboCanvas(trainer, _core.Settings);
            }

            _canvas.Location = new Point(350, 104);
            _canvas.Size = new Size(654, 420);
            _canvas.ShowHints = _showHints;
            _canvas.Completed += SaveBest;

            Ui.Option(_exercises, hero.Key == Invoker ? Txt.Get("Mostrar los orbes de cada hechizo", "Show the orbs of each spell") : Txt.Get("Mostrar la tecla de cada paso", "Show the key of each step"),
                40, y + 48, _showHints, on =>
                {
                    _showHints = _canvas.ShowHints = on;
                    _canvas.Focus();
                });
            Label help = Ui.Label(_exercises, "", 40, y + 82, 8.25f, Ui.Muted, false);
            help.AutoSize = false;
            help.Size = new Size(290, 150);
            Action refreshHelp = () => help.Text = _canvas.Help
                + Txt.Get("\n\nSon tus teclas de Dota: se cambian en la rueda de arriba. Esto es para los dedos, sin recargas ni maná, y no toca el juego.",
                    "\n\nThese are your Dota keys: change them with the cog above. This is finger practice, without cooldowns or mana, and it never touches the game.");
            refreshHelp();
            // Las teclas se pueden cambiar con esta pagina abierta.
            _canvas.GotFocus += (s, e) => refreshHelp();

            Controls.Add(_exercises);
            Controls.Add(_canvas);
            Select(_drill.ExerciseId);
            RefreshBests();
            ResumeLayout();
        }

        private void AddExercise(string id, string text, int y, Action start)
        {
            Guna2Button button = Ui.Button(_exercises, text, 40, y, 226, null);
            button.TextAlign = HorizontalAlignment.Left;
            button.Click += (s, e) =>
            {
                start();
                Select(id);
                _canvas.Reset();
                _canvas.Focus();
            };
            _buttons[id] = button;
            _bests[id] = Ui.Label(_exercises, "", 276, y + 5, 9f, Color.White, false);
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
            int mine = (int)Math.Round(_drill.Seconds * 1000), best;
            if (_core.Settings.TrainerBest.TryGetValue(_drill.ExerciseId, out best) && best <= mine)
                return;
            _core.Settings.TrainerBest[_drill.ExerciseId] = mine;
            _core.SaveSettings();
            _canvas.NewBest = true;
            RefreshBests();
        }
    }
}
