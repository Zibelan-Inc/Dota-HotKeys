using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Saca archivos de los paquetes VPK de Dota. El indice esta en pak01_dir.vpk y el
    /// contenido, en pak01_000.vpk, pak01_001.vpk... Solo lee: no toca nada del juego.
    /// Formato: https://developer.valvesoftware.com/wiki/VPK_(file_format)
    /// </summary>
    public static class VpkReader
    {
        private const uint Signature = 0x55aa1234;
        private const ushort InsideIndex = 0x7fff, EntryEnd = 0xffff;

        /// <summary>Los archivos pedidos que haya con esa extension: ruta y contenido.</summary>
        /// <param name="wanted">Con barras normales y sin extension: panorama/images/items/blink_png.</param>
        public static Dictionary<string, byte[]> Read(string index, string extension, ICollection<string> wanted)
        {
            HashSet<string> names = new HashSet<string>(wanted);
            HashSet<string> folders = new HashSet<string>(wanted.Select(w => w.Substring(0, w.LastIndexOf('/'))));
            byte[] data = File.ReadAllBytes(index);
            if (data.Length < 12 || BitConverter.ToUInt32(data, 0) != Signature)
                throw new InvalidDataException("No es un VPK: " + index);
            int header = BitConverter.ToUInt32(data, 4) == 2 ? 28 : 12;
            long contents = header + (long)BitConverter.ToUInt32(data, 8);

            Dictionary<string, byte[]> files = new Dictionary<string, byte[]>();
            int at = header;
            string ext, path;
            // Extension > carpeta > archivo; cada lista acaba con un nombre vacio.
            while ((ext = ReadText(data, ref at)).Length > 0)
            {
                while ((path = ReadText(data, ref at)).Length > 0)
                {
                    bool here = ext == extension && folders.Contains(path);
                    while (data[at] != 0)
                    {
                        string name = null;
                        if (here)
                            name = path + "/" + ReadText(data, ref at);
                        else
                            SkipText(data, ref at);
                        int preload = BitConverter.ToUInt16(data, at + 4);
                        if (BitConverter.ToUInt16(data, at + 16) != EntryEnd)
                            throw new InvalidDataException("Indice VPK danado: " + index);
                        if (here && names.Contains(name))
                            files[name] = ReadFile(index, data, contents, at, preload);
                        at += 18 + preload;
                    }
                    at++;
                }
            }
            return files;
        }

        private static byte[] ReadFile(string index, byte[] data, long contents, int entry, int preload)
        {
            ushort archive = BitConverter.ToUInt16(data, entry + 6);
            long offset = BitConverter.ToUInt32(data, entry + 8);
            int length = checked((int)BitConverter.ToUInt32(data, entry + 12));
            byte[] file = new byte[preload + length];
            Buffer.BlockCopy(data, entry + 18, file, 0, preload);
            if (length == 0)
                return file;
            string source = index;
            if (archive == InsideIndex)
                offset += contents;
            else
                source = index.Substring(0, index.Length - "dir.vpk".Length) + archive.ToString("000") + ".vpk";
            using (FileStream stream = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                stream.Position = offset;
                for (int done = 0; done < length; )
                {
                    int read = stream.Read(file, preload + done, length - done);
                    if (read == 0)
                        throw new EndOfStreamException(source);
                    done += read;
                }
            }
            return file;
        }

        private static string ReadText(byte[] data, ref int at)
        {
            int start = at;
            SkipText(data, ref at);
            return Encoding.UTF8.GetString(data, start, at - start - 1);
        }

        private static void SkipText(byte[] data, ref int at)
        {
            while (data[at] != 0)
                at++;
            at++;
        }
    }
}
