using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using Dota_HotKeys.Class;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Players
{
    /// <summary>
    /// Las rachas: la del jugador, a cualquier hora, y la de los diez de la partida cuando ya
    /// acabo la seleccion de heroes. Lo de los demas no se guarda en ningun sitio.
    /// </summary>
    public sealed class PlayerScout : IDisposable
    {
        public const string SteamService = "https://api.steampowered.com/";
        /// <summary>Donde da Steam la clave.</summary>
        public const string KeyPage = "https://steamcommunity.com/dev/apikey";
        // Una cuenta publica cualquiera (la de Gabe Newell): solo sirve para probar la clave.
        private const string AnyAccount = "76561197960287930";
        private const double OwnFresh = 600;

        private readonly AppSettings _settings;
        private readonly SynchronizationContext _ui;
        private readonly Func<IEnumerable<string>> _steams;
        private readonly Func<string, WebReply> _get;
        private readonly Stopwatch _watch = Stopwatch.StartNew();
        private ManualResetEvent _search;
        private string _asked;
        private long _ownAccount;
        private double _ownAt = double.NegativeInfinity;
        private bool _ownBusy, _picking;
        private volatile bool _disposed;

        /// <summary>Crear en el hilo de la ventana.</summary>
        /// <param name="steams">Carpetas donde puede estar Steam. Se llama desde otro hilo.</param>
        /// <param name="get">Pide una direccion; las pruebas ponen aqui un servicio inventado.</param>
        public PlayerScout(AppSettings settings, SynchronizationContext ui, Func<IEnumerable<string>> steams, Func<string, WebReply> get)
        {
            _settings = settings;
            _ui = ui;
            _steams = steams;
            _get = get;
        }

        /// <summary>Los de la partida en curso o de la ultima; null durante la seleccion.</summary>
        public Roster Roster { get; private set; }
        public bool Busy { get { return _search != null; } }
        /// <summary>Por que no hay rachas de la partida, o null.</summary>
        public string Problem { get; private set; }
        /// <summary>La del jugador segun OpenDota, o null.</summary>
        public PlayerForm Own { get; private set; }
        public string OwnProblem { get; private set; }

        /// <summary>Cambio algo de lo anterior. Llega en el hilo de la ventana.</summary>
        public event Action Changed;

        private bool Ready { get { return _settings.Streaks; } }

        /// <summary>Mira en que punto va la partida. Se llama varias veces por segundo.</summary>
        public void Follow(GsiSnapshot now)
        {
            if (now == null)
                return;
            // Aunque este apagado: es la propia, y asi al encenderlo ya se sabe cual es.
            if (now.Account > 0 && now.Account != _settings.AccountId)
            {
                _settings.AccountId = now.Account;
                try { _settings.Save(); }
                catch (Exception ex) { AppLog.Error(Txt.Get("guardar ajustes", "saving settings"), ex); }
                RefreshOwn();
            }
            if (!Ready)
                return;
            if (now.HasMatch && !now.Finished && !now.PicksOver)
            {
                // De aqui a que acabe la seleccion, de los demas no se busca ni se ensena nada.
                if (_picking)
                    return;
                _picking = true;
                Forget();
                RefreshOwn();
                Notify();
                return;
            }
            _picking = false;
            if (!now.PicksOver)
            {
                // Acabo la partida, o se salio de ella: lo que ya se sabe se queda a la vista. Si
                // vuelve a la misma, lo que faltaba se busca otra vez.
                if (Busy)
                {
                    Cancel();
                    _asked = null;
                }
                return;
            }
            // Con bots la partida es la "0", y de espectador no hay equipo propio.
            if (now.Account <= 0 || now.Team.Length == 0 || string.IsNullOrEmpty(now.MatchId) || now.MatchId == "0" || now.MatchId == _asked)
                return;
            Forget();
            _asked = now.MatchId;
            string key = _settings.ReadSteamKey();
            if (key.Length == 0)
                Problem = Txt.Get("Falta la clave de Steam", "The Steam key is missing");
            else
                Search(now.MatchId, now.Account, key);
            Notify();
        }

        /// <summary>Vuelve a intentarlo: cambio la clave, o se encendio a media partida.</summary>
        public void Retry()
        {
            Forget();
            Notify();
        }

        /// <summary>Se apaga: se olvida todo lo que vino de fuera.</summary>
        public void Stop()
        {
            Forget();
            Own = null;
            OwnProblem = null;
            _ownAt = double.NegativeInfinity;
            Notify();
        }

        private void Forget()
        {
            Cancel();
            Roster = null;
            Problem = null;
            _asked = null;
        }

        private void Cancel()
        {
            if (_search != null)
                _search.Set();
            _search = null;
        }

        private void Search(string matchId, long account, string key)
        {
            ManualResetEvent stop = _search = new ManualResetEvent(false);
            string steam = _settings.SteamService + "IDOTA2MatchStats_570/GetRealtimeStats/v1/?key=" + Uri.EscapeDataString(key) + "&server_steam_id=";
            PlayerSource source = new PlayerSource(_settings.MatchupService, _get, seconds => Wait(stop, seconds));
            RosterSearch search = new RosterSearch(matchId, account, () => LobbyFile.Find(_steams(), account), server => steam + server, source,
                _get, () => _watch.Elapsed.TotalSeconds, seconds => Wait(stop, seconds));
            Work("Players", () =>
            {
                string problem;
                try
                {
                    search.Run(roster => Post(() =>
                    {
                        // Puede llegar cuando ya se dejo esa busqueda.
                        if (_search != stop)
                            return;
                        Roster = roster;
                        Notify();
                    }));
                    problem = search.Problem;
                }
                catch (Exception ex)
                {
                    AppLog.Error(Txt.Get("buscar las rachas", "looking up streaks"), ex);
                    problem = ex.Message;
                }
                Post(() =>
                {
                    if (_search != stop)
                        return;
                    _search = null;
                    Problem = problem;
                    AppLog.Add(Txt.Get("Rachas: ", "Streaks: ") + (problem ?? Txt.Get(Roster.Players.Count + " jugadores", Roster.Players.Count + " players")));
                    Notify();
                });
            });
        }

        /// <summary>Pide las partidas del propio jugador, si no son de hace un momento.</summary>
        public void RefreshOwn()
        {
            long account = _settings.AccountId;
            if (!Ready || account <= 0 || _ownBusy)
                return;
            if (account != _ownAccount)
                Own = null;
            else if (_watch.Elapsed.TotalSeconds - _ownAt < OwnFresh)
                return;
            _ownBusy = true;
            _ownAccount = account;
            PlayerSource source = new PlayerSource(_settings.MatchupService, _get, seconds => { Thread.Sleep((int)(seconds * 1000)); return Ready && !_disposed; });
            Work("Own streak", () =>
            {
                PlayerForm form = null;
                string problem = null;
                bool left = false;
                try
                {
                    form = source.Recent(account);
                    List<HeroForm> heroes = form == null ? null : source.Heroes(account);
                    if (heroes != null)
                        form = form.WithHeroes(heroes);
                    if (form == null)
                        problem = source.Problem;
                }
                catch (SearchStopped stop) { problem = stop.Message; }
                // Se apago mientras tanto.
                catch (OperationCanceledException) { left = true; }
                catch (Exception ex)
                {
                    AppLog.Error(Txt.Get("buscar tu racha", "looking up your streak"), ex);
                    problem = ex.Message;
                }
                Post(() =>
                {
                    _ownBusy = false;
                    if (!Ready)
                        return;
                    // Mientras tanto pudo entrar otra cuenta, o encenderse otra vez.
                    if (left || _settings.AccountId != account)
                    {
                        RefreshOwn();
                        return;
                    }
                    if (problem == null)
                        _ownAt = _watch.Elapsed.TotalSeconds;
                    else
                        AppLog.Add(Txt.Get("Tu racha: ", "Your streak: ") + problem);
                    Own = form ?? Own;
                    OwnProblem = problem;
                    Notify();
                });
            });
        }

        /// <summary>Prueba una clave de Steam. Contesta en el hilo de la ventana: si Steam la rechaza, y un texto.</summary>
        public void CheckKey(string key, Action<bool, string> done)
        {
            string address = _settings.SteamService + "ISteamUser/GetPlayerSummaries/v2/?key=" + Uri.EscapeDataString(key) + "&steamids=" + AnyAccount;
            Work("Steam key", () =>
            {
                WebReply reply;
                try { reply = _get(address); }
                catch (Exception ex) { reply = new WebReply { Body = ex.Message }; }
                bool rejected = reply.Status == 401 || reply.Status == 403;
                string text = reply.Status == 200 ? Txt.Get("La clave funciona", "The key works")
                    : rejected ? Txt.Get("Steam no acepta esa clave", "Steam does not accept that key")
                    : Txt.Get("Guardada, pero Steam no contesta ahora (", "Saved, but Steam is not answering now (")
                        + (reply.Status == 0 ? reply.Body : "HTTP " + reply.Status.ToString(CultureInfo.InvariantCulture)) + ")";
                Post(() => done(rejected, text));
            });
        }

        private bool Wait(ManualResetEvent stop, double seconds)
        {
            return !stop.WaitOne(TimeSpan.FromSeconds(seconds)) && !_disposed;
        }

        private static void Work(string name, ThreadStart work)
        {
            new Thread(work) { IsBackground = true, Name = name }.Start();
        }

        private void Post(Action action)
        {
            if (!_disposed)
                _ui.Post(state => { if (!_disposed) action(); }, null);
        }

        private void Notify()
        {
            Action changed = Changed;
            if (changed != null)
                changed();
        }

        public void Dispose()
        {
            _disposed = true;
            Cancel();
        }
    }
}
