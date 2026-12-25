using System.Collections.Generic;

namespace Dota_HotKeys.Class
{
    public enum HeroAttribute { Strength, Agility, Intelligence }

    public enum HeroRange { Melee, Ranged, Both }

    public sealed class HeroInfo
    {
        /// <summary>Posicion en la parrilla: 1 es button1.</summary>
        public int Number { get; internal set; }
        public string Name { get; internal set; }
        public HeroAttribute Attribute { get; internal set; }
        public HeroRange Range { get; internal set; }

        public string AttributeText
        {
            get
            {
                switch (Attribute)
                {
                    case HeroAttribute.Strength: return Txt.Get("Fuerza", "Strength");
                    case HeroAttribute.Agility: return Txt.Get("Agilidad", "Agility");
                    default: return Txt.Get("Inteligencia", "Intelligence");
                }
            }
        }

        public string RangeText
        {
            get
            {
                switch (Range)
                {
                    case HeroRange.Melee: return Txt.Get("Cuerpo a cuerpo", "Melee");
                    case HeroRange.Ranged: return Txt.Get("A distancia", "Ranged");
                    default: return Txt.Get("Cuerpo a cuerpo y a distancia", "Melee and ranged");
                }
            }
        }
    }

    /// <summary>
    /// Heroes en el orden de la parrilla. Sustituye a una clase vacia por heroe y a
    /// los dos "switch" de 122 casos que habia que mantener iguales.
    /// </summary>
    public static class HeroCatalog
    {
        private static readonly List<HeroInfo> Heroes = new List<HeroInfo>();

