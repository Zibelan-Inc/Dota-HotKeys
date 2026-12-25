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
        private string _picked = "";
        private string _team = "";
        private int _lastGameTime;
        private bool _inMatch;
        private bool _minimap;
        private bool _items;
        private bool _playing;
        private bool _drafting;
        private string _draftId;
        private TurboMode _turbo = TurboMode.Auto;

        public MatchSession(MatchTimings timings, GameClock clock, Func<double> now)
        {
            _now = now;
            Clock = clock;
            Tracker = new MatchTracker(timings);
            Recorder = new MatchRecorder();
            Enemies = new EnemyWatch();
            Own = new OwnWatch();
            Role = new RoleGuess();
            Hero = "";
        }

        /// <summary>El ultimo mensaje del juego, o null si aun no llego ninguno.</summary>
        public GsiSnapshot Last { get; private set; }
        public GameClock Clock { get; private set; }
        public MatchTracker Tracker { get; private set; }
        /// <summary>Guarda los numeros del jugador para el resumen del final.</summary>
        public MatchRecorder Recorder { get; private set; }
        /// <summary>Los enemigos que se ven en el minimapa, si el juego los manda.</summary>
        public EnemyWatch Enemies { get; private set; }
        /// <summary>El buyback y el TP del jugador.</summary>
        public OwnWatch Own { get; private set; }
        /// <summary>De que juega el jugador.</summary>
        public RoleGuess Role { get; private set; }
        /// <summary>En que posiciones se juega un heroe (npc_dota_hero_...). Puede faltar.</summary>
        public Func<string, Position> PositionsOf { get; set; }
        /// <summary>Heroe del jugador (npc_dota_hero_...), vacio si aun no eligio.</summary>
        public string Hero { get; private set; }
        public bool Manual { get; private set; }
        /// <summary>
        /// Se marco a Roshan sin saber la hora de la partida: su cuenta atras vale,
        /// pero las de runas y demas no tendrian sentido.
        /// </summary>
        public bool RoshanOnly { get; private set; }

        /// <summary>El juego apunto una muerte por si mismo: "roshan" o "tormentor", y la hora.</summary>
        public event Action<string, int> KillSeen;
        /// <summary>El enemigo uso el glifo o un buyback, y la hora.</summary>
        public event Action<string, int> EnemySeen;
        /// <summary>El jugador ya tiene heroe en esta partida.</summary>
        public event Action<string> HeroPicked;
        /// <summary>
        /// Empieza la seleccion de heroes: verdadero si es otra partida, falso si es volver
        /// a la misma despues de un corte.
        /// </summary>
        public event Action<bool> DraftStarted;
        /// <summary>El jugador corrigio el reloj esos segundos.</summary>
        public event Action<int> ClockAdjusted;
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

        /// <summary>
        /// Si el juego manda el minimapa en la partida en curso. Null sin partida, o si se
        /// mira la de otros.
        /// </summary>
        public bool? SendsMinimap
        {
            get { return Live && !Manual && _team.Length > 0 ? _minimap : (bool?)null; }
        }

        /// <summary>Igual, con los objetos del jugador.</summary>
        public bool? SendsItems
        {
            get { return Live && !Manual && _team.Length > 0 ? _items : (bool?)null; }
        }

        /// <summary>Lo que se sabe de cada cosa a esa hora, segun el rol del jugador.</summary>
        public List<ObjectiveStatus> Statuses(int clock)
        {
            Tracker.Roles = Role.Now;
            List<ObjectiveStatus> rows = Tracker.GetStatuses(clock);
            foreach (ObjectiveStatus own in Own.Statuses(clock, Tracker.Turbo, Role.Now))
            {
                if (Tracker.Enabled.Contains(own.Id))
                    rows.Add(own);
            }
            return rows;
        }

        /// <summary>Lo que hay que avisar ahora, segun el rol del jugador.</summary>
        public List<ObjectiveAlert> TakeAlerts(int clock)
        {
            Tracker.Roles = Role.Now;
            List<ObjectiveAlert> alerts = Tracker.TakeAlerts(clock);
            foreach (ObjectiveAlert own in Own.TakeAlerts(clock, Tracker.Turbo, Role.Now))
            {
                if (Tracker.Enabled.Contains(own.Id))
                    alerts.Add(own);
            }
            return alerts;
        }

        /// <summary>
        /// Desde que se eligen heroes hasta que cae el Ancestro. Al cargar, el juego puede
        /// callarse un rato: eso no cuenta como que la partida acabo.
        /// </summary>
        public bool Playing
        {
            get { return _playing && _now() - _lastMessage <= 4 * SilenceLimit; }
        }

        public void Apply(GsiSnapshot s)
        {
            _lastMessage = _now();
            Last = s;
            _inMatch = s.InMatch;
            _playing = s.HasMatch && !s.Finished;
            FollowDraft(s);
            if (s.HasMatch && !s.InMatch)
            {
                // Un reloj puesto a mano ya no pinta nada: hay otra partida de verdad.
                if (Manual)
                    StopManual();
                FollowHero(s);
            }
            if (s.HasMatch)
                Recorder.Apply(s, _turbo == TurboMode.Auto ? s.LooksTurbo ?? Tracker.Turbo : Tracker.Turbo);
            if (!s.InMatch)
                return;

            // Demo y bots usan siempre la partida "0": ahi se nota por el salto atras.
            bool restarted = s.MatchId == "0" && s.GameTime < _lastGameTime - 30;
            if (s.MatchId != _matchId || restarted)
            {
                _matchId = s.MatchId;
                Forget();
                Tracker.Since = s.ClockTime;
                _seenEvents.Clear();
                Tracker.Turbo = _turbo == TurboMode.On;
                Action started = MatchStarted;
                if (started != null)
                    started();
            }
            else if (s.GameTime > _lastGameTime + 20)
            {
                // Hubo un corte: lo que paso mientras tanto no se sabe.
                Tracker.BackSince = s.ClockTime;
            }
            Manual = false;
            RoshanOnly = false;
            _team = s.Team;
            _minimap = s.HasMinimap;
            _items = s.HasItems;
            _lastGameTime = s.GameTime;
            Clock.Sync(s.ClockTime, !s.Paused);
            // Con el reloj ya en hora: segun cuando se elige, salen las notas o no.
            FollowHero(s);
            if (s.EnemiesInSight != null)
                Enemies.Observe(s.ClockTime, s.EnemiesInSight, s.DeathMarks, s.Team == "radiant" ? s.RadiantKills : s.DireKills, s.Place, s.HeroDead);

            // Mirando la partida de otros no hay nada suyo que seguir.
            if (_team.Length > 0 && s.Hero.Length > 0)
            {
                Own.Observe(s, Tracker.Turbo);
                Role.Hero = PositionsOf == null ? Position.None : PositionsOf(s.Hero);
                Role.Observe(s.ClockTime, s.Place, s.LastHits, _team == "radiant", s.HeroDead);
            }

            if (_turbo == TurboMode.Auto && s.LooksTurbo.HasValue)
                Tracker.Turbo = s.LooksTurbo.Value;

            // Dota repite el mismo suceso en varios mensajes seguidos.
            foreach (GsiEvent e in s.Events)
            {
                if (_seenEvents.Add(e.Type + "|" + e.GameTime + "|" + e.Player))
                    ApplyEvent(e, s.ToClock(e.GameTime));
            }
        }

        /// <summary>Lo de una partida no vale para otra.</summary>
        private void Forget()
        {
            Tracker.Reset();
            Enemies.Reset();
            Own.Reset();
            Role.Reset();
        }

        private void FollowDraft(GsiSnapshot s)
        {
            bool before = _drafting;
            _drafting = s.HasMatch && s.GameState == "DOTA_GAMERULES_STATE_HERO_SELECTION";
            if (!_drafting || before)
                return;
            // Con bots la partida es siempre la "0".
            bool another = s.MatchId != _draftId || s.MatchId == "0";
            _draftId = s.MatchId;
            Action<bool> started = DraftStarted;
            if (started != null)
                started(another);
        }

        /// <summary>El heroe se elige antes de que la partida empiece, asi que se mira aparte.</summary>
        private void FollowHero(GsiSnapshot s)
        {
            Hero = s.Hero;
            // Mientras se elige viene vacio: asi repetir heroe en la siguiente partida cuenta.
            string picked = s.Hero.Length == 0 ? "" : s.MatchId + "|" + s.Hero;
            if (picked == _picked)
                return;
            _picked = picked;
            Action<string> heroPicked = HeroPicked;
            if (picked.Length > 0 && heroPicked != null)
                heroPicked(s.Hero);
        }

        private bool IsEnemy(string team)
        {
            return _team.Length > 0 && team != _team;
        }

        private void ApplyEvent(GsiEvent e, int clock)
        {
            switch (e.Type)
            {
                case GsiEvent.RoshanKilled:
                    if (Tracker.RoshanKilled(clock, true))
                        Notify(KillSeen, MatchTracker.Roshan, clock);
                    break;
                case GsiEvent.AegisPickedUp:
                    Tracker.AegisPickedUp(clock);
                    break;
                case GsiEvent.TormentorKilled:
                    if (Tracker.TormentorKilled(clock, true))
                        Notify(KillSeen, MatchTracker.Tormentor, clock);
                    break;
                case GsiEvent.GlyphUsed:
                    if ((e.Player == 2 || e.Player == 3) && IsEnemy(e.Player == 2 ? "radiant" : "dire") && Tracker.EnemyGlyph(clock, true))
                        Notify(EnemySeen, EnemyTracker.Glyph, clock);
                    break;
                case GsiEvent.Buyback:
                    if (e.Player >= 0 && e.Player <= 9 && IsEnemy(e.Player < 5 ? "radiant" : "dire") && Tracker.EnemyBuyback(e.Player, clock, true))
                        Notify(EnemySeen, EnemyTracker.Buyback, clock);
                    break;
            }
        }

        private static void Notify(Action<string, int> seen, string id, int clock)
        {
            if (seen != null)
                seen(id, clock);
        }

        /// <summary>Pone el reloj a mano, para jugar sin conexion con el juego.</summary>
        public void StartManual(int clock)
        {
            Forget();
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
            Action<int> adjusted = ClockAdjusted;
            if (adjusted != null)
                adjusted(seconds);
        }

        public void StopManual()
        {
            Manual = false;
            RoshanOnly = false;
            Clock.Reset();
            Forget();
        }
    }
}
