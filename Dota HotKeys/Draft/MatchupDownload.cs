using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.Draft
{
    /// <summary>Lo que contesto el servidor.</summary>
    public sealed class WebReply
    {
        /// <summary>Codigo HTTP; 0 si no hubo respuesta.</summary>
        public int Status { get; set; }
        public string Body { get; set; }
    }

    /// <summary>
    /// Cuenta en OpenDota quien gana a quien en las partidas clasificatorias del ultimo
    /// mes. Se pide por tramos, del mas nuevo al mas viejo: la suma la hace su base de
    /// datos, y si un tramo tarda mas de lo que permite, se repite mas corto.
    /// </summary>
    public sealed class MatchupDownload
    {
        public const string Service = "https://api.opendota.com/api/";
        public const int Days = 30;
        public const int Target = 300000;
        /// <summary>Gratis dejan 3000 llamadas al dia, y cada consulta de estas cuenta como 10.</summary>
        public const int MostQueries = 20;
        // Permiten 6 por minuto: van 5 seguidas, para tener algo pronto, y luego al ritmo.
        private const int PerMinute = 5;
        private const double Minute = 61, Breath = 1;
        private const long FirstWindow = 200000, Narrowest = 5000, Widest = 20000000;
        private const int MostStumbles = 5;

        private readonly string _service;
        private readonly Func<string, WebReply> _get;
        private readonly Func<double> _now;
        private readonly Func<double, bool> _wait;
        private readonly Queue<double> _recent = new Queue<double>();
        private double _ended = double.NegativeInfinity;
        private double _took;
        private int _queries;

        /// <param name="get">Pide una direccion.</param>
        /// <param name="now">Reloj en segundos.</param>
        /// <param name="wait">Espera esos segundos; falso si hay que dejarlo.</param>
        public MatchupDownload(string service, Func<string, WebReply> get, Func<double> now, Func<double, bool> wait)
        {
            _service = service;
            _get = get;
            _now = now;
            _wait = wait;
            Table = new MatchupTable();
        }

        /// <summary>Lo contado hasta ahora.</summary>
        public MatchupTable Table { get; private set; }
        /// <summary>Por que no se llego al final, o null.</summary>
        public string Problem { get; private set; }

        private sealed class Stop : Exception
        {
            public Stop(string message) : base(message) { }
        }

        /// <param name="counted">Se llama despues de cada tramo.</param>
        public void Run(DateTime utcNow, Action counted)
        {
            Table.TakenAt = utcNow;
            try
            {
                Count((long)(utcNow.AddDays(-Days) - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds, counted);
            }
            catch (Stop stop)
            {
                Problem = stop.Message;
            }
        }

        private void Count(long since, Action counted)
        {
            bool slow;
            IList newest = Ask("SELECT MAX(match_id) AS newest FROM public_matches", out slow);
            long high = newest.Count == 0 ? 0 : Number(newest[0], "newest");
            if (high <= 0)
                throw new Stop(Txt.Get("OpenDota no tiene partidas ahora mismo", "OpenDota has no matches right now"));

            long width = FirstWindow;
            int empty = 0;
            while (_queries < MostQueries && Table.Matches < Target && high > 0)
            {
                long low = Math.Max(0, high - width);
                IList rows = Ask(Query(low, high, since), out slow);
                if (slow)
                {
                    if (width <= Narrowest)
                        throw new Stop(Txt.Get("OpenDota va demasiado lento ahora", "OpenDota is too slow right now"));
                    width = Math.Max(Narrowest, width / 4);
                    continue;
                }
                foreach (object row in rows)
                    Table.Add((int)Number(row, "a"), (int)Number(row, "b"), (int)Number(row, "g"), (int)Number(row, "w"));
                high = low;
                if (rows.Count == 0)
                {
                    // Tres tramos sin nada, cada vez mas largos: ya son partidas de hace mas de un mes.
                    if (++empty == 3)
                    {
                        high = 0;
                        break;
                    }
                    width = Math.Min(Widest, width * 4);
                    continue;
                }
                empty = 0;
                // Su limite son 15 segundos.
                if (_took < 4)
                    width = Math.Min(Widest, width * 2);
                else if (_took > 9)
                    width = Math.Max(Narrowest, width / 2);
                counted();
            }
            if (Table.Matches == 0)
                throw new Stop(Txt.Get("OpenDota no tiene partidas de este mes", "OpenDota has no matches for this month"));
            if (Table.Matches < Target && high > 0)
                throw new Stop(Txt.Get("OpenDota va lento: solo se contó una parte", "OpenDota is slow: only some matches were counted"));
        }

        /// <summary>
        /// Cada pareja de rivales una sola vez, con el numero menor delante: "g" son las
        /// partidas y "w" las que gano ese. 7 y 22: clasificatoria con All Pick.
        /// </summary>
        public static string Query(long low, long high, long since)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "SELECT LEAST(r, d) AS a, GREATEST(r, d) AS b, COUNT(*) AS g, SUM(CASE WHEN (r < d) = radiant_win THEN 1 ELSE 0 END) AS w"
                + " FROM public_matches, UNNEST(radiant_team) AS r, UNNEST(dire_team) AS d"
                + " WHERE match_id > {0} AND match_id <= {1} AND start_time > {2} AND lobby_type = 7 AND game_mode = 22 AND radiant_win IS NOT NULL"
                + " GROUP BY 1, 2", low, high, since);
        }

        /// <summary>Hace una consulta y devuelve sus filas, a un ritmo que el servidor permite.</summary>
        /// <param name="slow">Tardaba demasiado y la corto.</param>
        private IList Ask(string sql, out bool slow)
        {
            slow = false;
            string address = _service + "explorer?sql=" + Uri.EscapeDataString(sql);
            for (int stumbles = 0; ; stumbles++)
            {
                Pause(_ended + Breath - _now());
                if (_recent.Count == PerMinute)
                    Pause(_recent.Dequeue() + Minute - _now());
                double started = _now();
                _recent.Enqueue(started);
                _queries++;
                WebReply reply = _get(address);
                _ended = _now();
                _took = _ended - started;
                Dictionary<string, object> root = Parse(reply.Body);
                string error = Text(root, "err") ?? Text(root, "error");
                IList rows = root != null && root.ContainsKey("rows") ? root["rows"] as IList : null;
                if (reply.Status == 200 && error == null && rows != null)
                    return rows;
                if (reply.Status == 400 && error != null && error.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    slow = true;
                    return new object[0];
                }
                if (reply.Status == 429 && error != null && error.IndexOf("daily", StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new Stop(Txt.Get("OpenDota no deja hacer más consultas hoy", "OpenDota allows no more requests today"));
                string why = reply.Status == 0 ? reply.Body : "HTTP " + reply.Status + (error == null ? "" : ", " + error);
                // Un 400 es culpa de la consulta: repetirla da lo mismo.
                if (stumbles + 1 >= MostStumbles || reply.Status == 400)
                    throw new Stop(Txt.Get("OpenDota no responde bien (", "OpenDota is not answering properly (") + why + ")");
                // Ocupado, por encima del ritmo o sin conexion: suele pasar en un momento.
                Pause(reply.Status == 429 ? 60 : 5);
            }
        }

        private void Pause(double seconds)
        {
            if (seconds > 0 && !_wait(seconds))
                throw new Stop(Txt.Get("Descarga cancelada", "Download cancelled"));
        }

        private static Dictionary<string, object> Parse(string body)
        {
            try
            {
                return new JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024 }.DeserializeObject(body ?? "") as Dictionary<string, object>;
            }
            // Una pagina de error en vez de datos.
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        private static string Text(Dictionary<string, object> from, string key)
        {
            object value;
            return from != null && from.TryGetValue(key, out value) ? value as string : null;
        }

        /// <summary>Postgres manda los numeros grandes como texto.</summary>
        private static long Number(object row, string key)
        {
            Dictionary<string, object> cells = row as Dictionary<string, object>;
            object value;
            long number;
            if (cells == null || !cells.TryGetValue(key, out value) || value == null)
                return 0;
            return long.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out number) ? number : 0;
        }
    }
}
