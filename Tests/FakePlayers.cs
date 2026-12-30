using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Dota_HotKeys.Class;

namespace Tests
{
    /// <summary>
    /// Contesta como Steam y como OpenDota por diez jugadores inventados, de la cuenta 1001 a
    /// la 1010; el del programa es el 1003. Las pruebas nunca van a los servicios de verdad.
    /// </summary>
    sealed class FakePlayers
    {
        public const string Key = "0123456789abcdef0123456789ABCDEF";
        public const long Self = 1003, Hidden = 1007;
        /// <summary>El de [A:1:123:1].</summary>
        public const string Server = "90071996842377339";
        private const long Start = 1797000000;

        public string MatchId = "8600000001";
        /// <summary>Veces que Steam contesta 400 antes de contestar bien.</summary>
        public int NotReady;
        /// <summary>Se estan eligiendo heroes: Valve no manda los jugadores.</summary>
        public bool Picking;
        /// <summary>Veces que manda los jugadores antes de mandar tambien sus heroes.</summary>
        public int WithoutHeroes = 1;
        /// <summary>Si tiene algo, OpenDota contesta siempre eso.</summary>
        public WebReply Down;
        private readonly List<string> _asked = new List<string>();

        /// <summary>Lo que se le ha pedido, sin la direccion del servicio.</summary>
        public List<string> Asked
        {
            get { lock (_asked) return _asked.ToList(); }
        }

        public static bool Knows(string address)
        {
            return address.Contains("/GetRealtimeStats/") || address.Contains("/GetPlayerSummaries/") || address.Contains("/players/");
        }

        public WebReply Reply(string address)
        {
            lock (_asked)
            {
                _asked.Add(Regex.Replace(address, "^https?://[^/]*/", ""));
                if (address.Contains("/players/"))
                    return OpenDota(address);
                if (!address.Contains("key=" + Key))
                    return new WebReply { Status = 403, Body = "<html><head><title>Forbidden</title></head></html>" };
                if (address.Contains("/GetPlayerSummaries/"))
                    return Ok("{\"response\":{\"players\":[]}}");
                if (!address.EndsWith("server_steam_id=" + Server, StringComparison.Ordinal) || NotReady-- > 0)
                    return new WebReply { Status = 400, Body = "<html><head><title>Bad Request</title></head></html>" };
                return Ok("{\"match\":{\"server_steam_id\":\"" + Server + "\",\"match_id\":\"" + MatchId + "\",\"game_mode\":22}"
                    + (Picking ? ",\"delta_frame\":true}" : ",\"teams\":[" + Team(2, 1001) + "," + Team(3, 1006) + "]}"));
            }
        }

        private string Team(int number, long first)
        {
            bool heroes = number == 2 ? WithoutHeroes <= 0 : WithoutHeroes-- <= 0;
            // Del ultimo puesto al primero: Steam no promete el orden.
            return "{\"team_number\":" + number + ",\"players\":[" + string.Join(",", Enumerable.Range(0, 5).Reverse().Select(i =>
                "{\"accountid\":" + (first + i) + ",\"name\":\"Jugador " + (first + i - 1000) + "\",\"team\":" + number + ",\"heroid\":" + (heroes ? HeroOf(first + i) : 0) + ",\"team_slot\":" + i + "}")) + "]}";
        }

        /// <summary>El heroe con el que juega esta partida.</summary>
        public static int HeroOf(long account)
        {
            return HeroCatalog.All[(int)(account - 1001) * 9].Id;
        }

        private WebReply OpenDota(string address)
        {
            if (Down != null)
                return Down;
            Match asked = Regex.Match(address, @"players/(\d+)/(\w+)(\?significant=0)?$");
            long account = long.Parse(asked.Groups[1].Value, CultureInfo.InvariantCulture);
            if (account == Hidden)
                return Ok("[]");
            return Ok(asked.Groups[2].Value == "heroes" ? Heroes(account) : Recent(account));
        }

        /// <summary>Cuantas lleva seguidas: los pares ganando y los impares perdiendo.</summary>
        public static int StreakOf(long account)
        {
            int length = (int)(account % 5) + 1;
            return account % 2 == 0 ? length : -length;
        }

        private static string Recent(long account)
        {
            int streak = StreakOf(account);
            return "[" + string.Join(",", Enumerable.Range(0, 20).Select(i =>
            {
                bool won = i < Math.Abs(streak) ? streak > 0 : i == Math.Abs(streak) ? streak < 0 : i % 2 == 0;
                bool radiant = i % 3 != 0;
                return Row(8500000000 - i, radiant, radiant == won, Start - i * 3600, 7);
            })) + "]";
        }

        public static string Row(long id, bool radiant, bool? radiantWon, long start, int lobby)
        {
            return "{\"match_id\":" + id + ",\"player_slot\":" + (radiant ? 1 : 130) + ",\"radiant_win\":" + (radiantWon == null ? "null" : radiantWon.Value ? "true" : "false")
                + ",\"hero_id\":74,\"start_time\":" + start + ",\"duration\":2100,\"game_mode\":22,\"lobby_type\":" + lobby + "}";
        }

        private static string Heroes(long account)
        {
            // OpenDota manda el numero del heroe unas veces suelto y otras entre comillas.
            Func<int, int> games = i => 20 + i * 40, wins = i => games(i) * (43 + (int)(account * 7 + i * 13) % 21) / 100;
            return "[" + string.Join(",", Enumerable.Range(0, 6).Select(i => "{\"hero_id\":\"" + HeroCatalog.All[((int)(account - 1001) * 9 + i * 5) % HeroCatalog.All.Count].Id
                + "\",\"last_played\":0,\"games\":" + games(i) + ",\"win\":" + wins(i) + "}")) + ",{\"hero_id\":1,\"games\":0,\"win\":0}]";
        }

        private static WebReply Ok(string body)
        {
            return new WebReply { Status = 200, Body = body };
        }
    }
}
