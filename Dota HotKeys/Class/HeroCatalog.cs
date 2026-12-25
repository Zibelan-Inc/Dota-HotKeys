using System;
using System.Collections.Generic;

namespace Dota_HotKeys.Class
{
    public enum HeroAttribute { Strength, Agility, Intelligence, Universal }

    public enum HeroRange { Melee, Ranged, Both }

    /// <summary>De los papeles que Valve da a cada heroe, los que sirven para elegir.</summary>
    [Flags]
    public enum HeroRole { None = 0, Carry = 1, Support = 2, Initiator = 4 }

    public sealed class HeroInfo
    {
        /// <summary>Posicion en la parrilla, desde 1.</summary>
        public int Number { get; internal set; }
        public string Name { get; internal set; }
        /// <summary>Como lo llama Dota por dentro, sin el "npc_dota_hero_".</summary>
        public string Key { get; internal set; }
        /// <summary>El numero que le da Valve, con el que vienen los datos de partidas.</summary>
        public int Id { get; internal set; }
        public HeroRole Roles { get; internal set; }
        public HeroAttribute Attribute { get; internal set; }
        public HeroRange Range { get; internal set; }
        /// <summary>Numero de su foto en los recursos, o 0 si el programa no la trae.</summary>
        public int Picture { get; internal set; }

