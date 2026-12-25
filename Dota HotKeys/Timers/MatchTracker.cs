using System;
using System.Collections.Generic;
using System.Linq;

namespace Dota_HotKeys.Timers
{
    public enum ObjectivePhase
    {
        /// <summary>Falta tiempo para que salga.</summary>
        Waiting,
        /// <summary>Sale en menos del aviso configurado.</summary>
        Soon,
        /// <summary>Roshan: puede haber salido ya, pero no es seguro.</summary>
        Maybe,
        /// <summary>Esta en el mapa.</summary>
        Up,
        /// <summary>Es el momento justo de hacerlo (stackear).</summary>
        Now,
        /// <summary>El enemigo no puede usarlo: buen momento para atacar.</summary>
        Chance,
        /// <summary>Se empezo a mirar a mitad de partida: pudo morir antes.</summary>
        Unknown
    }

    /// <summary>Lo que se pinta en una fila del aviso en pantalla.</summary>
    public sealed class ObjectiveStatus
    {
        public string Id { get; set; }
        public ObjectivePhase Phase { get; set; }
        /// <summary>Segundos que faltan para el proximo cambio, o null si no hay cuenta atras.</summary>
        public int? SecondsLeft { get; set; }
        /// <summary>Hora de la partida a la que ocurre.</summary>
        public int? At { get; set; }
        /// <summary>Solo Roshan: segundos que le quedan a la Egida.</summary>
        public int? AegisLeft { get; set; }
        /// <summary>Solo Roshan y el Tormentor: si toca arriba (true) o abajo (false).</summary>
        public bool? Top { get; set; }
        /// <summary>
        /// Glifo: cargas que le quedan al enemigo. Buyback: enemigos que no lo tienen. El del
        /// jugador: oro que le falta. TP: segundos que lleva sin el.
        /// </summary>
        public int Count { get; set; }
        /// <summary>Solo el glifo: la cuenta es lo maximo que pueden tener.</summary>
        public bool AtMost { get; set; }
        /// <summary>Solo el TP: esta comprado, en el alijo.</summary>
        public bool Stash { get; set; }
        /// <summary>No urge: solo se ve si el jugador lo quiere siempre a la vista.</summary>
        public bool Quiet { get; set; }
        /// <summary>No es del rol del jugador: ni se ve ni se dice.</summary>
        public bool OffRole { get; set; }
    }

    public enum AlertKind
    {
        Soon,
        RoshanMaybe,
        RoshanUp,
        AegisEnding,
        GlyphOut,
        GlyphBack,
        BuybackBack,
        NoBuybackGold,
        NoTeleport,
        TeleportInStash
    }

    public sealed class ObjectiveAlert
    {
        public string Id { get; set; }
        public AlertKind Kind { get; set; }
        public int SecondsLeft { get; set; }
    }

    /// <summary>
    /// Lleva la cuenta de los objetivos de una partida. No sabe nada de ventanas
    /// ni de red: recibe la hora y responde que falta y que hay que avisar.
    /// </summary>
    public sealed class MatchTracker
    {
        public const string Roshan = "roshan";
        public const string Tormentor = "tormentor";
        /// <summary>Se avisa cada minuto, asi que lleva su propia antelacion.</summary>
        public const string Stack = "stack";
        /// <summary>La Egida avisa cuando le queda este tiempo.</summary>
        public const int AegisWarning = 30;
        /// <summary>Nadie mata a Roshan antes de esta hora.</summary>
        private const int RoshanSafeStart = 300;
        /// <summary>Valor de <see cref="Since"/> cuando no se sabe nada de la partida.</summary>
        public const int NeverKnown = int.MaxValue / 2;

        // Avisos ya dados, y a que hora.
        private readonly Dictionary<string, int> _fired = new Dictionary<string, int>();
        private readonly List<int> _roshanDeaths = new List<int>();
        private readonly List<int> _tormentorDeaths = new List<int>();
        private MatchTimings _timings;
        private readonly EnemyTracker _enemy = new EnemyTracker();
        private int? _aegisPickedAt;
        private int _lastClock;
        // La ultima muerte la apunto el jugador con el atajo, no el juego.
        private bool _roshanByHand;
        private bool _tormentorByHand;

