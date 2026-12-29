using System;
using System.Collections.Generic;
using System.Linq;

namespace Dota_HotKeys.Items
{
    /// <summary>Un objeto del plan.</summary>
    public sealed class PlanStep
    {
        public GameItem Item { get; internal set; }
        /// <summary>En que parte de las partidas se hizo, de 0 a 1.</summary>
        public double Share { get; internal set; }
        /// <summary>A que minuto lo tenia la mitad; null si no se sabe.</summary>
        public int? Minute { get; internal set; }
        /// <summary>El rival contra el que sirve, o null si solo es lo normal del heroe.</summary>
        public Answer Against { get; internal set; }
    }

    /// <summary>
    /// Que comprar despues, aprendido de las partidas de otros: se miran las que mas se
    /// parecen a la del jugador y que hicieron a continuacion. Asi el plan sigue a lo que el
    /// jugador ya tiene, y no mezcla dos caminos distintos.
    /// </summary>
    public sealed class ItemPlan
    {
        /// <summary>Lo mas barato no es un objeto que haya que planear.</summary>
        private const int Cheapest = 400;
        /// <summary>De los que son pieza de otro: si casi siempre acaban dentro, no son un final.</summary>
        private const double KeptAlone = 0.4;
        /// <summary>Con la mitad de su precio en piezas, ya se empezo.</summary>
        private const double Started = 0.35;
        private const int Length = 7;
        /// <summary>Estos salen siempre; los siguientes, solo si los hizo alguien que iba por el mismo camino.</summary>
        private const int Near = 3;
        /// <summary>Lo barato que no se compro a tiempo ya no se compra: diez minutos despues no se aconseja.</summary>
        private const int Cheap = 1000, Late = 10 * 60;
        private int? _now;

        private readonly ItemTable _table;
        private readonly List<List<Purchase>> _paths;
        private readonly List<BuildMatch> _matches;
        private readonly Dictionary<string, double> _against;
        private readonly Dictionary<string, Answer> _answers;

        /// <param name="matches">Las de un solo rol.</param>
        /// <param name="answers">Lo que sirve contra los rivales; puede ir vacio.</param>
        public ItemPlan(List<BuildMatch> matches, ItemTable table, IEnumerable<Answer> answers)
        {
            _table = table;
            _matches = matches;
            _answers = answers.GroupBy(a => a.Item.Key).ToDictionary(g => g.Key, g => g.First());
            _against = _answers.ToDictionary(a => a.Key, a => 1 + a.Value.Weight);
            _paths = Paths();
        }

        /// <summary>De cada partida, lo que se quedo hecho, en orden: sin gastos ni piezas.</summary>
        private List<List<Purchase>> Paths()
        {
            List<List<Purchase>> all = _matches.Select(m => m.Bought.Where(b => IsGoal(_table.Find(b.Key)))
                .GroupBy(b => b.Key).Select(g => g.First()).ToList()).ToList();
            // Cuantas veces se compro cada uno y cuantas no acabo dentro de otro mayor.
            Dictionary<string, int> bought = new Dictionary<string, int>(), kept = new Dictionary<string, int>();
            List<List<Purchase>> finals = new List<List<Purchase>>();
            foreach (List<Purchase> path in all)
            {
                List<Purchase> final = path.Where(b => !path.Any(o => _table.Contains(o.Key, b.Key))).ToList();
                finals.Add(final);
                foreach (Purchase b in path)
                    Add(bought, b.Key);
                foreach (Purchase b in final)
                    Add(kept, b.Key);
            }
            return finals.Select(f => f.Where(b => kept[b.Key] >= KeptAlone * bought[b.Key]).ToList()).ToList();
        }

        private static void Add(Dictionary<string, int> counts, string key)
        {
            int n;
            counts.TryGetValue(key, out n);
            counts[key] = n + 1;
        }

        internal static bool IsGoal(GameItem item)
        {
            return item != null && !item.Spent && item.Cost >= Cheapest;
        }

        public int Games { get { return _matches.Count; } }

        /// <summary>
        /// Lo que toca, en orden, desde lo que ya se tiene: el primero es el siguiente.
        /// </summary>
        /// <param name="done">Lo que el jugador tiene o tuvo en esta partida.</param>
        /// <param name="bag">Lo que tiene ahora, o null.</param>
        /// <param name="now">El segundo de la partida, o null para el plan desde cero.</param>
        public List<PlanStep> Steps(IEnumerable<string> done, Bag bag, int? now = null)
        {
            _now = now;
            HashSet<string> have = new HashSet<string>(done);
            List<PlanStep> steps = new List<PlanStep>();
            while (steps.Count < Length)
            {
                string next = Next(have, steps.Count == 0 ? bag : null, steps.Count >= Near);
                if (next == null)
                    break;
                have.Add(next);
                steps.Add(Step(next));
            }
            return steps;
        }

