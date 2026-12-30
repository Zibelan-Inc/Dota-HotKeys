using System;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Voz de Windows. Va aparte para que el resto funcione aunque falte el sintetizador.
    /// Windows guarda sus voces en dos sitios: las clasicas, que lee .NET, y las que se anaden
    /// en Configuracion > Voz, que a veces solo estan en el otro y se piden por COM.
    /// </summary>
    internal sealed class Voice : IDisposable
    {
        private const string Modern = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices";

        private SpeechSynthesizer _classic;
        private object _modern;

        /// <summary>Como se llama la voz elegida.</summary>
        public string Name { get; private set; }

        /// <summary>False si no hay ninguna voz instalada en ese idioma ("es", "en").</summary>
        public bool Select(string language)
        {
            return SelectClassic(language) || SelectModern(language);
        }

        public bool SelectClassic(string language)
        {
            _classic = new SpeechSynthesizer();
            foreach (InstalledVoice installed in _classic.GetInstalledVoices())
            {
                CultureInfo culture = installed.VoiceInfo.Culture;
                if (installed.Enabled && culture != null && culture.TwoLetterISOLanguageName == language)
                {
                    _classic.SelectVoice(installed.VoiceInfo.Name);
                    _classic.SetOutputToDefaultAudioDevice();
                    Name = installed.VoiceInfo.Name;
                    return true;
                }
            }
            _classic.Dispose();
            _classic = null;
            return false;
        }

        public bool SelectModern(string language)
        {
            Type categories = Type.GetTypeFromProgID("SAPI.SpObjectTokenCategory"), voices = Type.GetTypeFromProgID("SAPI.SpVoice");
            if (categories == null || voices == null)
                return false;
            object category = Activator.CreateInstance(categories), found = null;
            try
            {
                Call(category, "SetId", Modern, false);
                object tokens = Call(category, "EnumerateTokens", "", "");
                int count = (int)Get(tokens, "Count");
                for (int i = 0; i < count && found == null; i++)
                {
                    object token = Call(tokens, "Item", i);
                    if (Speaks((string)Call(token, "GetAttribute", "Language"), language))
                        found = token;
                }
                if (found == null)
                    return false;
                Name = (string)Call(found, "GetDescription", 0);
                _modern = Activator.CreateInstance(voices);
                _modern.GetType().InvokeMember("Voice", BindingFlags.SetProperty, null, _modern, new[] { found });
                return true;
            }
            catch (TargetInvocationException)
            {
                // Un Windows sin esa lista de voces.
                return false;
            }
            catch (COMException)
            {
                return false;
            }
            finally { Marshal.ReleaseComObject(category); }
        }

        /// <summary>La lista trae los idiomas en hexadecimal: "C0A" es el espanol de Espana.</summary>
        internal static bool Speaks(string codes, string language)
        {
            foreach (string code in (codes ?? "").Split(';'))
            {
                int id;
                if (!int.TryParse(code.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out id))
                    continue;
                try
                {
                    if (new CultureInfo(id).TwoLetterISOLanguageName == language)
                        return true;
                }
                catch (ArgumentException) { }
            }
            return false;
        }

        private static object Call(object target, string method, params object[] values)
        {
            return target.GetType().InvokeMember(method, BindingFlags.InvokeMethod, null, target, values);
        }

        private static object Get(object target, string property)
        {
            return target.GetType().InvokeMember(property, BindingFlags.GetProperty, null, target, null);
        }

        /// <summary>Empieza a decirlo y vuelve: no espera a que acabe.</summary>
        public void Say(string text)
        {
            const int WithoutWaiting = 1;
            if (_classic != null)
                _classic.SpeakAsync(text);
            else if (_modern != null)
                Call(_modern, "Speak", text, WithoutWaiting);
        }

        public void Dispose()
        {
            if (_classic != null)
                _classic.Dispose();
            if (_modern != null)
                Marshal.ReleaseComObject(_modern);
            _classic = null;
            _modern = null;
        }
    }
}
