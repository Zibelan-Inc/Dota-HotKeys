using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Dota_HotKeys.Timers
{
    /// <summary>
    /// Objetivo que sale a horas fijas de la partida (runas, lotos...).
    /// Todos los tiempos estan en segundos del reloj de la partida.
    /// </summary>
    public sealed class ScheduledObjective
    {
        public string Id { get; set; }
        public string NameEs { get; set; }
        public string NameEn { get; set; }
        /// <summary>Primera aparicion.</summary>
        public int First { get; set; }
        /// <summary>Cada cuanto se repite. 0 = solo una vez.</summary>
        public int Interval { get; set; }
        /// <summary>Ultima aparicion. 0 = sin limite.</summary>
        public int Last { get; set; }
        /// <summary>Desde esta hora se repite cada LaterInterval. 0 = no cambia nunca.</summary>
        public int LaterFrom { get; set; }
        public int LaterInterval { get; set; }
        /// <summary>Segundos que sigue siendo buen momento, contando el primero. 0 = no se dice.</summary>
        public int Stay { get; set; }
        /// <summary>Letra pequena de la fila; puede faltar.</summary>
        public string NoteEs { get; set; }
        public string NoteEn { get; set; }
        /// <summary>Valores para Turbo; 0 = igual que en una partida normal.</summary>
        public int TurboFirst { get; set; }
        public int TurboInterval { get; set; }

        /// <summary>
        /// A que posiciones les toca (carry, mid, offlane, support, support4, support5) y hasta
        /// que hora: 0 es toda la partida. Sin lista, a todas.
        /// </summary>
        public Dictionary<string, int> Positions { get; set; }

        /// <summary>Si la salida de esa hora le toca a alguno de esos roles.</summary>
        public bool IsFor(Position roles, int at)
        {
            if (Positions == null || Positions.Count == 0 || roles == Position.Any)
                return true;
            foreach (KeyValuePair<string, int> pair in Positions)
            {
                if ((Timers.Positions.Parse(pair.Key) & roles) != 0 && (pair.Value == 0 || at <= pair.Value))
                    return true;
            }
            return false;
        }

        /// <summary>Hora de la proxima aparicion, o null si ya no habra mas.</summary>
        public int? NextSpawn(int clock, bool turbo)
        {
            int first = turbo && TurboFirst > 0 ? TurboFirst : First;
            int interval = turbo && TurboInterval > 0 ? TurboInterval : Interval;
            int next;
            if (clock <= first)
            {
                next = first;
            }
            else
            {
                next = interval > 0 ? NextInSeries(first, interval, clock) : int.MaxValue;
            }
            if (LaterFrom > 0 && LaterInterval > 0 && next > LaterFrom)
                next = clock <= LaterFrom ? LaterFrom : NextInSeries(LaterFrom, LaterInterval, clock);
            if (next == int.MaxValue || (Last > 0 && next > Last))
                return null;
            return next;
        }

        /// <summary>Primera hora de la serie que no ha pasado, con clock posterior a start.</summary>
        private static int NextInSeries(int start, int interval, int clock)
        {
            return start + (clock - start + interval - 1) / interval * interval;
        }

        /// <summary>
        /// Como NextSpawn, pero sigue devolviendo la aparicion que acaba de pasar
        /// mientras dure su momento (Stay).
        /// </summary>
        public int? CurrentOrNext(int clock, bool turbo)
        {
            return NextSpawn(clock - Math.Max(0, Stay - 1), turbo);
        }
    }

    /// <summary>Tiempos de Roshan y el Tormentor en un modo de juego.</summary>
    public sealed class BossTimings
    {
        public int RoshanRespawnMin { get; set; }
        public int RoshanRespawnMax { get; set; }
        /// <summary>Segundos que se restan por cada vez que Roshan ya murio.</summary>
        public int RoshanReductionPerKill { get; set; }
        /// <summary>El minimo de reaparicion nunca baja de aqui.</summary>
        public int RoshanRespawnFloor { get; set; }
        public int AegisDuration { get; set; }
        public int TormentorFirst { get; set; }
        public int TormentorRespawn { get; set; }

        /// <summary>
        /// Ventana de reaparicion, en segundos desde la muerte.
        /// kills = muertes totales contando la ultima.
        /// </summary>
        public void RoshanWindow(int kills, out int min, out int max)
        {
            int width = RoshanRespawnMax - RoshanRespawnMin;
            int reduction = Math.Max(0, kills - 1) * RoshanReductionPerKill;
            min = Math.Max(RoshanRespawnFloor, RoshanRespawnMin - reduction);
            max = min + width;
        }

        public string Validate()
        {
            if (RoshanRespawnMin <= 0 || RoshanRespawnMax < RoshanRespawnMin)
                return "RoshanRespawnMin / RoshanRespawnMax";
            if (RoshanReductionPerKill < 0 || RoshanRespawnFloor <= 0 || RoshanRespawnFloor > RoshanRespawnMin)
                return "RoshanReductionPerKill / RoshanRespawnFloor";
            if (AegisDuration <= 0)
                return "AegisDuration";
            if (TormentorFirst <= 0 || TormentorRespawn <= 0)
                return "TormentorFirst / TormentorRespawn";
            return null;
        }
    }

    /// <summary>
    /// Tiempos del parche. Se guardan en timings.json para poder corregirlos
    /// cuando Valve los cambie, sin volver a compilar.
    /// </summary>
    public sealed class MatchTimings
    {
        public string Patch { get; set; }
        public BossTimings Normal { get; set; }
        public BossTimings Turbo { get; set; }
        /// <summary>Duracion del dia y de la noche.</summary>
        public int DayLength { get; set; }
        /// <summary>Roshan no cambia de guarida antes de esta hora.</summary>
        public int RoshanFirstMove { get; set; }
        /// <summary>De dia (y al empezar) Roshan esta en la guarida de arriba. El Tormentor, en la otra.</summary>
        public bool RoshanTopByDay { get; set; }
        /// <summary>Glifo: cuantas cargas caben y cuanto tarda en volver cada una.</summary>
        public int GlyphCharges { get; set; }
        public int GlyphRecharge { get; set; }
        /// <summary>Tiempo sin poder repetir el buyback.</summary>
        public int BuybackCooldown { get; set; }
        public List<ScheduledObjective> Objectives { get; set; }

        public MatchTimings()
        {
            // Un timings.json de la 2.1 no los trae: se quedan estos.
            GlyphCharges = 2;
            GlyphRecharge = 6 * 60;
            BuybackCooldown = 8 * 60;
            Objectives = new List<ScheduledObjective>();
        }

        public ScheduledObjective Find(string id)
        {
            return Objectives.Find(o => o.Id == id);
        }

        /// <summary>Lado del mapa en el que esta Roshan a esa hora.</summary>
        public bool RoshanIsTop(int clock)
        {
            bool day = clock < RoshanFirstMove || clock / DayLength % 2 == 0;
            return day == RoshanTopByDay;
        }

        /// <summary>El Tormentor sale siempre en el lado contrario a Roshan.</summary>
        public bool TormentorIsTop(int clock)
        {
            bool day = Math.Max(0, clock) / DayLength % 2 == 0;
            return day != RoshanTopByDay;
        }

        /// <summary>Lee timings.json; si falta o esta mal, usa los valores de fabrica.</summary>
        public static MatchTimings Load(string path, out string error)
        {
            error = null;
            try
            {
                if (File.Exists(path))
                {
                    MatchTimings loaded = new JavaScriptSerializer().Deserialize<MatchTimings>(File.ReadAllText(path));
                    error = loaded == null ? "archivo vacio" : loaded.Validate();
                    if (error == null)
                    {
                        loaded.FillPositions();
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
            return CreateDefault();
        }

        /// <summary>
        /// Un timings.json de antes de la 2.5 no dice a quien le toca cada cosa: se toma lo de
        /// fabrica. Para que algo le toque a todos se escribe "Positions": {}.
        /// </summary>
        private void FillPositions()
        {
            MatchTimings known = CreateDefault();
            foreach (ScheduledObjective o in Objectives)
            {
                ScheduledObjective same = known.Find(o.Id);
                if (o.Positions == null && same != null)
                    o.Positions = same.Positions;
            }
        }

        public string Validate()
        {
            if (Normal == null || Turbo == null)
                return "Normal / Turbo";
            string bosses = Normal.Validate() ?? Turbo.Validate();
            if (bosses != null)
                return bosses;
            if (DayLength <= 0)
                return "DayLength";
            if (GlyphCharges <= 0 || GlyphRecharge <= 0 || BuybackCooldown <= 0)
                return "GlyphCharges / GlyphRecharge / BuybackCooldown";
            if (Objectives == null)
                return "Objectives";
            HashSet<string> ids = new HashSet<string>();
            foreach (ScheduledObjective o in Objectives)
            {
                if (o == null || string.IsNullOrEmpty(o.Id) || !ids.Add(o.Id) || o.First < 0 || o.Interval < 0
                    || o.TurboFirst < 0 || o.TurboInterval < 0 || o.LaterFrom < 0 || o.LaterInterval < 0 || o.Stay < 0)
                    return "Objectives: " + (o == null ? "null" : o.Id);
                foreach (KeyValuePair<string, int> pair in o.Positions ?? new Dictionary<string, int>())
                {
                    if (Timers.Positions.Parse(pair.Key) == Position.None || pair.Value < 0)
                        return "Objectives: " + o.Id + ": Positions: " + pair.Key;
                }
            }
            return null;
        }

        /// <summary>Valores comprobados para el parche 7.42a (diciembre de 2026).</summary>
        public static MatchTimings CreateDefault()
        {
            return new MatchTimings
            {
                Patch = "7.42a",
                DayLength = 5 * 60,
                RoshanFirstMove = 15 * 60,
                RoshanTopByDay = true,
                Normal = new BossTimings
                {
                    RoshanRespawnMin = 8 * 60,
                    RoshanRespawnMax = 11 * 60,
                    RoshanReductionPerKill = 60,
                    RoshanRespawnFloor = 5 * 60,
                    AegisDuration = 5 * 60,
                    TormentorFirst = 15 * 60,
                    TormentorRespawn = 10 * 60
                },
                Turbo = new BossTimings
                {
                    RoshanRespawnMin = 4 * 60,
                    RoshanRespawnMax = 5 * 60 + 30,
                    RoshanReductionPerKill = 30,
                    RoshanRespawnFloor = 2 * 60 + 30,
                    AegisDuration = 4 * 60,
                    TormentorFirst = 7 * 60 + 30,
                    TormentorRespawn = 5 * 60
                },
                // A quien le toca cada cosa sale de guias de la 7.42; los minutos son los ultimos
                // que nombran, y donde no se ponen de acuerdo, los mas prudentes.
                Objectives = new List<ScheduledObjective>
                {
                    new ScheduledObjective { Id = "power",  NameEs = "Runa de poder",     NameEn = "Power rune",    First = 6 * 60, Interval = 2 * 60,
                        Positions = new Dictionary<string, int> { { "mid", 30 * 60 }, { "support", 12 * 60 } } },
                    new ScheduledObjective { Id = "water",  NameEs = "Runa de agua",      NameEn = "Water rune",    First = 2 * 60, Interval = 2 * 60, Last = 4 * 60,
                        Positions = new Dictionary<string, int> { { "mid", 0 } } },
                    new ScheduledObjective { Id = "bounty", NameEs = "Runa de recompensa", NameEn = "Bounty rune",  First = 0,      Interval = 4 * 60,
                        Positions = new Dictionary<string, int> { { "support", 0 } } },
                    new ScheduledObjective { Id = "wisdom", NameEs = "Sabiduría", NameEn = "Wisdom shrine", First = 7 * 60, Interval = 7 * 60,
                        Positions = new Dictionary<string, int> { { "support", 0 }, { "offlane", 21 * 60 } } },
                    new ScheduledObjective { Id = "lotus",  NameEs = "Lotos curativos",   NameEn = "Healing lotus", First = 3 * 60, Interval = 3 * 60, TurboFirst = 90, TurboInterval = 90,
                        Positions = new Dictionary<string, int> { { "support", 0 }, { "offlane", 12 * 60 }, { "carry", 6 * 60 } } },
                    new ScheduledObjective { Id = "siege",  NameEs = "Catapulta",         NameEn = "Siege wave",    First = 5 * 60, Interval = 5 * 60, LaterFrom = 30 * 60, LaterInterval = 150,
                        Positions = new Dictionary<string, int> { { "carry", 0 }, { "mid", 0 }, { "offlane", 0 } } },
                    // Los campamentos salen en cada minuto en punto. Los grandes se sacan al segundo 53, los medianos al 54 y los pequenos al 55.
                    new ScheduledObjective { Id = MatchTracker.Stack, NameEs = "Stackear", NameEn = "Stack camps",  First = 60 + 53, Interval = 60, Stay = 3, NoteEs = "grande :53, pequeño :55", NoteEn = "large :53, small :55",
                        Positions = new Dictionary<string, int> { { "support", 15 * 60 } } }
                }
            };
        }
    }
}
