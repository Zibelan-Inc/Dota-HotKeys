using System.Linq;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.Trainer
{
    /// <summary>Lo que se puede pulsar en un combo.</summary>
    public enum GameKey
    {
        Ability1, Ability2, Ability3, Ability4, Ability5, Ability6,
        Item1, Item2, Item3,
        Attack,
        /// <summary>Elegir el heroe.</summary>
        Hero,
        /// <summary>Elegir el resto de unidades: el doble, el oso, los familiares.</summary>
        Others,
        /// <summary>La unidad siguiente del grupo.</summary>
        Next,
        /// <summary>Elegir todas las unidades.</summary>
        All
    }

    /// <summary>Las teclas de Dota del jugador, que se ponen en la rueda de arriba.</summary>
    public static class PlayerKeys
    {
        /// <summary>En el orden de GameKey: su numero en los ajustes.</summary>
        private static readonly int[] Numbers = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 15, 13, 23, 20, 14 };
        private static readonly string[] Usual = { "Q", "W", "E", "D", "F", "R", "Z", "X", "C", "A", "F1", "2", "Tab", "1" };
        private const int ControlGroup1 = 22;

        public static string Text(AppSettings settings, GameKey key)
        {
            string text = settings.Key(Numbers[(int)key]);
            // Dota no trae tecla para elegirlas todas: lo normal es el grupo de control 1.
            if (key == GameKey.All && !IsKey(text))
                text = settings.Key(ControlGroup1);
            // Vacia, o un boton del raton: aqui se usa la de siempre.
            return IsKey(text) ? text : Usual[(int)key];
        }

        private static bool IsKey(string text)
        {
            Hotkey hotkey;
            return HotkeyText.TryParse(text, out hotkey);
        }

        /// <summary>Lo que hace esa tecla. Puede ser mas de una cosa si esta repetida en los ajustes.</summary>
        public static GameKey[] Find(AppSettings settings, string pressed)
        {
            return Enumerable.Range(0, Usual.Length).Select(i => (GameKey)i)
                .Where(k => HotkeyText.AreSame(Text(settings, k), pressed)).ToArray();
        }
    }
}
