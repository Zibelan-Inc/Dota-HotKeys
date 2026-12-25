using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace Dota_HotKeys.Timers
{
    /// <summary>Suceso que manda el juego (Roshan muerto, Egida recogida...).</summary>
    public sealed class GsiEvent
    {
        public const string RoshanKilled = "roshan_killed";
        public const string AegisPickedUp = "aegis_picked_up";
        /// <summary>Asi llama Dota por dentro al Tormentor.</summary>
        public const string TormentorKilled = "CHAT_MESSAGE_MINIBOSS_KILL";

        /// <summary>event_type o, en los "generic_event", el tipo que llevan dentro.</summary>
        public string Type { get; set; }
        /// <summary>Hora del suceso en game_time (no es el reloj que ve el jugador).</summary>
        public int GameTime { get; set; }
    }

    /// <summary>
    /// Lo que nos interesa de cada mensaje de Game State Integration, la via
    /// oficial de Valve: el propio juego manda estos datos por HTTP al PC del
    /// jugador. No se lee ni se toca la memoria del juego.
    /// </summary>
    public sealed class GsiSnapshot
    {
        public string Token { get; private set; }
        public bool HasMap { get; private set; }
        public string MatchId { get; private set; }
        public string GameState { get; private set; }
        public int ClockTime { get; private set; }
        public int GameTime { get; private set; }
        public bool Paused { get; private set; }
        /// <summary>Partida de arcade: ahi no valen los tiempos de Dota.</summary>
        public bool CustomGame { get; private set; }
        /// <summary>Oro ganado solo por el paso del tiempo.</summary>
        public int PassiveGold { get; private set; }
        public List<GsiEvent> Events { get; private set; }

        private GsiSnapshot()
        {
            Events = new List<GsiEvent>();
        }

        /// <summary>La partida ya empezo (o esta en los segundos previos al cuerno).</summary>
        public bool InMatch
        {
            get
            {
                return HasMap && !CustomGame && (GameState == "DOTA_GAMERULES_STATE_GAME_IN_PROGRESS"
                               || GameState == "DOTA_GAMERULES_STATE_PRE_GAME");
            }
        }

        /// <summary>
        /// El juego no dice si es Turbo, pero el oro pasivo lo delata: unos 1,5 por
        /// segundo en una partida normal y el doble en Turbo. Null si aun es pronto.
        /// </summary>
        public bool? LooksTurbo
        {
            get
            {
                if (ClockTime < 60 || PassiveGold <= 0)
                    return null;
                return (double)PassiveGold / ClockTime > 2.25;
            }
        }

        /// <summary>Pasa la hora de un suceso al reloj que ve el jugador.</summary>
        public int ToClock(int gameTime)
        {
            return ClockTime - (GameTime - gameTime);
        }

        public static GsiSnapshot Parse(string json)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 };
            Dictionary<string, object> root = serializer.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null)
                throw new FormatException("El mensaje no es un objeto JSON.");

            GsiSnapshot s = new GsiSnapshot();
            s.Token = Text(Child(root, "auth"), "token");

            Dictionary<string, object> map = Child(root, "map");
            if (map != null && map.ContainsKey("clock_time"))
            {
                s.HasMap = true;
                s.MatchId = Text(map, "matchid");
                s.GameState = Text(map, "game_state");
                s.ClockTime = Number(map, "clock_time");
                s.GameTime = Number(map, "game_time");
                s.Paused = Flag(map, "paused") ?? false;
                s.CustomGame = !string.IsNullOrEmpty(Text(map, "customgamename"));
            }
            s.PassiveGold = Number(Child(root, "player"), "gold_from_income");

            object events;
            if (root.TryGetValue("events", out events))
            {
                // Segun la version llega como lista o como objeto con claves.
                Dictionary<string, object> keyed = events as Dictionary<string, object>;
                IEnumerable list = keyed != null ? (IEnumerable)keyed.Values : events as object[];
                if (list != null)
                {
                    foreach (object item in list)
                    {
                        GsiEvent e = ReadEvent(item as Dictionary<string, object>, serializer);
                        if (e != null)
                            s.Events.Add(e);
                    }
                    // Dota manda primero lo mas nuevo; se cuentan en el orden en que pasaron.
                    s.Events = Enumerable.Reverse(s.Events).OrderBy(e => e.GameTime).ToList();
                }
            }
            return s;
        }

        private static GsiEvent ReadEvent(Dictionary<string, object> e, JavaScriptSerializer serializer)
        {
            string type = Text(e, "event_type");
            if (type == null)
                return null;
            if (type == "generic_event")
            {
                // El detalle viene como un JSON metido dentro de un texto.
                string data = Text(e, "data");
                if (string.IsNullOrEmpty(data))
                    return null;
                try { type = Text(serializer.DeserializeObject(data) as Dictionary<string, object>, "type"); }
                catch (ArgumentException) { return null; }
                if (type == null)
                    return null;
            }
            return new GsiEvent { Type = type, GameTime = Number(e, "game_time") };
        }

        private static Dictionary<string, object> Child(Dictionary<string, object> parent, string key)
        {
            object value;
            return parent != null && parent.TryGetValue(key, out value) ? value as Dictionary<string, object> : null;
        }

        private static string Text(Dictionary<string, object> parent, string key)
        {
            object value;
            if (parent == null || !parent.TryGetValue(key, out value) || value == null)
                return null;
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static int Number(Dictionary<string, object> parent, string key)
        {
            double number;
            return double.TryParse(Text(parent, key), NumberStyles.Float, CultureInfo.InvariantCulture, out number)
                ? (int)Math.Floor(number) : 0;
        }

        private static bool? Flag(Dictionary<string, object> parent, string key)
        {
            object value;
            if (parent == null || !parent.TryGetValue(key, out value))
                return null;
            return value as bool?;
        }
    }
}
