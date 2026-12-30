using System.Collections.Generic;
using System.Linq;

namespace Dota_HotKeys.Players
{
    public sealed class LivePlayer
    {
        /// <summary>Numero de cuenta; 0 si no se sabe.</summary>
        public long Account { get; internal set; }
        public string Name { get; internal set; }
        public bool Radiant { get; internal set; }
        /// <summary>Numero de Valve del heroe; 0 mientras Steam no lo dice.</summary>
        public int HeroId { get; internal set; }
    }

    /// <summary>
    /// Lo que cuenta Steam de una partida en marcha (GetRealtimeStats). Hasta que acaba la
    /// seleccion de heroes, Valve no manda los jugadores.
    /// </summary>
    public sealed class LiveMatch
    {
        private LiveMatch()
        {
            Players = new List<LivePlayer>();
        }

        public string MatchId { get; private set; }
        public List<LivePlayer> Players { get; private set; }

        public static LiveMatch Parse(string body)
        {
            object root = Json.Parse(body);
            LiveMatch match = new LiveMatch { MatchId = Json.Text(Json.Get(root, "match"), "match_id") };
            foreach (object team in Json.List(Json.Get(root, "teams")))
            {
                long number = Json.Number(team, "team_number");
                if (number != 2 && number != 3)
                    continue;
                foreach (object player in Json.List(Json.Get(team, "players")).OrderBy(p => Json.Number(p, "team_slot")))
                    match.Players.Add(new LivePlayer
                    {
                        Account = Json.Number(player, "accountid"),
                        Name = Json.Text(player, "name").Trim(),
                        Radiant = number == 2,
                        HeroId = (int)Json.Number(player, "heroid")
                    });
            }
            return match;
        }
    }
}
