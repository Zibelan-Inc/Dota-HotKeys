using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using Dota_HotKeys.Items;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Las fotos de los objetos, sacadas del Dota instalado en este PC. Sin ellas se pintan
    /// sus iniciales.
    /// </summary>
    public sealed class ItemPictures : IDisposable
    {
        private const string Folder = "panorama/images/items";

        private readonly string _cache;
        private readonly ItemTable _table;
        private readonly SynchronizationContext _ui;
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>();
        private bool _disposed;

        public ItemPictures(string cache, ItemTable table, SynchronizationContext ui)
        {
            _cache = cache;
            _table = table;
            _ui = ui;
        }

        /// <summary>Llegaron las fotos. En el hilo de la ventana.</summary>
        public event Action Changed;

        public void Refresh(Func<string> findDota)
        {
            Dictionary<string, string> names = _table.Items.ToDictionary(i => i.Key + "_png", i => i.Key);
            ThreadPool.QueueUserWorkItem(state =>
            {
                string message;
                try
                {
                    string dota = findDota();
                    if (dota == null)
                        return;
                    message = Txt.Get("Fotos de los objetos sacadas de Dota: ", "Item pictures read from Dota: ")
                        + GamePictures.Extract(Path.Combine(dota, "game", "dota", "pak01_dir.vpk"), _cache, Folder, names);
                }
                catch (Exception ex)
                {
                    message = Txt.Get("Fotos de los objetos: no pude leer las de Dota (", "Item pictures: could not read Dota's (") + ex.Message + ")";
                }
                _ui.Post(s => Finish(message), null);
            });
        }

        private void Finish(string message)
        {
            if (_disposed)
                return;
            AppLog.Add(message);
            Clear();
            Action changed = Changed;
            if (changed != null)
                changed();
        }

        /// <summary>La foto, o null. No guardar la referencia: al cambiar las fotos se liberan.</summary>
        public Image Get(string key)
        {
            Image image;
            if (_images.TryGetValue(key, out image))
                return image;
            try { image = GamePictures.Load(Path.Combine(_cache, key + ".png")); }
            catch (Exception ex) { AppLog.Add(key + ": " + ex.Message); }
            return _images[key] = image;
        }

        private void Clear()
        {
            foreach (Image image in _images.Values.Where(i => i != null))
                image.Dispose();
            _images.Clear();
        }

        public void Dispose()
        {
            _disposed = true;
            Clear();
        }
    }
}
