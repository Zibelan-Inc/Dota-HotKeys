using System;
using System.Collections.Generic;
using System.Globalization;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.Players
{
    /// <summary>No se puede seguir buscando; el texto es para el jugador.</summary>
    public sealed class SearchStopped : Exception
    {
        public SearchStopped(string message) : base(message) { }
    }

    /// <summary>
    /// Pregunta a OpenDota por un jugador. Quien tiene su historial oculto en Dota sale vacio.
    /// </summary>
    public sealed class PlayerSource
    {
        private const int Tries = 3;
        private readonly string _service;
        private readonly Func<string, WebReply> _get;
        private readonly Func<double, bool> _wait;

        /// <param name="wait">Espera esos segundos; falso si hay que dejarlo.</param>
        public PlayerSource(string service, Func<string, WebReply> get, Func<double, bool> wait)
        {
            _service = service;
            _get = get;
            _wait = wait;
        }

        /// <summary>Por que fallo lo ultimo que se pidio.</summary>
        public string Problem { get; private set; }

        /// <summary>Sus ultimas partidas, o null si no se pudo.</summary>
        public PlayerForm Recent(long account)
        {
            return Ask(account, "recentMatches", PlayerForm.FromRecent);
        }

        /// <summary>
        /// Los heroes que ha jugado, o null si no se pudo. Con significant=0 entran las de Turbo,
        /// que en las ultimas partidas ya vienen.
        /// </summary>
        public List<HeroForm> Heroes(long account)
        {
            return Ask(account, "heroes?significant=0", PlayerForm.ReadHeroes);
        }

        private T Ask<T>(long account, string what, Func<string, T> read) where T : class
        {
            string address = _service + "players/" + account.ToString(CultureInfo.InvariantCulture) + "/" + what;
            for (int i = 1; ; i++)
            {
                // Si ya se dejo la busqueda, no sale ni una pregunta mas.
                if (!_wait(0))
                    throw new OperationCanceledException();
                WebReply reply = _get(address);
                T result = reply.Status == 200 ? read(reply.Body) : null;
                if (result != null)
                    return result;
                if (reply.Status == 429 && (reply.Body ?? "").IndexOf("daily", StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new SearchStopped(Txt.Get("OpenDota no deja hacer más consultas hoy", "OpenDota allows no more requests today"));
                Problem = Txt.Get("OpenDota no responde bien (", "OpenDota is not answering properly (") + (reply.Status == 0 ? reply.Body : "HTTP " + reply.Status) + ")";
                // Un 404 o un 400 no se arreglan repitiendo.
                if (i == Tries || (reply.Status >= 400 && reply.Status < 500 && reply.Status != 429))
                    return null;
                if (!_wait(reply.Status == 429 ? 20 : 2))
                    throw new OperationCanceledException();
            }
        }
    }
}
