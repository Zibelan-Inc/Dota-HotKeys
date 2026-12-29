using System;
using System.Collections.Generic;
using System.Linq;

namespace Dota_HotKeys.Timers
{
    /// <summary>Un heroe enemigo que el jugador ve ahora mismo en su minimapa.</summary>
    public sealed class EnemySight
    {
        /// <summary>Nombre interno: npc_dota_hero_...</summary>
        public string Hero { get; set; }
        public MapPoint Place { get; set; }
        /// <summary>El juego sigue ensenando un momento al que acaba de morir.</summary>
        public bool Dead { get; set; }
    }

    public enum EnemyNoticeKind
    {
        /// <summary>Hace rato que no se ve al rival de un carril.</summary>
        Missing,
        /// <summary>Se le ve en otro carril.</summary>
        Away,
        /// <summary>No se ve a ningun enemigo.</summary>
        Nobody
    }

    public sealed class EnemyNotice
    {
        public EnemyNoticeKind Kind { get; internal set; }
        public string Hero { get; internal set; }
        /// <summary>Su carril de siempre.</summary>
        public Lane Home { get; internal set; }
        /// <summary>Donde se le ve, si salio de su carril.</summary>
        public Lane Place { get; internal set; }
        /// <summary>Lo que lleva sin verse.</summary>
        public int Seconds { get; internal set; }
    }

    /// <summary>
    /// Sigue a los heroes enemigos que el propio juego dice que se ven en el minimapa:
    /// aprende el carril de cada uno y avisa si falta o sale de el. De lo que esta en la
    /// niebla no se sabe nada, igual que el jugador.
    /// </summary>
    public sealed class EnemyWatch
    {
        /// <summary>Con la fase de carriles acabada, que uno falte ya no dice nada.</summary>
        public const int LanesEnd = 12 * 60;
        private const int LearnFrom = 60;
        private const int WatchFrom = 90;
        /// <summary>Una muestra cada tantos segundos: con tres ya se conoce el carril.</summary>
        private const int SampleEvery = 5, SamplesNeeded = 3;
        /// <summary>Cuentan las ultimas: si cambian de carril tras caer una torre, se nota en un minuto.</summary>
        private const int SamplesKept = 24;
        /// <summary>Lo que puede tardar el marcador en subir tras una muerte, o al reves.</summary>
        private const int KillDelay = 2;
        /// <summary>Dota da senales cada 10 s como mucho; con mas silencio no se sabe nada.</summary>
        private const int Silence = 12;
        /// <summary>Las filas del aviso son pocas: solo los que mas importan.</summary>
        private const int MostNotices = 2;
        /// <summary>El mismo aviso no se repite antes.</summary>
        private const int RepeatHero = 45, RepeatNobody = 120;

        private sealed class LaneCount
        {
            private readonly Queue<Lane> _samples = new Queue<Lane>();
            private int? _last;

            public void Add(Lane lane, int clock)
            {
                // El bosque, el rio y la base no dicen de que carril es.
                if (lane == Lane.None || clock < LearnFrom || clock > LanesEnd || clock - _last < SampleEvery)
                    return;
                _last = clock;
                _samples.Enqueue(lane);
                if (_samples.Count > SamplesKept)
                    _samples.Dequeue();
            }

            /// <summary>Donde estuvo mas de la mitad de las veces.</summary>
            public Lane Home
            {
                get
                {
                    if (_samples.Count < SamplesNeeded)
                        return Lane.None;
                    IGrouping<Lane, Lane> most = _samples.GroupBy(l => l).OrderByDescending(g => g.Count()).First();
                    return most.Count() * 2 > _samples.Count ? most.Key : Lane.None;
                }
            }
        }

