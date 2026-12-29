using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dota_HotKeys.Class;

namespace Tests
{
    /// <summary>
    /// Contesta como OpenDota por las compras de un heroe y por los numeros de su gente. Las
    /// partidas son inventadas: las mismas para todos los heroes.
    /// </summary>
    sealed class FakeBuilds
    {
        /// <summary>Partidas de cada rol.</summary>
        public int Each = 20;
        /// <summary>Si tiene algo, contesta siempre eso.</summary>
        public WebReply Down;
        public readonly List<string> Asked = new List<string>();

        private const string Carry = "-80 tango,-80 branches,-80 branches,-80 quelling_blade,-80 magic_stick,150 boots,240 magic_wand,380 power_treads,900 bfury,1000 yasha,1300 manta,1700 black_king_bar,2100 basher,2300 abyssal_blade,2700 butterfly";
        private const string CarryOther = "-80 tango,-80 branches,-80 branches,-80 quelling_blade,-80 magic_stick,150 boots,240 magic_wand,400 phase_boots,1000 black_king_bar,1500 monkey_king_bar,2100 satanic";
        private const string Offlane = "-80 tango,-80 flask,-80 quelling_blade,-80 circlet,200 boots,500 phase_boots,800 blink,1200 blade_mail,1600 black_king_bar,2100 aghanims_shard";
        private const string Support = "-80 tango,-80 blood_grenade,-80 branches,-80 branches,-80 ward_sentry,300 boots,600 arcane_boots,1100 glimmer_cape,1500 force_staff,2000 aether_lens,2400 aghanims_shard";

        public static bool Knows(string address)
        {
            return address.Contains("/benchmarks?") || address.Contains("purchase_log");
        }

        public WebReply Reply(string address)
        {
            lock (Asked) Asked.Add(address);
            if (Down != null)
                return Down;
            if (address.Contains("benchmarks?"))
                return new WebReply { Status = 200, Body = Norms(address.Contains("role=support")) };
            List<string> rows = new List<string>();
            for (int i = 0; i < Each; i++)
            {
                rows.Add(Row(1, i % 3, i % 4 == 3 ? CarryOther : Carry, i));
                rows.Add(Row(3, 2, Offlane, i));
                rows.Add(Row(i % 2 == 0 ? 1 : 3, 3 + i % 2, Support, i));
            }
            // Una sin compras y otra a medias: OpenDota tiene de las dos.
            rows.Add("{\"lane_role\":1,\"purchase_log\":[],\"win\":true,\"ahead\":\"0\"}");
            rows.Add("{\"lane_role\":null,\"purchase_log\":[{\"key\":\"boots\"},{\"time\":100}],\"win\":null,\"ahead\":null}");
            return new WebReply { Status = 200, Body = "{\"command\":\"SELECT\",\"rows\":[" + string.Join(",", rows) + "],\"err\":null}" };
        }

        private static string Row(int lane, int ahead, string bought, int n)
        {
            IEnumerable<string> log = bought.Split(',').Select(b => b.Split(' '))
                .Select(b => "{\"time\":" + (int.Parse(b[0]) + (b[0][0] == '-' ? 0 : n * 3)) + ",\"key\":\"" + b[1] + "\"}");
            return "{\"lane_role\":" + lane + ",\"purchase_log\":[" + string.Join(",", log) + "],\"win\":" + (n % 2 == 0 ? "true" : "false") + ",\"ahead\":\"" + ahead + "\"}";
        }

        private static string Norms(bool support)
        {
            double gold = support ? 310 : 520, xp = support ? 440 : 620, hits = support ? 1.3 : 5.6, deaths = support ? 0.22 : 0.17;
            Func<string, double, string> list = (name, middle) => "\"" + name + "\":[" + string.Join(",",
                new[] { 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 0.95, 0.99 }.Select(p =>
                    FormattableString.Invariant($"{{\"percentile\":{p},\"value\":{middle * (0.6 + 0.8 * p):0.###}}}"))) + "]";
            return "{\"hero_id\":1,\"result\":{" + list("gold_per_min", gold) + "," + list("xp_per_min", xp) + "," + list("last_hits_per_min", hits) + "," + list("deaths_per_min", deaths) + "}}";
        }
    }
}
