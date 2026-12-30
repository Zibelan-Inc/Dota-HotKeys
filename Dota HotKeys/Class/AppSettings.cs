using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Web.Script.Serialization;
using Dota_HotKeys.Draft;
using Dota_HotKeys.Players;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Ajustes del programa, en %AppData%\Dota HotKeys\settings.json. La primera vez
    /// recupera las teclas del Settings.dat de las versiones anteriores.
    /// </summary>
    public sealed class AppSettings
    {
        public const string RoshanKey = "Roshan";
        public const string TormentorKey = "Tormentor";
        public const string OverlayKey = "Overlay";
        public const string WindowKey = "Window";
        public const string ClockKey = "Clock";
        public const string GlyphKey = "Glyph";
        public const string BuybackKey = "Buyback";
        public const string CardKey = "Card";
        public const string MissingKey = "Missing";
        public const string PlayersKey = "Players";
        public const string ItemsKey = "Items";
        public const string AutoRole = "auto";

        /// <summary>Teclas de Dota: Keys1..Keys41, mas Keys42..Keys46 para los combos.</summary>
        public Dictionary<string, string> Keys { get; set; }
        /// <summary>Atajos propios del programa.</summary>
        public Dictionary<string, string> AppKeys { get; set; }
        public bool AutoDelivery { get; set; }
        /// <summary>Encendidos de fabrica; se apagan en la pagina de cada heroe.</summary>
        public bool MacrosEnabled { get; set; }
        /// <summary>"es", "en" o vacio para usar el idioma de Windows.</summary>
        public string Language { get; set; }

        public bool GsiEnabled { get; set; }
        public int GsiPort { get; set; }
        public string GsiToken { get; set; }
        /// <summary>Carpeta "dota 2 beta" elegida a mano, si no se encontro sola.</summary>
        public string DotaFolder { get; set; }

        public List<string> Objectives { get; set; }
        /// <summary>Los que ya existian al guardar: los de una version nueva se encienden solos.</summary>
        public List<string> KnownObjectives { get; set; }
        /// <summary>Los que se ven siempre; el resto solo aparece al acercarse.</summary>
        public List<string> AlwaysVisible { get; set; }
        public int WarnSeconds { get; set; }
        /// <summary>Antelacion del aviso para stackear, que sale cada minuto.</summary>
        public int StackWarnSeconds { get; set; }
        /// <summary>"auto", "on" u "off".</summary>
        public string Turbo { get; set; }
        /// <summary>De que juega: "auto", "all" o una posicion (carry, mid, offlane, support).</summary>
        public string Role { get; set; }
        /// <summary>Notas del jugador para cada heroe.</summary>
        public Dictionary<string, string> HeroNotes { get; set; }
        /// <summary>Ensenar las notas encima del juego al elegir heroe.</summary>
        public bool NotesOnPick { get; set; }
        /// <summary>Ensenar el resumen encima del juego al acabar.</summary>
        public bool SummaryAtEnd { get; set; }
        /// <summary>Entrenador: mejor tiempo de cada ejercicio, en milisegundos.</summary>
        public Dictionary<string, int> TrainerBest { get; set; }
        /// <summary>Entrenador: ultimo heroe elegido.</summary>
        public string TrainerHero { get; set; }
        /// <summary>DRAFT: los heroes que el jugador marco como suyos; null si aun no marco.</summary>
        public List<string> MyHeroes { get; set; }
        /// <summary>
        /// Avisar solo de enemigos perdidos, con lo que Dota manda del minimapa. Apagado de
        /// fabrica: Valve no lo ha aprobado.
        /// </summary>
        public bool WatchEnemies { get; set; }
        /// <summary>Dota ya mando datos alguna vez: la opcion de Steam esta puesta.</summary>
        public bool DotaAnswered { get; set; }
        /// <summary>De donde se descargan los datos de heroes.</summary>
        public string MatchupService { get; set; }
        /// <summary>
        /// Buscar las rachas del jugador y las de la partida. Apagado de fabrica: para eso hay
        /// que mandar numeros de cuenta a opendota.com.
        /// </summary>
        public bool Streaks { get; set; }
        /// <summary>Ensenar las rachas encima del juego al acabar la seleccion de heroes.</summary>
        public bool StreakCard { get; set; }
        /// <summary>Clave de Steam del jugador, cifrada. Se lee con ReadSteamKey.</summary>
        public string SteamKey { get; set; }
        /// <summary>De donde salen los jugadores de la partida.</summary>
        public string SteamService { get; set; }
        /// <summary>Numero de cuenta del jugador, que lo dice el juego; 0 si aun no se sabe.</summary>
        public long AccountId { get; set; }
        /// <summary>La fila con el siguiente objeto y el oro que falta.</summary>
        public bool ItemRow { get; set; }
        /// <summary>Decir de viva voz que ya hay oro para el siguiente.</summary>
        public bool ItemVoice { get; set; }
        /// <summary>Ensenar la compra inicial al elegir heroe.</summary>
        public bool ItemStart { get; set; }
        /// <summary>Buscar en opendota.com que compran los profesionales. Solo se manda el numero del heroe.</summary>
        public bool ItemsOnline { get; set; }
        public bool Sound { get; set; }
        public bool Voice { get; set; }

        public bool OverlayEnabled { get; set; }
        /// <summary>Ver el aviso solo con Dota en primer plano.</summary>
        public bool OverlayOnlyInDota { get; set; }
        /// <summary>Posicion como fraccion de la ventana del juego (0 a 1).</summary>
        public double OverlayX { get; set; }
        public double OverlayY { get; set; }
        public double OverlayScale { get; set; }
        public double OverlayOpacity { get; set; }

        [ScriptIgnore]
        public string FilePath { get; private set; }

        public AppSettings()
        {
            Keys = new Dictionary<string, string>();
            AppKeys = new Dictionary<string, string>();
            HeroNotes = new Dictionary<string, string>();
            TrainerBest = new Dictionary<string, int>();
            NotesOnPick = true;
            SummaryAtEnd = true;
            StreakCard = true;
            ItemRow = ItemVoice = ItemStart = ItemsOnline = true;
            Language = "";
            Turbo = "auto";
            Role = AutoRole;
            MacrosEnabled = true;
            GsiEnabled = true;
            GsiPort = 47010;
            WarnSeconds = 30;
            StackWarnSeconds = 10;
            Sound = true;
            Voice = true;
            OverlayEnabled = true;
            OverlayOnlyInDota = true;
            // Encima del minimapa, donde el programa ponia antes el aviso de Roshan.
            OverlayX = 0.005;
            OverlayY = 0.72;
            OverlayScale = 1.0;
            OverlayOpacity = 0.92;
        }

        public static string DefaultFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Dota HotKeys"); }
        }

        public static Dictionary<string, string> DefaultKeys()
        {
            string[] values =
            {
                "Q", "W", "E", "D", "F", "R",               // 1-6   habilidades
                "Z", "X", "C", "V", "B", "N",               // 7-12  objetos
                "F1", "", "A", "H",                         // 13-16 unidades
                "F2", "F3", "F5",                           // 17-19 mensajero y compra rapida
                "Tab", "", "1", "2", "3", "4",              // 20-25 grupos
                "O", "U", "M", "", "", "S", "", "J", "P", "", "", "", "", "F8", "", "F4", // 26-41 avanzadas
                "Ctrl+1", "Ctrl+2", "Ctrl+3", "Ctrl+4", "Ctrl+5"                         // 42-46 combos
            };
            Dictionary<string, string> keys = new Dictionary<string, string>();
            for (int i = 0; i < values.Length; i++)
                keys["Keys" + (i + 1)] = values[i];
            return keys;
        }

        public static Dictionary<string, string> DefaultAppKeys()
        {
            return new Dictionary<string, string>
            {
                { WindowKey, "Alt+Home" },
                { RoshanKey, "Alt+H" },
                { TormentorKey, "Alt+J" },
                { OverlayKey, "Alt+K" },
                { ClockKey, "" },
                { CardKey, "Alt+N" },
                { MissingKey, "Alt+T" },
                { PlayersKey, "Alt+P" },
                { ItemsKey, "Alt+I" },
                // El juego ya avisa de estos dos: solo hacen falta sin conexion.
                { GlyphKey, "" },
                { BuybackKey, "" }
            };
        }

        public string Key(int number)
        {
            string value;
            return Keys.TryGetValue("Keys" + number, out value) ? value ?? "" : "";
        }

        public string AppKey(string name)
        {
            string value;
            return AppKeys.TryGetValue(name, out value) ? value ?? "" : "";
        }

        /// <summary>La clave de Steam, o vacio si no hay o se guardo con otra cuenta de Windows.</summary>
        public string ReadSteamKey()
        {
            return Secret.Show(SteamKey);
        }

        public void WriteSteamKey(string key)
        {
            SteamKey = Secret.Hide(key);
        }

        /// <summary>Nombre de la tecla que ya usa ese texto, o null si esta libre.</summary>
        public string FindConflict(string name, string text)
        {
            foreach (KeyValuePair<string, string> pair in Keys)
            {
                if (pair.Key != name && HotkeyText.AreSame(pair.Value, text))
                    return pair.Key;
            }
            foreach (KeyValuePair<string, string> pair in AppKeys)
            {
                if (pair.Key != name && HotkeyText.AreSame(pair.Value, text))
                    return pair.Key;
            }
            return null;
        }

        /// <param name="folder">Carpeta de settings.json.</param>
        /// <param name="legacyFile">Settings.dat antiguo; puede no existir.</param>
        public static AppSettings Load(string folder, string legacyFile, out string notice)
        {
            notice = null;
            string path = Path.Combine(folder, "settings.json");
            AppSettings settings = null;
            if (File.Exists(path))
            {
                try
                {
                    settings = new JavaScriptSerializer().Deserialize<AppSettings>(File.ReadAllText(path));
                    if (settings == null)
                        throw new FormatException(Txt.Get("está vacío", "it is empty"));
                }
                catch (Exception ex)
                {
                    string backup = SafeFile.KeepAside(path);
                    notice = Txt.Get("settings.json no se pudo leer (" + ex.Message + "). Copia en " + backup,
                                     "settings.json could not be read (" + ex.Message + "). Copy at " + backup);
                }
            }
            if (settings == null)
            {
                settings = new AppSettings();
                if (File.Exists(legacyFile))
                {
                    try
                    {
                        settings.ImportLegacy(legacyFile);
                        notice = Txt.Get("Teclas recuperadas de " + legacyFile, "Keys imported from " + legacyFile);
                    }
                    catch (Exception ex)
                    {
                        notice = Txt.Get("No se pudo leer " + legacyFile + ": " + ex.Message, "Could not read " + legacyFile + ": " + ex.Message);
                    }
                }
            }
            settings.FilePath = path;
            settings.FillMissing();
            return settings;
        }

        /// <summary>Completa lo que falte y corrige valores fuera de rango.</summary>
        private void FillMissing()
        {
            Keys = Merge(Keys, DefaultKeys());
            Dictionary<string, string> saved = AppKeys ?? new Dictionary<string, string>();
            AppKeys = Merge(saved, DefaultAppKeys());
            // Al actualizar, un atajo nuevo no le quita la tecla a lo que ya la usaba.
            foreach (string name in new[] { CardKey, MissingKey, PlayersKey, ItemsKey })
            {
                if (!saved.ContainsKey(name) && FindConflict(name, AppKey(name)) != null)
                    AppKeys[name] = "";
            }
            if (string.IsNullOrEmpty(GsiToken))
                GsiToken = Guid.NewGuid().ToString("N");
            if (GsiPort < 1024 || GsiPort > 65535)
                GsiPort = 47010;
            if (AlwaysVisible == null)
                AlwaysVisible = new List<string> { "roshan", "tormentor", "power", OwnWatch.Buyback };
            else if (KnownObjectives == null || !KnownObjectives.Contains(OwnWatch.Buyback))
                AlwaysVisible.Add(OwnWatch.Buyback);
            FillObjectives();
            if (Positions.Parse(Role) == Position.None)
                Role = AutoRole;
            Language = Language ?? "";
            if (string.IsNullOrEmpty(MatchupService))
                MatchupService = MatchupDownload.Service;
            if (string.IsNullOrEmpty(SteamService))
                SteamService = PlayerScout.SteamService;
            if (Turbo != "on" && Turbo != "off")
                Turbo = "auto";
            HeroNotes = HeroNotes ?? new Dictionary<string, string>();
            TrainerBest = TrainerBest ?? new Dictionary<string, int>();
            WarnSeconds = Math.Max(5, Math.Min(120, WarnSeconds));
            StackWarnSeconds = Math.Max(3, Math.Min(30, StackWarnSeconds));
            OverlayX = Clamp(OverlayX, 0, 1);
            OverlayY = Clamp(OverlayY, 0, 1);
            OverlayScale = Clamp(OverlayScale, 0.7, 2);
            OverlayOpacity = Clamp(OverlayOpacity, 0.3, 1);
        }

        /// <summary>Enciende los objetivos que no existian cuando se guardaron los ajustes.</summary>
        private void FillObjectives()
        {
            string[] all = { "roshan", "tormentor", "power", "water", "bounty", "wisdom", "lotus", "siege", "stack", "glyph", "buyback", OwnWatch.Buyback, OwnWatch.Teleport };
            // La 2.0 no guardaba esta lista: tenia los siete primeros.
            List<string> known = KnownObjectives ?? new List<string>(all).GetRange(0, 7);
            if (Objectives == null)
                Objectives = new List<string>(all);
            foreach (string id in all)
            {
                if (!known.Contains(id) && !Objectives.Contains(id))
                    Objectives.Add(id);
            }
            KnownObjectives = new List<string>(all);
        }

        private static double Clamp(double value, double min, double max)
        {
            return double.IsNaN(value) ? min : Math.Max(min, Math.Min(max, value));
        }

        private static Dictionary<string, string> Merge(Dictionary<string, string> mine, Dictionary<string, string> defaults)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(defaults);
            if (mine != null)
            {
                foreach (KeyValuePair<string, string> pair in mine)
                    result[pair.Key] = pair.Value ?? "";
            }
            return result;
        }

        public void Save()
        {
            SafeFile.Write(FilePath, new JavaScriptSerializer().Serialize(this));
        }

        private void ImportLegacy(string file)
        {
            Confi old;
            using (FileStream stream = File.OpenRead(file))
                old = (Confi)new BinaryFormatter { Binder = new LegacyBinder() }.Deserialize(stream);

            foreach (PropertyInfo property in typeof(Confi).GetProperties())
            {
                string value = property.GetValue(old, null) as string;
                if (property.Name.StartsWith("Keys", StringComparison.Ordinal) && value != null)
                    Keys[property.Name] = value.Trim();
            }
            AutoDelivery = old.AutoDelivery == "True";
        }

        /// <summary>Solo deja leer la clase Confi: un Settings.dat manipulado no puede crear otra cosa.</summary>
        private sealed class LegacyBinder : SerializationBinder
        {
            public override Type BindToType(string assemblyName, string typeName)
            {
                if (typeName == typeof(Confi).FullName)
                    return typeof(Confi);
                throw new SerializationException(typeName);
            }
        }
    }
}
