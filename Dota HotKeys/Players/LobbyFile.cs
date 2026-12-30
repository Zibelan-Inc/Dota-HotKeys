using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Dota_HotKeys.Players
{
    /// <summary>
    /// Al entrar en una partida, Dota apunta en la carpeta de Steam del jugador en que servidor
    /// esta, para poder volver si se corta. Con ese numero Steam dice quien juega.
    /// </summary>
    public static class LobbyFile
    {
        public const string Name = "dota_local_disk_lobby_data.txt";
        private static readonly Regex Connect = new Regex("\"connect\"\\s+\"=?\\[A:1:(\\d{1,10}):(\\d{1,7})\\]\"", RegexOptions.CultureInvariant);

        public static string PathIn(string steam, long account)
        {
            return Path.Combine(steam, "userdata", account.ToString(CultureInfo.InvariantCulture), "570", "remote", "scripts", Name);
        }

        /// <summary>Numero de Steam del servidor que dice ese texto, o null.</summary>
        public static string Server(string text)
        {
            Match match = Connect.Match(text ?? "");
            uint account, instance;
            if (!match.Success || !uint.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out account)
                || !uint.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out instance) || instance >= 1 << 20)
                return null;
            // Universo publico (1) y servidor anonimo de juego (4), que es lo que quiere decir "A:1".
            ulong id = (1UL << 56) | (4UL << 52) | ((ulong)instance << 32) | account;
            return id.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>El servidor de la ultima partida de esa cuenta, o null si no se encuentra.</summary>
        public static string Find(IEnumerable<string> steams, long account)
        {
            string found = null;
            DateTime newest = DateTime.MinValue;
            foreach (string steam in steams)
            {
                try
                {
                    string path = PathIn(steam, account);
                    if (!File.Exists(path) || File.GetLastWriteTimeUtc(path) <= newest)
                        continue;
                    string text;
                    using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (StreamReader reader = new StreamReader(stream))
                        text = reader.ReadToEnd();
                    string server = Server(text);
                    if (server == null)
                        continue;
                    found = server;
                    newest = File.GetLastWriteTimeUtc(path);
                }
                // Dota lo esta escribiendo, o la carpeta no se puede leer: se prueba luego.
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return found;
        }
    }
}
