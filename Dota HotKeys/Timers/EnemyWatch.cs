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
        private const int LearnFrom = 60, LearnUntil = 6 * 60;
        private const int WatchFrom = 90;
        /// <summary>Una muestra cada tantos segundos: con tres ya se conoce el carril.</summary>
        private const int SampleEvery = 5, SamplesNeeded = 3;
        /// <summary>Dota da senales cada 10 s como mucho; con mas silencio no se sabe nada.</summary>
        private const int Silence = 12;
        /// <summary>Las filas del aviso son pocas: solo los que mas importan.</summary>
        private const int MostNotices = 2;
        /// <summary>El mismo aviso no se repite antes.</summary>
        private const int RepeatHero = 45, RepeatNobody = 120;

        private sealed class LaneCount
        {
            private readonly int[] _samples = new int[4];
            private int _last = int.MinValue;

            public void Add(Lane lane, int clock)
            {
                if (clock < LearnFrom || clock > LearnUntil || (_last != int.MinValue && clock - _last < SampleEvery))
                    return;
                _last = clock;
                _samples[(int)lane]++;
            }

            /// <summary>Donde estuvo mas de la mitad de las veces, sin contar bosque y base.</summary>
            public Lane Home
            {
                get
                {
                    int total = _samples[1] + _samples[2] + _samples[3];
                    int best = Array.IndexOf(_samples, Math.Max(_samples[1], Math.Max(_samples[2], _samples[3])), 1);
                    return _samples[best] >= SamplesNeeded && _samples[best] * 2 > total ? (Lane)best : Lane.None;
                }
            }
        }

        private sealed class Enemy
        {
            public string Name;
            public readonly LaneCount Lanes = new LaneCount();
            /// <summary>Ultima vez que se le vio; null si hubo un corte.</summary>
            public int? Seen;
            public bool Dead;
            public Lane Visiting;
            public int VisitingSince, VisitingSeen;
            public bool MissingSaid, AwaySaid;
            public int? SaidAt;
        }

        private readonly Dictionary<string, Enemy> _enemies = new Dictionary<string, Enemy>();
        private LaneCount _mine = new LaneCount();
        private int? _clock;
        private int? _kills;
        private int? _killAt;
        private bool _nobodySaid;
        private int? _nobodySaidAt;

        /// <summary>El juego manda el minimapa en esta partida.</summary>
        public bool Receiving
        {
            get { return _clock.HasValue; }
        }

        /// <summary>Otra partida.</summary>
        public void Reset()
        {
            _enemies.Clear();
            _mine = new LaneCount();
            _clock = _kills = _killAt = _nobodySaidAt = null;
            _nobodySaid = false;
        }

        /// <param name="sights">Los enemigos a la vista. Con ilusiones, uno puede salir varias veces.</param>
        /// <param name="kills">Muertes que lleva el equipo del jugador.</param>
        /// <param name="me">Donde esta el jugador, si se sabe.</param>
        public void Observe(int clock, IList<EnemySight> sights, int kills, MapPoint? me)
        {
            if (_clock.HasValue && (clock > _clock.Value + 20 || clock < _clock.Value))
            {
                // Hubo un corte: no se sabe si se les vio mientras tanto.
                foreach (Enemy enemy in _enemies.Values)
                {
                    enemy.Seen = null;
                    enemy.Visiting = Lane.None;
                }
                _killAt = null;
            }
            _clock = clock;
            if (_kills.HasValue && kills > _kills.Value)
                _killAt = clock;
            _kills = kills;
            if (me.HasValue)
                _mine.Add(LaneMap.At(me.Value), clock);

            HashSet<string> inSight = new HashSet<string>();
            foreach (IGrouping<string, EnemySight> same in sights.GroupBy(s => s.Hero))
            {
                Enemy enemy;
                if (!_enemies.TryGetValue(same.Key, out enemy))
                    _enemies[same.Key] = enemy = new Enemy { Name = same.Key };
                inSight.Add(same.Key);
                See(enemy, clock, same.Select(s => LaneMap.At(s.Place)).ToList());
            }
            foreach (Enemy enemy in _enemies.Values)
            {
                // El juego no dice quien murio: es el que dejo de verse justo entonces.
                if (!inSight.Contains(enemy.Name) && _killAt.HasValue
                    && enemy.Seen >= _killAt.Value - 3 && enemy.Seen <= _killAt.Value + 2)
                    enemy.Dead = true;
            }
            if (inSight.Count > 0)
                _nobodySaid = false;
        }

        private static void See(Enemy enemy, int clock, List<Lane> places)
        {
            enemy.Seen = clock;
            enemy.Dead = enemy.MissingSaid = false;
            // Con ilusiones no se sabe cual es el de verdad.
            if (places.Count == 1)
                enemy.Lanes.Add(places[0], clock);

            Lane home = enemy.Lanes.Home;
            if (home == Lane.None || places.Contains(home))
            {
                enemy.Visiting = Lane.None;
                enemy.AwaySaid = false;
                return;
            }
            Lane other = places.FirstOrDefault(p => p != Lane.None);
            if (other == Lane.None)
                return;
            if (enemy.Visiting != other)
            {
                enemy.Visiting = other;
                enemy.VisitingSince = clock;
            }
            enemy.VisitingSeen = clock;
        }

        /// <summary>Lo que hay que ensenar ahora, lo mas importante primero.</summary>
        public List<EnemyNotice> Notices(int clock)
        {
            List<EnemyNotice> notices = new List<EnemyNotice>();
            if (!_clock.HasValue || clock < _clock.Value - 1 || clock - _clock.Value > Silence)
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
                notices = notices.OrderByDescending(n => n.Home == mine || n.Place == mine)
                    .ThenByDescending(n => n.Seconds).ThenBy(n => n.Hero, StringComparer.Ordinal).Take(MostNotices).ToList();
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
                return matters && gone <= MissingTimer.Longest
                    ? new EnemyNotice { Kind = EnemyNoticeKind.Missing, Hero = enemy.Name, Home = home, Seconds = gone }
                    : null;
            }
            // Un par de segundos: pasar por el borde del carril no es ir a el.
            bool there = enemy.Visiting != Lane.None && enemy.VisitingSeen - enemy.VisitingSince >= 2 && clock - enemy.VisitingSeen <= 5;
            return there && (matters || enemy.Visiting == mine)
                ? new EnemyNotice { Kind = EnemyNoticeKind.Away, Hero = enemy.Name, Home = home, Place = enemy.Visiting }
                : null;
        }

        /// <summary>De lo que se ensena, lo que aun no se ha dicho en voz alta.</summary>
        public List<EnemyNotice> TakeAlerts(int clock)
        {
            return Notices(clock).Where(n => Take(n, clock)).ToList();
        }

        private bool Take(EnemyNotice notice, int clock)
        {
            if (notice.Kind == EnemyNoticeKind.Nobody)
            {
                if (_nobodySaid)
                    return false;
                _nobodySaid = true;
                if (clock - _nobodySaidAt < RepeatNobody)
                    return false;
                _nobodySaidAt = clock;
                return true;
            }
            Enemy enemy = _enemies[notice.Hero];
            bool away = notice.Kind == EnemyNoticeKind.Away;
            if (away ? enemy.AwaySaid : enemy.MissingSaid)
                return false;
            if (away)
                enemy.AwaySaid = true;
            else
                enemy.MissingSaid = true;
            // Verlo llegar a otro carril siempre es noticia; que falte otra vez, no tanto.
            if (!away && clock - enemy.SaidAt < RepeatHero)
                return false;
            enemy.SaidAt = clock;
            return true;
        }
    }
}
