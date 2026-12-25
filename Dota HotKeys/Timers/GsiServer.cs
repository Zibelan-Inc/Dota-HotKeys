using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace Dota_HotKeys.Timers
{
    /// <summary>
    /// Escucha en localhost los mensajes que manda Dota. Solo acepta los que
    /// traen la clave que escribimos en el archivo de configuracion del juego.
    /// </summary>
    public sealed class GsiServer : IDisposable
    {
        private const int MaxBody = 4 * 1024 * 1024;

        private readonly int _port;
        private readonly string _token;
        private HttpListener _listener;
        private Thread _thread;

        public GsiServer(int port, string token)
        {
            _port = port;
            _token = token;
        }

        /// <summary>Se lanza en un hilo secundario.</summary>
        public event Action<GsiSnapshot> Received;
        /// <summary>Mensaje ilegible; se lanza en un hilo secundario.</summary>
        public event Action<string> Failed;

        public bool Running
        {
            get { return _listener != null && _listener.IsListening; }
        }

        public void Start()
        {
            if (Running)
                return;
            HttpListener listener = new HttpListener();
            // Con "localhost" Windows no pide permisos de administrador.
            listener.Prefixes.Add("http://localhost:" + _port + "/");
            listener.Start();
            _listener = listener;
            _thread = new Thread(Listen) { IsBackground = true, Name = "GSI" };
            _thread.Start(listener);
        }

        public void Dispose()
        {
            HttpListener listener = _listener;
            _listener = null;
            if (listener != null)
            {
                try { listener.Close(); }
                catch (ObjectDisposedException) { }
            }
        }

        private void Listen(object state)
        {
            HttpListener listener = (HttpListener)state;
            while (true)
            {
                HttpListenerContext context;
                try
                {
                    context = listener.GetContext();
                }
                catch (Exception)
                {
                    // Close() despierta GetContext con una excepcion: es la salida normal.
                    if (!listener.IsListening || _listener != listener)
                        return;
                    continue;
                }
                Handle(context);
            }
        }

        private void Handle(HttpListenerContext context)
        {
            string body = null;
            int status = 200;
            try
            {
                if (context.Request.HttpMethod != "POST")
                    status = 405;
                else if (context.Request.ContentLength64 > MaxBody)
                    status = 413;
                else
                {
                    using (StreamReader reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                        body = reader.ReadToEnd();
                }
                // Se contesta antes de procesar: Dota no manda el siguiente hasta tener respuesta.
                context.Response.StatusCode = status;
                context.Response.Close();
            }
            catch (Exception)
            {
                // Dota corto la conexion a medias (al cerrarse, por ejemplo).
                return;
            }
            if (body == null)
                return;

            try
            {
                GsiSnapshot snapshot = GsiSnapshot.Parse(body);
                Action<GsiSnapshot> received = Received;
                if (snapshot.Token == _token && received != null)
                    received(snapshot);
            }
            catch (Exception ex)
            {
                Action<string> failed = Failed;
                if (failed != null)
                    failed(ex.Message);
            }
        }
    }
}