        public MatchTracker(MatchTimings timings)
        {
            if (timings == null)
                throw new ArgumentNullException("timings");
            _timings = timings;
            WarnSeconds = 30;
            StackWarnSeconds = 10;
            Roles = Position.Any;
            Enabled = new HashSet<string> { Roshan, Tormentor, EnemyTracker.Glyph, EnemyTracker.Buyback };
            foreach (ScheduledObjective o in timings.Objectives)
                Enabled.Add(o.Id);
        }

        /// <summary>Segundos de antelacion de los avisos.</summary>
        public int WarnSeconds { get; set; }
        /// <summary>Segundos de antelacion para llegar al campamento.</summary>
        public int StackWarnSeconds { get; set; }
        public bool Turbo { get; set; }
        /// <summary>El rol del jugador, o los que puede ser: solo se avisa de lo que les toca.</summary>
        public Position Roles { get; set; }
        /// <summary>Hora desde la que se sigue la partida; lo anterior no se sabe.</summary>
        public int Since { get; set; }
        /// <summary>Hora a la que volvieron los datos tras el ultimo corte. Null si no hubo.</summary>
        public int? BackSince { get; set; }
        public HashSet<string> Enabled { get; private set; }
        public int RoshanKills { get { return _roshanDeaths.Count; } }
        public int TormentorKills { get { return _tormentorDeaths.Count; } }

        public BossTimings Bosses
        {
            get { return Turbo ? _timings.Turbo : _timings.Normal; }
        }

        public MatchTimings Timings
        {
            get { return _timings; }
            set { _timings = value ?? _timings; }
        }

        public void Reset()
        {
            _fired.Clear();
            _roshanDeaths.Clear();
            _tormentorDeaths.Clear();
            _aegisPickedAt = null;
            _enemy.Reset();
            Since = 0;
            BackSince = null;
        }

        /// <summary>El reloj estaba mal: todo lo apuntado se corre lo mismo.</summary>
        public void Shift(int seconds)
        {
            for (int i = 0; i < _roshanDeaths.Count; i++)
                _roshanDeaths[i] += seconds;
            for (int i = 0; i < _tormentorDeaths.Count; i++)
                _tormentorDeaths[i] += seconds;
            _aegisPickedAt += seconds;
            _enemy.Shift(seconds);
            Since += seconds;
        }

        /// <summary>
        /// Tiempo minimo y maximo que tarda Roshan tras la ultima muerte. Cada muerte lo
        /// acorta, asi que si pudo haber otras que no vimos se cuenta con el minimo.
        /// </summary>
        private void RoshanWindow(out int min, out int max)
        {
            Bosses.RoshanWindow(Math.Max(1, _roshanDeaths.Count), out min, out max);
            if (Since > RoshanSafeStart)
                min = Math.Min(min, Bosses.RoshanRespawnFloor);
        }

        /// <summary>
        /// La Egida caduca contando desde que se recoge. Si el juego no lo dice, se
        /// cuenta desde la muerte de Roshan, que como mucho se adelanta unos segundos.
        /// </summary>
        public void AegisPickedUp(int clock)
        {
            if (_roshanDeaths.Count > 0 && clock >= _roshanDeaths[_roshanDeaths.Count - 1])
                _aegisPickedAt = clock;
        }

        private int AegisEnd
        {
            get
            {
                int death = _roshanDeaths[_roshanDeaths.Count - 1];
                int from = _aegisPickedAt.HasValue && _aegisPickedAt.Value >= death ? _aegisPickedAt.Value : death;
                return from + Bosses.AegisDuration;
            }
        }

        /// <summary>
        /// Apunta una muerte de Roshan. Devuelve false si es la misma que ya estaba
        /// apuntada: el juego y el jugador pueden avisar los dos de la misma. Si no
        /// coinciden en la hora, manda la del juego.
        /// </summary>
        public bool RoshanKilled(int clock, bool fromGame)
        {
            int min, max;
            RoshanWindow(out min, out max);
            return AddDeath(_roshanDeaths, clock, min, fromGame, ref _roshanByHand);
        }

        public bool TormentorKilled(int clock, bool fromGame)
        {
            if (clock < Bosses.TormentorFirst)
                return false;
            return AddDeath(_tormentorDeaths, clock, Bosses.TormentorRespawn, fromGame, ref _tormentorByHand);
        }

        /// <summary>El otro equipo uso el glifo. Falso si ya estaba apuntado.</summary>
        public bool EnemyGlyph(int clock, bool fromGame)
        {
            return _enemy.GlyphUsed(clock, fromGame);
        }

