using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Dota_HotKeys.Class;
using Dota_HotKeys.Draft;

namespace Tests
{
    /// <summary>
    /// Contesta como OpenDota con partidas inventadas, repartidas por igual entre todos los
    /// heroes. Las pruebas nunca van al servicio de verdad.
    /// </summary>
    sealed class FakeOpenDota
    {
        public const long Newest = 8600000000;
        /// <summary>Partidas por cada mil numeros de partida.</summary>
        public double Density = 20;
        /// <summary>Hasta donde llega el ultimo mes.</summary>
        public long Month = 60000000;
        /// <summary>Tramo mas largo que contesta a tiempo.</summary>
        public long Slowest = long.MaxValue;
        public readonly List<long> Windows = new List<long>();
        /// <summary>Respuestas que salen antes que las buenas.</summary>
        public readonly Queue<WebReply> First = new Queue<WebReply>();

        /// <summary>Lo que gana de verdad el primero contra el segundo, de 0 a 1.</summary>
        public static double Truth(int a, int b)
        {
            return 0.5 + Strength(a) - Strength(b) + Edge(a, b);
        }

        public static double Strength(int id)
        {
            return ((id * 37) % 11 - 5) * 0.006;
        }

        /// <summary>Cada heroe le gana a unos y pierde con otros.</summary>
        public static double Edge(int a, int b)
        {
            int n = ((Math.Min(a, b) * 13 + Math.Max(a, b) * 7) % 9) - 4;
            return (a < b ? n : -n) * 0.012;
        }

        public WebReply Reply(string address)
        {
            if (First.Count > 0)
                return First.Dequeue();
            string sql = Uri.UnescapeDataString(address.Substring(address.IndexOf("sql=", StringComparison.Ordinal) + 4));
            if (sql.Contains("MAX(match_id)"))
                return Rows("{\"newest\":\"" + Newest + "\"}");
            Match window = Regex.Match(sql, @"match_id > (\d+) AND match_id <= (\d+)");
            long low = long.Parse(window.Groups[1].Value), high = long.Parse(window.Groups[2].Value);
            if (high - low > Slowest)
                return new WebReply { Status = 400, Body = "{\"err\":\"error: canceling statement due to statement timeout\",\"rows\":[]}" };
            Windows.Add(high - low);
            low = Math.Max(low, Newest - Month);
            IList<HeroInfo> all = HeroCatalog.All;
            // 25 parejas de rivales por partida, entre todas las parejas que hay.
            double games = Math.Max(0, high - low) / 1000.0 * Density * 25 / (all.Count * (all.Count - 1) / 2.0);
            List<string> rows = new List<string>();
            for (int i = 0; i < all.Count && games >= 1; i++)
            {
                for (int j = i + 1; j < all.Count; j++)
                {
                    int a = Math.Min(all[i].Id, all[j].Id), b = Math.Max(all[i].Id, all[j].Id);
                    // Los numeros grandes van entre comillas, como los manda Postgres.
                    rows.Add("{\"a\":" + a + ",\"b\":" + b + ",\"g\":\"" + (int)games + "\",\"w\":\"" + (int)Math.Round((int)games * Truth(a, b)) + "\"}");
                }
            }
            return Rows(string.Join(",", rows));
        }

        private static WebReply Rows(string rows)
        {
            return new WebReply { Status = 200, Body = "{\"command\":\"SELECT\",\"rowCount\":1,\"rows\":[" + rows + "],\"err\":null}" };
        }

        /// <summary>Lo usa smoke.ps1: el mismo servicio, en un puerto de este PC.</summary>
        public static void Serve(int port)
        {
            FakeOpenDota fake = new FakeOpenDota { Density = 200 };
            FakeBuilds builds = new FakeBuilds();
            FakePlayers players = new FakePlayers { NotReady = 1 };
            using (HttpListener listener = new HttpListener())
            {
                listener.Prefixes.Add("http://localhost:" + port + "/");
                listener.Start();
                while (true)
                {
                    HttpListenerContext context = listener.GetContext();
                    string asked = context.Request.Url.OriginalString;
                    // "pedidos" es de la prueba: lo que se ha preguntado de jugadores.
                    WebReply reply = asked.EndsWith("/pedidos", StringComparison.Ordinal) ? new WebReply { Status = 200, Body = string.Join("\n", players.Asked.Concat(builds.Asked)) }
                        : FakePlayers.Knows(asked) ? players.Reply(asked) : FakeBuilds.Knows(asked) ? builds.Reply(asked) : fake.Reply(context.Request.RawUrl);
                    byte[] body = Encoding.UTF8.GetBytes(reply.Body);
                    context.Response.StatusCode = reply.Status;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    context.Response.OutputStream.Write(body, 0, body.Length);
                    context.Response.Close();
                }
            }
        }
    }
}
