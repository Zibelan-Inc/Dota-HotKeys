using System;
using System.Collections.Generic;
using System.Globalization;
using Dota_HotKeys.Score;

namespace Dota_HotKeys.Timers
{
    /// <summary>Una muerte del jugador, con lo que se sabia justo antes.</summary>
    public sealed class DeathNote
    {
        /// <summary>Con menos, el oro sin gastar no habria cambiado nada.</summary>
        public const int MuchGold = 1000;

        /// <summary>Hora de la partida.</summary>
        public int At { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        /// <summary>El oro que llevaba.</summary>
        public int Gold { get; set; }
        /// <summary>Lo que hacia bien en guardar para el buyback; 0 si aun no tocaba.</summary>
        public int Kept { get; set; }

        /// <summary>El oro que pudo gastar antes de morir.</summary>
        public int Unspent()
        {
            return Math.Max(0, Gold - Kept);
        }
    }

    /// <summary>Los numeros de una partida acabada, tal como se guardan.</summary>
    public sealed class MatchRecord
    {
        public string MatchId { get; set; }
        /// <summary>Cuenta que la jugo; 0 en las guardadas antes de la 2.6.</summary>
        public long Account { get; set; }
        /// <summary>Cuando acabo, en hora universal: "2026-12-25T05:14:25Z".</summary>
        public string EndedAt { get; set; }
        /// <summary>Nombre interno del heroe.</summary>
        public string Hero { get; set; }
        /// <summary>"radiant" o "dire"; null en las guardadas antes de la 2.5.</summary>
        public string Team { get; set; }
        /// <summary>Null si el juego no dijo quien gano.</summary>
        public bool? Won { get; set; }
        public bool Turbo { get; set; }
        /// <summary>Duracion en segundos.</summary>
        public int Duration { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public int Assists { get; set; }
        /// <summary>Muertes que hizo el equipo entero.</summary>
        public int TeamKills { get; set; }
        public int LastHits { get; set; }
        public int Denies { get; set; }
        public int GoldPerMinute { get; set; }
        public int XpPerMinute { get; set; }
        /// <summary>Last hits al minuto 10. Null si no se siguio ese momento.</summary>
        public int? LastHitsAt10 { get; set; }
        /// <summary>
        /// Las muertes que se vieron. Pueden ser menos que <see cref="Deaths"/>, si hubo un
        /// corte; null en las guardadas antes de la 2.5.
        /// </summary>
        public List<DeathNote> DeathLog { get; set; }
        /// <summary>La nota, de 1 a 100. Null en las de practica, las muy cortas y las de antes de la 2.7.</summary>
        public int? Score { get; set; }
        /// <summary>De que rol se puso: "Carry", "Mid", "Offlane" o "Support".</summary>
        public string Role { get; set; }
        /// <summary>De que sale la nota.</summary>
        public List<ScorePart> Parts { get; set; }

        /// <summary>Demo, bots y salas propias: Dota les pone siempre el numero 0.</summary>
        public bool Practice()
        {
            return MatchId == "0";
        }

        public double LastHitsPerMinute()
        {
            return Duration > 0 ? LastHits * 60.0 / Duration : 0;
        }

        /// <summary>En que parte de las muertes del equipo estuvo, de 0 a 1.</summary>
        public double? KillParticipation()
        {
            return TeamKills > 0 ? (double?)Math.Min(1.0, (double)(Kills + Assists) / TeamKills) : null;
        }
    }

    /// <summary>Sigue los numeros del jugador y los entrega cuando la partida acaba.</summary>
    public sealed class MatchRecorder
    {
        private const int Ten = 10 * 60;
        /// <summary>Lo mas corto no dice nada: pruebas y partidas anuladas.</summary>
        private const int Shortest = 5 * 60;

        private string _matchId;
        private int _lastGameTime;
        private int _lastClock;
        private int? _lastHitsAt10;
        private int _finishedSeen;
        private bool _done;
        private List<DeathNote> _deaths = new List<DeathNote>();
        private int? _lastDeaths;
        // Lo ultimo que se vio con el heroe vivo.
        private DeathNote _alive;

        /// <summary>La partida acabo. Sale una vez por partida.</summary>
        public event Action<MatchRecord> Finished;

        public void Apply(GsiSnapshot s, bool turbo)
        {
            // Las de practica llevan todas el mismo numero: ahi se nota por el salto atras.
            if (s.MatchId != _matchId || (s.MatchId == "0" && s.GameTime < _lastGameTime - 30))
            {
                _matchId = s.MatchId;
                _lastHitsAt10 = null;
                _finishedSeen = 0;
                _done = false;
                _deaths = new List<DeathNote>();
                _lastDeaths = null;
                _alive = null;
                _lastClock = int.MinValue;
            }
            _lastGameTime = s.GameTime;
            // Los datos llegan cada medio segundo: si entre uno y otro paso el 10:00, vale.
            if (s.HasStats && s.ClockTime >= Ten && s.ClockTime < Ten + 15 && _lastClock < Ten && _lastClock >= Ten - 15)
                _lastHitsAt10 = s.LastHits;
            FollowDeaths(s, turbo);
            _lastClock = s.ClockTime;

            if (_done || !s.Finished || !s.HasStats || s.Hero.Length == 0)
                return;
            // El ganador puede llegar un mensaje despues que el final.
            if (s.Winner.Length == 0 && ++_finishedSeen < 4)
                return;
            _done = true;
            Action<MatchRecord> finished = Finished;
            if (s.ClockTime >= Shortest && finished != null)
                finished(Read(s, turbo));
        }

        /// <summary>
        /// Muere cuando sube su contador: estar muerto sin que suba es la Egida o la
        /// reencarnacion del Wraith King.
        /// </summary>
        private void FollowDeaths(GsiSnapshot s, bool turbo)
        {
            if (!s.InMatch || !s.HasStats || s.Hero.Length == 0)
                return;
            // Tras un corte no se sabe cuando ni donde murio.
            if (_lastDeaths.HasValue && s.Deaths == _lastDeaths.Value + 1 && s.ClockTime - _lastClock <= 15 && _alive != null)
                _deaths.Add(new DeathNote { At = s.ClockTime, X = _alive.X, Y = _alive.Y, Gold = _alive.Gold, Kept = _alive.Kept });
            _lastDeaths = s.Deaths;
            if (s.HeroDead || !s.Place.HasValue)
                return;
            bool keeps = s.ClockTime >= OwnWatch.KeepGoldFrom(turbo, Position.Core) && s.BuybackCooldown == 0;
            _alive = new DeathNote { X = (int)s.Place.Value.X, Y = (int)s.Place.Value.Y, Gold = s.Gold, Kept = keeps ? OwnWatch.GoldToKeep(s, turbo) : 0 };
        }

        private MatchRecord Read(GsiSnapshot s, bool turbo)
        {
            return new MatchRecord
            {
                MatchId = s.MatchId,
                Account = s.Account,
                EndedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                Hero = s.Hero,
                Team = s.Team,
                Won = s.Winner.Length == 0 || s.Team.Length == 0 ? (bool?)null : s.Winner == s.Team,
                Turbo = turbo,
                Duration = s.ClockTime,
                Kills = s.Kills,
                Deaths = s.Deaths,
                Assists = s.Assists,
                TeamKills = s.Team == "dire" ? s.DireKills : s.RadiantKills,
                LastHits = s.LastHits,
                Denies = s.Denies,
                GoldPerMinute = s.GoldPerMinute,
                XpPerMinute = s.XpPerMinute,
                LastHitsAt10 = _lastHitsAt10,
                DeathLog = _deaths
            };
        }
    }
}
