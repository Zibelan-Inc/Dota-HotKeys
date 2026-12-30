using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace Dota_HotKeys.Items
{
    /// <summary>
    /// Los objetos del parche y contra que sirven. Estan en items.json para poder corregirlos
    /// cuando Valve los cambie, sin volver a compilar.
    /// </summary>
    public sealed class ItemTable
    {
        public const string Shard = "aghanims_shard", Scepter = "ultimate_scepter", Boots = "boots";

        private Dictionary<string, GameItem> _byKey = new Dictionary<string, GameItem>();
        // De cada objeto, todo lo que lleva dentro, piezas de piezas incluidas.
        private Dictionary<string, HashSet<string>> _inside = new Dictionary<string, HashSet<string>>();

        public string Patch { get; set; }
        /// <summary>Cuando salio el parche, en segundos desde 1970: las partidas de antes no valen.</summary>
        public long PatchSince { get; set; }
        /// <summary>El oro con que se empieza.</summary>
        public int StartingGold { get; set; }
        public List<GameItem> Items { get; set; }
        /// <summary>Lo que tienen los rivales y con que se responde.</summary>
        public List<Threat> Threats { get; set; }
        /// <summary>De cada heroe, lo que tiene y cuanto pesa: "illusions:3 silence:1".</summary>
        public Dictionary<string, string> Heroes { get; set; }

        /// <summary>El objeto, o null si no esta en la tabla.</summary>
        public GameItem Find(string key)
        {
            GameItem item;
            return key != null && _byKey.TryGetValue(key, out item) ? item : null;
        }

        /// <summary>Si un objeto lleva dentro a otro, en cualquier piso.</summary>
        public bool Contains(string item, string part)
        {
            HashSet<string> inside;
            return _inside.TryGetValue(item, out inside) && inside.Contains(part);
        }

        /// <summary>Unas botas que no son las primeras.</summary>
        public bool IsBoots(string key)
        {
            return Contains(key, Boots);
        }

        /// <summary>Lee el archivo; si no se puede, devuelve una tabla vacia y dice por que.</summary>
        public static ItemTable Load(string path, out string error)
        {
            error = null;
            try
            {
                ItemTable table = new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024 }.Deserialize<ItemTable>(File.ReadAllText(path));
                if (table == null || table.Items == null || table.Items.Count == 0)
                    throw new FormatException("Items");
                table.Prepare();
                return table;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                ItemTable empty = new ItemTable { Patch = "" };
                empty.Prepare();
                return empty;
            }
        }

        internal void Prepare()
        {
            Items = Items ?? new List<GameItem>();
            Threats = Threats ?? new List<Threat>();
            Heroes = Heroes ?? new Dictionary<string, string>();
            foreach (GameItem item in Items)
            {
                if (string.IsNullOrEmpty(item.Key) || item.Cost < 0 || _byKey.ContainsKey(item.Key))
                    throw new FormatException("Items: " + item.Key);
                _byKey[item.Key] = item;
            }
            foreach (GameItem item in Items)
            {
                HashSet<string> inside = new HashSet<string>();
                Collect(item, inside);
                _inside[item.Key] = inside;
            }
        }

        private void Collect(GameItem item, HashSet<string> inside)
        {
            foreach (string part in item.Recipes.SelectMany(r => r))
            {
                GameItem found = Find(part);
                if (found == null)
                    throw new FormatException("Items: " + item.Key + " > " + part);
                if (inside.Add(part))
                    Collect(found, inside);
            }
        }
    }
}
