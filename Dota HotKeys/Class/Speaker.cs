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
        private string _asked, _missing;
        private string _name;
        private bool _loading, _none, _failed;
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

        /// <summary>Como se llama la voz, o null si no hay o aun se esta cargando.</summary>
        public string VoiceName
        {
            get { lock (_sync) return _name; }
        }

        /// <summary>Se busco una voz en el idioma del programa y Windows no la tiene.</summary>
        public bool VoiceMissing
        {
            get { lock (_sync) return _none; }
        }

        /// <summary>La voz no arranco, por ejemplo sin tarjeta de sonido. El motivo queda en el registro.</summary>
        public bool VoiceFailed
        {
            get { lock (_sync) return _failed; }
        }

        /// <summary>
        /// Carga la voz de Windows en segundo plano. La primera vez tarda un par de segundos,
        /// y haciendolo al ir a hablar se congelaba el aviso en plena partida.
        /// </summary>
        /// <param name="again">Buscarla otra vez si no estaba: el jugador pudo instalarla.</param>
        public void Prepare(bool again = false)
        {
            string language = Txt.Spanish ? "es" : "en";
            IDisposable other = null;
            lock (_sync)
            {
                if (_disposed || (_asked == language && (!again || _loading || _voice != null)))
                    return;
                if (_asked != language)
                {
                    // Los avisos ya van en el idioma nuevo: la voz del otro no los lee bien.
                    other = _voice;
                    _voice = null;
                }
                _asked = language;
                _loading = true;
                _none = _failed = false;
                _name = null;
            }
            ThreadPool.QueueUserWorkItem(state =>
            {
                try
                {
                    if (other != null)
                        other.Dispose();
                    Load(language);
                }
                catch (Exception ex)
                {
                    // Un Windows recortado, sin el sintetizador: ni siquiera se puede crear la voz.
                    lock (_sync)
                    {
                        _loading = false;
                        _failed = true;
                    }
                    AppLog.Error(Txt.Get("voz", "voice"), ex);
                }
            });
        }

        private void Load(string language)
        {
            Voice voice = null;
            string name = null;
            bool none = false, failed = false;
            try
            {
                voice = new Voice();
                if (!voice.Select(language))
                {
                    voice.Dispose();
                    voice = null;
                    none = true;
                    // Se dice una vez, no cada vez que se vuelve a mirar.
                    if (Interlocked.Exchange(ref _missing, language) != language)
                        AppLog.Add(Txt.Get("Windows no tiene una voz en español: los avisos sonarán sin hablar.",
                                       "Windows has no English voice: alerts will play a sound instead."));
                }
                else
                {
                    Interlocked.Exchange(ref _missing, null);
                    name = voice.Name;
                    AppLog.Add(Txt.Get("Voz: ", "Voice: ") + name);
                }
            }
            catch (Exception ex)
            {
                // Sin sintetizador o sin tarjeta de sonido: seguimos sin voz.
                if (voice != null)
                    voice.Dispose();
                voice = null;
                failed = true;
                AppLog.Error(Txt.Get("voz", "voice"), ex);
            }
            Voice unused;
            lock (_sync)
            {
                // Mientras cargaba se pudo cerrar el programa o cambiar de idioma.
                bool wanted = !_disposed && _asked == language;
                unused = wanted ? _voice : voice;
                if (wanted)
                {
                    _voice = voice;
                    _name = name;
                    _none = none;
                    _failed = failed;
                    _loading = false;
                }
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
                    _name = null;
                    _failed = true;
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
