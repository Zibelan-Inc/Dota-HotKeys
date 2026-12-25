using System;
using System.Globalization;
using System.Speech.Synthesis;

namespace Dota_HotKeys.Class
{
    /// <summary>Voz de Windows. Va aparte para que el resto funcione aunque falte el sintetizador.</summary>
    internal sealed class Voice : IDisposable
    {
        private readonly SpeechSynthesizer _synthesizer = new SpeechSynthesizer();

        /// <summary>False si no hay ninguna voz instalada en ese idioma ("es", "en").</summary>
        public bool Select(string language)
        {
            foreach (InstalledVoice installed in _synthesizer.GetInstalledVoices())
            {
                CultureInfo culture = installed.VoiceInfo.Culture;
                if (installed.Enabled && culture != null && culture.TwoLetterISOLanguageName == language)
                {
                    _synthesizer.SelectVoice(installed.VoiceInfo.Name);
                    _synthesizer.SetOutputToDefaultAudioDevice();
                    return true;
                }
            }
            return false;
        }

        public void Say(string text)
        {
            _synthesizer.SpeakAsync(text);
        }

        public void Dispose()
        {
            _synthesizer.Dispose();
        }
    }
}
