using System;
using System.Collections.Generic;
using System.Linq;

namespace Dota_HotKeys.Items
{
    /// <summary>Un objeto de la tienda, tal como esta en items.json.</summary>
    public sealed class GameItem
    {
        /// <summary>Como lo llama Dota por dentro, sin el "item_".</summary>
        public string Key { get; set; }
        /// <summary>El numero que le da Valve.</summary>
        public int Id { get; set; }
        /// <summary>En ingles tambien con Dota en espanol: es como los llaman los jugadores.</summary>
        public string Name { get; set; }
        /// <summary>Lo que cuesta entero.</summary>
        public int Cost { get; set; }
        /// <summary>
        /// De que se hace, separado por espacios; vacio si se compra suelto. Si vale mas de una
        /// receta, van separadas por "|".
        /// </summary>
        public string Parts { get; set; }
        /// <summary>Se gasta al usarlo: nunca es "el siguiente objeto".</summary>
        public bool Spent { get; set; }

        private List<string[]> _recipes;

        /// <summary>Cada forma de hacerlo; ninguna si se compra suelto.</summary>
        internal List<string[]> Recipes
        {
            get
            {
                if (_recipes == null)
                    _recipes = (Parts ?? "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(r => r.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)).Where(r => r.Length > 0).ToList();
                return _recipes;
            }
        }
    }
}