        private sealed class Enemy
        {
            public string Name;
            public readonly LaneCount Lanes = new LaneCount();
            /// <summary>Ultima vez que se le vio; null si hubo un corte.</summary>
            public int? Seen;
            public MapPoint Place;
            /// <summary>El carril donde se le vio por ultima vez; None en el bosque.</summary>
            public Lane Last;
            public bool Dead;
            /// <summary>Ya se conto en el marcador.</summary>
            public bool Counted;
            public Lane Visiting;
            public int VisitingSince, VisitingSeen;
            public bool MissingSaid, AwaySaid;
            public int? SaidAt;
        }

        /// <summary>La cruz que sale en el minimapa donde muere alguien.</summary>
        private sealed class DeathMark
        {
            public MapPoint Place;
            public int Clock;
        }

        private readonly Dictionary<string, Enemy> _enemies = new Dictionary<string, Enemy>();
        private readonly List<DeathMark> _marks = new List<DeathMark>();
        private HashSet<MapPoint> _marksSeen = new HashSet<MapPoint>();
        private LaneCount _mine = new LaneCount();
        private int? _clock;
        private bool _dead;
        private int? _kills;
        /// <summary>Muertes del marcador que aun no se sabe de quien son, y de cuando.</summary>
        private int _unknownDead;
        private int _killAt;
        private bool _nobodySaid;
        private int? _nobodySaidAt;

        /// <summary>Enemigos vistos en esta partida.</summary>
        public int Known
        {
            get { return _enemies.Count; }
        }

        /// <summary>Quienes son (npc_dota_hero_...).</summary>
        public List<string> Heroes
        {
            get { return _enemies.Keys.ToList(); }
        }

        /// <summary>Otra partida.</summary>
        public void Reset()
        {
            _enemies.Clear();
            _marks.Clear();
            _marksSeen.Clear();
            _mine = new LaneCount();
            _clock = _kills = _nobodySaidAt = null;
            _unknownDead = 0;
            _nobodySaid = _dead = false;
        }

        /// <param name="sights">Los enemigos a la vista. Con ilusiones, uno puede salir varias veces.</param>
        /// <param name="deaths">Las cruces de muerte del minimapa, de los dos equipos.</param>
        /// <param name="kills">Muertes que lleva el equipo del jugador.</param>
        /// <param name="me">Donde esta el jugador, si se sabe.</param>
        /// <param name="dead">El jugador esta muerto.</param>
        public void Observe(int clock, IList<EnemySight> sights, IList<MapPoint> deaths, int kills, MapPoint? me, bool dead = false)
        {
            _dead = dead;
            if (_clock.HasValue && (clock > _clock.Value + 20 || clock < _clock.Value))
            {
                // Hubo un corte: no se sabe si se les vio mientras tanto.
                foreach (Enemy enemy in _enemies.Values)
                {
                    enemy.Seen = null;
                    enemy.Visiting = Lane.None;
                }
                _marks.Clear();
                _unknownDead = 0;
                _kills = kills;
            }
            _clock = clock;
            if (me.HasValue)
                _mine.Add(LaneMap.At(me.Value), clock);

            HashSet<string> alive = new HashSet<string>();
            foreach (IGrouping<string, EnemySight> same in sights.GroupBy(s => s.Hero))
            {
                Enemy enemy;
                if (!_enemies.TryGetValue(same.Key, out enemy))
                    _enemies[same.Key] = enemy = new Enemy { Name = same.Key };
                List<EnemySight> living = same.Where(s => !s.Dead).ToList();
                if (living.Count > 0)
                {
                    alive.Add(same.Key);
                    See(enemy, clock, living);
                }
                else if (!enemy.Dead)
                {
                    enemy.Seen = clock;
                    enemy.Dead = true;
                    enemy.Counted = false;
                }
            }
            FollowDeaths(clock, alive, deaths, kills);
            if (alive.Count > 0)
                _nobodySaid = false;
        }

