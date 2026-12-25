using System;
using System.Collections.Generic;
using System.Linq;

namespace Dota_HotKeys.Trainer
{
    /// <summary>
    /// Practica de cualquier heroe: pulsar en orden las teclas de un combo, o diez pasos
    /// sueltos al azar para encontrar cada tecla sin mirar.
    /// </summary>
    public sealed class ComboTrainer : Drill
    {
        private readonly Random _random;
        private readonly List<ComboStep> _steps = new List<ComboStep>();

        /// <param name="now">Reloj en segundos.</param>
        public ComboTrainer(Func<double> now, Random random, HeroDrill hero) : base(now)
        {
            _random = random;
            Hero = hero;
            StartSeries();
        }

        public HeroDrill Hero { get; private set; }
        /// <summary>Combo que se practica, o null con pasos sueltos.</summary>
        public HeroCombo Combo { get; private set; }
        public IList<ComboStep> Steps { get { return _steps.AsReadOnly(); } }
        public ComboStep Next { get { return Finished ? null : _steps[Progress]; } }

        public override string ExerciseId { get { return Combo == null ? Hero.SeriesId : Combo.Id; } }
        public override int Count { get { return _steps.Count; } }

        public override string NameOf(int step)
        {
            return _steps[step].Name;
        }

        public void StartSeries()
        {
            Combo = null;
            _steps.Clear();
            List<ComboStep> all = Hero.Combos.SelectMany(c => c.Steps).GroupBy(s => s.Key + s.Name).Select(g => g.First()).ToList();
            while (_steps.Count < SeriesLength)
            {
                ComboStep step = all[_random.Next(all.Count)];
                // Dos veces la misma tecla seguida no ensena nada.
                if (_steps.Count == 0 || _steps[_steps.Count - 1].Key != step.Key)
                    _steps.Add(step);
            }
            Clear();
        }

        public void StartCombo(HeroCombo combo)
        {
            Combo = combo;
            _steps.Clear();
            _steps.AddRange(combo.Steps);
            Clear();
        }

        public override void Restart()
        {
            if (Combo == null)
                StartSeries();
            else
                StartCombo(Combo);
        }

        /// <param name="keys">Lo que hace la tecla pulsada; vacio si no es de las del juego.</param>
        public TrainerStep Press(ICollection<GameKey> keys)
        {
            if (keys.Count == 0 || !Begin())
                return TrainerStep.None;
            return keys.Contains(Next.Key) ? Right() : Wrong();
        }
    }
}
