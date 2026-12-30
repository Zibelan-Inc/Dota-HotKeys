using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Class
{
    /// <summary>Medias de varias partidas.</summary>
    public sealed class MatchAverages
    {
        public int Count { get; internal set; }
        public int Wins { get; internal set; }
        /// <summary>Partidas en las que se sabe quien gano.</summary>
        public int Decided { get; internal set; }
        public double GoldPerMinute { get; internal set; }
        public double XpPerMinute { get; internal set; }
        public double LastHitsPerMinute { get; internal set; }
        public double? LastHitsAt10 { get; internal set; }
        public double? KillParticipation { get; internal set; }
        public double Deaths { get; internal set; }
        /// <summary>Null si ninguna tiene nota.</summary>
        public double? Score { get; internal set; }
        /// <summary>Solo de partidas con este heroe (npc_dota_hero_...); null si son de cualquiera.</summary>
        public string Hero { get; internal set; }
    }

    /// <summary>
    /// Las partidas del jugador, en %AppData%\Dota HotKeys\matches.json. No sale nada
    /// del ordenador.
    /// </summary>
    public sealed class MatchHistory
    {
        private const int Most = 1000;
        /// <summary>Con cuantas se hace la media.</summary>
        public const int Sample = 20;
        /// <summary>Con menos partidas de un heroe, su media no dice nada.</summary>
        public const int EnoughOfHero = 3;

        private readonly string _path;
        private readonly List<MatchRecord> _records = new List<MatchRecord>();

        /// <param name="notice">Lo que hay que contarle al jugador, o null.</param>
        public MatchHistory(string folder, out string notice)
        {
            notice = null;
            _path = Path.Combine(folder, "matches.json");
            if (!File.Exists(_path))
                return;
            try
            {
                List<MatchRecord> saved = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 }.Deserialize<List<MatchRecord>>(File.ReadAllText(_path));
                if (saved == null)
                    throw new FormatException(Txt.Get("está vacío", "it is empty"));
                _records.AddRange(saved.Where(r => r != null && r.Duration > 0));
            }
            catch (Exception ex)
            {
                string backup = SafeFile.KeepAside(_path);
                notice = Txt.Get("matches.json no se pudo leer (" + ex.Message + "). Copia en " + backup,
                                 "matches.json could not be read (" + ex.Message + "). Copy at " + backup);
            }
        }

        /// <summary>De la mas nueva a la mas antigua.</summary>
        public IList<MatchRecord> Records { get { return _records.AsReadOnly(); } }

        /// <summary>Guarda una partida. Falso si ya estaba: pasa al reabrir el programa en el resumen.</summary>
        public bool Add(MatchRecord record)
        {
            if (!record.Practice() && _records.Exists(r => r.MatchId == record.MatchId))
                return false;
            _records.Insert(0, record);
            if (_records.Count > Most)
                _records.RemoveRange(Most, _records.Count - Most);
            SafeFile.Write(_path, new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 }.Serialize(_records));
            return true;
        }

        /// <summary>
        /// Media de las ultimas partidas del mismo modo, o null si no hay ninguna. Las de
        /// bots se guardan, pero no cuentan: suben los numeros.
        /// </summary>
        /// <param name="except">Partida que no cuenta: la que se compara.</param>
        /// <param name="hero">Solo las de ese heroe; null para todas.</param>
        /// <param name="account">La cuenta del jugador; 0 si no se sabe.</param>
        public MatchAverages Average(bool turbo, MatchRecord except, string hero = null, long account = 0)
        {
            List<MatchRecord> sample = _records.Where(r => r.Turbo == turbo && r != except && MayBeOf(r, account) && !r.Practice() && (hero == null || r.Hero == hero))
                .Take(Sample).ToList();
            if (sample.Count == 0)
                return null;
            return new MatchAverages
            {
                Count = sample.Count,
                Wins = sample.Count(r => r.Won == true),
                Decided = sample.Count(r => r.Won.HasValue),
                GoldPerMinute = sample.Average(r => r.GoldPerMinute),
                XpPerMinute = sample.Average(r => r.XpPerMinute),
                LastHitsPerMinute = sample.Average(r => r.LastHitsPerMinute()),
                // Average salta los null, y da null si no hay ninguno.
                LastHitsAt10 = sample.Average(r => r.LastHitsAt10),
                KillParticipation = sample.Average(r => r.KillParticipation()),
                Deaths = sample.Average(r => r.Deaths),
                Score = sample.Average(r => r.Score),
                Hero = hero
            };
        }

        /// <summary>
        /// Partidas seguidas ganadas en ese modo, o perdidas si es negativo. Con un heroe, solo
        /// cuentan las suyas.
        /// </summary>
        public int Streak(bool turbo, string hero, long account = 0)
        {
            List<bool> results = _records.Where(r => r.Turbo == turbo && MayBeOf(r, account) && r.Won.HasValue && !r.Practice() && (hero == null || r.Hero == hero))
                .Select(r => r.Won.Value).ToList();
            if (results.Count == 0)
                return 0;
            int length = results.TakeWhile(won => won == results[0]).Count();
            return results[0] ? length : -length;
        }

        /// <summary>En un PC pueden jugar dos cuentas. Las antiguas no dicen de cual son, y valen.</summary>
        private static bool MayBeOf(MatchRecord record, long account)
        {
            return account <= 0 || record.Account <= 0 || record.Account == account;
        }

        /// <summary>
        /// Con que se compara una partida: con las del mismo heroe si hay bastantes y, si no,
        /// con todas. Un support no farmea como un carry.
        /// </summary>
        public MatchAverages Usual(MatchRecord record)
        {
            MatchAverages same = Average(record.Turbo, record, record.Hero, record.Account);
            return same != null && same.Count >= EnoughOfHero ? same : Average(record.Turbo, record, null, record.Account);
        }
    }
}
