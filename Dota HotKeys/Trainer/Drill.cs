using System;

namespace Dota_HotKeys.Trainer
{
    public enum TrainerStep
    {
        /// <summary>Una tecla que no dice si vas bien o mal, como un orbe de Invoker.</summary>
        None,
        /// <summary>Lo que tocaba.</summary>
        Right,
        Wrong,
        /// <summary>Ejercicio terminado.</summary>
        Done
    }

    /// <summary>
    /// Lo comun a todos los ejercicios: una lista de pasos en orden, los fallos y el reloj.
    /// Aqui no hay recargas ni mana, solo dedos.
    /// </summary>
    public abstract class Drill
    {
        /// <summary>Pasos de una serie suelta.</summary>
        public const int SeriesLength = 10;

        private readonly Func<double> _now;
        private double _start;
        private double _end;

        /// <param name="now">Reloj en segundos.</param>
        protected Drill(Func<double> now)
        {
            _now = now;
        }

        /// <summary>Con el que se guarda el mejor tiempo.</summary>
        public abstract string ExerciseId { get; }
        public abstract int Count { get; }
        /// <summary>Lo que hay que hacer en ese paso.</summary>
        public abstract string NameOf(int step);
        /// <summary>Vuelve a empezar el mismo ejercicio.</summary>
        public abstract void Restart();

        /// <summary>Cuantos van bien: tambien es la posicion del siguiente.</summary>
        public int Progress { get; private set; }
        public int Errors { get; private set; }
        /// <summary>El reloj empieza con la primera tecla.</summary>
        public bool Running { get; private set; }
        public bool Finished { get { return Progress == Count; } }

        public double Seconds
        {
            get { return Running ? _now() - _start : _end - _start; }
        }

        protected virtual void Clear()
        {
            Progress = Errors = 0;
            Running = false;
            _start = _end = 0;
        }

        /// <summary>Se ha pulsado algo: false si el ejercicio ya habia acabado.</summary>
        protected bool Begin()
        {
            if (Finished)
                return false;
            if (!Running)
            {
                Running = true;
                _start = _now();
            }
            return true;
        }

        protected TrainerStep Right()
        {
            Progress++;
            if (!Finished)
                return TrainerStep.Right;
            _end = _now();
            Running = false;
            return TrainerStep.Done;
        }

        protected TrainerStep Wrong()
        {
            Errors++;
            return TrainerStep.Wrong;
        }
    }
}
