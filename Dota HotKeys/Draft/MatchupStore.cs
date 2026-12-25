using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.Draft
{
    /// <summary>
    /// Los datos de quien gana a quien: los guarda en el PC y los renueva cada semana. La
    /// primera descarga la pide el jugador; hasta entonces no se conecta a nada.
    /// </summary>
    public sealed class MatchupStore : IDisposable
    {
        private const int FreshDays = 7;
        /// <summary>Con menos partidas las ventajas dicen poco: se intenta completar.</summary>
        private const int Enough = 50000;

        private readonly string _path;
        private readonly string _service;
        private readonly SynchronizationContext _ui;
        private readonly ManualResetEvent _closing = new ManualResetEvent(false);
        private bool _tried;
        /// <summary>Lo que ya se usa de una descarga a medias.</summary>
        private MatchupTable _unsaved;

        /// <summary>Crear en el hilo de la ventana.</summary>
        public MatchupStore(string path, string service, SynchronizationContext ui)
        {
            _path = path;
            _service = service;
            _ui = ui;
            Table = MatchupTable.Load(path);
        }

        /// <summary>Los datos, o null si aun no hay.</summary>
        public MatchupTable Table { get; private set; }
        public bool Busy { get; private set; }
        /// <summary>Partidas contadas en la descarga en marcha.</summary>
        public int Counted { get; private set; }
        /// <summary>Por que fallo la ultima descarga, o null.</summary>
        public string Problem { get; private set; }

        /// <summary>Cambio algo de lo anterior. Llega en el hilo de la ventana.</summary>
        public event Action Changed;

        /// <summary>Renueva los datos si son viejos o pocos. Si nunca se descargaron, no hace nada.</summary>
        public void RefreshIfOld()
        {
            if (Table != null && !_tried && (DateTime.UtcNow - Table.TakenAt > TimeSpan.FromDays(FreshDays) || Table.Matches < Enough))
                Download();
        }

        public void Download()
        {
            if (Busy)
                return;
            Busy = _tried = true;
            Counted = 0;
            Problem = null;
            Notify();
            new Thread(Work) { IsBackground = true, Name = "Matchups" }.Start();
        }

        private void Work()
        {
            Stopwatch watch = Stopwatch.StartNew();
            MatchupDownload download = new MatchupDownload(_service, Get, () => watch.Elapsed.TotalSeconds,
                seconds => !_closing.WaitOne(TimeSpan.FromSeconds(seconds)));
            string problem = null;
            try
            {
                download.Run(DateTime.UtcNow, () =>
                {
                    MatchupTable soFar = download.Table.Copy();
                    Post(() => Progress(soFar));
                });
                problem = download.Problem;
            }
            catch (Exception ex)
            {
                AppLog.Error(Txt.Get("descargar los datos de héroes", "downloading hero data"), ex);
                problem = ex.Message;
            }
            MatchupTable table = download.Table;
            Post(() => Finish(table, problem));
        }

        private void Finish(MatchupTable table, string problem)
        {
            Busy = false;
            Problem = problem;
            _unsaved = null;
            // Entera, sustituye a la vieja aunque este mes haya menos partidas.
            if (table.Matches > 0 && (problem == null || Better(table)))
            {
                Table = table;
                AppLog.Add(Txt.Get("Datos de héroes: " + table.Matches + " partidas de OpenDota", "Hero data: " + table.Matches + " matches from OpenDota"));
                Save(table);
            }
            if (problem != null)
                AppLog.Add(Txt.Get("Datos de héroes: ", "Hero data: ") + problem);
            Notify();
        }

        private void Save(MatchupTable table)
        {
            try { table.Save(_path); }
            catch (Exception ex) { AppLog.Error(Txt.Get("guardar los datos de héroes", "saving hero data"), ex); }
        }

        /// <summary>
        /// Una descarga a medias solo sustituye a lo que hay si trae mas partidas, o las
        /// suficientes cuando lo que hay es de hace mas de un mes: quiza de otro parche.
        /// </summary>
        private bool Better(MatchupTable table)
        {
            return Table == null || table.Matches >= Table.Matches
                || (table.Matches >= Enough && table.TakenAt - Table.TakenAt > TimeSpan.FromDays(MatchupDownload.Days));
        }

        /// <summary>Lo que va llegando ya se usa, si no hay nada mejor.</summary>
        private void Progress(MatchupTable soFar)
        {
            Counted = soFar.Matches;
            if (Better(soFar))
                Table = _unsaved = soFar;
            Notify();
        }

        private void Post(Action action)
        {
            if (!_closing.WaitOne(0))
                _ui.Post(state => { if (!_closing.WaitOne(0)) action(); }, null);
        }

        private void Notify()
        {
            Action changed = Changed;
            if (changed != null)
                changed();
        }

        private static WebReply Get(string address)
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(address);
                request.Timeout = request.ReadWriteTimeout = 40000;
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

        public void Dispose()
        {
            // El hilo no se espera: si esta a media peticion, muere con el programa.
            _closing.Set();
            if (_unsaved != null)
                Save(_unsaved);
        }
    }
}
