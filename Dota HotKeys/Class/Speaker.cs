using System;
using System.IO;
using System.Media;

namespace Dota_HotKeys.Class
{
    /// <summary>Sonidos del programa y avisos hablados.</summary>
    public sealed class Speaker : IDisposable
    {
        private readonly string _folder;
        private Voice _voice;
        private string _language;
        private bool _canTalk;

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
        /// Dice el texto. Devuelve false si Windows no tiene una voz en el idioma del
        /// programa: leer espanol con voz inglesa no se entiende.
        /// </summary>
        public bool Say(string text)
        {
            try
            {
                string language = Txt.Spanish ? "es" : "en";
                if (_language != language)
                {
                    _language = language;
                    _canTalk = false;
                    if (_voice == null)
                        _voice = new Voice();
                    _canTalk = _voice.Select(language);
                    if (!_canTalk)
                        AppLog.Add(Txt.Get("Windows no tiene una voz en español: los avisos sonarán sin hablar.",
                                           "Windows has no English voice: alerts will play a sound instead."));
                }
                if (_canTalk)
                    _voice.Say(text);
            }
            catch (Exception ex)
            {
                // Sin sintetizador o sin tarjeta de sonido: seguimos sin voz.
                _canTalk = false;
                AppLog.Error(Txt.Get("voz", "voice"), ex);
            }
            return _canTalk;
        }

        public void Dispose()
        {
            if (_voice != null)
                _voice.Dispose();
            _voice = null;
            _language = null;
        }
    }
}
