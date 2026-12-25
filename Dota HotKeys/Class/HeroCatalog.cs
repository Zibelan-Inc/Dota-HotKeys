using System;
using System.Collections.Generic;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Class
{
    public enum HeroAttribute { Strength, Agility, Intelligence, Universal }

    public enum HeroRange { Melee, Ranged, Both }

    public sealed class HeroInfo
    {
        /// <summary>Posicion en la parrilla, desde 1.</summary>
        public int Number { get; internal set; }
        public string Name { get; internal set; }
        /// <summary>Como lo llama Dota por dentro, sin el "npc_dota_hero_".</summary>
        public string Key { get; internal set; }
        /// <summary>El numero que le da Valve, con el que vienen los datos de partidas.</summary>
        public int Id { get; internal set; }
        /// <summary>Donde se juega de verdad en la 7.42, no los papeles que le pone Valve.</summary>
        public Position Positions { get; internal set; }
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
            Add("Alchemist", "alchemist", HeroAttribute.Strength, HeroRange.Melee, 2, 73, Position.Carry | Position.Mid | Position.Offlane);
            Add("Axe", "axe", HeroAttribute.Strength, HeroRange.Melee, 3, 2, Position.Offlane);
            Add("Bristleback", "bristleback", HeroAttribute.Strength, HeroRange.Melee, 6, 99, Position.Offlane);
            Add("Centaur Warrunner", "centaur", HeroAttribute.Strength, HeroRange.Melee, 7, 96, Position.Offlane);
            Add("Chaos Knight", "chaos_knight", HeroAttribute.Strength, HeroRange.Melee, 8, 81, Position.Carry | Position.Offlane);
            Add("Clockwerk", "rattletrap", HeroAttribute.Strength, HeroRange.Melee, 9, 51, Position.Offlane | Position.Support);
            Add("Dawnbreaker", "dawnbreaker", HeroAttribute.Strength, HeroRange.Melee, 10, 135, Position.Offlane);
            Add("Doom", "doom_bringer", HeroAttribute.Strength, HeroRange.Melee, 11, 69, Position.Offlane);
            Add("Dragon Knight", "dragon_knight", HeroAttribute.Strength, HeroRange.Melee, 12, 49, Position.Carry | Position.Mid | Position.Offlane);
            Add("Earth Spirit", "earth_spirit", HeroAttribute.Strength, HeroRange.Melee, 13, 107, Position.Mid | Position.Offlane | Position.Support);
            Add("Earthshaker", "earthshaker", HeroAttribute.Strength, HeroRange.Melee, 14, 7, Position.Mid | Position.Offlane | Position.Support4);
            Add("Elder Titan", "elder_titan", HeroAttribute.Strength, HeroRange.Melee, 15, 103, Position.Offlane | Position.Support);
            Add("Huskar", "huskar", HeroAttribute.Strength, HeroRange.Ranged, 16, 59, Position.Mid | Position.Offlane);
            Add("Kunkka", "kunkka", HeroAttribute.Strength, HeroRange.Melee, 18, 23, Position.Mid | Position.Offlane);
            Add("Largo", "largo", HeroAttribute.Strength, HeroRange.Melee, 125, 155, Position.Offlane | Position.Support);
            Add("Legion Commander", "legion_commander", HeroAttribute.Strength, HeroRange.Melee, 19, 104, Position.Offlane);
            Add("Lifestealer", "life_stealer", HeroAttribute.Strength, HeroRange.Melee, 20, 54, Position.Carry);
            Add("Lycan", "lycan", HeroAttribute.Strength, HeroRange.Melee, 21, 77, Position.Mid | Position.Offlane);
            Add("Mars", "mars", HeroAttribute.Strength, HeroRange.Melee, 24, 129, Position.Offlane);
            Add("Night Stalker", "night_stalker", HeroAttribute.Strength, HeroRange.Melee, 25, 60, Position.Offlane);
            Add("Ogre Magi", "ogre_magi", HeroAttribute.Strength, HeroRange.Melee, 102, 84, Position.Offlane | Position.Support);
            Add("Omniknight", "omniknight", HeroAttribute.Strength, HeroRange.Melee, 26, 57, Position.Offlane | Position.Support5);
            Add("Phoenix", "phoenix", HeroAttribute.Strength, HeroRange.Ranged, 27, 110, Position.Mid | Position.Offlane | Position.Support);
            Add("Primal Beast", "primal_beast", HeroAttribute.Strength, HeroRange.Melee, 127, 137, Position.Mid | Position.Offlane);
            Add("Pudge", "pudge", HeroAttribute.Strength, HeroRange.Melee, 28, 14, Position.Mid | Position.Offlane | Position.Support);
            Add("Slardar", "slardar", HeroAttribute.Strength, HeroRange.Melee, 30, 28, Position.Mid | Position.Offlane);
            Add("Spirit Breaker", "spirit_breaker", HeroAttribute.Strength, HeroRange.Melee, 32, 71, Position.Offlane | Position.Support);
            Add("Sven", "sven", HeroAttribute.Strength, HeroRange.Melee, 33, 18, Position.Carry);
            Add("Tidehunter", "tidehunter", HeroAttribute.Strength, HeroRange.Melee, 34, 29, Position.Offlane);
            Add("Timbersaw", "shredder", HeroAttribute.Strength, HeroRange.Melee, 35, 98, Position.Offlane);
            Add("Tiny", "tiny", HeroAttribute.Strength, HeroRange.Melee, 36, 19, Position.Carry | Position.Mid | Position.Offlane | Position.Support4);
            Add("Treant Protector", "treant", HeroAttribute.Strength, HeroRange.Melee, 37, 83, Position.Support);
            Add("Tusk", "tusk", HeroAttribute.Strength, HeroRange.Melee, 38, 100, Position.Support);
            Add("Underlord", "abyssal_underlord", HeroAttribute.Strength, HeroRange.Melee, 39, 108, Position.Offlane);
            Add("Undying", "undying", HeroAttribute.Strength, HeroRange.Melee, 40, 85, Position.Offlane | Position.Support);
            Add("Wraith King", "skeleton_king", HeroAttribute.Strength, HeroRange.Melee, 41, 42, Position.Carry | Position.Offlane);
            // Agilidad
            Add("Anti-Mage", "antimage", HeroAttribute.Agility, HeroRange.Melee, 42, 1, Position.Carry);
            Add("Bloodseeker", "bloodseeker", HeroAttribute.Agility, HeroRange.Melee, 44, 4, Position.Carry | Position.Mid | Position.Offlane);
            Add("Bounty Hunter", "bounty_hunter", HeroAttribute.Agility, HeroRange.Melee, 45, 62, Position.Support);
            Add("Broodmother", "broodmother", HeroAttribute.Agility, HeroRange.Melee, 46, 61, Position.Carry | Position.Mid | Position.Offlane);
            Add("Clinkz", "clinkz", HeroAttribute.Agility, HeroRange.Ranged, 47, 56, Position.Carry | Position.Mid);
            Add("Drow Ranger", "drow_ranger", HeroAttribute.Agility, HeroRange.Ranged, 48, 6, Position.Carry);
            Add("Ember Spirit", "ember_spirit", HeroAttribute.Agility, HeroRange.Melee, 49, 106, Position.Mid);
            Add("Faceless Void", "faceless_void", HeroAttribute.Agility, HeroRange.Melee, 50, 41, Position.Carry);
            Add("Gyrocopter", "gyrocopter", HeroAttribute.Agility, HeroRange.Ranged, 51, 72, Position.Carry | Position.Support);
            Add("Hoodwink", "hoodwink", HeroAttribute.Agility, HeroRange.Ranged, 52, 123, Position.Support);
            Add("Juggernaut", "juggernaut", HeroAttribute.Agility, HeroRange.Melee, 53, 8, Position.Carry);
            Add("Kez", "kez", HeroAttribute.Agility, HeroRange.Melee, 124, 145, Position.Carry | Position.Mid);
            Add("Lone Druid", "lone_druid", HeroAttribute.Agility, HeroRange.Both, 54, 80, Position.Carry | Position.Mid | Position.Offlane);
            Add("Luna", "luna", HeroAttribute.Agility, HeroRange.Ranged, 55, 48, Position.Carry);
            Add("Medusa", "medusa", HeroAttribute.Agility, HeroRange.Ranged, 56, 94, Position.Carry | Position.Mid);
            Add("Mirana", "mirana", HeroAttribute.Agility, HeroRange.Ranged, 58, 9, Position.Support);
            Add("Monkey King", "monkey_king", HeroAttribute.Agility, HeroRange.Melee, 59, 114, Position.Carry | Position.Mid);
            Add("Morphling", "morphling", HeroAttribute.Agility, HeroRange.Ranged, 60, 10, Position.Carry);
            Add("Naga Siren", "naga_siren", HeroAttribute.Agility, HeroRange.Melee, 61, 89, Position.Carry);
            Add("Phantom Assassin", "phantom_assassin", HeroAttribute.Agility, HeroRange.Melee, 64, 44, Position.Carry);
            Add("Phantom Lancer", "phantom_lancer", HeroAttribute.Agility, HeroRange.Melee, 65, 12, Position.Carry);
            Add("Razor", "razor", HeroAttribute.Agility, HeroRange.Ranged, 66, 15, Position.Carry | Position.Mid | Position.Offlane);
            Add("Riki", "riki", HeroAttribute.Agility, HeroRange.Melee, 67, 32, Position.Carry | Position.Mid);
            Add("Shadow Fiend", "nevermore", HeroAttribute.Agility, HeroRange.Ranged, 68, 11, Position.Carry | Position.Mid);
            Add("Slark", "slark", HeroAttribute.Agility, HeroRange.Melee, 69, 93, Position.Carry | Position.Mid);
            Add("Sniper", "sniper", HeroAttribute.Agility, HeroRange.Ranged, 70, 35, Position.Carry | Position.Mid);
            Add("Spectre", "spectre", HeroAttribute.Agility, HeroRange.Melee, 71, 67, Position.Carry);
            Add("Templar Assassin", "templar_assassin", HeroAttribute.Agility, HeroRange.Ranged, 72, 46, Position.Carry | Position.Mid);
            Add("Terrorblade", "terrorblade", HeroAttribute.Agility, HeroRange.Both, 73, 109, Position.Carry);
            Add("Troll Warlord", "troll_warlord", HeroAttribute.Agility, HeroRange.Both, 74, 95, Position.Carry);
            Add("Ursa", "ursa", HeroAttribute.Agility, HeroRange.Melee, 75, 70, Position.Carry);
            Add("Vengeful Spirit", "vengefulspirit", HeroAttribute.Agility, HeroRange.Ranged, 76, 20, Position.Carry | Position.Offlane | Position.Support);
            Add("Viper", "viper", HeroAttribute.Agility, HeroRange.Ranged, 78, 47, Position.Mid | Position.Offlane);
            Add("Weaver", "weaver", HeroAttribute.Agility, HeroRange.Ranged, 79, 63, Position.Carry | Position.Support);
            // Inteligencia
            Add("Ancient Apparition", "ancient_apparition", HeroAttribute.Intelligence, HeroRange.Ranged, 80, 68, Position.Support);
            Add("Bex", "bex", HeroAttribute.Intelligence, HeroRange.Ranged, 123, 150, Position.Mid | Position.Support);
            Add("Chen", "chen", HeroAttribute.Intelligence, HeroRange.Ranged, 83, 66, Position.Support);
            Add("Crystal Maiden", "crystal_maiden", HeroAttribute.Intelligence, HeroRange.Ranged, 84, 5, Position.Support);
            Add("Dark Seer", "dark_seer", HeroAttribute.Intelligence, HeroRange.Melee, 85, 55, Position.Offlane);
            Add("Dark Willow", "dark_willow", HeroAttribute.Intelligence, HeroRange.Ranged, 86, 119, Position.Support);
            Add("Disruptor", "disruptor", HeroAttribute.Intelligence, HeroRange.Ranged, 89, 87, Position.Support);
            Add("Enchantress", "enchantress", HeroAttribute.Intelligence, HeroRange.Ranged, 90, 58, Position.Support);
            Add("Grimstroke", "grimstroke", HeroAttribute.Intelligence, HeroRange.Ranged, 92, 121, Position.Support);
            Add("Invoker", "invoker", HeroAttribute.Intelligence, HeroRange.Ranged, 93, 74, Position.Mid | Position.Support4);
            Add("Jakiro", "jakiro", HeroAttribute.Intelligence, HeroRange.Ranged, 94, 64, Position.Support);
            Add("Keeper of the Light", "keeper_of_the_light", HeroAttribute.Intelligence, HeroRange.Ranged, 95, 90, Position.Mid | Position.Support);
            Add("Leshrac", "leshrac", HeroAttribute.Intelligence, HeroRange.Ranged, 96, 52, Position.Mid);
            Add("Lich", "lich", HeroAttribute.Intelligence, HeroRange.Ranged, 97, 31, Position.Support);
            Add("Lina", "lina", HeroAttribute.Intelligence, HeroRange.Ranged, 98, 25, Position.Mid | Position.Support4);
            Add("Lion", "lion", HeroAttribute.Intelligence, HeroRange.Ranged, 99, 26, Position.Support);
            Add("Muerta", "muerta", HeroAttribute.Intelligence, HeroRange.Ranged, 126, 138, Position.Carry | Position.Mid);
            Add("Necrophos", "necrolyte", HeroAttribute.Intelligence, HeroRange.Ranged, 101, 36, Position.Mid | Position.Offlane);
            Add("Oracle", "oracle", HeroAttribute.Intelligence, HeroRange.Ranged, 103, 111, Position.Support);
            Add("Outworld Destroyer", "obsidian_destroyer", HeroAttribute.Intelligence, HeroRange.Ranged, 104, 76, Position.Mid);
            Add("Puck", "puck", HeroAttribute.Intelligence, HeroRange.Ranged, 105, 13, Position.Mid);
            Add("Pugna", "pugna", HeroAttribute.Intelligence, HeroRange.Ranged, 106, 45, Position.Mid | Position.Support);
            Add("Queen of Pain", "queenofpain", HeroAttribute.Intelligence, HeroRange.Ranged, 107, 39, Position.Mid);
            Add("Ringmaster", "ringmaster", HeroAttribute.Intelligence, HeroRange.Ranged, 128, 131, Position.Support);
            Add("Rubick", "rubick", HeroAttribute.Intelligence, HeroRange.Ranged, 108, 86, Position.Mid | Position.Support);
            Add("Shadow Demon", "shadow_demon", HeroAttribute.Intelligence, HeroRange.Ranged, 109, 79, Position.Support);
            Add("Shadow Shaman", "shadow_shaman", HeroAttribute.Intelligence, HeroRange.Ranged, 110, 27, Position.Support);
            Add("Silencer", "silencer", HeroAttribute.Intelligence, HeroRange.Ranged, 111, 75, Position.Mid | Position.Support);
            Add("Skywrath Mage", "skywrath_mage", HeroAttribute.Intelligence, HeroRange.Ranged, 112, 101, Position.Support);
            Add("Storm Spirit", "storm_spirit", HeroAttribute.Intelligence, HeroRange.Ranged, 113, 17, Position.Mid);
            Add("Tinker", "tinker", HeroAttribute.Intelligence, HeroRange.Ranged, 115, 34, Position.Mid);
            Add("Warlock", "warlock", HeroAttribute.Intelligence, HeroRange.Ranged, 118, 37, Position.Support);
            Add("Winter Wyvern", "winter_wyvern", HeroAttribute.Intelligence, HeroRange.Ranged, 120, 112, Position.Support);
            Add("Witch Doctor", "witch_doctor", HeroAttribute.Intelligence, HeroRange.Ranged, 121, 30, Position.Support);
            Add("Zeus", "zuus", HeroAttribute.Intelligence, HeroRange.Ranged, 122, 22, Position.Mid | Position.Support);
            // Universales
            Add("Abaddon", "abaddon", HeroAttribute.Universal, HeroRange.Melee, 1, 102, Position.Offlane | Position.Support5);
            Add("Arc Warden", "arc_warden", HeroAttribute.Universal, HeroRange.Ranged, 43, 113, Position.Mid);
            Add("Bane", "bane", HeroAttribute.Universal, HeroRange.Ranged, 81, 3, Position.Support);
            Add("Batrider", "batrider", HeroAttribute.Universal, HeroRange.Ranged, 82, 65, Position.Carry | Position.Mid | Position.Offlane | Position.Support4);
            Add("Beastmaster", "beastmaster", HeroAttribute.Universal, HeroRange.Melee, 4, 38, Position.Mid | Position.Offlane);
            Add("Brewmaster", "brewmaster", HeroAttribute.Universal, HeroRange.Melee, 5, 78, Position.Offlane);
            Add("Dazzle", "dazzle", HeroAttribute.Universal, HeroRange.Ranged, 87, 50, Position.Support);
            Add("Death Prophet", "death_prophet", HeroAttribute.Universal, HeroRange.Ranged, 88, 43, Position.Mid | Position.Offlane);
            Add("Enigma", "enigma", HeroAttribute.Universal, HeroRange.Ranged, 91, 33, Position.Offlane | Position.Support);
            Add("Io", "wisp", HeroAttribute.Universal, HeroRange.Ranged, 17, 91, Position.Mid | Position.Support);
            Add("Magnus", "magnataur", HeroAttribute.Universal, HeroRange.Melee, 22, 97, Position.Mid | Position.Offlane | Position.Support4);
            Add("Marci", "marci", HeroAttribute.Universal, HeroRange.Melee, 23, 136, Position.Mid | Position.Offlane | Position.Support);
            Add("Meepo", "meepo", HeroAttribute.Universal, HeroRange.Melee, 57, 82, Position.Carry | Position.Mid);
            Add("Nature's Prophet", "furion", HeroAttribute.Universal, HeroRange.Ranged, 100, 53, Position.Carry | Position.Mid | Position.Support);
            Add("Nyx Assassin", "nyx_assassin", HeroAttribute.Universal, HeroRange.Melee, 62, 88, Position.Mid | Position.Support);
            Add("Pangolier", "pangolier", HeroAttribute.Universal, HeroRange.Melee, 63, 120, Position.Mid | Position.Offlane);
            Add("Sand King", "sand_king", HeroAttribute.Universal, HeroRange.Melee, 29, 16, Position.Mid | Position.Offlane);
            Add("Snapfire", "snapfire", HeroAttribute.Universal, HeroRange.Ranged, 31, 128, Position.Mid | Position.Support);
            Add("Techies", "techies", HeroAttribute.Universal, HeroRange.Ranged, 114, 105, Position.Support);
            Add("Venomancer", "venomancer", HeroAttribute.Universal, HeroRange.Ranged, 77, 40, Position.Support);
            Add("Visage", "visage", HeroAttribute.Universal, HeroRange.Ranged, 116, 92, Position.Mid | Position.Offlane);
            Add("Void Spirit", "void_spirit", HeroAttribute.Universal, HeroRange.Melee, 117, 126, Position.Carry | Position.Mid);
            Add("Windranger", "windrunner", HeroAttribute.Universal, HeroRange.Ranged, 119, 21, Position.Mid | Position.Support);
        }

        private static void Add(string name, string key, HeroAttribute attribute, HeroRange range, int picture, int id, Position positions)
        {
            Heroes.Add(new HeroInfo { Number = Heroes.Count + 1, Name = name, Key = key, Attribute = attribute, Range = range, Picture = picture, Id = id, Positions = positions });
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
