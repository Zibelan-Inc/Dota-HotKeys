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
        public const string GlyphUsed = "CHAT_MESSAGE_GLYPH_USED";
        public const string Buyback = "CHAT_MESSAGE_BUYBACK";

        /// <summary>event_type o, en los "generic_event", el tipo que llevan dentro.</summary>
        public string Type { get; set; }
        /// <summary>Hora del suceso en game_time (no es el reloj que ve el jugador).</summary>
        public int GameTime { get; set; }
        /// <summary>
        /// Numero del jugador: 0 a 4 Radiant, 5 a 9 Dire. En el glifo es el equipo: 2
        /// Radiant, 3 Dire. -1 si el suceso no lo trae.
        /// </summary>
        public int Player { get; set; }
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
        /// <summary>Numero de cuenta del jugador; 0 si no viene.</summary>
        public long Account { get; private set; }
        /// <summary>"radiant" o "dire"; vacio si se mira de espectador.</summary>
        public string Team { get; private set; }
        /// <summary>Equipo que gano, o vacio mientras no hay ganador.</summary>
        public string Winner { get; private set; }
        public int RadiantKills { get; private set; }
        public int DireKills { get; private set; }
        /// <summary>Nombre interno del heroe (npc_dota_hero_...), vacio si no hay.</summary>
        public string Hero { get; private set; }
        /// <summary>El mensaje trae los numeros del jugador.</summary>
        public bool HasStats { get; private set; }
        public int Kills { get; private set; }
        public int Deaths { get; private set; }
        public int Assists { get; private set; }
        public int LastHits { get; private set; }
        public int Denies { get; private set; }
        public int GoldPerMinute { get; private set; }
        public int XpPerMinute { get; private set; }
        /// <summary>Todo el oro que tiene.</summary>
        public int Gold { get; private set; }
        /// <summary>La parte que se puede perder al morir.</summary>
        public int UnreliableGold { get; private set; }
        /// <summary>Lo que cuesta su buyback; 0 si no viene.</summary>
        public int BuybackCost { get; private set; }
        /// <summary>Segundos hasta que pueda volver a usarlo.</summary>
        public int BuybackCooldown { get; private set; }
        /// <summary>El mensaje trae los objetos del jugador.</summary>
        public bool HasItems { get; private set; }
        /// <summary>Lleva un TP, unas Boots of Travel o una habilidad que hace lo mismo.</summary>
        public bool CarriesTeleport { get; private set; }
        /// <summary>Compro un TP y sigue en el alijo.</summary>
        public bool TeleportInStash { get; private set; }
        /// <summary>Lo que lleva encima, mochila incluida, sin el "item_"; null si no viene.</summary>
        public List<string> Carried { get; private set; }
        /// <summary>Lo que tiene en el alijo.</summary>
        public List<string> Stash { get; private set; }
        /// <summary>Ya uso el Aghanim's Shard, o tiene el efecto del Scepter.</summary>
        public bool HasShard { get; private set; }
        public bool HasScepter { get; private set; }
        /// <summary>El heroe del jugador esta muerto, o aun no ha salido.</summary>
        public bool HeroDead { get; private set; }
        /// <summary>Donde esta el heroe del jugador, o null si no viene.</summary>
        public MapPoint? Place { get; private set; }
        /// <summary>El mensaje trae el minimapa.</summary>
        public bool HasMinimap { get; private set; }
        /// <summary>
        /// Los heroes enemigos que se ven en el minimapa del jugador. Null de espectador, o si
        /// el juego no lo manda: solo lo hace si se le pide en el archivo de conexion.
        /// </summary>
        public List<EnemySight> EnemiesInSight { get; private set; }
        /// <summary>Las cruces que salen en el minimapa donde muere alguien, de los dos equipos.</summary>
        public List<MapPoint> DeathMarks { get; private set; }
        public List<GsiEvent> Events { get; private set; }

        private GsiSnapshot()
        {
            Events = new List<GsiEvent>();
            DeathMarks = new List<MapPoint>();
            Team = Winner = Hero = "";
        }

        /// <summary>Hay una partida de Dota: eligiendo heroe, jugando o en el resumen.</summary>
        public bool HasMatch
        {
            get { return HasMap && !CustomGame; }
        }

        /// <summary>La partida acabo.</summary>
        public bool Finished
        {
            get { return HasMatch && GameState == "DOTA_GAMERULES_STATE_POST_GAME"; }
        }

        /// <summary>
        /// Ya acabo la seleccion de heroes y la partida no ha terminado. Hasta entonces Valve
        /// esconde quienes son los demas jugadores, y el programa tampoco lo busca.
        /// </summary>
        public bool PicksOver
        {
            get
            {
                return InMatch || (HasMatch && (GameState == "DOTA_GAMERULES_STATE_STRATEGY_TIME"
                    || GameState == "DOTA_GAMERULES_STATE_TEAM_SHOWCASE"
                    || GameState == "DOTA_GAMERULES_STATE_WAIT_FOR_MAP_TO_LOAD"));
            }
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
                s.Winner = TeamName(Text(map, "win_team"));
                s.RadiantKills = Number(map, "radiant_score");
                s.DireKills = Number(map, "dire_score");
            }
            Dictionary<string, object> player = Child(root, "player");
            s.PassiveGold = Number(player, "gold_from_income");
            s.Team = TeamName(Text(player, "team_name"));
            long account;
            s.Account = long.TryParse(Text(player, "accountid"), NumberStyles.None, CultureInfo.InvariantCulture, out account) ? account : 0;
            s.HasStats = player != null && player.ContainsKey("gpm");
            s.Kills = Number(player, "kills");
            s.Deaths = Number(player, "deaths");
            s.Assists = Number(player, "assists");
            s.LastHits = Number(player, "last_hits");
            s.Denies = Number(player, "denies");
            s.GoldPerMinute = Number(player, "gpm");
            s.XpPerMinute = Number(player, "xpm");
            Dictionary<string, object> hero = Child(root, "hero");
            s.Hero = Text(hero, "name") ?? "";
            s.HasShard = Flag(hero, "aghanims_shard") == true;
            s.HasScepter = Flag(hero, "aghanims_scepter") == true;
            s.HeroDead = Flag(hero, "alive") == false;
            s.Gold = Number(player, "gold");
            s.UnreliableGold = Number(player, "gold_unreliable");
            s.BuybackCost = Number(hero, "buyback_cost");
            s.BuybackCooldown = Number(hero, "buyback_cooldown");
            s.ReadItems(Child(root, "items"));
            s.Place = ReadPlace(hero);
            s.ReadMinimap(Child(root, "minimap"));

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
            int player = -1;
            if (type == "generic_event")
            {
                // El detalle viene como un JSON metido dentro de un texto.
                string data = Text(e, "data");
                if (string.IsNullOrEmpty(data))
                    return null;
                Dictionary<string, object> inner;
                try { inner = serializer.DeserializeObject(data) as Dictionary<string, object>; }
                catch (ArgumentException) { return null; }
                type = Text(inner, "type");
                if (inner != null && inner.ContainsKey("playerid1"))
                    player = Number(inner, "playerid1");
                if (type == null)
                    return null;
            }
            return new GsiEvent { Type = type, GameTime = Number(e, "game_time"), Player = player };
        }

        /// <summary>Se mueven por el mapa sin TP.</summary>
        private static readonly HashSet<string> OwnTeleport = new HashSet<string> { "npc_dota_hero_furion", "npc_dota_hero_tinker" };

        private void ReadItems(Dictionary<string, object> items)
        {
            HasItems = items != null && items.ContainsKey("teleport0");
            if (!HasItems)
                return;
            CarriesTeleport = OwnTeleport.Contains(Hero);
            Carried = new List<string>();
            Stash = new List<string>();
            foreach (string slot in items.Keys)
            {
                string name = Text(Child(items, slot), "name") ?? "";
                bool stash = slot.StartsWith("stash", StringComparison.Ordinal);
                if (name.StartsWith("item_", StringComparison.Ordinal) && (stash || slot.StartsWith("slot", StringComparison.Ordinal)))
                    (stash ? Stash : Carried).Add(name.Substring(5));
                if (name != "item_tpscroll" && !name.StartsWith("item_travel_boots", StringComparison.Ordinal))
                    continue;
                if (stash)
                    TeleportInStash = true;
                // En la mochila (slot6 a slot8) las botas no hacen nada.
                else if (name == "item_tpscroll" || string.CompareOrdinal(slot, "slot5") <= 0)
                    CarriesTeleport = true;
            }
        }

        private void ReadMinimap(Dictionary<string, object> minimap)
        {
            HasMinimap = minimap != null;
            if (!HasMinimap || Team.Length == 0)
                return;
            int own = Team == "radiant" ? 2 : 3;
            EnemiesInSight = new List<EnemySight>();
            foreach (object value in minimap.Values)
            {
                Dictionary<string, object> icon = value as Dictionary<string, object>;
                string image = Text(icon, "image"), hero = Text(icon, "unitname") ?? "";
                MapPoint? place = ReadPlace(icon);
                if (!place.HasValue)
                    continue;
                if (image == "minimap_death")
                    DeathMarks.Add(place.Value);
                // Con otro dibujo vienen los heroes elegidos y otros que no estan en la partida.
                else if (image == "minimap_enemyicon" && Number(icon, "team") != own && hero.StartsWith("npc_dota_hero_", StringComparison.Ordinal))
                    EnemiesInSight.Add(new EnemySight { Hero = hero, Place = place.Value, Dead = Text(icon, "visionrange") == "0" });
            }
        }

        /// <summary>En 0, 0 justo es que aun no esta puesto en el mapa.</summary>
        private static MapPoint? ReadPlace(Dictionary<string, object> unit)
        {
            int x = Number(unit, "xpos"), y = Number(unit, "ypos");
            return x == 0 && y == 0 ? (MapPoint?)null : new MapPoint(x, y);
        }

        private static string TeamName(string text)
        {
            return text == "radiant" || text == "dire" ? text : "";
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
