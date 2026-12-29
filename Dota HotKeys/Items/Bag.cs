using System;
using System.Collections.Generic;
using System.Linq;

namespace Dota_HotKeys.Items
{
    /// <summary>Lo que tiene el jugador, contando el alijo y lo que trae el mensajero.</summary>
    public sealed class Bag
    {
        private readonly Dictionary<string, int> _items = new Dictionary<string, int>();

        public Bag(IEnumerable<string> keys)
        {
            foreach (string key in keys)
                _items[key] = Count(key) + 1;
        }

        private Bag(Bag other)
        {
            _items = new Dictionary<string, int>(other._items);
        }

        public int Count(string key)
        {
            int count;
            return _items.TryGetValue(key, out count) ? count : 0;
        }

        private bool Take(string key)
        {
            int count = Count(key);
            if (count > 0)
                _items[key] = count - 1;
            return count > 0;
        }

        /// <summary>
        /// Lo que queda por pagar de un objeto, descontando las piezas que ya se tienen y las
        /// piezas de esas piezas. Cada una se descuenta una vez.
        /// </summary>
        public int CostLeft(GameItem item, ItemTable table)
        {
            Bag pool = new Bag(this);
            return pool.Pay(item, table, 0);
        }

        private int Pay(GameItem item, ItemTable table, int depth)
        {
            // Ningun objeto tiene tantos pisos: es un items.json con una pieza que se contiene.
            if (item.Recipes.Count == 0 || depth > 8)
                return item.Cost;
            int best = int.MaxValue;
            Dictionary<string, int> left = null;
            foreach (string[] recipe in item.Recipes)
            {
                Bag trial = new Bag(this);
                int cost = trial.PayParts(item, recipe, table, depth);
                if (cost < best)
                {
                    best = cost;
                    left = trial._items;
                }
            }
            _items.Clear();
            foreach (KeyValuePair<string, int> pair in left)
                _items[pair.Key] = pair.Value;
            return best;
        }

        private int PayParts(GameItem item, string[] recipe, ItemTable table, int depth)
        {
            List<GameItem> parts = recipe.Select(table.Find).Where(p => p != null).ToList();
            // Lo que no suman las piezas es el papel de la receta.
            int cost = Take("recipe_" + item.Key) ? 0 : Math.Max(0, item.Cost - parts.Sum(p => p.Cost));
            // Primero las que ya estan: asi una pieza suelta no se gasta en hacer otra que ya se tiene.
            List<GameItem> missing = parts.Where(p => !Take(p.Key)).ToList();
            foreach (GameItem part in missing)
                cost += Pay(part, table, depth + 1);
            return cost;
        }
    }
}
