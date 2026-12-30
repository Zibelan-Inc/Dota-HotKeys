using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using Dota_HotKeys.Items;
using Dota_HotKeys.Overlay;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Los iconos de los objetos y de los avisos: los del Dota instalado en este PC o, si no se encuentra, los
    /// que trae el programa. Un objeto sin icono sale con sus iniciales.
    /// </summary>
    public sealed class ItemPictures : IDisposable
    {
        private const string Folder = "panorama/images/items/";

        private readonly string _cache, _own;
        private readonly ItemTable _table;
        private readonly SynchronizationContext _ui;
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>();
        private bool _disposed;

        /// <param name="cache">Donde se guardan los sacados de Dota.</param>
        /// <param name="own">Los que trae el programa.</param>
        public ItemPictures(string cache, string own, ItemTable table, SynchronizationContext ui)
        {
            _cache = cache;
            _own = own;
            _table = table;
            _ui = ui;
        }

        /// <summary>Llegaron las fotos. En el hilo de la ventana.</summary>
        public event Action Changed;

        public void Refresh(Func<string> findDota)
        {
            Dictionary<string, string> names = _table.Items.ToDictionary(i => Folder + i.Key + "_png", i => i.Key);
            foreach (KeyValuePair<string, string> icon in TimerIcons.Sources)
                names[icon.Key] = icon.Value;
            ThreadPool.QueueUserWorkItem(state =>
            {
                string message;
                try
                {
                    string dota = findDota();
                    if (dota == null)
                        return;
                    message = Txt.Get("Iconos sacados de Dota: ", "Icons read from Dota: ")
                        + GamePictures.Extract(Path.Combine(dota, "game", "dota", "pak01_dir.vpk"), _cache, names);
                }
                catch (Exception ex)
                {
                    message = Txt.Get("Iconos: no pude leer los de Dota (", "Icons: could not read Dota's (") + ex.Message + ")";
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
            return _images[key] = Load(_cache, key) ?? Load(_own, key);
        }

        private static Image Load(string folder, string key)
        {
            try { return GamePictures.Load(Path.Combine(folder, key + ".png")); }
            catch (Exception ex)
            {
                AppLog.Add(key + ": " + ex.Message);
                return null;
            }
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
