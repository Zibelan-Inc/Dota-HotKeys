using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;

namespace Dota_HotKeys.Players
{
    /// <summary>Lee JSON de fuera sin fiarse de que venga entero.</summary>
    internal static class Json
    {
        /// <summary>Objeto, lista o valor; null si no es JSON.</summary>
        public static object Parse(string body)
        {
            try
            {
                return new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 }.DeserializeObject(body ?? "");
            }
            // Una pagina de error en vez de datos.
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        public static object Get(object from, string key)
        {
            Dictionary<string, object> cells = from as Dictionary<string, object>;
            object value;
            return cells != null && cells.TryGetValue(key, out value) ? value : null;
        }

        public static object[] List(object from)
        {
            return from as object[] ?? new object[0];
        }

        public static string Text(object from, string key)
        {
            return Convert.ToString(Get(from, key), CultureInfo.InvariantCulture) ?? "";
        }

        /// <summary>Un numero, venga suelto o entre comillas; 0 si no lo es.</summary>
        public static long Number(object from, string key)
        {
            long number;
            return long.TryParse(Text(from, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out number) ? number : 0;
        }
    }
}
