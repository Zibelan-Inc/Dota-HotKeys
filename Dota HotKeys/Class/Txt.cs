using System.Globalization;

namespace Dota_HotKeys.Class
{
    /// <summary>Textos en espanol e ingles. El idioma sale de Windows o de los ajustes.</summary>
    public static class Txt
    {
        public static bool Spanish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";

        public static string Get(string es, string en)
        {
            return Spanish ? es : en;
        }
    }
}
