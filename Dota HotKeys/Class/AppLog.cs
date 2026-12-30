using System;
using System.Collections.Generic;
using System.IO;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Registro de lo que va pasando. Se ve en la pestana LOG y se guarda en
    /// log.txt, que empieza de cero cuando pasa de medio mega.
    /// </summary>
    public static class AppLog
    {
        private const int MaxLines = 500;
        private const long MaxFile = 512 * 1024;
        private static readonly object Sync = new object();
        private static readonly List<string> Lines = new List<string>();
        private static string _path;

        /// <summary>Puede llegar desde cualquier hilo.</summary>
        public static event Action<string> Added;

        public static void Open(string path)
        {
            lock (Sync)
            {
                _path = path;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    if (File.Exists(path) && new FileInfo(path).Length > MaxFile)
                        File.Delete(path);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public static void Add(string text)
        {
            Write(text, null);
        }

        /// <summary>En pantalla va el mensaje; en el archivo, tambien donde fallo.</summary>
        public static void Error(string where, Exception ex)
        {
            Write("ERROR " + where + ": " + ex.Message, ex.ToString());
        }

        private static void Write(string text, string detail)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + "  " + text;
            lock (Sync)
            {
                Lines.Add(line);
                if (Lines.Count > MaxLines)
                    Lines.RemoveAt(0);
                if (_path != null)
                {
                    // Un registro que no se puede escribir no debe tumbar el programa.
                    try { File.AppendAllText(_path, DateTime.Now.ToString("yyyy-MM-dd ") + line + Environment.NewLine
                        + (detail == null ? "" : detail + Environment.NewLine)); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            Action<string> added = Added;
            if (added != null)
                added(line);
        }

        public static string[] Snapshot()
        {
            lock (Sync)
                return Lines.ToArray();
        }

        public static void Clear()
        {
            lock (Sync)
                Lines.Clear();
        }
    }
}