        /// <summary>
        /// El juego no dice que enemigo murio. Cuando sube el marcador, es el que se vio mas
        /// cerca de la cruz del minimapa; sin cruz, el que dejo de verse justo entonces.
        /// </summary>
        private void FollowDeaths(int clock, HashSet<string> alive, IList<MapPoint> deaths, int kills)
        {
            if (_kills.HasValue && kills > _kills.Value)
            {
                _unknownDead += kills - _kills.Value;
                _killAt = clock;
            }
            _kills = kills;
            // La misma cruz viene en todos los mensajes mientras dura.
            foreach (MapPoint place in deaths.Where(d => !_marksSeen.Contains(d)))
                _marks.Add(new DeathMark { Place = place, Clock = clock });
            _marksSeen = new HashSet<MapPoint>(deaths);
            _marks.RemoveAll(m => clock - m.Clock > 2 * KillDelay);

            while (_unknownDead > 0)
            {
                Enemy dead = _enemies.Values.FirstOrDefault(e => e.Dead && !e.Counted && e.Seen >= _killAt - 2 * KillDelay);
                if (dead == null)
                {
                    List<Enemy> hidden = _enemies.Values.Where(e => !e.Dead && e.Seen.HasValue && !alive.Contains(e.Name)).ToList();
                    dead = NearestToMark(hidden);
                    if (dead == null)
                    {
                        // La cruz puede llegar un poco despues que el marcador.
                        if (clock - _killAt < KillDelay)
                            return;
                        dead = hidden.Where(e => e.Seen >= _killAt - KillDelay - 1 && e.Seen <= _killAt + KillDelay)
                            .OrderBy(e => Math.Abs(e.Seen.Value - _killAt)).FirstOrDefault();
                    }
                }
                if (dead == null)
                {
                    // Murio uno al que no se seguia.
                    _unknownDead = 0;
                    return;
                }
                dead.Dead = dead.Counted = true;
                _unknownDead--;
            }
        }

        private Enemy NearestToMark(List<Enemy> hidden)
        {
            var nearest = (from mark in _marks
                           from enemy in hidden
                           let gone = Math.Max(0, mark.Clock - enemy.Seen.Value)
                           let distance = MapPoint.Distance(mark.Place, enemy.Place)
                           // Lo que pudo andar desde que se le vio.
                           where gone <= MissingTimer.WarnAt && distance <= 800 + 450 * gone
                           orderby distance
                           select new { mark, enemy }).FirstOrDefault();
            if (nearest == null)
                return null;
            _marks.Remove(nearest.mark);
            return nearest.enemy;
        }

        private static void See(Enemy enemy, int clock, List<EnemySight> sights)
        {
            enemy.Seen = clock;
            enemy.Place = sights[0].Place;
            enemy.Dead = enemy.MissingSaid = false;
            List<Lane> places = sights.Select(s => LaneMap.At(s.Place)).ToList();
            // Con ilusiones no se sabe cual es el de verdad.
            if (places.Count == 1)
                enemy.Lanes.Add(places[0], clock);

            Lane home = enemy.Lanes.Home;
            if (home == Lane.None || places.Contains(home))
            {
                enemy.Last = home;
                enemy.Visiting = Lane.None;
                enemy.AwaySaid = false;
                return;
            }
            enemy.Last = places.FirstOrDefault(p => p != Lane.None);
            if (enemy.Last == Lane.None)
                return;
            // Otro carril, o el mismo despues de un rato sin verle: es otra visita.
            if (enemy.Visiting != enemy.Last || clock - enemy.VisitingSeen > MissingTimer.WarnAt)
            {
                enemy.Visiting = enemy.Last;
                enemy.VisitingSince = clock;
                enemy.AwaySaid = false;
            }
            enemy.VisitingSeen = clock;
        }

        /// <summary>Lo que hay que ensenar ahora, lo mas importante primero.</summary>
        public List<EnemyNotice> Notices(int clock)
        {
            return All(clock).Take(MostNotices).ToList();
        }