        static HeroCatalog()
        {
            Add("Abaddon", HeroAttribute.Strength, HeroRange.Melee);
            Add("Alchemist", HeroAttribute.Strength, HeroRange.Melee);
            Add("Axe", HeroAttribute.Strength, HeroRange.Melee);
            Add("Beastmaster", HeroAttribute.Strength, HeroRange.Melee);
            Add("Brewmaster", HeroAttribute.Strength, HeroRange.Melee);
            Add("Bristleback", HeroAttribute.Strength, HeroRange.Melee);
            Add("Centaur Warrunner", HeroAttribute.Strength, HeroRange.Melee);
            Add("Chaos Knight", HeroAttribute.Strength, HeroRange.Melee);
            Add("Clockwerk", HeroAttribute.Strength, HeroRange.Melee);
            Add("Dawnbreaker", HeroAttribute.Strength, HeroRange.Melee);
            Add("Doom", HeroAttribute.Strength, HeroRange.Melee);
            Add("Dragon Knight", HeroAttribute.Strength, HeroRange.Melee);
            Add("Earth Spirit", HeroAttribute.Strength, HeroRange.Melee);
            Add("Earthshaker", HeroAttribute.Strength, HeroRange.Melee);
            Add("Elder Titan", HeroAttribute.Strength, HeroRange.Melee);
            Add("Huskar", HeroAttribute.Strength, HeroRange.Ranged);
            Add("Io", HeroAttribute.Strength, HeroRange.Ranged);
            Add("Kunkka", HeroAttribute.Strength, HeroRange.Melee);
            Add("Legion Commander", HeroAttribute.Strength, HeroRange.Melee);
            Add("Lifestealer", HeroAttribute.Strength, HeroRange.Melee);
            Add("Lycan", HeroAttribute.Strength, HeroRange.Melee);
            Add("Magnus", HeroAttribute.Strength, HeroRange.Melee);
            Add("Marci", HeroAttribute.Strength, HeroRange.Melee);
            Add("Mars", HeroAttribute.Strength, HeroRange.Melee);
            Add("Night Stalker", HeroAttribute.Strength, HeroRange.Melee);
            Add("Omniknight", HeroAttribute.Strength, HeroRange.Melee);
            Add("Phoenix", HeroAttribute.Strength, HeroRange.Ranged);
            Add("Pudge", HeroAttribute.Strength, HeroRange.Melee);
            Add("Sand King", HeroAttribute.Strength, HeroRange.Melee);
            Add("Slardar", HeroAttribute.Strength, HeroRange.Melee);
            Add("Snapfire", HeroAttribute.Strength, HeroRange.Ranged);
            Add("Spirit Breaker", HeroAttribute.Strength, HeroRange.Melee);
            Add("Sven", HeroAttribute.Strength, HeroRange.Melee);
            Add("Tidehunter", HeroAttribute.Strength, HeroRange.Melee);
            Add("Timbersaw", HeroAttribute.Strength, HeroRange.Melee);
            Add("Tiny", HeroAttribute.Strength, HeroRange.Melee);
            Add("Treant Protector", HeroAttribute.Strength, HeroRange.Melee);
            Add("Tusk", HeroAttribute.Strength, HeroRange.Melee);
            Add("Underlord", HeroAttribute.Strength, HeroRange.Melee);
            Add("Undying", HeroAttribute.Strength, HeroRange.Melee);
            Add("Wraith King", HeroAttribute.Strength, HeroRange.Melee);
            Add("Anti-Mage", HeroAttribute.Agility, HeroRange.Melee);
            Add("Arc Warden", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Bloodseeker", HeroAttribute.Agility, HeroRange.Melee);
            Add("Bounty Hunter", HeroAttribute.Agility, HeroRange.Melee);
            Add("Broodmother", HeroAttribute.Agility, HeroRange.Melee);
            Add("Clinkz", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Drow Ranger", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Ember Spirit", HeroAttribute.Agility, HeroRange.Melee);
            Add("Faceless Void", HeroAttribute.Agility, HeroRange.Melee);
            Add("Gyrocopter", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Hoodwink", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Juggernaut", HeroAttribute.Agility, HeroRange.Melee);
            Add("Lone Druid", HeroAttribute.Agility, HeroRange.Both);
            Add("Luna", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Medusa", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Meepo", HeroAttribute.Agility, HeroRange.Melee);
            Add("Mirana", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Monkey King", HeroAttribute.Agility, HeroRange.Melee);
            Add("Morphling", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Naga Siren", HeroAttribute.Agility, HeroRange.Melee);
            Add("Nyx Assassin", HeroAttribute.Agility, HeroRange.Melee);
            Add("Pangolier", HeroAttribute.Agility, HeroRange.Melee);
            Add("Phantom Assassin", HeroAttribute.Agility, HeroRange.Melee);
            Add("Phantom Lancer", HeroAttribute.Agility, HeroRange.Melee);
            Add("Razor", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Riki", HeroAttribute.Agility, HeroRange.Melee);
            Add("Shadow Fiend", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Slark", HeroAttribute.Agility, HeroRange.Melee);
            Add("Sniper", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Spectre", HeroAttribute.Agility, HeroRange.Melee);
            Add("Templar Assassin", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Terrorblade", HeroAttribute.Agility, HeroRange.Both);
            Add("Troll Warlord", HeroAttribute.Agility, HeroRange.Both);
            Add("Ursa", HeroAttribute.Agility, HeroRange.Melee);
            Add("Vengeful Spirit", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Venomancer", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Viper", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Weaver", HeroAttribute.Agility, HeroRange.Ranged);
            Add("Ancient Apparition", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Bane", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Batrider", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Chen", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Crystal Maiden", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Dark Seer", HeroAttribute.Intelligence, HeroRange.Melee);
            Add("Dark Willow", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Dazzle", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Death Prophet", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Disruptor", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Enchantress", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Enigma", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Grimstroke", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Invoker", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Jakiro", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Keeper of the Light", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Leshrac", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Lich", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Lina", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Lion", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Nature's Prophet", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Necrophos", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Ogre Magi", HeroAttribute.Intelligence, HeroRange.Melee);
            Add("Oracle", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Outworld Destroyer", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Puck", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Pugna", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Queen of Pain", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Rubick", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Shadow Demon", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Shadow Shaman", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Silencer", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Skywrath Mage", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Storm Spirit", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Techies", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Tinker", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Visage", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Void Spirit", HeroAttribute.Intelligence, HeroRange.Melee);
            Add("Warlock", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Windranger", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Winter Wyvern", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Witch Doctor", HeroAttribute.Intelligence, HeroRange.Ranged);
            Add("Zeus", HeroAttribute.Intelligence, HeroRange.Ranged);
        }

        private static void Add(string name, HeroAttribute attribute, HeroRange range)
        {
            Heroes.Add(new HeroInfo { Number = Heroes.Count + 1, Name = name, Attribute = attribute, Range = range });
        }

        public static int Count { get { return Heroes.Count; } }

        /// <summary>Heroe por su numero, o null si no existe.</summary>
        public static HeroInfo Get(int number)
        {
            return number >= 1 && number <= Heroes.Count ? Heroes[number - 1] : null;
        }
    }
}
