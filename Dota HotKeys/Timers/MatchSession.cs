using System;
using System.Collections.Generic;

namespace Dota_HotKeys.Timers
{
    public enum TurboMode
    {
        /// <summary>Se deduce del oro pasivo.</summary>
        Auto,
        Off,
        On
    }

    /// <summary>
    /// Une los mensajes del juego con el reloj y el seguimiento de objetivos.
    /// Todo se usa desde un solo hilo (el de la ventana).
    /// </summary>
    public sealed class MatchSession
    {
        /// <summary>Dota da senales de vida cada 10 s aunque no cambie nada.</summary>
        public const double SilenceLimit = 30;

        private readonly Func<double> _now;
        private readonly HashSet<string> _seenEvents = new HashSet<string>();
        private double _lastMessage = double.NegativeInfinity;
        private string _matchId;
        private int _lastGameTime;
        private bool _inMatch;
        private TurboMode _turbo = TurboMode.Auto;

        public MatchSession(MatchTimings timings, GameClock clock, Func<double> now)
        {
            _now = now;
            Clock = clock;
            Tracker = new MatchTracker(timings);
        }

        public GameClock Clock { get; private set; }
        public MatchTracker Tracker { get; private set; }
        public bool Manual { get; private set; }
        /// <summary>
        /// Se marco a Roshan sin saber la hora de la partida: su cuenta atras vale,
        /// pero las de runas y demas no tendrian sentido.
        /// </summary>
        public bool RoshanOnly { get; private set; }

        /// <summary>El juego apunto una muerte por si mismo: "roshan" o "tormentor", y la hora.</summary>
        public event Action<string, int> KillSeen;
        /// <summary>Empezo otra partida.</summary>
        public event Action MatchStarted;

        public TurboMode Turbo
        {
            get { return _turbo; }
            set
            {
                _turbo = value;
                Tracker.Turbo = value == TurboMode.On;
            }
        }

        /// <summary>Llegan datos del juego.</summary>
        public bool Connected
        {
            get { return _now() - _lastMessage <= SilenceLimit; }
        }

        /// <summary>Hay una partida que seguir.</summary>
        public bool Live
        {
            get { return Clock.Started && (Manual || (Connected && _inMatch)); }
        }

        public void Apply(GsiSnapshot s)
        {
            _lastMessage = _now();
            _inMatch = s.InMatch;
            if (!s.InMatch)
                return;

            // Demo y bots usan siempre la partida "0": ahi se nota por el salto atras.
            bool restarted = s.MatchId == "0" && s.GameTime < _lastGameTime - 30;
            if (s.MatchId != _matchId || restarted)
            {
                _matchId = s.MatchId;
                Tracker.Reset();
                Tracker.Since = s.ClockTime;
                _seenEvents.Clear();
                Tracker.Turbo = _turbo == TurboMode.On;
                Action started = MatchStarted;
                if (started != null)
                    started();
            }
            Manual = false;
            RoshanOnly = false;
            _lastGameTime = s.GameTime;
            Clock.Sync(s.ClockTime, !s.Paused);

            if (_turbo == TurboMode.Auto && s.LooksTurbo.HasValue)
                Tracker.Turbo = s.LooksTurbo.Value;

            // Dota repite el mismo suceso en varios mensajes seguidos.
            foreach (GsiEvent e in s.Events)
            {
                if (_seenEvents.Add(e.Type + "|" + e.GameTime))
                    ApplyEvent(e.Type, s.ToClock(e.GameTime));
            }
        }

        private void ApplyEvent(string type, int clock)
        {
            switch (type)
            {
                case GsiEvent.RoshanKilled:
                    if (Tracker.RoshanKilled(clock, true))
                        Notify(MatchTracker.Roshan, clock);
                    break;
                case GsiEvent.AegisPickedUp:
                    Tracker.AegisPickedUp(clock);
                    break;
                case GsiEvent.TormentorKilled:
                    if (Tracker.TormentorKilled(clock, true))
                        Notify(MatchTracker.Tormentor, clock);
                    break;
            }
        }

        private void Notify(string id, int clock)
        {
            Action<string, int> seen = KillSeen;
            if (seen != null)
                seen(id, clock);
        }

        /// <summary>Pone el reloj a mano, para jugar sin conexion con el juego.</summary>
        public void StartManual(int clock)
        {
            Tracker.Reset();
            Tracker.Since = clock;
            Manual = true;
            RoshanOnly = false;
            _matchId = null;
            Clock.StartManual(clock);
        }

        /// <summary>Cuenta solo la reaparicion de Roshan, desde este momento.</summary>
        public void StartRoshanOnly()
        {
            StartManual(0);
            RoshanOnly = true;
            Tracker.Since = MatchTracker.NeverKnown;
            Tracker.RoshanKilled(0, false);
        }

        /// <summary>Corrige el reloj puesto a mano.</summary>
        public void AdjustManual(int seconds)
        {
            if (!Manual || RoshanOnly)
                return;
            Clock.Adjust(seconds);
            Tracker.Shift(seconds);
        }

        public void StopManual()
        {
            Manual = false;
            RoshanOnly = false;
            Clock.Reset();
            Tracker.Reset();
        }
    }
}
