using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;

namespace Tests
{
    /// <summary>
    /// Una carpeta de Dota de mentira, con la misma forma que la de verdad: las fotos
    /// dentro de un VPK y los videos sueltos. Las imagenes estan hechas aqui.
    /// </summary>
    static class FakeDota
    {
        /// <summary>Heroes con foto. Entre ellos, uno sin foto en el programa.</summary>
        public static readonly string[] Cards = { "axe", "muerta", "abaddon" };

        private sealed class Entry
        {
            public string Extension, Folder, Name;
            public byte[] Data;
            public int Preload;
            public bool Inside;
        }

        public static void Create(string folder, byte[] movie)
        {
            string game = Path.Combine(folder, "game", "dota");
            Directory.CreateDirectory(Path.Combine(game, "cfg"));
            string movies = Path.Combine(game, "panorama", "videos", "heroes");
            Directory.CreateDirectory(movies);
            foreach (string hero in Cards)
                File.WriteAllBytes(Path.Combine(movies, "npc_dota_hero_" + hero + ".webm"), movie);

            const string cards = "panorama/images/heroes/selection";
            List<Entry> entries = new List<Entry>
            {
                new Entry { Extension = "txt", Folder = "scripts", Name = "algo", Data = Encoding.ASCII.GetBytes("hola"), Preload = 4 },
                new Entry { Extension = "vtex_c", Folder = "panorama/images/heroes", Name = "npc_dota_hero_sven_png", Data = Texture(Color.Blue) },
                new Entry { Extension = "vtex_c", Folder = cards, Name = "npc_dota_hero_axe_png", Data = Texture(Color.Firebrick) },
                // Un trozo en el indice y el resto dentro de el, no en otro archivo.
                new Entry { Extension = "vtex_c", Folder = cards, Name = "npc_dota_hero_muerta_png", Data = Texture(Color.SeaGreen), Preload = 100, Inside = true },
                new Entry { Extension = "vtex_c", Folder = cards, Name = "npc_dota_hero_abaddon_png", Data = Texture(Color.SteelBlue) },
                new Entry { Extension = "vtex_c", Folder = cards, Name = "npc_dota_hero_axe_persona1_png", Data = Texture(Color.Gray) },
                new Entry { Extension = "vtex_c", Folder = cards, Name = "npc_dota_hero_lina_png", Data = new byte[] { 8, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 } }
            };
            WriteVpk(Path.Combine(game, "pak01"), entries);
        }

        /// <summary>Cabecera que empieza por su tamano y, detras, un PNG.</summary>
        private static byte[] Texture(Color color)
        {
            using (Bitmap image = new Bitmap(142, 188))
            using (MemoryStream png = new MemoryStream())
            {
                using (Graphics g = Graphics.FromImage(image))
                {
                    g.Clear(color);
                    g.FillEllipse(Brushes.White, 30, 30, 80, 80);
                }
                image.Save(png, ImageFormat.Png);
                byte[] header = new byte[200];
                BitConverter.GetBytes(header.Length).CopyTo(header, 0);
                return header.Concat(png.ToArray()).ToArray();
            }
        }

        private static void WriteVpk(string path, List<Entry> entries)
        {
            MemoryStream tree = new MemoryStream(), inside = new MemoryStream(), archive = new MemoryStream();
            BinaryWriter w = new BinaryWriter(tree);
            foreach (var extension in entries.GroupBy(e => e.Extension))
            {
                Text(w, extension.Key);
                foreach (var folder in extension.GroupBy(e => e.Folder))
                {
                    Text(w, folder.Key);
                    foreach (Entry e in folder)
                    {
                        MemoryStream target = e.Inside ? inside : archive;
                        Text(w, e.Name);
                        w.Write(0u);
                        w.Write((ushort)e.Preload);
                        w.Write((ushort)(e.Inside ? 0x7fff : 0));
                        w.Write((uint)target.Length);
                        w.Write((uint)(e.Data.Length - e.Preload));
                        w.Write((ushort)0xffff);
                        w.Write(e.Data, 0, e.Preload);
                        target.Write(e.Data, e.Preload, e.Data.Length - e.Preload);
                    }
                    w.Write((byte)0);
                }
                w.Write((byte)0);
            }
            w.Write((byte)0);
            using (BinaryWriter index = new BinaryWriter(File.Create(path + "_dir.vpk")))
            {
                foreach (uint value in new uint[] { 0x55aa1234, 2, (uint)tree.Length, (uint)inside.Length, 0, 0, 0 })
                    index.Write(value);
                index.Write(tree.ToArray());
                index.Write(inside.ToArray());
            }
            File.WriteAllBytes(path + "_000.vpk", archive.ToArray());
        }

        private static void Text(BinaryWriter w, string text)
        {
            w.Write(Encoding.UTF8.GetBytes(text));
            w.Write((byte)0);
        }
    }
}
