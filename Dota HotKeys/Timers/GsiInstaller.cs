using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dota_HotKeys.Timers
{
    /// <summary>
    /// Encuentra Dota 2 y escribe el archivo que le dice al juego que mande sus
    /// datos a este programa.
    /// </summary>
    public static class GsiInstaller
    {
        public const string FileName = "gamestate_integration_dotahotkeys.cfg";
        /// <summary>Opcion de lanzamiento que el jugador debe poner en Steam.</summary>
        public const string LaunchOption = "-gamestateintegration";
        private const string DotaFolder = @"steamapps\common\dota 2 beta";

        /// <summary>Carpeta "dota 2 beta", o null si no aparece.</summary>
        public static string FindDota()
        {
            foreach (string steam in SteamFolders())
            {
                foreach (string library in Libraries(steam))
                {
                    string dota = Path.Combine(library, DotaFolder);
                    if (IsDota(dota))
                        return dota;
                }
            }
            return null;
        }

        public static bool IsDota(string folder)
        {
            return !string.IsNullOrEmpty(folder) && Directory.Exists(CfgFolder(folder));
        }

        public static string CfgFolder(string dota)
        {
            return Path.Combine(dota, "game", "dota", "cfg");
        }

        public static string CfgPath(string dota)
        {
            return Path.Combine(CfgFolder(dota), "gamestate_integration", FileName);
        }

        public static bool IsInstalled(string dota, int port, string token, bool minimap)
        {
            return HasFile(dota) && File.ReadAllText(CfgPath(dota)) == BuildCfg(port, token, minimap);
        }

        /// <summary>Hay un archivo nuestro, aunque sea de otra version o con otros ajustes.</summary>
        public static bool HasFile(string dota)
        {
            return File.Exists(CfgPath(dota));
        }

        /// <summary>
        /// Dota lee el archivo al abrirse: si ya estaba abierto cuando se escribio, no se
        /// entera hasta que se reinicia.
        /// </summary>
        public static bool NeedsRestart(string dota)
        {
            if (!HasFile(dota))
                return false;
            DateTime written = File.GetLastWriteTime(CfgPath(dota));
            bool old = false;
            foreach (Process process in Process.GetProcessesByName("dota2"))
            {
                using (process)
                {
                    try { old |= process.StartTime < written; }
                    catch (Exception)
                    {
                        // Abierto como administrador, o cerrandose: no se sabe.
                    }
                }
            }
            return old;
        }

        /// <param name="minimap">Pedir tambien lo que se ve en el minimapa.</param>
        public static string Install(string dota, int port, string token, bool minimap)
        {
            string path = CfgPath(dota);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, BuildCfg(port, token, minimap), new UTF8Encoding(false));
            return path;
        }

        public static void Uninstall(string dota)
        {
            string path = CfgPath(dota);
            if (File.Exists(path))
                File.Delete(path);
        }

        public static string BuildCfg(int port, string token, bool minimap)
        {
            StringBuilder cfg = new StringBuilder();
            cfg.Append("\"Dota HotKeys\"\r\n{\r\n");
            cfg.Append("    \"uri\"        \"http://localhost:").Append(port).Append("/\"\r\n");
            cfg.Append("    \"timeout\"    \"5.0\"\r\n");
            cfg.Append("    \"buffer\"     \"0.1\"\r\n");
            cfg.Append("    \"throttle\"   \"0.5\"\r\n");
            cfg.Append("    \"heartbeat\"  \"10.0\"\r\n");
            cfg.Append("    \"auth\"\r\n    {\r\n");
            cfg.Append("        \"token\"  \"").Append(token).Append("\"\r\n    }\r\n");
            cfg.Append("    \"data\"\r\n    {\r\n");
            foreach (string block in new[] { "provider", "map", "player", "hero", "items", "events" })
                cfg.Append("        \"").Append(block).Append("\"  \"1\"\r\n");
            if (minimap)
                cfg.Append("        \"minimap\"  \"1\"\r\n");
            cfg.Append("    }\r\n}\r\n");
            return cfg.ToString();
        }

        /// <summary>Donde puede estar Steam: lo que dice Windows y la carpeta que tiene dentro a Dota.</summary>
        public static IEnumerable<string> SteamFolders(string dota)
        {
            foreach (string steam in SteamFolders())
                yield return steam;
            DirectoryInfo library = string.IsNullOrEmpty(dota) ? null : new DirectoryInfo(dota);
            // steamapps\common\dota 2 beta: tres mas arriba.
            for (int i = 0; i < 3 && library != null; i++)
                library = library.Parent;
            if (library != null)
                yield return library.FullName;
        }

        private static IEnumerable<string> SteamFolders()
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] candidates =
            {
                ReadRegistry(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath"),
                ReadRegistry(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
                ReadRegistry(Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath"),
                @"C:\Program Files (x86)\Steam"
            };
            foreach (string candidate in candidates)
            {
                if (string.IsNullOrEmpty(candidate))
                    continue;
                string folder = candidate.Replace('/', Path.DirectorySeparatorChar);
                if (seen.Add(folder) && Directory.Exists(folder))
                    yield return folder;
            }
        }

        private static string ReadRegistry(RegistryKey hive, string path, string name)
        {
            try
            {
                using (RegistryKey key = hive.OpenSubKey(path))
                    return key == null ? null : key.GetValue(name) as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Steam puede tener juegos en varios discos: estan en libraryfolders.vdf.</summary>
        public static IEnumerable<string> Libraries(string steam)
        {
            yield return steam;
            string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdf))
                yield break;
            foreach (string folder in ParseLibraries(File.ReadAllText(vdf)))
                yield return folder;
        }

        public static List<string> ParseLibraries(string vdf)
        {
            List<string> folders = new List<string>();
            foreach (Match match in Regex.Matches(vdf, "\"path\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\""))
                folders.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
            return folders;
        }
    }
}
