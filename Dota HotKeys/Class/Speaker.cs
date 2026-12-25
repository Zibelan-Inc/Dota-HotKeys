using System;
using System.IO;
using System.Media;
using System.Threading;

namespace Dota_HotKeys.Class
{
    /// <summary>Sonidos del programa y avisos hablados.</summary>
    public sealed class Speaker : IDisposable
    {
        private readonly string _folder;
        private readonly object _sync = new object();
        private Voice _voice;
        private string _asked;
        private bool _disposed;

        public Speaker(string soundFolder)
        {
            _folder = soundFolder;
        }

        public void Play(string wav)
        {
            string path = Path.Combine(_folder, wav);
            if (!File.Exists(path))
                return;
            try
            {
                new SoundPlayer(path).Play();
            }
            catch (Exception ex)
            {
                AppLog.Error(wav, ex);
            }
        }

        /// <summary>
        /// Carga la voz de Windows en segundo plano. La primera vez tarda un par de segundos,
        /// y haciendolo al ir a hablar se congelaba el aviso en plena partida.
        /// </summary>
        public void Prepare()
        {
            string language = Txt.Spanish ? "es" : "en";
            lock (_sync)
            {
                if (_disposed || _asked == language)
                    return;
                _asked = language;
            }
            ThreadPool.QueueUserWorkItem(state => Load(language));
        }

        private void Load(string language)
        {
            Voice voice = null;
            try
            {
                voice = new Voice();
                if (!voice.Select(language))
                {
                    voice.Dispose();
                    voice = null;
                    AppLog.Add(Txt.Get("Windows no tiene una voz en español: los avisos sonarán sin hablar.",
                                       "Windows has no English voice: alerts will play a sound instead."));
                }
            }
            catch (Exception ex)
            {
                // Sin sintetizador o sin tarjeta de sonido: seguimos sin voz.
                voice = null;
                AppLog.Error(Txt.Get("voz", "voice"), ex);
            }
            Voice unused;
            lock (_sync)
            {
                // Mientras cargaba se pudo cerrar el programa o cambiar de idioma.
                bool wanted = !_disposed && _asked == language;
                unused = wanted ? _voice : voice;
                if (wanted)
                    _voice = voice;
            }
            if (unused != null)
                unused.Dispose();
        }

        /// <summary>
        /// Dice el texto. Devuelve false si la voz aun no esta lista o si Windows no tiene una
        /// en el idioma del programa: leer espanol con voz inglesa no se entiende.
        /// </summary>
        public bool Say(string text)
        {
            Prepare();
            lock (_sync)
            {
                if (_voice == null)
                    return false;
                try
                {
                    _voice.Say(text);
                    return true;
                }
                catch (Exception ex)
                {
                    _voice = null;
                    AppLog.Error(Txt.Get("voz", "voice"), ex);
                    return false;
                }
            }
        }

        public void Dispose()
        {
            Voice voice;
            lock (_sync)
            {
                _disposed = true;
                voice = _voice;
                _voice = null;
            }
            if (voice != null)
                voice.Dispose();
        }
    }
}
