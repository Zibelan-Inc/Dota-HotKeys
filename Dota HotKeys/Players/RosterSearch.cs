using System;
using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.Players
{
    public sealed class ScoutedPlayer
    {
        public LivePlayer Player { get; internal set; }
        /// <summary>Como viene, o null si aun no se sabe.</summary>
        public PlayerForm Form { get; internal set; }
        /// <summary>Se busco y no se pudo.</summary>
        public bool Failed { get; internal set; }
        /// <summary>Es el propio jugador.</summary>
        public bool Self { get; internal set; }
    }

    /// <summary>Los jugadores de una partida, con lo que se sabe de cada uno. No cambia.</summary>
    public sealed class Roster
    {
        internal Roster(string matchId, IEnumerable<ScoutedPlayer> players)
        {
            MatchId = matchId;
            Players = players.ToList();
            ScoutedPlayer self = Players.FirstOrDefault(p => p.Self);
            Radiant = self == null || self.Player.Radiant;
        }

        public string MatchId { get; private set; }
        public IList<ScoutedPlayer> Players { get; private set; }
        /// <summary>El jugador es de Radiant.</summary>
        public bool Radiant { get; private set; }

        public List<ScoutedPlayer> Side(bool own)
        {
            return Players.Where(p => p.Player.Radiant == Radiant == own).ToList();
        }

        /// <summary>El mismo, con la racha del propio jugador puesta al dia.</summary>
        public Roster WithOwn(Func<PlayerForm, PlayerForm> update)
        {
            return new Roster(MatchId, Players.Select(p => p.Self && p.Form != null ? new ScoutedPlayer { Player = p.Player, Form = update(p.Form), Self = true } : p));
        }

        /// <summary>Que parte de sus ultimas partidas gana un equipo, de 0 a 100; null si no se sabe.</summary>
        public double? WinRate(bool own)
        {
            List<PlayerForm> forms = Side(own).Where(p => p.Form != null && p.Form.Recent.Count > 0).Select(p => p.Form).ToList();
            return forms.Count == 0 ? (double?)null : 100.0 * forms.Sum(f => f.Wins) / forms.Sum(f => f.Recent.Count);
        }
    }

    /// <summary>
    /// Averigua quien juega una partida y como viene cada uno. Solo se usa cuando ya acabo la
    /// seleccion de heroes: antes, ni Steam dice quienes son ni el programa lo pregunta.
    /// </summary>
    public sealed class RosterSearch
    {
        /// <summary>Lo que se insiste para encontrar a los jugadores: hasta que la partida anda.</summary>
        private const double Patience = 420;
        private const double Quick = 3, Slow = 15, QuickFor = 150;
        private const int HeroPolls = 40;
        private const int MostFailures = 3;

        private readonly string _matchId;
        private readonly long _self;
        private readonly Func<string> _server;
        private readonly Func<string, string> _address;
        private readonly PlayerSource _source;
        private readonly Func<string, WebReply> _get;
        private readonly Func<double> _now;
        private readonly Func<double, bool> _wait;
        private List<ScoutedPlayer> _players = new List<ScoutedPlayer>();
        private Action<Roster> _changed;

        /// <param name="self">Cuenta del propio jugador.</param>
        /// <param name="server">Servidor de la partida, o null si aun no se sabe.</param>
        /// <param name="address">Direccion de Steam para ese servidor.</param>
        /// <param name="wait">Espera esos segundos; falso si hay que dejarlo.</param>
        public RosterSearch(string matchId, long self, Func<string> server, Func<string, string> address, PlayerSource source,
            Func<string, WebReply> get, Func<double> now, Func<double, bool> wait)
        {
            _matchId = matchId;
            _self = self;
            _server = server;
            _address = address;
            _source = source;
            _get = get;
            _now = now;
            _wait = wait;
        }

        /// <summary>Por que no se llego al final, o null.</summary>
        public string Problem { get; private set; }

        /// <param name="changed">Se llama cada vez que se sabe algo mas.</param>
        public void Run(Action<Roster> changed)
        {
            _changed = changed;
            try
            {
                FindPlayers();
                Fill();
                FindHeroes();
            }
            catch (SearchStopped stop)
            {
                Problem = stop.Message;
                foreach (ScoutedPlayer p in _players.Where(p => p.Form == null))
                    p.Failed = true;
                Tell();
            }
            // Acabo la partida, o se cierra el programa.
            catch (OperationCanceledException) { }
        }

        private void Tell()
        {
            if (_players.Count > 0)
                _changed(new Roster(_matchId, _players.Select(p => new ScoutedPlayer { Player = p.Player, Form = p.Form, Failed = p.Failed, Self = p.Self })));
        }

        private void Pause(double seconds)
        {
            if (!_wait(seconds))
                throw new OperationCanceledException();
        }

        private void FindPlayers()
        {
            double started = _now();
            while (true)
            {
                string why;
                LiveMatch match = Ask(out why);
                if (match != null && match.Players.Count > 0)
                {
                    _players = match.Players.Select(p => new ScoutedPlayer { Player = p, Self = p.Account == _self }).ToList();
                    Tell();
                    return;
                }
                double spent = _now() - started;
                if (spent > Patience)
                    throw new SearchStopped(why ?? Txt.Get("Steam no dice quién juega esta partida", "Steam does not say who plays this match"));
                Pause(spent < QuickFor ? Quick : Slow);
            }
        }

        /// <summary>Lo que dice Steam de esta partida, o null y el motivo.</summary>
        private LiveMatch Ask(out string why)
        {
            why = null;
            string server = _server();
            if (server == null)
            {
                why = Txt.Get("Dota no ha apuntado en qué servidor juegas", "Dota has not written down which server you play on");
                return null;
            }
            WebReply reply = _get(_address(server));
            if (reply.Status == 401 || reply.Status == 403)
                throw new SearchStopped(Txt.Get("Steam no acepta tu clave", "Steam does not accept your key"));
            if (reply.Status == 429)
                Pause(30);
            if (reply.Status != 200)
            {
                // Steam contesta 400 a menudo mientras la partida se prepara.
                why = Txt.Get("Steam no responde bien (", "Steam is not answering properly (") + (reply.Status == 0 ? reply.Body : "HTTP " + reply.Status) + ")";
                return null;
            }
            LiveMatch match = LiveMatch.Parse(reply.Body);
            // Lo apuntado puede ser todavia de la partida anterior.
            return match.MatchId == _matchId ? match : null;
        }

        private void Fill()
        {
            int failures = 0;
            foreach (ScoutedPlayer p in _players)
            {
                if (p.Player.Account <= 0)
                {
                    p.Failed = true;
                    continue;
                }
                p.Form = _source.Recent(p.Player.Account);
                p.Failed = p.Form == null;
                failures = p.Failed ? failures + 1 : 0;
                if (failures == MostFailures)
                    throw new SearchStopped(_source.Problem);
                Tell();
            }
            foreach (ScoutedPlayer p in _players.Where(p => p.Form != null))
            {
                List<HeroForm> heroes = _source.Heroes(p.Player.Account);
                if (heroes == null)
                    continue;
                p.Form = p.Form.WithHeroes(heroes);
                Tell();
            }
        }

        /// <summary>Steam va unos dos minutos por detras: los heroes llegan mas tarde que los jugadores.</summary>
        private void FindHeroes()
        {
            for (int i = 0; i < HeroPolls && _players.Any(p => p.Player.HeroId == 0 && p.Player.Account > 0); i++)
            {
                Pause(Slow);
                string why;
                LiveMatch match = Ask(out why);
                if (match == null)
                    continue;
                bool any = false;
                foreach (ScoutedPlayer p in _players)
                {
                    LivePlayer now = match.Players.FirstOrDefault(n => n.Account == p.Player.Account && n.Radiant == p.Player.Radiant);
                    if (now == null || now.HeroId == p.Player.HeroId || p.Player.Account <= 0)
                        continue;
                    p.Player = now;
                    any = true;
                }
                if (any)
                    Tell();
            }
        }
    }
}
