using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Dota_HotKeys.Class;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Players
{
    public sealed class PlayedMatch
    {
        public string Id { get; internal set; }
        public bool Won { get; internal set; }
        public DateTime Start { get; internal set; }
    }

    /// <summary>Como le va a un jugador con un heroe.</summary>
    public sealed class HeroForm
    {
        /// <summary>Numero de Valve.</summary>
        public int HeroId { get; internal set; }
        public int Games { get; internal set; }
        public int Wins { get; internal set; }
        /// <summary>De 0 a 100.</summary>
        public double WinRate { get { return Games == 0 ? 0 : 100.0 * Wins / Games; } }
    }

    /// <summary>Como viene un jugador: sus ultimas partidas y los heroes que juega. No cambia.</summary>
    public sealed class PlayerForm
    {
        public const int Sample = 20;
        // Practica y contra bots: no dicen como juega nadie.
        private const int PracticeLobby = 1, BotLobby = 4;
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Las de practica o bots que dijo OpenDota: tampoco cuentan si las guardo el programa.
        private readonly HashSet<string> _skipped;

        private PlayerForm(IEnumerable<PlayedMatch> recent, List<HeroForm> heroes, HashSet<string> skipped)
        {
            _skipped = skipped ?? new HashSet<string>();
            Recent = recent.OrderByDescending(m => m.Start).Take(Sample).ToList();
            Heroes = heroes;
            Wins = Recent.Count(m => m.Won);
            if (Recent.Count > 0)
            {
                bool won = Recent[0].Won;
                int length = Recent.TakeWhile(m => m.Won == won).Count();
                Streak = won ? length : -length;
                // Todas iguales: la racha puede venir de antes.
                Longer = length == Recent.Count && length + _skipped.Count >= Sample;
            }
        }

        /// <summary>De la mas nueva a la mas antigua.</summary>
        public IList<PlayedMatch> Recent { get; private set; }
        public int Wins { get; private set; }
        /// <summary>Partidas seguidas ganadas, o perdidas si es negativo.</summary>
        public int Streak { get; private set; }
        /// <summary>La racha es al menos esa.</summary>
        public bool Longer { get; private set; }
        /// <summary>Del que mas juega al que menos; null si aun no se sabe.</summary>
        public IList<HeroForm> Heroes { get; private set; }

        /// <summary>No hay nada suyo: lo tiene oculto, o nadie ha visto sus partidas.</summary>
        public bool Empty
        {
            get { return Recent.Count == 0 && (Heroes == null || Heroes.Count == 0); }
        }

        public HeroForm With(int heroId)
        {
            return Heroes == null ? null : Heroes.FirstOrDefault(h => h.HeroId == heroId);
        }

        /// <summary>De la respuesta de OpenDota a "recentMatches", o null si no se entiende.</summary>
        public static PlayerForm FromRecent(string body)
        {
            object[] rows = Json.Parse(body) as object[];
            if (rows == null)
                return null;
            List<PlayedMatch> matches = new List<PlayedMatch>();
            HashSet<string> skipped = new HashSet<string>();
            foreach (object row in rows)
            {
                object radiantWon = Json.Get(row, "radiant_win");
                long lobby = Json.Number(row, "lobby_type");
                if (lobby == PracticeLobby || lobby == BotLobby)
                {
                    skipped.Add(Json.Text(row, "match_id"));
                    continue;
                }
                if (!(radiantWon is bool))
                    continue;
                matches.Add(new PlayedMatch
                {
                    Id = Json.Text(row, "match_id"),
                    // De 0 a 127, Radiant.
                    Won = (Json.Number(row, "player_slot") < 128) == (bool)radiantWon,
                    Start = Epoch.AddSeconds(Json.Number(row, "start_time"))
                });
            }
            return new PlayerForm(matches, null, skipped);
        }

        /// <summary>De la respuesta de OpenDota a "heroes", o null si no se entiende.</summary>
        public static List<HeroForm> ReadHeroes(string body)
        {
            object[] rows = Json.Parse(body) as object[];
            if (rows == null)
                return null;
            return rows.Select(row => new HeroForm
            {
                HeroId = (int)Json.Number(row, "hero_id"),
                Games = (int)Json.Number(row, "games"),
                Wins = (int)Json.Number(row, "win")
            }).Where(h => h.Games > 0).OrderByDescending(h => h.Games).ToList();
        }

        public PlayerForm WithHeroes(List<HeroForm> heroes)
        {
            return new PlayerForm(Recent, heroes, _skipped);
        }

        /// <summary>
        /// La del propio jugador con las partidas que guardo el programa: solas o, si ya hay
        /// datos de OpenDota, con las que alli todavia no salen.
        /// </summary>
        /// <param name="account">La cuenta del jugador; 0 si aun no se sabe.</param>
        public static PlayerForm Own(PlayerForm known, IEnumerable<MatchRecord> records, long account)
        {
            // En un PC pueden jugar dos cuentas. Las guardadas antes de la 2.6 no dicen de cual
            // son: valen solo si no hay nada mejor.
            bool nothing = known == null || known.Empty;
            List<MatchRecord> mine = records.Where(r => r.Won.HasValue && !r.Practice()
                && (account <= 0 || r.Account == account || (r.Account <= 0 && nothing))
                && (known == null || !known._skipped.Contains(r.MatchId))).ToList();
            HashSet<string> seen = new HashSet<string>(known == null ? new string[0] : known.Recent.Select(m => m.Id));
            DateTime last = known == null || known.Recent.Count == 0 ? DateTime.MinValue : known.Recent[0].Start;
            // Las antiguas ya no caben en la muestra de OpenDota: no son nuevas.
            List<PlayedMatch> added = mine.Select(r => new PlayedMatch { Id = r.MatchId, Won = r.Won.Value, Start = Started(r) })
                .Where(m => !seen.Contains(m.Id) && m.Start > last).ToList();
            // Null es que aun no se sabe: las pocas guardadas aqui no son las que ha jugado.
            if (known != null && (known.Heroes == null || known.Heroes.Count > 0))
                return added.Count == 0 ? known : new PlayerForm(known.Recent.Concat(added), known.Heroes == null ? null : known.Heroes.ToList(), known._skipped);
            List<HeroForm> heroes = mine.GroupBy(r => HeroCatalog.Find(r.Hero)).Where(g => g.Key != null)
                .Select(g => new HeroForm { HeroId = g.Key.Id, Games = g.Count(), Wins = g.Count(r => r.Won.Value) })
                .OrderByDescending(h => h.Games).ToList();
            return new PlayerForm((known == null ? new PlayedMatch[0] : known.Recent).Concat(added), heroes, known == null ? null : known._skipped);
        }

        private static DateTime Started(MatchRecord record)
        {
            DateTime ended;
            return DateTime.TryParse(record.EndedAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out ended)
                ? ended.AddSeconds(-record.Duration) : DateTime.MinValue.AddTicks(1);
        }
    }
}
