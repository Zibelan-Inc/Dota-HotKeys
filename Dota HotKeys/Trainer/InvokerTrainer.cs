using System;
using System.Collections.Generic;

namespace Dota_HotKeys.Trainer
{
    public enum InvokerKey { Quas, Wex, Exort, Invoke, Slot1, Slot2 }

    /// <summary>
    /// Imita las teclas de Invoker para practicar a mano, sin Dota abierto: los orbes, las
    /// dos ranuras y los hechizos.
    /// </summary>
    public sealed class InvokerTrainer : Drill
    {
        public const string SeriesId = "series";

        private readonly Random _random;
        private readonly List<char> _orbs = new List<char>();

        /// <param name="now">Reloj en segundos.</param>
        public InvokerTrainer(Func<double> now, Random random) : base(now)
        {
            _random = random;
            Targets = new List<InvokerSpell>();
            StartSeries();
        }

        /// <summary>Combo que se practica, o null con hechizos sueltos.</summary>
        public InvokerCombo Combo { get; private set; }
        public List<InvokerSpell> Targets { get; private set; }
        /// <summary>Los ultimos tres orbes, del mas viejo al mas nuevo.</summary>
        public IList<char> Orbs { get { return _orbs.AsReadOnly(); } }
        /// <summary>El ultimo hechizo invocado (tecla D).</summary>
        public InvokerSpell Slot1 { get; private set; }
        /// <summary>El anterior (tecla F).</summary>
        public InvokerSpell Slot2 { get; private set; }

        public override string ExerciseId { get { return Combo == null ? SeriesId : Combo.Id; } }
        public override int Count { get { return Targets.Count; } }

        public override string NameOf(int step)
        {
            return Targets[step].Name;
        }

        public InvokerSpell Next
        {
            get { return Finished ? null : Targets[Progress]; }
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

        public override void Restart()
        {
            if (Combo == null)
                StartSeries();
            else
                StartCombo(Combo);
        }

        protected override void Clear()
        {
            base.Clear();
            _orbs.Clear();
            Slot1 = Slot2 = null;
        }

        public TrainerStep Press(InvokerKey key)
        {
            if (!Begin())
                return TrainerStep.None;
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
    }
}
