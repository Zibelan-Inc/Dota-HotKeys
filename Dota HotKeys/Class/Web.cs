using System.IO;
using System.Net;

namespace Dota_HotKeys.Class
{
    /// <summary>Lo que contesto el servidor.</summary>
    public sealed class WebReply
    {
        /// <summary>Codigo HTTP; 0 si no hubo respuesta.</summary>
        public int Status { get; set; }
        public string Body { get; set; }
    }

    public static class Web
    {
        /// <summary>
        /// Pide una direccion y no falla nunca: si no hay respuesta, el motivo va en el texto.
        /// Ese texto no lleva la direccion, que puede tener dentro la clave del jugador.
        /// </summary>
        public static WebReply Get(string address, int seconds)
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(address);
                request.Timeout = request.ReadWriteTimeout = seconds * 1000;
                request.Accept = "application/json";
                request.UserAgent = "matchups/1.0";
                request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    return Read(response);
            }
            catch (WebException ex)
            {
                HttpWebResponse response = ex.Response as HttpWebResponse;
                if (response == null)
                    return new WebReply { Body = ex.Message };
                using (response)
                {
                    try { return Read(response); }
                    catch (IOException) { return new WebReply { Status = (int)response.StatusCode }; }
                }
            }
            catch (IOException ex)
            {
                return new WebReply { Body = ex.Message };
            }
        }

        private static WebReply Read(HttpWebResponse response)
        {
            using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                return new WebReply { Status = (int)response.StatusCode, Body = reader.ReadToEnd() };
        }
    }
}
