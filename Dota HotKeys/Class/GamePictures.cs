using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace Dota_HotKeys.Class
{
    /// <summary>Copia fotos del archivo de Dota a una carpeta, para no leerlo cada vez.</summary>
    public static class GamePictures
    {
        private const string Stamp = "origen.txt";
        /// <summary>Al leer mas formatos u otras fotos, subirlo: las fotos guardadas se sacan otra vez.</summary>
        private const string Reader = "4|";
        // La ventana lee las fotos mientras otro hilo puede estar cambiandolas.
        private static readonly object Files = new object();

        /// <summary>
        /// Saca las fotos. Si el juego no cambio desde la ultima vez, no hace nada. Devuelve
        /// cuantas hay.
        /// </summary>
        /// <param name="names">Las que interesan: donde estan alli y como se guardan aqui.</param>
        public static int Extract(string index, string cache, Dictionary<string, string> names)
        {
            FileInfo source = new FileInfo(index);
            string origin = Reader + source.FullName + "|" + source.Length + "|" + source.LastWriteTimeUtc.Ticks;
            string stamp = Path.Combine(cache, Stamp);
            if (!File.Exists(stamp) || File.ReadAllText(stamp) != origin)
            {
                Dictionary<string, byte[]> found = VpkReader.Read(index, "vtex_c", names.Keys);
                Directory.CreateDirectory(cache);
                lock (Files)
                {
                    // La marca se quita antes y se pone al final: si se corta, se repite entero.
                    File.Delete(stamp);
                    foreach (string old in Directory.GetFiles(cache, "*.png"))
                        File.Delete(old);
                    foreach (KeyValuePair<string, byte[]> picture in found)
                    {
                        byte[] png = DotaTexture.ToPng(picture.Value);
                        if (png != null)
                            File.WriteAllBytes(Path.Combine(cache, names[picture.Key] + ".png"), png);
                    }
                    File.WriteAllText(stamp, origin);
                }
            }
            return Directory.GetFiles(cache, "*.png").Length;
        }

        /// <summary>Una foto de la carpeta, o null si no esta.</summary>
        public static Image Load(string file)
        {
            lock (Files)
            {
                if (!File.Exists(file))
                    return null;
                // Copia: abrirla del archivo lo dejaria bloqueado.
                using (Image image = Image.FromFile(file))
                    return new Bitmap(image);
            }
        }
    }
}
