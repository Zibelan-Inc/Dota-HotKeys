using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Pasa a PNG las texturas de las fotos de heroes y objetos (.vtex_c). Dota guarda unas
    /// como un PNG normal detras de una cabecera, otras comprimidas para la tarjeta grafica
    /// (DXT5 con los colores en YCoCg) y otras punto a punto. Los demas formatos no se leen.
    /// </summary>
    public static class DotaTexture
    {
        private const int Dxt5 = 2, Bgra = 28, Largest = 4096;
        private static readonly byte[] PngStart = { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10 };
        private static readonly byte[] YCoCgMark = Encoding.ASCII.GetBytes("YCoCg");

        /// <summary>El PNG, o null si la textura no es de un formato conocido.</summary>
        public static byte[] ToPng(byte[] texture)
        {
            if (texture.Length < 16)
                return null;
            // Lo primero es el tamano de la cabecera; la imagen va justo detras.
            long start = BitConverter.ToUInt32(texture, 0);
            if (start > texture.Length)
                return null;
            if (Has(texture, (int)start, PngStart))
                return texture.Skip((int)start).ToArray();

            int data = FindData(texture);
            if (data < 0 || data + 28 > texture.Length || (texture[data + 26] != Dxt5 && texture[data + 26] != Bgra))
                return null;
            int width = BitConverter.ToUInt16(texture, data + 20), height = BitConverter.ToUInt16(texture, data + 22);
            int columns = (width + 3) / 4, rows = (height + 3) / 4;
            if (width == 0 || height == 0 || width > Largest || height > Largest)
                return null;
            // Si trae copias mas pequenas van delante: la foto entera es siempre lo ultimo.
            bool plain = texture[data + 26] == Bgra;
            long pixels = texture.Length - (plain ? width * (long)height * 4 : columns * (long)rows * 16);
            if (pixels < start)
                return null;
            if (plain)
                return Save(texture.Skip((int)pixels).ToArray(), width, height);
            bool yCoCg = Enumerable.Range(0, (int)start).Any(i => texture[i] == YCoCgMark[0] && Has(texture, i, YCoCgMark));
            return Save(Decode(texture, (int)pixels, width, height, yCoCg), width, height);
        }

        private static bool Has(byte[] bytes, int at, byte[] what)
        {
            if (at + what.Length > bytes.Length)
                return false;
            for (int i = 0; i < what.Length; i++)
            {
                if (bytes[at + i] != what[i])
                    return false;
            }
            return true;
        }

        /// <summary>Donde empieza el bloque DATA: la cabecera es una lista de bloques con nombre.</summary>
        private static int FindData(byte[] texture)
        {
            long entry = 8 + (long)BitConverter.ToUInt32(texture, 8);
            uint count = BitConverter.ToUInt32(texture, 12);
            for (uint i = 0; i < count && entry + 12 <= texture.Length; i++, entry += 12)
            {
                if (Encoding.ASCII.GetString(texture, (int)entry, 4) != "DATA")
                    continue;
                long data = entry + 4 + BitConverter.ToUInt32(texture, (int)entry + 4);
                return data < texture.Length ? (int)data : -1;
            }
            return -1;
        }

        /// <summary>Cuadros de 4x4 puntos en 16 bytes: 8 de transparencia y 8 de color.</summary>
        private static byte[] Decode(byte[] source, int at, int width, int height, bool yCoCg)
        {
            byte[] pixels = new byte[width * height * 4];
            int[] alpha = new int[8], red = new int[4], green = new int[4], blue = new int[4];
            for (int top = 0; top < height; top += 4)
            {
                for (int left = 0; left < width; left += 4, at += 16)
                {
                    int a0 = alpha[0] = source[at], a1 = alpha[1] = source[at + 1];
                    int steps = a0 > a1 ? 7 : 5;
                    for (int i = 1; i < steps; i++)
                        alpha[i + 1] = ((steps - i) * a0 + i * a1) / steps;
                    if (steps == 5)
                    {
                        alpha[6] = 0;
                        alpha[7] = 255;
                    }
                    ulong alphaBits = BitConverter.ToUInt64(source, at) >> 16;

                    for (int i = 0; i < 2; i++)
                    {
                        int color = BitConverter.ToUInt16(source, at + 8 + i * 2);
                        red[i] = (color >> 11) * 255 / 31;
                        green[i] = (color >> 5 & 63) * 255 / 63;
                        blue[i] = (color & 31) * 255 / 31;
                    }
                    Between(red);
                    Between(green);
                    Between(blue);
                    uint colorBits = BitConverter.ToUInt32(source, at + 12);

                    for (int i = 0; i < 16; i++)
                    {
                        int x = left + i % 4, y = top + i / 4;
                        if (x >= width || y >= height)
                            continue;
                        int c = (int)(colorBits >> 2 * i & 3), a = alpha[(int)(alphaBits >> 3 * i & 7)];
                        double r = red[c], g = green[c], b = blue[c];
                        if (yCoCg)
                        {
                            // La luz va en la transparencia, y el azul dice cuanto se ampliaron los otros dos.
                            int scale = blue[c] / 8 + 1;
                            double orange = (r - 128) / scale, greenish = (g - 128) / scale;
                            r = a + orange - greenish;
                            g = a + greenish;
                            b = a - orange - greenish;
                            a = 255;
                        }
                        int p = (y * width + x) * 4;
                        pixels[p] = Byte(b);
                        pixels[p + 1] = Byte(g);
                        pixels[p + 2] = Byte(r);
                        pixels[p + 3] = (byte)a;
                    }
                }
            }
            return pixels;
        }

        private static void Between(int[] ends)
        {
            ends[2] = (2 * ends[0] + ends[1]) / 3;
            ends[3] = (ends[0] + 2 * ends[1]) / 3;
        }

        private static byte Byte(double value)
        {
            return (byte)Math.Max(0, Math.Min(255, Math.Round(value)));
        }

        private static byte[] Save(byte[] pixels, int width, int height)
        {
            using (Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (MemoryStream png = new MemoryStream())
            {
                BitmapData bits = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                Marshal.Copy(pixels, 0, bits.Scan0, pixels.Length);
                bitmap.UnlockBits(bits);
                bitmap.Save(png, ImageFormat.Png);
                return png.ToArray();
            }
        }
    }
}
