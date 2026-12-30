using System.Globalization;

namespace Dota_HotKeys.Class
{
    /// <summary>Textos en espanol e ingles. El idioma sale de Windows o de los ajustes.</summary>
    public static class Txt
    {
        /// <summary>El idioma en que se ven los menus de Windows.</summary>
        public static readonly bool WindowsSpanish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";

        public static bool Spanish = WindowsSpanish;

        /// <param name="language">"es", "en" o cualquier otra cosa para el de Windows.</param>
        public static void Use(string language)
        {
            Spanish = language == "es" || (language != "en" && WindowsSpanish);
        }

        public static string Get(string es, string en)
        {
            return Spanish ? es : en;
        }
    }
}
