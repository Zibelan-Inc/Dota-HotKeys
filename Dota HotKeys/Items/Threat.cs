using System;
using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.Items
{
    /// <summary>Algo que hacen algunos heroes y que cambia lo que conviene comprar.</summary>
    public sealed class Threat
    {
        public string Id { get; set; }
        public string NameEs { get; set; }
        public string NameEn { get; set; }
        /// <summary>Con que responde quien farmea, del mejor al peor, separado por espacios.</summary>
        public string Core { get; set; }
        /// <summary>Igual, un support.</summary>
        public string Support { get; set; }

        public string Name { get { return Txt.Get(NameEs, NameEn); } }
    }

    /// <summary>Un objeto que sirve contra los rivales de la partida.</summary>
    public sealed class Answer
    {
        public GameItem Item { get; internal set; }
        public Threat Threat { get; internal set; }
        /// <summary>Contra quienes, del que mas pesa al que menos.</summary>
        public List<HeroInfo> Rivals { get; internal set; }
        /// <summary>Cuanto conviene, de 0 a algo mas de 1.</summary>
        public double Weight { get; internal set; }
    }

    public static class Answers
    {
        /// <summary>Con menos no compensa cambiar de objetos.</summary>
        private const int Serious = 3;

        /// <summary>Lo que sirve contra esos rivales, de lo mas util a lo menos; cada objeto una vez.</summary>
        public static List<Answer> For(ItemTable table, IEnumerable<HeroInfo> rivals, bool support)
        {
            List<HeroInfo> all = rivals.Distinct().ToList();
            List<Answer> answers = new List<Answer>();
            foreach (Threat threat in table.Threats)
            {
                var who = all.Select(h => new { Hero = h, Points = Points(table, h, threat.Id) }).Where(h => h.Points > 0).OrderByDescending(h => h.Points).ToList();
                int total = who.Sum(h => h.Points);
                if (total < Serious)
                    continue;
                string[] keys = ((support ? threat.Support : threat.Core) ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < keys.Length; i++)
                {
                    GameItem item = table.Find(keys[i]);
                    if (item != null)
                        answers.Add(new Answer { Item = item, Threat = threat, Rivals = who.Select(h => h.Hero).ToList(), Weight = Math.Min(1.5, total / 4.0) * (1 - 0.15 * i) });
                }
            }
            return answers.GroupBy(a => a.Item.Key).Select(g => g.OrderByDescending(a => a.Weight).First()).OrderByDescending(a => a.Weight).ToList();
        }

        private static int Points(ItemTable table, HeroInfo hero, string threat)
        {
            string text;
            int points;
            if (!table.Heroes.TryGetValue(hero.Key, out text))
                return 0;
            foreach (string part in (text ?? "").Split(' '))
            {
                string[] pair = part.Split(':');
                if (pair.Length == 2 && pair[0] == threat && int.TryParse(pair[1], out points))
                    return points;
            }
            return 0;
        }
    }
}