        private PlanStep Step(string key)
        {
            List<int> minutes = _paths.SelectMany(p => p).Where(b => b.Key == key && b.At.HasValue).Select(b => b.At.Value / 60).OrderBy(m => m).ToList();
            Answer answer;
            _answers.TryGetValue(key, out answer);
            return new PlanStep
            {
                Item = _table.Find(key),
                Share = Share(key),
                Minute = minutes.Count == 0 ? (int?)null : minutes[minutes.Count / 2],
                Against = answer
            };
        }

        /// <summary>En que parte de las partidas se hizo, de 0 a 1.</summary>
        public double Share(string key)
        {
            return _paths.Count == 0 ? 0 : (double)_paths.Count(p => p.Any(b => b.Key == key)) / _paths.Count;
        }

        /// <summary>Ya se tiene, se tuvo, esta dentro de otro o son unas segundas botas.</summary>
        private bool Covered(string key, HashSet<string> have)
        {
            if (have.Contains(key) || have.Any(h => _table.Contains(h, key)))
                return true;
            // Con unas botas hechas, otras iguales no hacen falta; las que se hacen con ellas, si.
            return _table.IsBoots(key) && have.Any(h => _table.IsBoots(h) && !_table.Contains(key, h) && _table.Find(h).Cost + 500 >= _table.Find(key).Cost);
        }

        private bool Missed(Purchase b)
        {
            return _now.HasValue && b.At.HasValue && b.At.Value + Late < _now.Value && _table.Find(b.Key).Cost < Cheap;
        }

        private string Next(HashSet<string> have, Bag bag, bool strict)
        {
            int goals = strict ? have.Count(k => _paths.Any(p => p.Any(b => b.Key == k))) : 0;
            Dictionary<string, double> votes = new Dictionary<string, double>();
            int voters = 0;
            for (int i = 0; i < _paths.Count; i++)
            {
                List<Purchase> path = _paths[i];
                Purchase first = path.FirstOrDefault(b => !Covered(b.Key, have) && !Missed(b));
                if (first == null)
                    continue;
                // Pesa mucho mas la partida que hizo lo mismo que el jugador.
                int same = path.Count(b => have.Contains(b.Key));
                if (2 * same < goals)
                    continue;
                voters++;
                double weight = Math.Pow(4, same) * (_matches[i].Won ? 1.2 : 1);
                double extra;
                if (_against.TryGetValue(first.Key, out extra))
                    weight *= extra;
                double sum;
                votes.TryGetValue(first.Key, out sum);
                votes[first.Key] = sum + weight;
            }
            // Al final quedan solo las partidas mas largas: de dos o tres no se aprende.
            if (votes.Count == 0 || voters < Math.Min(4, _paths.Count / 5))
                return null;
            string best = votes.OrderByDescending(v => v.Value).ThenBy(v => v.Key, StringComparer.Ordinal).First().Key;
            return bag == null ? best : Begun(have, bag) ?? best;
        }

        /// <summary>Lo que el jugador ya empezo a hacer, si es algo que se hace con este heroe.</summary>
        private string Begun(HashSet<string> have, Bag bag)
        {
            return _paths.SelectMany(p => p).Select(b => b.Key).Distinct().Where(k => !Covered(k, have))
                .Select(k => new { Key = k, Paid = 1 - (double)bag.CostLeft(_table.Find(k), _table) / _table.Find(k).Cost, Share = Share(k) })
                .Where(k => k.Paid >= Started && k.Share >= 0.05)
                .OrderByDescending(k => k.Paid * (0.5 + k.Share)).ThenBy(k => k.Key, StringComparer.Ordinal)
                .Select(k => k.Key).FirstOrDefault();
        }

        /// <summary>
        /// La compra inicial mas repetida, sin pasarse del oro que hay; vacia si no se sabe.
        /// </summary>
        public List<GameItem> Start(int gold)
        {
            var best = _matches.Where(m => m.Start != null && m.Start.Count > 0)
                .Select(m => Joined(m.Start).OrderByDescending(i => i.Cost).ThenBy(i => i.Key, StringComparer.Ordinal).ToList())
                .Where(s => s.Count > 0 && s.Sum(i => i.Cost) <= gold)
                // Quien gasto menos de la mitad compro el resto despues de empezar.
                .Where(s => s.Sum(i => i.Cost) * 2 >= gold)
                .GroupBy(s => string.Join(" ", s.Select(i => i.Key)))
                .OrderByDescending(g => g.Count()).ThenByDescending(g => g.First().Sum(i => i.Cost)).ThenBy(g => g.Key, StringComparer.Ordinal)
                .FirstOrDefault();
            return best == null ? new List<GameItem>() : best.First();
        }

        /// <summary>El juego apunta las piezas y tambien lo que sale de ellas: aqui queda solo lo segundo.</summary>
        private List<GameItem> Joined(List<string> keys)
        {
            List<GameItem> items = keys.Select(_table.Find).Where(i => i != null).ToList();
            foreach (GameItem whole in items.Where(i => i.Recipes.Count > 0).OrderByDescending(i => i.Cost).ToList())
            {
                foreach (string part in whole.Recipes[0])
                    items.Remove(items.FirstOrDefault(i => i.Key == part));
            }
            return items;
        }
    }
}
