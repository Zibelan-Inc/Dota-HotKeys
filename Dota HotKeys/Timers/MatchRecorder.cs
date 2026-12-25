using System;
using System.Globalization;

namespace Dota_HotKeys.Timers
{
    /// <summary>Los numeros de una partida acabada, tal como se guardan.</summary>
    public sealed class MatchRecord
    {
        public string MatchId { get; set; }
        /// <summary>Cuando acabo, en hora universal: "2026-12-25T05:14:25Z".</summary>
        public string EndedAt { get; set; }
        /// <summary>Nombre interno del heroe.</summary>
        public string Hero { get; set; }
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
                _lastClock = int.MinValue;
            }
            _lastGameTime = s.GameTime;
            // Los datos llegan cada medio segundo: si entre uno y otro paso el 10:00, vale.
            if (s.HasStats && s.ClockTime >= Ten && s.ClockTime < Ten + 15 && _lastClock < Ten && _lastClock >= Ten - 15)
                _lastHitsAt10 = s.LastHits;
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

        private MatchRecord Read(GsiSnapshot s, bool turbo)
        {
            return new MatchRecord
            {
                MatchId = s.MatchId,
                EndedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                Hero = s.Hero,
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
                LastHitsAt10 = _lastHitsAt10
            };
        }
    }
}
