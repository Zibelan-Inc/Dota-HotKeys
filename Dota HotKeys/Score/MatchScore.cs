using System;
using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Items;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Score
{
    /// <summary>
    /// La nota de una partida, de 1 a 100, hecha solo con los numeros del jugador. Cada cosa se
    /// compara con la gente que juega ese heroe, si hay datos, o con lo normal del rol.
    /// 50 es una partida corriente. Ganar cuenta, pero no manda.
    /// </summary>
    public static class MatchScore
    {
        public const string Gold = "gold", Xp = "xp", LastHits = "lh", LastHitsAt10 = "lh10", Deaths = "deaths", Fights = "fights", Unspent = "unspent";

        /// <summary>En menos no da tiempo a nada.</summary>
        private const int Shortest = 10 * 60;
        private const int GoodFrom = 62, BadUpTo = 42, MostShown = 3;

        /// <summary>Lo normal de cada rol en una partida clasificatoria: valor y cuanto varia. Son aproximados.</summary>
        private sealed class Usual
        {
            public double Gold, GoldBy, Xp, XpBy, Hits, HitsBy, At10, At10By, Dies, DiesBy, Fights, FightsBy;
        }

        private static readonly Usual Carry = new Usual { Gold = 560, GoldBy = 120, Xp = 650, XpBy = 130, Hits = 6.3, HitsBy = 1.7, At10 = 50, At10By = 16, Dies = 1.7, DiesBy = 0.8, Fights = 0.47, FightsBy = 0.14 };
        private static readonly Usual Mid = new Usual { Gold = 540, GoldBy = 115, Xp = 690, XpBy = 140, Hits = 5.5, HitsBy = 1.6, At10 = 48, At10By = 15, Dies = 1.8, DiesBy = 0.8, Fights = 0.54, FightsBy = 0.14 };
        private static readonly Usual Offlane = new Usual { Gold = 460, GoldBy = 100, Xp = 580, XpBy = 125, Hits = 4.2, HitsBy = 1.4, At10 = 36, At10By = 13, Dies = 2.0, DiesBy = 0.8, Fights = 0.55, FightsBy = 0.14 };
        private static readonly Usual Support = new Usual { Gold = 315, GoldBy = 70, Xp = 430, XpBy = 100, Hits = 1.4, HitsBy = 0.8, At10 = 8, At10By = 8, Dies = 2.3, DiesBy = 0.9, Fights = 0.57, FightsBy = 0.14 };
        /// <summary>En Turbo el oro y la experiencia van a mas del doble de paso; aqui, lo que se nota al final.</summary>
        private const double TurboGold = 1.7, TurboXp = 1.6;

        /// <summary>El rol con el que se mide. Si puede ser mas de uno, lo dicen los last hits.</summary>
        public static Position RoleFor(MatchRecord r, Position guess)
        {
            bool core = (guess & Position.Core) != 0, support = (guess & Position.Support) != 0;
            if (core == support)
                core = r.LastHitsPerMinute() >= 2.8;
            if (!core)
                return Position.Support;
            foreach (Position one in new[] { Position.Carry, Position.Mid, Position.Offlane })
            {
                if ((guess & one) != 0)
                    return one;
            }
            return Position.Carry;
        }

        /// <summary>Le pone la nota a la partida. Las de practica y las muy cortas se quedan sin ella.</summary>
        /// <param name="norms">Los numeros de la gente con ese heroe, o null.</param>
        public static void Grade(MatchRecord r, Position guess, HeroNorms norms)
        {
            if (r.Practice() || r.Duration < Shortest)
                return;
            Position role = RoleFor(r, guess);
            bool support = role == Position.Support;
            Usual u = support ? Support : role == Position.Mid ? Mid : role == Position.Offlane ? Offlane : Carry;
            HeroNorms people = r.Turbo ? null : norms;
            double gold = r.Turbo ? TurboGold : 1, xp = r.Turbo ? TurboXp : 1, tens = r.Duration / 600.0;

            List<ScorePart> parts = new List<ScorePart>
            {
                Part(Gold, r.GoldPerMinute, support ? 10 : 20, u.Gold * gold, u.GoldBy * gold, people, support, "gold_per_min", 1),
                Part(Xp, r.XpPerMinute, support ? 15 : 10, u.Xp * xp, u.XpBy * xp, people, support, "xp_per_min", 1),
                Part(Deaths, r.Deaths / tens, support ? 25 : 20, u.Dies, -u.DiesBy, people, support, "deaths_per_min", 10)
            };
            if (!support)
            {
                parts.Add(Part(LastHits, r.LastHitsPerMinute(), 8, u.Hits, u.HitsBy, people, false, "last_hits_per_min", 1));
                if (r.LastHitsAt10.HasValue)
                    parts.Add(Part(LastHitsAt10, r.LastHitsAt10.Value, 12, u.At10, u.At10By, null, false, null, 1));
            }
            double? fights = r.KillParticipation();
            if (fights.HasValue)
                parts.Add(Part(Fights, 100 * fights.Value, support ? 30 : 15, 100 * u.Fights, 100 * u.FightsBy, null, support, null, 1));

            double sum = parts.Sum(p => p.Points * p.Weight), weight = parts.Sum(p => p.Weight);
            if (r.Won.HasValue)
            {
                sum += (r.Won.Value ? 80 : 32) * 18;
                weight += 18;
            }
            double score = sum / weight;
            // Morir con oro que se pudo gastar es un descuido aparte: tres puntos cada vez.
            int wasted = r.DeathLog == null ? 0 : r.DeathLog.Count(d => d.Unspent() >= DeathNote.MuchGold);
            if (wasted > 0)
            {
                score -= Math.Min(9, 3 * wasted);
                parts.Add(new ScorePart { Id = Unspent, Value = wasted, Points = Math.Max(0, 40 - 10 * wasted), Weight = 10 });
            }
            r.Role = Positions.Name(role);
            r.Score = Math.Max(1, Math.Min(100, (int)Math.Round(score)));
            r.Parts = parts;
        }

        /// <param name="by">Cuanto varia de una persona a otra; negativo si es mejor tener menos.</param>
        /// <param name="scale">De la medida de OpenDota a la de aqui.</param>
        private static ScorePart Part(string id, double value, double weight, double usual, double by, HeroNorms people, bool support, string what, double scale)
        {
            double? beats = people == null ? null : people.Beats(support, what, value / scale), middle = people == null ? null : people.Usual(support, what);
            double points = beats.HasValue && middle.HasValue ? 100 * (by < 0 ? 1 - beats.Value : beats.Value) : 100 / (1 + Math.Exp(-1.6 * (value - usual) / by));
            // Nadie saca un cero en algo, ni un cien.
            return new ScorePart { Id = id, Value = value, Usual = middle.HasValue ? middle.Value * scale : usual, Points = Math.Max(4, Math.Min(97, points)), Weight = weight };
        }

        /// <summary>Lo que hizo bien, de lo que mas conto a lo que menos.</summary>
        public static List<ScorePart> Good(MatchRecord r)
        {
            return Pick(r, p => p.Points >= GoodFrom, p => (p.Points - 50) * p.Weight);
        }

        /// <summary>Lo que mas puntos le costo.</summary>
        public static List<ScorePart> Improve(MatchRecord r)
        {
            return Pick(r, p => p.Points <= BadUpTo, p => (50 - p.Points) * p.Weight);
        }

        private static List<ScorePart> Pick(MatchRecord r, Func<ScorePart, bool> which, Func<ScorePart, double> order)
        {
            if (r.Parts == null)
                return new List<ScorePart>();
            List<ScorePart> chosen = r.Parts.Where(which).OrderByDescending(order).ToList();
            // Los last hits y el oro dicen casi lo mismo: con uno basta.
            if (chosen.Exists(p => p.Id == LastHitsAt10) || chosen.Exists(p => p.Id == Gold))
                chosen.RemoveAll(p => p.Id == LastHits);
            return chosen.Take(MostShown).ToList();
        }
    }
}
