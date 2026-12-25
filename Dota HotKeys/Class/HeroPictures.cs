using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Las fotos y los videos de los heroes salen del Dota instalado en este PC: son los
    /// mismos del juego, y un heroe nuevo aparece solo. Si no se encuentra Dota, quedan
    /// las fotos pequenas que trae el programa.
    /// </summary>
    public sealed class HeroPictures : IDisposable
    {
        private const string CardFolder = "panorama/images/heroes/selection";
        private const string Stamp = "origen.txt";
        private static readonly byte[] PngStart = { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10 };

        private readonly string _cache;
        private readonly SynchronizationContext _ui;
        private readonly Func<int, Image> _builtIn;
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>();
        private bool _disposed;

        /// <summary>Cambiaron las fotos o los videos. En el hilo de la ventana.</summary>
        public event Action Changed;

        /// <param name="cache">Donde se guardan las fotos ya sacadas del juego.</param>
        /// <param name="builtIn">Foto que trae el programa, por su numero.</param>
        public HeroPictures(string cache, SynchronizationContext ui, Func<int, Image> builtIn)
        {
            _builtIn = builtIn;
            _cache = cache;
            _ui = ui;
        }

        /// <summary>Carpeta con los videos del juego, o null.</summary>
        public string MovieFolder { get; private set; }
        /// <summary>Ya se busco Dota y no aparece.</summary>
        public bool DotaMissing { get; private set; }

        /// <summary>Busca las fotos en segundo plano: el indice del juego es grande.</summary>
        public void Refresh(Func<string> findDota)
        {
            ThreadPool.QueueUserWorkItem(state =>
            {
                string dota = null, movies = null, message;
                try
                {
                    dota = findDota();
                    if (dota == null)
                    {
                        message = Txt.Get("Fotos de los héroes: no encuentro Dota, uso las del programa.", "Hero pictures: Dota not found, using the built-in ones.");
                    }
                    else
                    {
                        movies = Path.Combine(dota, "game", "dota", "panorama", "videos", "heroes");
                        int moving = HeroCatalog.All.Count(h => File.Exists(Path.Combine(movies, MovieName(h))));
                        if (moving == 0)
                            movies = null;
                        int cards = Extract(Path.Combine(dota, "game", "dota", "pak01_dir.vpk"), _cache);
                        message = Txt.Get("Fotos de los héroes sacadas de Dota: " + cards + ", con vídeo: " + moving,
                                          "Hero pictures read from Dota: " + cards + ", with video: " + moving);
                    }
                }
                catch (Exception ex)
                {
                    // Las fotos son un adorno: sin ellas el programa sigue igual.
                    message = Txt.Get("Fotos de los héroes: no pude leer las de Dota (", "Hero pictures: could not read Dota's (") + ex.Message + ")";
                }
                _ui.Post(s => Finish(dota, movies, message), null);
            });
        }

        private void Finish(string dota, string movies, string message)
        {
            if (_disposed)
                return;
            AppLog.Add(message);
            MovieFolder = movies;
            DotaMissing = dota == null;
            ClearImages();
            Action changed = Changed;
            if (changed != null)
                changed();
        }

        // La ventana lee las fotos mientras otro hilo puede estar cambiandolas.
        private static readonly object Files = new object();

        /// <summary>
        /// Copia las fotos del juego a la carpeta de cache. Si el juego no cambio desde la
        /// ultima vez, no hace nada. Devuelve cuantas hay.
        /// </summary>
        public static int Extract(string index, string cache)
        {
            FileInfo source = new FileInfo(index);
            string origin = source.FullName + "|" + source.Length + "|" + source.LastWriteTimeUtc.Ticks;
            string stamp = Path.Combine(cache, Stamp);
            if (!File.Exists(stamp) || File.ReadAllText(stamp) != origin)
            {
                Dictionary<string, HeroInfo> heroes = HeroCatalog.All.ToDictionary(h => HeroCatalog.Prefix + h.Key + "_png");
                Dictionary<string, byte[]> cards = VpkReader.Read(index, "vtex_c", CardFolder, heroes.ContainsKey);
                Directory.CreateDirectory(cache);
                lock (Files)
                {
                    // La marca se quita antes y se pone al final: si se corta, se repite entero.
                    File.Delete(stamp);
                    foreach (string old in Directory.GetFiles(cache, "*.png"))
                        File.Delete(old);
                    foreach (KeyValuePair<string, byte[]> card in cards)
                    {
                        byte[] png = ReadPng(card.Value);
                        if (png != null)
                            File.WriteAllBytes(Path.Combine(cache, heroes[card.Key].Key + ".png"), png);
                    }
                    File.WriteAllText(stamp, origin);
                }
            }
            return Directory.GetFiles(cache, "*.png").Length;
        }

        /// <summary>
        /// Una textura de Dota es una cabecera, que empieza por su propio tamano, y detras la
        /// imagen. En las fotos de los heroes la imagen es un PNG normal. Null si no lo es.
        /// </summary>
        public static byte[] ReadPng(byte[] texture)
        {
            if (texture.Length < 4)
                return null;
            long start = BitConverter.ToUInt32(texture, 0);
            if (start + PngStart.Length > texture.Length || !PngStart.SequenceEqual(texture.Skip((int)start).Take(PngStart.Length)))
                return null;
            byte[] png = new byte[texture.Length - start];
            Buffer.BlockCopy(texture, (int)start, png, 0, png.Length);
            return png;
        }

        /// <summary>
        /// Foto del heroe, o null si no hay ninguna. No guardar la referencia: al cambiar
        /// las fotos se liberan.
        /// </summary>
        public Image Get(HeroInfo hero)
        {
            Image image;
            if (!_images.TryGetValue(hero.Key, out image))
                _images[hero.Key] = image = Load(hero);
            return image;
        }

        private Image Load(HeroInfo hero)
        {
            string file = Path.Combine(_cache, hero.Key + ".png");
            try
            {
                lock (Files)
                {
                    if (File.Exists(file))
                    {
                        // Copia: abrirla del archivo lo dejaria bloqueado.
                        using (Image image = Image.FromFile(file))
                            return new Bitmap(image);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Add(hero.Name + ": " + ex.Message);
            }
            return hero.Picture == 0 ? null : _builtIn(hero.Picture);
        }

        /// <summary>El juego tiene un video de este heroe.</summary>
        public bool HasMovie(HeroInfo hero)
        {
            return MovieFolder != null && File.Exists(Path.Combine(MovieFolder, MovieName(hero)));
        }

        public static string MovieName(HeroInfo hero)
        {
            return HeroCatalog.Prefix + hero.Key + ".webm";
        }

        private void ClearImages()
        {
            foreach (Image image in _images.Values.Where(i => i != null))
                image.Dispose();
            _images.Clear();
        }

        public void Dispose()
        {
            _disposed = true;
            ClearImages();
        }
    }
}
