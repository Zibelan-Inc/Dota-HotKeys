namespace Dota_HotKeys.Timers
{
    /// <summary>
    /// Cuanto lleva sin verse el rival del carril. Lo apunta el jugador con una tecla: no
    /// usa ningun dato del juego. El automatico es EnemyWatch.
    /// </summary>
    public sealed class MissingTimer
    {
        /// <summary>A esta hora se avisa: ya le ha dado tiempo a llegar a otro carril.</summary>
        public const int WarnAt = 15;
        /// <summary>Se quita sola: tanto rato despues ya no dice nada util.</summary>
        public const int Longest = 90;

        private int? _since;
        private bool _warned;

        /// <summary>Empieza a contar, o lo quita si el rival ya aparecio.</summary>
        public void Toggle(int clock)
        {
            _since = Seconds(clock).HasValue ? (int?)null : clock;
            _warned = false;
        }

        /// <summary>El jugador corrigio el reloj: lo que lleva perdido no cambia.</summary>
        public void Shift(int seconds)
        {
            _since += seconds;
        }

        public void Clear()
        {
            _since = null;
        }

        /// <summary>Segundos que lleva perdido, o null si no se esta contando.</summary>
        public int? Seconds(int clock)
        {
            // Hacia atras: el reloj se corrigio o es otra partida.
            if (_since.HasValue && (clock < _since.Value || clock - _since.Value > Longest))
                _since = null;
            return clock - _since;
        }

        /// <summary>Verdadero una sola vez, cuando toca avisar.</summary>
        public bool TakeWarning(int clock)
        {
            if (_warned || !(Seconds(clock) >= WarnAt))
                return false;
            _warned = true;
            return true;
        }
    }
}
