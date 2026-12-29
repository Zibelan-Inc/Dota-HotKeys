using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Dota_HotKeys.Class;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Items
{
    /// <summary>
    /// De donde salen las compras: las ultimas partidas de profesionales con ese heroe, que
    /// guarda OpenDota. Solo se manda el numero del heroe.
    /// </summary>
    public sealed class BuildSource
    {
        /// <summary>Partidas que se piden, de las mas nuevas.</summary>
        public const int Most = 250;
        /// <summary>Lo mas viejo que vale, aunque el parche sea anterior.</summary>
        private const int Days = 75;
        private const int Tries = 3;

        private readonly string _service;
        private readonly Func<string, WebReply> _get;
        private readonly Func<double, bool> _wait;

        /// <param name="wait">Espera esos segundos; falso si hay que dejarlo.</param>
        public BuildSource(string service, Func<string, WebReply> get, Func<double, bool> wait)
        {
            _service = service;
            _get = get;
            _wait = wait;
        }

        /// <summary>Por que no se pudo, o null.</summary>
        public string Problem { get; private set; }

        /// <summary>
        /// "ahead" son los de su equipo que acabaron con mas valor: los dos ultimos son los
        /// supports. La consulta va por el indice de heroe y partida, que es rapido.
        /// </summary>
        public static string Query(int hero, long since)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "SELECT pm.lane_role, pm.purchase_log, ((pm.player_slot < 128) = m.radiant_win) AS win,"
                + " (SELECT COUNT(*) FROM player_matches t WHERE t.match_id = pm.match_id AND (t.player_slot < 128) = (pm.player_slot < 128)"
                + " AND t.net_worth > pm.net_worth) AS ahead"
                + " FROM player_matches pm JOIN matches m ON m.match_id = pm.match_id"
                + " WHERE pm.hero_id = {0} AND pm.match_id >= (SELECT match_id FROM matches WHERE start_time >= {1} ORDER BY start_time LIMIT 1)"
                + " AND m.start_time >= {1} AND pm.purchase_log IS NOT NULL"
                + " ORDER BY pm.match_id DESC LIMIT {2}", hero, since, Most);
        }

        /// <summary>Las compras de un heroe, o null si no se pudo; el motivo queda en Problem.</summary>
        /// <param name="patchSince">Cuando salio el parche, en segundos desde 1970.</param>
        public HeroBuild Read(HeroInfo hero, long patchSince, DateTime utcNow)
        {
            Problem = null;
            long oldest = (long)(utcNow.AddDays(-Days) - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            string address = _service + "explorer?sql=" + Uri.EscapeDataString(Query(hero.Id, Math.Max(patchSince, oldest)));
            for (int i = 1; ; i++)
            {
                if (!_wait(0))
                    throw new OperationCanceledException();
                WebReply reply = _get(address);
                List<BuildMatch> matches = reply.Status == 200 ? Parse(reply.Body) : null;
                if (matches != null)
                {
                    Problem = null;
                    return new HeroBuild { Hero = hero.Key, FromMatches = true, TakenAt = utcNow, Matches = matches, Norms = ReadNorms(hero) };
                }
                Problem = Txt.Get("OpenDota no responde bien (", "OpenDota is not answering properly (") + (reply.Status == 0 ? reply.Body : "HTTP " + reply.Status) + ")";
                bool daily = reply.Status == 429 && (reply.Body ?? "").IndexOf("daily", StringComparison.OrdinalIgnoreCase) >= 0;
                if (daily)
                    Problem = Txt.Get("OpenDota no deja hacer más consultas hoy", "OpenDota allows no more requests today");
                if (i == Tries || daily || (reply.Status >= 400 && reply.Status < 500 && reply.Status != 429 && !Slow(reply.Body)))
                    return null;
                if (!_wait(reply.Status == 429 ? 20 : 3))
                    throw new OperationCanceledException();
            }
        }

        private static bool Slow(string body)
        {
            return (body ?? "").IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static List<BuildMatch> Parse(string body)
        {
            Dictionary<string, object> root = Root(body);
            object value;
            IList rows = root != null && root.TryGetValue("rows", out value) ? value as IList : null;
            if (rows == null)
                return null;
            List<BuildMatch> matches = new List<BuildMatch>();
            foreach (object row in rows)
            {
                BuildMatch match = ReadMatch(row as Dictionary<string, object>);
                if (match != null)
                    matches.Add(match);
            }
            return matches;
        }

        private static Dictionary<string, object> Root(string body)
        {
            try { return new JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024 }.DeserializeObject(body ?? "") as Dictionary<string, object>; }
            // Una pagina de error en vez de datos.
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        /// <summary>
        /// Los numeros de la gente con ese heroe en partidas normales: separando a quien farmea
        /// de los supports, OpenDota ya deja fuera las de Turbo. Sin ellos se sigue igual.
        /// </summary>
        private HeroNorms ReadNorms(HeroInfo hero)
        {
            HeroNorms norms = new HeroNorms { Values = new Dictionary<string, List<double[]>>() };
            foreach (string role in new[] { "core", "support" })
            {
                if (!_wait(0))
                    throw new OperationCanceledException();
                WebReply reply = _get(_service + "benchmarks?hero_id=" + hero.Id.ToString(CultureInfo.InvariantCulture) + "&role=" + role);
                Dictionary<string, object> root = reply.Status == 200 ? Root(reply.Body) : null;
                object value;
                Dictionary<string, object> result = root != null && root.TryGetValue("result", out value) ? value as Dictionary<string, object> : null;
                if (result == null)
                    continue;
                foreach (string what in new[] { "gold_per_min", "xp_per_min", "last_hits_per_min", "deaths_per_min" })
                {
                    IList list = result.TryGetValue(what, out value) ? value as IList : null;
                    List<double[]> steps = list == null ? null : list.Cast<object>().Select(ReadStep).Where(s => s != null).OrderBy(s => s[0]).ToList();
                    if (steps != null && steps.Count > 4 && steps[steps.Count - 1][1] > 0)
                        norms.Values[role + "/" + what] = steps;
                }
            }
            return norms.Values.Count == 0 ? null : norms;
        }

        private static double[] ReadStep(object row)
        {
            Dictionary<string, object> cells = row as Dictionary<string, object>;
            object share, value;
            if (cells == null || !cells.TryGetValue("percentile", out share) || !cells.TryGetValue("value", out value) || share == null || value == null)
                return null;
            return new[] { Convert.ToDouble(share, CultureInfo.InvariantCulture), Convert.ToDouble(value, CultureInfo.InvariantCulture) };
        }

        private static BuildMatch ReadMatch(Dictionary<string, object> row)
        {
            object value;
            IList log = row != null && row.TryGetValue("purchase_log", out value) ? value as IList : null;
            if (log == null || log.Count == 0)
                return null;
            BuildMatch match = new BuildMatch
            {
                Role = RoleOf(Number(row, "lane_role"), Number(row, "ahead")),
                Won = row.TryGetValue("win", out value) && value is bool && (bool)value,
                Start = new List<string>(),
                Bought = new List<Purchase>()
            };
            foreach (object entry in log)
            {
                Dictionary<string, object> cells = entry as Dictionary<string, object>;
                string key = cells != null && cells.TryGetValue("key", out value) ? value as string : null;
                int? at = Number(cells, "time");
                if (string.IsNullOrEmpty(key) || at == null)
                    continue;
                if (at < 0)
                {
                    // Con "charges" vienen dos iguales de una vez.
                    for (int n = Math.Max(1, Math.Min(4, Number(cells, "charges") ?? 1)); n > 0; n--)
                        match.Start.Add(key);
                }
                match.Bought.Add(new Purchase { Key = key, At = at });
            }
            return match.Bought.Count == 0 ? null : match;
        }

        /// <summary>
        /// Los dos que acaban con menos valor en su equipo son los supports. Los demas, por su
        /// carril: 1 es el seguro, 2 el medio y 3 el dificil.
        /// </summary>
        private static Position RoleOf(int? lane, int? ahead)
        {
            if (ahead >= 3)
                return Position.Support;
            switch (lane)
            {
                case 1: return Position.Carry;
                case 2: return Position.Mid;
                case 3: return Position.Offlane;
                default: return Position.None;
            }
        }

        private static int? Number(Dictionary<string, object> row, string key)
        {
            object value;
            int number;
            if (row == null || !row.TryGetValue(key, out value) || value == null)
                return null;
            // Las cuentas de Postgres vienen entre comillas.
            return int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out number) ? number : (int?)null;
        }

        // ---- La guia que trae Dota ----

        /// <summary>
        /// La guia de Valve para ese heroe, que esta en la carpeta de Dota. Vale para cuando no
        /// hay datos de partidas. Null si no esta.
        /// </summary>
        public static HeroBuild FromGame(string dota, HeroInfo hero)
        {
            string file = Path.Combine(dota, "game", "dota", "itembuilds", "default_" + hero.Key + ".txt");
            if (!File.Exists(file))
                return null;
            BuildMatch guide = new BuildMatch { Start = new List<string>(), Bought = new List<Purchase>() };
            // "#DOTA_Item_Build_Starting_Items" { "item" "item_tango" ... }
            string text = File.ReadAllText(file);
            foreach (Match part in Regex.Matches(text, "\"#DOTA_Item_Build_(\\w+)\"\\s*\\{([^}]*)\\}"))
            {
                string name = part.Groups[1].Value;
                if (name.StartsWith("Other", StringComparison.Ordinal))
                    continue;
                foreach (Match item in Regex.Matches(part.Groups[2].Value, "\"item\"\\s*\"item_(\\w+)\""))
                {
                    string key = item.Groups[1].Value;
                    if (name.StartsWith("Starting", StringComparison.Ordinal))
                        guide.Start.Add(key);
                    else
                        guide.Bought.Add(new Purchase { Key = key });
                }
            }
            if (guide.Bought.Count == 0)
                return null;
            return new HeroBuild { Hero = hero.Key, TakenAt = File.GetLastWriteTimeUtc(file), Matches = new List<BuildMatch> { guide } };
        }
    }
}
