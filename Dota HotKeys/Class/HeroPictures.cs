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
    /// las fotos fijas que trae el programa.
    /// </summary>
    public sealed class HeroPictures : IDisposable
    {
        private const string CardFolder = "panorama/images/heroes/selection";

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

        /// <summary>Copia las fotos del juego a la carpeta de cache. Devuelve cuantas hay.</summary>
        public static int Extract(string index, string cache)
        {
            return GamePictures.Extract(index, cache, HeroCatalog.All.ToDictionary(h => CardFolder + "/" + HeroCatalog.Prefix + h.Key + "_png", h => h.Key));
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
                Image image = GamePictures.Load(file);
                if (image != null)
                    return image;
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
