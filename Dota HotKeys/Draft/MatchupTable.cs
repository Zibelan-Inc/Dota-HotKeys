using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Web.Script.Serialization;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.Draft
{
    /// <summary>
    /// Cuantas partidas ha jugado cada heroe contra cada otro y cuantas gano. De ahi sale
    /// la ventaja: lo que gana de mas contra ese rival, quitando lo buenos que son los dos
    /// en general.
    /// </summary>
    public sealed class MatchupTable
    {
        /// <summary>
        /// Partidas a favor de "no hay ventaja" que se suman a cada pareja. Con pocas
        /// partidas la ventaja es casi toda suerte: asi se queda cerca de cero.
        /// </summary>
        public const int PairDoubt = 600;
        private const int HeroDoubt = 200;

        // Por HeroInfo.Number, que empieza en 1.
        private readonly int[,] _games;
        private readonly int[,] _wins;
        private readonly long[] _heroGames;
        private readonly long[] _heroWins;
        private long _seen;

        public MatchupTable()
        {
            int size = HeroCatalog.All.Count + 1;
            _games = new int[size, size];
            _wins = new int[size, size];
            _heroGames = new long[size];
            _heroWins = new long[size];
        }

        private MatchupTable(MatchupTable other)
        {
            _games = (int[,])other._games.Clone();
            _wins = (int[,])other._wins.Clone();
            _heroGames = (long[])other._heroGames.Clone();
            _heroWins = (long[])other._heroWins.Clone();
            _seen = other._seen;
            TakenAt = other.TakenAt;
        }

        /// <summary>Cuando se descargaron (UTC).</summary>
        public DateTime TakenAt { get; set; }

        /// <summary>Partidas contadas: en cada una hay 25 parejas de rivales.</summary>
        public int Matches { get { return (int)(_seen / 25); } }

        public MatchupTable Copy()
        {
            return new MatchupTable(this);
        }

        /// <summary>Suma partidas entre dos heroes, por su numero de Valve.</summary>
        /// <param name="wins">Las que gano el primero.</param>
        public void Add(int heroId, int enemyId, int games, int wins)
        {
            if (games <= 0 || wins < 0 || wins > games || heroId == enemyId)
                return;
            _seen += games;
            HeroInfo hero = HeroCatalog.FindId(heroId), enemy = HeroCatalog.FindId(enemyId);
            // Un heroe que salio despues que esta version: se cuenta la partida y nada mas.
            if (hero == null || enemy == null)
                return;
            AddSide(hero.Number, enemy.Number, games, wins);
            AddSide(enemy.Number, hero.Number, games, games - wins);
        }

        private void AddSide(int hero, int enemy, int games, int wins)
        {
            _games[hero, enemy] += games;
            _wins[hero, enemy] += wins;
            _heroGames[hero] += games;
            _heroWins[hero] += wins;
        }

        public int Games(HeroInfo hero, HeroInfo enemy)
        {
            return _games[hero.Number, enemy.Number];
        }

        /// <summary>Lo que gana el heroe en general, de 0 a 1.</summary>
        public double WinRate(HeroInfo hero)
        {
            // Cada partida suya esta cinco veces, una por rival.
            return (_heroWins[hero.Number] / 5.0 + HeroDoubt / 2.0) / (_heroGames[hero.Number] / 5.0 + HeroDoubt);
        }

        /// <summary>
        /// Lo que gana de mas (o de menos) contra ese rival, de -1 a 1. Es simetrica: lo que
        /// uno gana lo pierde el otro.
        /// </summary>
        public double Advantage(HeroInfo hero, HeroInfo enemy)
        {
            int games = Games(hero, enemy);
            if (games == 0)
                return 0;
            double expected = 1 / (1 + Math.Exp(Logit(WinRate(enemy)) - Logit(WinRate(hero))));
            return (_wins[hero.Number, enemy.Number] - games * expected) / (games + PairDoubt);
        }

        private static double Logit(double p)
        {
            return Math.Log(p / (1 - p));
        }

        // ---- Archivo ----

        private sealed class Saved
        {
            public string TakenAt { get; set; }
            /// <summary>Heroe, rival, partidas y victorias del heroe, seguidos.</summary>
            public List<int> Rows { get; set; }
        }

        public void Save(string path)
        {
            List<int> rows = new List<int>();
            IList<HeroInfo> all = HeroCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                for (int j = i + 1; j < all.Count; j++)
                {
                    int games = Games(all[i], all[j]);
                    if (games > 0)
                        rows.AddRange(new[] { all[i].Id, all[j].Id, games, _wins[all[i].Number, all[j].Number] });
                }
            }
            Saved saved = new Saved { TakenAt = TakenAt.ToString("o", CultureInfo.InvariantCulture), Rows = rows };
            SafeFile.Write(path, new JavaScriptSerializer { MaxJsonLength = MaxLength }.Serialize(saved));
        }

        private const int MaxLength = 32 * 1024 * 1024;

        /// <summary>Lo guardado, o null si no hay o no se entiende: se puede volver a descargar.</summary>
        public static MatchupTable Load(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return null;
                Saved saved = new JavaScriptSerializer { MaxJsonLength = MaxLength }.Deserialize<Saved>(File.ReadAllText(path));
                MatchupTable table = new MatchupTable
                {
                    TakenAt = DateTime.Parse(saved.TakenAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
                };
                for (int i = 0; i + 3 < saved.Rows.Count; i += 4)
                    table.Add(saved.Rows[i], saved.Rows[i + 1], saved.Rows[i + 2], saved.Rows[i + 3]);
                return table.Matches > 0 ? table : null;
            }
            catch (Exception ex)
            {
                AppLog.Add(Txt.Get("No se pudieron leer los datos de héroes: ", "Could not read the hero data: ") + ex.Message);
                return null;
            }
        }
    }
}
