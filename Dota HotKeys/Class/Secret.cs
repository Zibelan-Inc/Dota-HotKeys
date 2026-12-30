using System;
using System.Security.Cryptography;
using System.Text;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Cifra un texto con la cuenta de Windows del jugador: el archivo de ajustes copiado a
    /// otro PC, o leido desde otra cuenta, no dice nada.
    /// </summary>
    public static class Secret
    {
        public static string Hide(string text)
        {
            return string.IsNullOrEmpty(text) ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));
        }

        /// <summary>El texto, o vacio si no se puede descifrar aqui.</summary>
        public static string Show(string hidden)
        {
            if (string.IsNullOrEmpty(hidden))
                return "";
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(hidden), null, DataProtectionScope.CurrentUser)); }
            catch (FormatException) { return ""; }
            catch (CryptographicException) { return ""; }
        }
    }
}