        /// <summary>Un enemigo hizo buyback. Falso si ya estaba apuntado.</summary>
        public bool EnemyBuyback(int player, int clock, bool fromGame)
        {
            return _enemy.BoughtBack(player, clock, fromGame);
        }

        /// <summary>Deshace la ultima muerte apuntada (por si se pulso sin querer).</summary>
        public bool UndoRoshan()
        {
            return RemoveLast(_roshanDeaths);
        }

        public bool UndoTormentor()
        {
            return RemoveLast(_tormentorDeaths);
        }

        private static bool AddDeath(List<int> deaths, int clock, int minimumGap, bool fromGame, ref bool lastByHand)
        {
            bool sameDeath = deaths.Count > 0 && Math.Abs(clock - deaths[deaths.Count - 1]) < minimumGap;
            if (sameDeath)
            {
                if (!fromGame || !lastByHand)
                    return false;
                deaths[deaths.Count - 1] = clock;
            }
            else
            {
                deaths.Add(clock);
            }
            lastByHand = !fromGame;
            return true;
        }

        private static bool RemoveLast(List<int> deaths)
        {
            if (deaths.Count == 0)
                return false;
            deaths.RemoveAt(deaths.Count - 1);
            return true;
        }

        /// <summary>
        /// Quita lo posterior a la hora actual: pasa si se rebobina una repeticion o
        /// se atrasa el reloj a mano. Los avisos de ese rato vuelven a salir.
        /// </summary>
        private void DropFuture(int clock)
        {
            // Dota corrige el reloj uno o dos segundos: eso no repite avisos.
            if (clock < _lastClock - 5)
            {
                foreach (string key in _fired.Keys.Where(k => _fired[k] >= clock).ToList())
                    _fired.Remove(key);
            }
            _lastClock = clock;
            _roshanDeaths.RemoveAll(t => t > clock);
            _tormentorDeaths.RemoveAll(t => t > clock);
            _enemy.DropFuture(clock);
            if (_aegisPickedAt > clock)
                _aegisPickedAt = null;
        }

        public List<ObjectiveStatus> GetStatuses(int clock)
        {
            DropFuture(clock);
            List<ObjectiveStatus> rows = new List<ObjectiveStatus>();
            if (Enabled.Contains(Roshan))
            {
                ObjectiveStatus row = RoshanStatus(clock);
                if (KnowsSide(row))
                    row.Top = _timings.RoshanIsTop(row.At ?? clock);
                rows.Add(row);
            }
            if (Enabled.Contains(Tormentor))
            {
                ObjectiveStatus row = TormentorStatus(clock);
                if (KnowsSide(row))
                    row.Top = _timings.TormentorIsTop(row.At ?? clock);
                rows.Add(row);
            }
            foreach (ScheduledObjective o in _timings.Objectives)
            {
                if (!Enabled.Contains(o.Id))
                    continue;
                int? at = o.CurrentOrNext(clock, Turbo);
                if (!at.HasValue)
                    continue;
                ObjectiveStatus row = Countdown(o.Id, at.Value, clock);
                if (o.Stay > 0 && at.Value <= clock)
                    row.Phase = ObjectivePhase.Now;
                row.OffRole = !o.IsFor(Roles, at.Value);
                rows.Add(row);
            }
            rows.AddRange(_enemy.Statuses(clock, BackSince ?? Since, WarnSeconds, _timings).Where(s => Enabled.Contains(s.Id)));
            return rows;
        }

        /// <summary>Valve avisa de que en Turbo los lados pueden no seguir la regla.</summary>
        private bool KnowsSide(ObjectiveStatus row)
        {
            return !Turbo && row.Phase != ObjectivePhase.Unknown;
        }

        private ObjectiveStatus Countdown(string id, int at, int clock)
        {
            int left = at - clock;
            return new ObjectiveStatus
            {
                Id = id,
                At = at,
                SecondsLeft = left,
                Phase = left <= WarnFor(id) ? ObjectivePhase.Soon : ObjectivePhase.Waiting
            };
        }

        private int WarnFor(string id)
        {
            return id == Stack ? StackWarnSeconds : WarnSeconds;
        }

