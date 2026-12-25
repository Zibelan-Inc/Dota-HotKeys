using System.IO;

namespace Dota_HotKeys.Class
{
    internal static class SafeFile
    {
        /// <summary>Se escribe aparte y luego se cambia: un corte de luz no deja el archivo a medias.</summary>
        public static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, text);
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }

        /// <summary>Aparta un archivo ilegible sin borrarlo: el usuario puede querer recuperarlo.</summary>
        public static string KeepAside(string path)
        {
            string backup = path + ".bad";
            File.Copy(path, backup, true);
            return backup;
        }
    }
}
