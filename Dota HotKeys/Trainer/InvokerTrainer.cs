using System;
using System.Collections.Generic;

namespace Dota_HotKeys.Trainer
{
    public enum InvokerKey { Quas, Wex, Exort, Invoke, Slot1, Slot2 }

    public enum TrainerStep
    {
        /// <summary>Un orbe, o una invocacion que no cambia nada.</summary>
        None,
        /// <summary>Lo que tocaba.</summary>
        Right,
        Wrong,
        /// <summary>Ejercicio terminado.</summary>
        Done
    }

    /// <summary>
    /// Imita las teclas de Invoker para practicar a mano, sin Dota abierto: los orbes, las
    /// dos ranuras y los hechizos. Aqui no hay recargas ni mana, solo dedos.
    /// </summary>
    public sealed class InvokerTrainer
    {
        /// <summary>Hechizos de una serie suelta.</summary>
        public const int SeriesLength = 10;
        public const string SeriesId = "series";

        private readonly Func<double> _now;
        private readonly Random _random;
        private readonly List<char> _orbs = new List<char>();
        private double _start;
        private double _end;

        /// <param name="now">Reloj en segundos.</param>
        public InvokerTrainer(Func<double> now, Random random)
        {
            _now = now;
            _random = random;
            Targets = new List<InvokerSpell>();
            StartSeries();
        }

        /// <summary>Combo que se practica, o null con hechizos sueltos.</summary>
        public InvokerCombo Combo { get; private set; }
        public List<InvokerSpell> Targets { get; private set; }
        /// <summary>Cuantos van bien: el siguiente es Targets[Progress].</summary>
        public int Progress { get; private set; }
        public int Errors { get; private set; }
        /// <summary>El reloj empieza con la primera tecla.</summary>
        public bool Running { get; private set; }
        public bool Finished { get { return Progress == Targets.Count; } }
        /// <summary>Los ultimos tres orbes, del mas viejo al mas nuevo.</summary>
        public IList<char> Orbs { get { return _orbs.AsReadOnly(); } }
        /// <summary>El ultimo hechizo invocado (tecla D).</summary>
        public InvokerSpell Slot1 { get; private set; }
        /// <summary>El anterior (tecla F).</summary>
        public InvokerSpell Slot2 { get; private set; }

        public string ExerciseId { get { return Combo == null ? SeriesId : Combo.Id; } }

        public InvokerSpell Next
        {
            get { return Finished ? null : Targets[Progress]; }
        }

        public double Seconds
        {
            get { return Running ? _now() - _start : _end - _start; }
        }

        /// <summary>Diez hechizos al azar: hay que invocarlos, no lanzarlos.</summary>
        public void StartSeries()
        {
            Combo = null;
            Targets.Clear();
            while (Targets.Count < SeriesLength)
            {
                InvokerSpell spell = InvokerSpell.All[_random.Next(InvokerSpell.All.Count)];
                // Dos iguales seguidos no se pueden invocar: ya estaria en la ranura.
                if (Targets.Count == 0 || Targets[Targets.Count - 1] != spell)
                    Targets.Add(spell);
            }
            Clear();
        }

        /// <summary>Un combo: hay que invocar cada hechizo y lanzarlo, en orden.</summary>
        public void StartCombo(InvokerCombo combo)
        {
            Combo = combo;
            Targets.Clear();
            Targets.AddRange(combo.Spells);
            Clear();
        }

        /// <summary>Vuelve a empezar el mismo ejercicio.</summary>
        public void Restart()
        {
            if (Combo == null)
                StartSeries();
            else
                StartCombo(Combo);
        }

        private void Clear()
        {
            _orbs.Clear();
            Slot1 = Slot2 = null;
            Progress = Errors = 0;
            Running = false;
            _start = _end = 0;
        }

        public TrainerStep Press(InvokerKey key)
        {
            if (Finished)
                return TrainerStep.None;
            if (!Running)
            {
                Running = true;
                _start = _now();
            }
            switch (key)
            {
                case InvokerKey.Quas: return AddOrb('Q');
                case InvokerKey.Wex: return AddOrb('W');
                case InvokerKey.Exort: return AddOrb('E');
                case InvokerKey.Invoke: return Invoke();
                case InvokerKey.Slot1: return Cast(Slot1);
                default: return Cast(Slot2);
            }
        }

        private TrainerStep AddOrb(char orb)
        {
            _orbs.Add(orb);
            if (_orbs.Count > 3)
                _orbs.RemoveAt(0);
            return TrainerStep.None;
        }

        private TrainerStep Invoke()
        {
            if (_orbs.Count < 3)
                return Wrong();
            InvokerSpell spell = InvokerSpell.From(_orbs);
            if (spell != Slot1)
            {
                // Si ya estaba en la segunda ranura, las dos se cambian, como en el juego.
                Slot2 = Slot1;
                Slot1 = spell;
            }
            if (Combo == null)
                return spell == Next ? Right() : Wrong();
            // En un combo se puede invocar por adelantado; lo que cuenta es lanzarlo.
            return TrainerStep.None;
        }

        private TrainerStep Cast(InvokerSpell spell)
        {
            if (Combo == null)
                return TrainerStep.None;
            return spell != null && spell == Next ? Right() : Wrong();
        }

        private TrainerStep Right()
        {
            Progress++;
            if (!Finished)
                return TrainerStep.Right;
            _end = _now();
            Running = false;
            return TrainerStep.Done;
        }

        private TrainerStep Wrong()
        {
            Errors++;
            return TrainerStep.Wrong;
        }
    }
}
