using System;
using System.Diagnostics;

namespace Dota_HotKeys.Timers
{
    /// <summary>
    /// Reloj de la partida. Dota manda la hora cada medio segundo mas o menos;
    /// entre un dato y el siguiente el reloj sigue solo, y se detiene en pausa.
    /// Tambien puede llevarse a mano cuando no hay conexion con el juego.
    /// </summary>
    public sealed class GameClock
    {
        private readonly Func<double> _now;
        private double _baseClock;
        private double _baseTime;

        public GameClock() : this(null) { }

        public GameClock(Func<double> now)
        {
            if (now == null)
            {
                Stopwatch watch = Stopwatch.StartNew();
                now = () => watch.Elapsed.TotalSeconds;
            }
            _now = now;
        }

        public bool Started { get; private set; }
        public bool Running { get; private set; }

        /// <summary>Hora actual en segundos (negativa antes del cuerno).</summary>
        public int Seconds
        {
            get { return (int)Math.Floor(Exact); }
        }

        private double Exact
        {
            get
            {
                if (!Started)
                    return 0;
                return Running ? _baseClock + (_now() - _baseTime) : _baseClock;
            }
        }

        /// <summary>
        /// Ajusta el reloj con la hora del juego. Dota manda segundos enteros, asi
        /// que si la nuestra ya esta dentro de ese segundo no se toca: el contador
        /// no da saltos.
        /// </summary>
        public void Sync(int clock, bool running)
        {
            double mine = Exact;
            bool sameSecond = Started && mine >= clock && mine < clock + 1.0;
            _baseClock = sameSecond ? mine : clock;
            _baseTime = _now();
            Started = true;
            Running = running;
        }

        public void StartManual(int clock)
        {
            _baseClock = clock;
            _baseTime = _now();
            Started = true;
            Running = true;
        }

        public void Adjust(int seconds)
        {
            if (Started)
                _baseClock += seconds;
        }

        public void Pause()
        {
            _baseClock = Exact;
            _baseTime = _now();
            Running = false;
        }

        public void Resume()
        {
            if (!Started || Running)
                return;
            _baseTime = _now();
            Running = true;
        }

        public void Reset()
        {
            Started = false;
            Running = false;
            _baseClock = 0;
        }

        public static string Format(int seconds)
        {
            string sign = seconds < 0 ? "-" : "";
            int abs = Math.Abs(seconds);
            return sign + (abs / 60) + ":" + (abs % 60).ToString("00");
        }
    }
}