        public string AttributeText
        {
            get { return HeroCatalog.AttributeText(Attribute); }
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
    /// Los 128 heroes de la 7.42a en el orden de la parrilla: por atributo, como en el
    /// juego, y por nombre.
    /// </summary>
    public static class HeroCatalog
    {
        public const string Prefix = "npc_dota_hero_";
        private static readonly List<HeroInfo> Heroes = new List<HeroInfo>();

        static HeroCatalog()
        {
            // Fuerza
            Add("Alchemist", "alchemist", HeroAttribute.Strength, HeroRange.Melee, 2, 73, HeroRole.Carry | HeroRole.Support | HeroRole.Initiator);
            Add("Axe", "axe", HeroAttribute.Strength, HeroRange.Melee, 3, 2, HeroRole.Carry | HeroRole.Initiator);
            Add("Bristleback", "bristleback", HeroAttribute.Strength, HeroRange.Melee, 6, 99, HeroRole.Carry | HeroRole.Initiator);
            Add("Centaur Warrunner", "centaur", HeroAttribute.Strength, HeroRange.Melee, 7, 96, HeroRole.Initiator);
            Add("Chaos Knight", "chaos_knight", HeroAttribute.Strength, HeroRange.Melee, 8, 81, HeroRole.Carry | HeroRole.Initiator);
            Add("Clockwerk", "rattletrap", HeroAttribute.Strength, HeroRange.Melee, 9, 51, HeroRole.Initiator);
            Add("Dawnbreaker", "dawnbreaker", HeroAttribute.Strength, HeroRange.Melee, 10, 135, HeroRole.Carry);
            Add("Doom", "doom_bringer", HeroAttribute.Strength, HeroRange.Melee, 11, 69, HeroRole.Carry | HeroRole.Initiator);
            Add("Dragon Knight", "dragon_knight", HeroAttribute.Strength, HeroRange.Melee, 12, 49, HeroRole.Carry | HeroRole.Initiator);
            Add("Earth Spirit", "earth_spirit", HeroAttribute.Strength, HeroRange.Melee, 13, 107, HeroRole.Initiator);
            Add("Earthshaker", "earthshaker", HeroAttribute.Strength, HeroRange.Melee, 14, 7, HeroRole.Support | HeroRole.Initiator);
            Add("Elder Titan", "elder_titan", HeroAttribute.Strength, HeroRange.Melee, 15, 103, HeroRole.Initiator);
            Add("Huskar", "huskar", HeroAttribute.Strength, HeroRange.Ranged, 16, 59, HeroRole.Carry | HeroRole.Initiator);
            Add("Kunkka", "kunkka", HeroAttribute.Strength, HeroRange.Melee, 18, 23, HeroRole.Carry | HeroRole.Support | HeroRole.Initiator);
            Add("Largo", "largo", HeroAttribute.Strength, HeroRange.Melee, 125, 155, HeroRole.Support);
            Add("Legion Commander", "legion_commander", HeroAttribute.Strength, HeroRange.Melee, 19, 104, HeroRole.Carry | HeroRole.Initiator);
            Add("Lifestealer", "life_stealer", HeroAttribute.Strength, HeroRange.Melee, 20, 54, HeroRole.Carry);
            Add("Lycan", "lycan", HeroAttribute.Strength, HeroRange.Melee, 21, 77, HeroRole.Carry);
            Add("Mars", "mars", HeroAttribute.Strength, HeroRange.Melee, 24, 129, HeroRole.Carry | HeroRole.Initiator);
            Add("Night Stalker", "night_stalker", HeroAttribute.Strength, HeroRange.Melee, 25, 60, HeroRole.Carry | HeroRole.Initiator);
            Add("Ogre Magi", "ogre_magi", HeroAttribute.Strength, HeroRange.Melee, 102, 84, HeroRole.Support | HeroRole.Initiator);
            Add("Omniknight", "omniknight", HeroAttribute.Strength, HeroRange.Melee, 26, 57, HeroRole.Support);
            Add("Phoenix", "phoenix", HeroAttribute.Strength, HeroRange.Ranged, 27, 110, HeroRole.Support | HeroRole.Initiator);
            Add("Primal Beast", "primal_beast", HeroAttribute.Strength, HeroRange.Melee, 127, 137, HeroRole.Initiator);
            Add("Pudge", "pudge", HeroAttribute.Strength, HeroRange.Melee, 28, 14, HeroRole.Initiator);
            Add("Slardar", "slardar", HeroAttribute.Strength, HeroRange.Melee, 30, 28, HeroRole.Carry | HeroRole.Initiator);
            Add("Spirit Breaker", "spirit_breaker", HeroAttribute.Strength, HeroRange.Melee, 32, 71, HeroRole.Carry | HeroRole.Initiator);
            Add("Sven", "sven", HeroAttribute.Strength, HeroRange.Melee, 33, 18, HeroRole.Carry | HeroRole.Initiator);
            Add("Tidehunter", "tidehunter", HeroAttribute.Strength, HeroRange.Melee, 34, 29, HeroRole.Carry | HeroRole.Initiator);
            Add("Timbersaw", "shredder", HeroAttribute.Strength, HeroRange.Melee, 35, 98, HeroRole.None);
            Add("Tiny", "tiny", HeroAttribute.Strength, HeroRange.Melee, 36, 19, HeroRole.Carry | HeroRole.Initiator);
            Add("Treant Protector", "treant", HeroAttribute.Strength, HeroRange.Melee, 37, 83, HeroRole.Support | HeroRole.Initiator);
            Add("Tusk", "tusk", HeroAttribute.Strength, HeroRange.Melee, 38, 100, HeroRole.Initiator);
            Add("Underlord", "abyssal_underlord", HeroAttribute.Strength, HeroRange.Melee, 39, 108, HeroRole.Support);
            Add("Undying", "undying", HeroAttribute.Strength, HeroRange.Melee, 40, 85, HeroRole.Support);
            Add("Wraith King", "skeleton_king", HeroAttribute.Strength, HeroRange.Melee, 41, 42, HeroRole.Carry | HeroRole.Support | HeroRole.Initiator);
            // Agilidad
            Add("Anti-Mage", "antimage", HeroAttribute.Agility, HeroRange.Melee, 42, 1, HeroRole.Carry);
            Add("Bloodseeker", "bloodseeker", HeroAttribute.Agility, HeroRange.Melee, 44, 4, HeroRole.Carry | HeroRole.Initiator);
            Add("Bounty Hunter", "bounty_hunter", HeroAttribute.Agility, HeroRange.Melee, 45, 62, HeroRole.None);
            Add("Broodmother", "broodmother", HeroAttribute.Agility, HeroRange.Melee, 46, 61, HeroRole.Carry);
            Add("Clinkz", "clinkz", HeroAttribute.Agility, HeroRange.Ranged, 47, 56, HeroRole.Carry);
            Add("Drow Ranger", "drow_ranger", HeroAttribute.Agility, HeroRange.Ranged, 48, 6, HeroRole.Carry);
            Add("Ember Spirit", "ember_spirit", HeroAttribute.Agility, HeroRange.Melee, 49, 106, HeroRole.Carry | HeroRole.Initiator);
            Add("Faceless Void", "faceless_void", HeroAttribute.Agility, HeroRange.Melee, 50, 41, HeroRole.Carry | HeroRole.Initiator);
            Add("Gyrocopter", "gyrocopter", HeroAttribute.Agility, HeroRange.Ranged, 51, 72, HeroRole.Carry);
            Add("Hoodwink", "hoodwink", HeroAttribute.Agility, HeroRange.Ranged, 52, 123, HeroRole.Support);
            Add("Juggernaut", "juggernaut", HeroAttribute.Agility, HeroRange.Melee, 53, 8, HeroRole.Carry);
            Add("Kez", "kez", HeroAttribute.Agility, HeroRange.Melee, 124, 145, HeroRole.Carry);
            Add("Lone Druid", "lone_druid", HeroAttribute.Agility, HeroRange.Both, 54, 80, HeroRole.Carry);
            Add("Luna", "luna", HeroAttribute.Agility, HeroRange.Ranged, 55, 48, HeroRole.Carry);
            Add("Medusa", "medusa", HeroAttribute.Agility, HeroRange.Ranged, 56, 94, HeroRole.Carry);
            Add("Mirana", "mirana", HeroAttribute.Agility, HeroRange.Ranged, 58, 9, HeroRole.Carry | HeroRole.Support);
            Add("Monkey King", "monkey_king", HeroAttribute.Agility, HeroRange.Melee, 59, 114, HeroRole.Carry | HeroRole.Initiator);
            Add("Morphling", "morphling", HeroAttribute.Agility, HeroRange.Ranged, 60, 10, HeroRole.Carry);
            Add("Naga Siren", "naga_siren", HeroAttribute.Agility, HeroRange.Melee, 61, 89, HeroRole.Carry | HeroRole.Support | HeroRole.Initiator);
            Add("Phantom Assassin", "phantom_assassin", HeroAttribute.Agility, HeroRange.Melee, 64, 44, HeroRole.Carry);
            Add("Phantom Lancer", "phantom_lancer", HeroAttribute.Agility, HeroRange.Melee, 65, 12, HeroRole.Carry);
            Add("Razor", "razor", HeroAttribute.Agility, HeroRange.Ranged, 66, 15, HeroRole.Carry);
            Add("Riki", "riki", HeroAttribute.Agility, HeroRange.Melee, 67, 32, HeroRole.Carry);
            Add("Shadow Fiend", "nevermore", HeroAttribute.Agility, HeroRange.Ranged, 68, 11, HeroRole.Carry);
            Add("Slark", "slark", HeroAttribute.Agility, HeroRange.Melee, 69, 93, HeroRole.Carry);
            Add("Sniper", "sniper", HeroAttribute.Agility, HeroRange.Ranged, 70, 35, HeroRole.Carry);
            Add("Spectre", "spectre", HeroAttribute.Agility, HeroRange.Melee, 71, 67, HeroRole.Carry);
            Add("Templar Assassin", "templar_assassin", HeroAttribute.Agility, HeroRange.Ranged, 72, 46, HeroRole.Carry);
            Add("Terrorblade", "terrorblade", HeroAttribute.Agility, HeroRange.Both, 73, 109, HeroRole.Carry);
            Add("Troll Warlord", "troll_warlord", HeroAttribute.Agility, HeroRange.Both, 74, 95, HeroRole.Carry);
            Add("Ursa", "ursa", HeroAttribute.Agility, HeroRange.Melee, 75, 70, HeroRole.Carry);
            Add("Vengeful Spirit", "vengefulspirit", HeroAttribute.Agility, HeroRange.Ranged, 76, 20, HeroRole.Support | HeroRole.Initiator);
            Add("Viper", "viper", HeroAttribute.Agility, HeroRange.Ranged, 78, 47, HeroRole.Carry | HeroRole.Initiator);
            Add("Weaver", "weaver", HeroAttribute.Agility, HeroRange.Ranged, 79, 63, HeroRole.Carry);
            // Inteligencia
            Add("Ancient Apparition", "ancient_apparition", HeroAttribute.Intelligence, HeroRange.Ranged, 80, 68, HeroRole.Support);
            Add("Bex", "bex", HeroAttribute.Intelligence, HeroRange.Ranged, 123, 150, HeroRole.Support | HeroRole.Initiator);
            Add("Chen", "chen", HeroAttribute.Intelligence, HeroRange.Ranged, 83, 66, HeroRole.Support);
            Add("Crystal Maiden", "crystal_maiden", HeroAttribute.Intelligence, HeroRange.Ranged, 84, 5, HeroRole.Support);
            Add("Dark Seer", "dark_seer", HeroAttribute.Intelligence, HeroRange.Melee, 85, 55, HeroRole.Initiator);
            Add("Dark Willow", "dark_willow", HeroAttribute.Intelligence, HeroRange.Ranged, 86, 119, HeroRole.Support);
            Add("Disruptor", "disruptor", HeroAttribute.Intelligence, HeroRange.Ranged, 89, 87, HeroRole.Support | HeroRole.Initiator);
            Add("Enchantress", "enchantress", HeroAttribute.Intelligence, HeroRange.Ranged, 90, 58, HeroRole.Support);
            Add("Grimstroke", "grimstroke", HeroAttribute.Intelligence, HeroRange.Ranged, 92, 121, HeroRole.Support);
            Add("Invoker", "invoker", HeroAttribute.Intelligence, HeroRange.Ranged, 93, 74, HeroRole.Carry);
            Add("Jakiro", "jakiro", HeroAttribute.Intelligence, HeroRange.Ranged, 94, 64, HeroRole.Support);
            Add("Keeper of the Light", "keeper_of_the_light", HeroAttribute.Intelligence, HeroRange.Ranged, 95, 90, HeroRole.Support);
            Add("Leshrac", "leshrac", HeroAttribute.Intelligence, HeroRange.Ranged, 96, 52, HeroRole.Carry | HeroRole.Support);
            Add("Lich", "lich", HeroAttribute.Intelligence, HeroRange.Ranged, 97, 31, HeroRole.Support);
            Add("Lina", "lina", HeroAttribute.Intelligence, HeroRange.Ranged, 98, 25, HeroRole.Carry | HeroRole.Support);
            Add("Lion", "lion", HeroAttribute.Intelligence, HeroRange.Ranged, 99, 26, HeroRole.Support | HeroRole.Initiator);
            Add("Muerta", "muerta", HeroAttribute.Intelligence, HeroRange.Ranged, 126, 138, HeroRole.Carry);
            Add("Necrophos", "necrolyte", HeroAttribute.Intelligence, HeroRange.Ranged, 101, 36, HeroRole.Carry);
            Add("Oracle", "oracle", HeroAttribute.Intelligence, HeroRange.Ranged, 103, 111, HeroRole.Support);
            Add("Outworld Destroyer", "obsidian_destroyer", HeroAttribute.Intelligence, HeroRange.Ranged, 104, 76, HeroRole.Carry);
            Add("Puck", "puck", HeroAttribute.Intelligence, HeroRange.Ranged, 105, 13, HeroRole.Initiator);
            Add("Pugna", "pugna", HeroAttribute.Intelligence, HeroRange.Ranged, 106, 45, HeroRole.None);
            Add("Queen of Pain", "queenofpain", HeroAttribute.Intelligence, HeroRange.Ranged, 107, 39, HeroRole.Carry);
            Add("Ringmaster", "ringmaster", HeroAttribute.Intelligence, HeroRange.Ranged, 128, 131, HeroRole.Support);
            Add("Rubick", "rubick", HeroAttribute.Intelligence, HeroRange.Ranged, 108, 86, HeroRole.Support);
            Add("Shadow Demon", "shadow_demon", HeroAttribute.Intelligence, HeroRange.Ranged, 109, 79, HeroRole.Support | HeroRole.Initiator);
            Add("Shadow Shaman", "shadow_shaman", HeroAttribute.Intelligence, HeroRange.Ranged, 110, 27, HeroRole.Support | HeroRole.Initiator);
            Add("Silencer", "silencer", HeroAttribute.Intelligence, HeroRange.Ranged, 111, 75, HeroRole.Carry | HeroRole.Support | HeroRole.Initiator);
            Add("Skywrath Mage", "skywrath_mage", HeroAttribute.Intelligence, HeroRange.Ranged, 112, 101, HeroRole.Support);
            Add("Storm Spirit", "storm_spirit", HeroAttribute.Intelligence, HeroRange.Ranged, 113, 17, HeroRole.Carry | HeroRole.Initiator);
            Add("Tinker", "tinker", HeroAttribute.Intelligence, HeroRange.Ranged, 115, 34, HeroRole.Carry);
            Add("Warlock", "warlock", HeroAttribute.Intelligence, HeroRange.Ranged, 118, 37, HeroRole.Support | HeroRole.Initiator);
            Add("Winter Wyvern", "winter_wyvern", HeroAttribute.Intelligence, HeroRange.Ranged, 120, 112, HeroRole.Support);
            Add("Witch Doctor", "witch_doctor", HeroAttribute.Intelligence, HeroRange.Ranged, 121, 30, HeroRole.Support);
            Add("Zeus", "zuus", HeroAttribute.Intelligence, HeroRange.Ranged, 122, 22, HeroRole.Carry);
            // Universales
            Add("Abaddon", "abaddon", HeroAttribute.Universal, HeroRange.Melee, 1, 102, HeroRole.Carry | HeroRole.Support);
            Add("Arc Warden", "arc_warden", HeroAttribute.Universal, HeroRange.Ranged, 43, 113, HeroRole.Carry);
            Add("Bane", "bane", HeroAttribute.Universal, HeroRange.Ranged, 81, 3, HeroRole.Support);
            Add("Batrider", "batrider", HeroAttribute.Universal, HeroRange.Ranged, 82, 65, HeroRole.Initiator);
            Add("Beastmaster", "beastmaster", HeroAttribute.Universal, HeroRange.Melee, 4, 38, HeroRole.Initiator);
            Add("Brewmaster", "brewmaster", HeroAttribute.Universal, HeroRange.Melee, 5, 78, HeroRole.Carry | HeroRole.Initiator);
            Add("Dazzle", "dazzle", HeroAttribute.Universal, HeroRange.Ranged, 87, 50, HeroRole.Support);
            Add("Death Prophet", "death_prophet", HeroAttribute.Universal, HeroRange.Ranged, 88, 43, HeroRole.Carry);
            Add("Enigma", "enigma", HeroAttribute.Universal, HeroRange.Ranged, 91, 33, HeroRole.Initiator);
            Add("Io", "wisp", HeroAttribute.Universal, HeroRange.Ranged, 17, 91, HeroRole.Support);
            Add("Magnus", "magnataur", HeroAttribute.Universal, HeroRange.Melee, 22, 97, HeroRole.Initiator);
            Add("Marci", "marci", HeroAttribute.Universal, HeroRange.Melee, 23, 136, HeroRole.Carry | HeroRole.Support | HeroRole.Initiator);
            Add("Meepo", "meepo", HeroAttribute.Universal, HeroRange.Melee, 57, 82, HeroRole.Carry | HeroRole.Initiator);
            Add("Nature's Prophet", "furion", HeroAttribute.Universal, HeroRange.Ranged, 100, 53, HeroRole.Carry);
            Add("Nyx Assassin", "nyx_assassin", HeroAttribute.Universal, HeroRange.Melee, 62, 88, HeroRole.Initiator);
            Add("Pangolier", "pangolier", HeroAttribute.Universal, HeroRange.Melee, 63, 120, HeroRole.Carry | HeroRole.Initiator);
            Add("Sand King", "sand_king", HeroAttribute.Universal, HeroRange.Melee, 29, 16, HeroRole.Support | HeroRole.Initiator);
            Add("Snapfire", "snapfire", HeroAttribute.Universal, HeroRange.Ranged, 31, 128, HeroRole.Support);
            Add("Techies", "techies", HeroAttribute.Universal, HeroRange.Ranged, 114, 105, HeroRole.None);
            Add("Venomancer", "venomancer", HeroAttribute.Universal, HeroRange.Ranged, 77, 40, HeroRole.Support | HeroRole.Initiator);
            Add("Visage", "visage", HeroAttribute.Universal, HeroRange.Ranged, 116, 92, HeroRole.Support);
            Add("Void Spirit", "void_spirit", HeroAttribute.Universal, HeroRange.Melee, 117, 126, HeroRole.Carry);
            Add("Windranger", "windrunner", HeroAttribute.Universal, HeroRange.Ranged, 119, 21, HeroRole.Carry | HeroRole.Support);
        }

        private static void Add(string name, string key, HeroAttribute attribute, HeroRange range, int picture, int id, HeroRole roles)
        {
            Heroes.Add(new HeroInfo { Number = Heroes.Count + 1, Name = name, Key = key, Attribute = attribute, Range = range, Picture = picture, Id = id, Roles = roles });
        }

        public static IList<HeroInfo> All { get { return Heroes.AsReadOnly(); } }

        /// <summary>Heroe por su numero, o null si no existe.</summary>
        public static HeroInfo Get(int number)
        {
            return number >= 1 && number <= Heroes.Count ? Heroes[number - 1] : null;
        }

        /// <summary>Heroe por el nombre que manda el juego (npc_dota_hero_zuus), o null.</summary>
        public static HeroInfo Find(string internalName)
        {
            if (internalName == null || !internalName.StartsWith(Prefix, StringComparison.Ordinal))
                return null;
            return FindKey(internalName.Substring(Prefix.Length));
        }

        /// <summary>Heroe por ese mismo nombre sin el "npc_dota_hero_", o null.</summary>
        public static HeroInfo FindKey(string key)
        {
            return Heroes.Find(h => h.Key == key);
        }

        /// <summary>Heroe por el numero de Valve, o null si es uno que aun no conocemos.</summary>
        public static HeroInfo FindId(int id)
        {
            return Heroes.Find(h => h.Id == id);
        }

        public static string AttributeText(HeroAttribute attribute)
        {
            switch (attribute)
            {
                case HeroAttribute.Strength: return Txt.Get("Fuerza", "Strength");
                case HeroAttribute.Agility: return Txt.Get("Agilidad", "Agility");
                case HeroAttribute.Intelligence: return Txt.Get("Inteligencia", "Intelligence");
                default: return Txt.Get("Universal", "Universal");
            }
        }
    }
}