        private ObjectiveStatus RoshanStatus(int clock)
        {
            int min, max;
            RoshanWindow(out min, out max);
            if (_roshanDeaths.Count == 0)
            {
                // Pasado el maximo sin verlo morir, seguro que esta vivo.
                bool sure = Since <= RoshanSafeStart || clock >= Since + max;
                return new ObjectiveStatus { Id = Roshan, Phase = sure ? ObjectivePhase.Up : ObjectivePhase.Unknown };
            }

            int death = _roshanDeaths[_roshanDeaths.Count - 1];
            ObjectiveStatus status;
            if (clock < death + min)
            {
                status = Countdown(Roshan, death + min, clock);
            }
            else if (clock < death + max)
            {
                status = Countdown(Roshan, death + max, clock);
                status.Phase = ObjectivePhase.Maybe;
            }
            else
            {
                status = new ObjectiveStatus { Id = Roshan, Phase = ObjectivePhase.Up };
            }

            int aegis = AegisEnd - clock;
            if (aegis > 0)
                status.AegisLeft = aegis;
            return status;
        }

        private ObjectiveStatus TormentorStatus(int clock)
        {
            int at = _tormentorDeaths.Count == 0
                ? Bosses.TormentorFirst
                : _tormentorDeaths[_tormentorDeaths.Count - 1] + Bosses.TormentorRespawn;
            if (clock < at)
                return Countdown(Tormentor, at, clock);
            bool sure = _tormentorDeaths.Count > 0 || Since <= at || clock >= Since + Bosses.TormentorRespawn;
            return new ObjectiveStatus { Id = Tormentor, Phase = sure ? ObjectivePhase.Up : ObjectivePhase.Unknown };
        }

        /// <summary>
        /// Avisos que tocan en este momento. Cada uno sale una sola vez, y no salen
        /// los que ya pasaron (por ejemplo al reconectar a mitad de partida).
        /// </summary>
        public List<ObjectiveAlert> TakeAlerts(int clock)
        {
            DropFuture(clock);
            List<ObjectiveAlert> alerts = new List<ObjectiveAlert>();

            foreach (ScheduledObjective o in _timings.Objectives)
            {
                // Con mucha antelacion caben varias salidas: se miran todas, para que
                // las que coinciden se avisen a la vez.
                int? next = o.NextSpawn(clock + 1, Turbo);
                while (next.HasValue && next.Value - clock <= WarnFor(o.Id))
                {
                    if (o.IsFor(Roles, next.Value))
                        Before(alerts, o.Id, next.Value, clock);
                    next = o.NextSpawn(next.Value + 1, Turbo);
                }
            }

            Before(alerts, Tormentor, Bosses.TormentorFirst, clock);
            foreach (int death in _tormentorDeaths)
                Before(alerts, Tormentor, death + Bosses.TormentorRespawn, clock);

            if (_roshanDeaths.Count > 0)
            {
                int death = _roshanDeaths[_roshanDeaths.Count - 1];
                int min, max;
                RoshanWindow(out min, out max);
                Moment(alerts, Roshan, AlertKind.AegisEnding, AegisEnd - AegisWarning, clock, AegisWarning);
                Before(alerts, Roshan, death + min, clock);
                Moment(alerts, Roshan, AlertKind.RoshanMaybe, death + min, clock, 0);
                Moment(alerts, Roshan, AlertKind.RoshanUp, death + max, clock, 0);
            }

            foreach (KeyValuePair<AlertKind, int> moment in _enemy.Moments(clock, _timings))
                Moment(alerts, moment.Key == AlertKind.BuybackBack ? EnemyTracker.Buyback : EnemyTracker.Glyph, moment.Key, moment.Value, clock, 0);
            return alerts;
        }

        private void Before(List<ObjectiveAlert> alerts, string id, int at, int clock)
        {
            int left = at - clock;
            if (left <= 0 || left > WarnFor(id))
                return;
            Fire(alerts, id, AlertKind.Soon, at, clock, left);
        }

        /// <summary>Avisa en el momento justo, con 5 segundos de margen.</summary>
        private void Moment(List<ObjectiveAlert> alerts, string id, AlertKind kind, int at, int clock, int left)
        {
            if (clock < at || clock > at + 5)
                return;
            Fire(alerts, id, kind, at, clock, Math.Max(0, left - (clock - at)));
        }

        private void Fire(List<ObjectiveAlert> alerts, string id, AlertKind kind, int at, int clock, int left)
        {
            string key = id + "|" + kind + "|" + at;
            if (!Enabled.Contains(id) || _fired.ContainsKey(key))
                return;
            _fired.Add(key, clock);
            alerts.Add(new ObjectiveAlert { Id = id, Kind = kind, SecondsLeft = left });
        }
    }
}
