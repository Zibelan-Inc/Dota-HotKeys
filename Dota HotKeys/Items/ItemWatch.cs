using System;
using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Items
{
    /// <summary>
    /// Lo que lleva el jugador durante la partida, segun Dota. El juego no dice lo que trae el
    /// mensajero: lo que sale del alijo y no aparece encima se da por en camino un rato.
    /// </summary>
    public sealed class ItemWatch
    {
        private const int Delivery = 90;

        private readonly ItemTable _table;
        private readonly HashSet<string> _done = new HashSet<string>();
        private readonly List<KeyValuePair<string, int>> _coming = new List<KeyValuePair<string, int>>();
        private List<string> _carried = new List<string>(), _stash = new List<string>();
        private string _match;
        private int _clock;

        public ItemWatch(ItemTable table)
        {
            _table = table;
            Reset();
        }

        /// <summary>El juego manda sus objetos.</summary>
        public bool Known { get; private set; }
        public Bag Bag { get; private set; }
        public int Gold { get; private set; }
        /// <summary>El segundo de la partida.</summary>
        public int Clock { get { return _clock; } }
        /// <summary>Todo lo que tiene o tuvo en esta partida: lo vendido o gastado no se compra otra vez.</summary>
        public ICollection<string> Done { get { return _done; } }
        /// <summary>Cambia cuando cambia lo que tiene.</summary>
        public string Mark { get; private set; }

        private void Reset()
        {
            _done.Clear();
            _coming.Clear();
            _carried = new List<string>();
            _stash = new List<string>();
            _clock = int.MinValue;
            Known = false;
            Bag = new Bag(new string[0]);
            Mark = "";
        }

        public void Observe(GsiSnapshot s)
        {
            if (!s.InMatch || s.Team.Length == 0 || s.Hero.Length == 0)
                return;
            string match = s.MatchId + "|" + s.Hero;
            // Las de practica llevan todas el mismo numero: se nota por el salto atras.
            if (match != _match || s.ClockTime < _clock - 30)
            {
                Reset();
                _match = match;
            }
            _clock = s.ClockTime;
            Gold = s.Gold;
            Known = s.Carried != null;
            if (!Known)
                return;

            List<string> arrived = Minus(s.Carried, _carried);
            foreach (string key in arrived)
            {
                // Llego tal cual, o se junto con otras piezas al llegar.
                if (!Drop(key))
                    _coming.RemoveAll(c => _table.Contains(key, c.Key));
            }
            foreach (string key in Minus(_stash, s.Stash))
            {
                if (!arrived.Remove(key) && !arrived.Concat(Minus(s.Stash, _stash)).Any(a => _table.Contains(a, key)))
                    _coming.Add(new KeyValuePair<string, int>(key, _clock + Delivery));
            }
            _coming.RemoveAll(c => c.Value < _clock);
            _carried = s.Carried;
            _stash = s.Stash;

            List<string> all = _carried.Concat(_stash).Concat(_coming.Select(c => c.Key)).ToList();
            _done.UnionWith(all);
            if (s.HasShard)
                _done.Add(ItemTable.Shard);
            if (s.HasScepter)
                _done.Add(ItemTable.Scepter);
            Bag = new Bag(all);
            Mark = string.Join(" ", all.OrderBy(k => k, StringComparer.Ordinal)) + "|" + _done.Count;
        }

        private bool Drop(string key)
        {
            int at = _coming.FindIndex(c => c.Key == key);
            if (at >= 0)
                _coming.RemoveAt(at);
            return at >= 0;
        }

        /// <summary>Lo que hay en la primera y no en la segunda, contando repetidos.</summary>
        private static List<string> Minus(List<string> from, List<string> take)
        {
            List<string> left = new List<string>(from);
            foreach (string key in take)
                left.Remove(key);
            return left;
        }
    }
}