        private List<EnemyNotice> All(int clock)
        {
            List<EnemyNotice> notices = new List<EnemyNotice>();
            // Muerto no corre peligro: si al volver sigue igual, se dice entonces.
            if (_dead || !_clock.HasValue || clock < _clock.Value - 1 || clock - _clock.Value > Silence)
                return notices;

            Lane mine = _mine.Home;
            if (clock >= WatchFrom && clock <= LanesEnd)
            {
                foreach (Enemy enemy in _enemies.Values)
                {
                    EnemyNotice notice = Notice(enemy, clock, mine);
                    if (notice != null)
                        notices.Add(notice);
                }
                // Lo primero, quien viene al carril del jugador; luego, su rival.
                notices = notices.OrderByDescending(n => n.Place != Lane.None && n.Place == mine).ThenByDescending(n => n.Home == mine)
                    .ThenByDescending(n => n.Seconds).ThenBy(n => n.Hero, StringComparer.Ordinal).ToList();
            }
            if (notices.Count == 0 && clock >= WatchFrom)
            {
                int? last = _enemies.Values.Max(e => e.Seen);
                int gone = clock - last ?? 0;
                if (gone >= MissingTimer.WarnAt && _enemies.Values.Any(e => !e.Dead))
                    notices.Add(new EnemyNotice { Kind = EnemyNoticeKind.Nobody, Seconds = gone });
            }
            return notices;
        }

        /// <summary>
        /// De los demas carriles no se avisa: solo del rival del jugador, del de medio, que
        /// es el que mas se mueve, y de quien venga a su carril.
        /// </summary>
        private static EnemyNotice Notice(Enemy enemy, int clock, Lane mine)
        {
            Lane home = enemy.Lanes.Home;
            if (home == Lane.None || !enemy.Seen.HasValue || enemy.Dead)
                return null;
            int gone = Math.Max(0, clock - enemy.Seen.Value);
            bool matters = home == mine || home == Lane.Mid;
            if (gone >= MissingTimer.WarnAt)
            {
                // Si lo ultimo fue verle en otro carril, ya se sabe que no esta en el suyo.
                return matters && gone <= MissingTimer.Longest && (enemy.Last == home || enemy.Last == Lane.None)
                    ? new EnemyNotice { Kind = EnemyNoticeKind.Missing, Hero = enemy.Name, Home = home, Seconds = gone }
                    : null;
            }
            // Un par de segundos: pasar por el borde del carril no es ir a el.
            bool there = enemy.Visiting != Lane.None && enemy.VisitingSeen - enemy.VisitingSince >= 2 && clock - enemy.VisitingSeen <= 5;
            return there && (matters || enemy.Visiting == mine)
                ? new EnemyNotice { Kind = EnemyNoticeKind.Away, Hero = enemy.Name, Home = home, Place = enemy.Visiting }
                : null;
        }

        /// <summary>Lo que aun no se ha dicho en voz alta, quepa o no en pantalla.</summary>
        public List<EnemyNotice> TakeAlerts(int clock)
        {
            return All(clock).Where(n => Take(n, clock)).ToList();
        }

        /// <summary>Lo que se repite pronto espera su turno: se dice despues, si sigue igual.</summary>
        private bool Take(EnemyNotice notice, int clock)
        {
            if (notice.Kind == EnemyNoticeKind.Nobody)
            {
                if (_nobodySaid || clock - _nobodySaidAt < RepeatNobody)
                    return false;
                _nobodySaid = true;
                _nobodySaidAt = clock;
                return true;
            }
            Enemy enemy = _enemies[notice.Hero];
            if (notice.Kind == EnemyNoticeKind.Away)
            {
                // Verlo llegar a otro carril siempre es noticia.
                if (enemy.AwaySaid)
                    return false;
                enemy.AwaySaid = true;
                return true;
            }
            if (enemy.MissingSaid || clock - enemy.SaidAt < RepeatHero)
                return false;
            enemy.MissingSaid = true;
            enemy.SaidAt = clock;
            return true;
        }
    }
}
