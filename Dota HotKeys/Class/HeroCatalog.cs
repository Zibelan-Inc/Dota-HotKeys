using System;
using System.Collections.Generic;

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
            Add("Alchemist", "alchemist", HeroAttribute.Strength, HeroRange.Melee, 2);
            Add("Axe", "axe", HeroAttribute.Strength, HeroRange.Melee, 3);
            Add("Bristleback", "bristleback", HeroAttribute.Strength, HeroRange.Melee, 6);
            Add("Centaur Warrunner", "centaur", HeroAttribute.Strength, HeroRange.Melee, 7);
            Add("Chaos Knight", "chaos_knight", HeroAttribute.Strength, HeroRange.Melee, 8);
            Add("Clockwerk", "rattletrap", HeroAttribute.Strength, HeroRange.Melee, 9);
            Add("Dawnbreaker", "dawnbreaker", HeroAttribute.Strength, HeroRange.Melee, 10);
            Add("Doom", "doom_bringer", HeroAttribute.Strength, HeroRange.Melee, 11);
            Add("Dragon Knight", "dragon_knight", HeroAttribute.Strength, HeroRange.Melee, 12);
            Add("Earth Spirit", "earth_spirit", HeroAttribute.Strength, HeroRange.Melee, 13);
            Add("Earthshaker", "earthshaker", HeroAttribute.Strength, HeroRange.Melee, 14);
            Add("Elder Titan", "elder_titan", HeroAttribute.Strength, HeroRange.Melee, 15);
            Add("Huskar", "huskar", HeroAttribute.Strength, HeroRange.Ranged, 16);
            Add("Kunkka", "kunkka", HeroAttribute.Strength, HeroRange.Melee, 18);
            Add("Largo", "largo", HeroAttribute.Strength, HeroRange.Melee, 125);
            Add("Legion Commander", "legion_commander", HeroAttribute.Strength, HeroRange.Melee, 19);
            Add("Lifestealer", "life_stealer", HeroAttribute.Strength, HeroRange.Melee, 20);
            Add("Lycan", "lycan", HeroAttribute.Strength, HeroRange.Melee, 21);
            Add("Mars", "mars", HeroAttribute.Strength, HeroRange.Melee, 24);
            Add("Night Stalker", "night_stalker", HeroAttribute.Strength, HeroRange.Melee, 25);
            Add("Ogre Magi", "ogre_magi", HeroAttribute.Strength, HeroRange.Melee, 102);
            Add("Omniknight", "omniknight", HeroAttribute.Strength, HeroRange.Melee, 26);
            Add("Phoenix", "phoenix", HeroAttribute.Strength, HeroRange.Ranged, 27);
            Add("Primal Beast", "primal_beast", HeroAttribute.Strength, HeroRange.Melee, 127);
            Add("Pudge", "pudge", HeroAttribute.Strength, HeroRange.Melee, 28);
            Add("Slardar", "slardar", HeroAttribute.Strength, HeroRange.Melee, 30);
            Add("Spirit Breaker", "spirit_breaker", HeroAttribute.Strength, HeroRange.Melee, 32);
            Add("Sven", "sven", HeroAttribute.Strength, HeroRange.Melee, 33);
            Add("Tidehunter", "tidehunter", HeroAttribute.Strength, HeroRange.Melee, 34);
            Add("Timbersaw", "shredder", HeroAttribute.Strength, HeroRange.Melee, 35);
            Add("Tiny", "tiny", HeroAttribute.Strength, HeroRange.Melee, 36);
            Add("Treant Protector", "treant", HeroAttribute.Strength, HeroRange.Melee, 37);
            Add("Tusk", "tusk", HeroAttribute.Strength, HeroRange.Melee, 38);
            Add("Underlord", "abyssal_underlord", HeroAttribute.Strength, HeroRange.Melee, 39);
            Add("Undying", "undying", HeroAttribute.Strength, HeroRange.Melee, 40);
            Add("Wraith King", "skeleton_king", HeroAttribute.Strength, HeroRange.Melee, 41);
            // Agilidad
            Add("Anti-Mage", "antimage", HeroAttribute.Agility, HeroRange.Melee, 42);
            Add("Bloodseeker", "bloodseeker", HeroAttribute.Agility, HeroRange.Melee, 44);
            Add("Bounty Hunter", "bounty_hunter", HeroAttribute.Agility, HeroRange.Melee, 45);
            Add("Broodmother", "broodmother", HeroAttribute.Agility, HeroRange.Melee, 46);
            Add("Clinkz", "clinkz", HeroAttribute.Agility, HeroRange.Ranged, 47);
            Add("Drow Ranger", "drow_ranger", HeroAttribute.Agility, HeroRange.Ranged, 48);
            Add("Ember Spirit", "ember_spirit", HeroAttribute.Agility, HeroRange.Melee, 49);
            Add("Faceless Void", "faceless_void", HeroAttribute.Agility, HeroRange.Melee, 50);
            Add("Gyrocopter", "gyrocopter", HeroAttribute.Agility, HeroRange.Ranged, 51);
            Add("Hoodwink", "hoodwink", HeroAttribute.Agility, HeroRange.Ranged, 52);
            Add("Juggernaut", "juggernaut", HeroAttribute.Agility, HeroRange.Melee, 53);
            Add("Kez", "kez", HeroAttribute.Agility, HeroRange.Melee, 124);
            Add("Lone Druid", "lone_druid", HeroAttribute.Agility, HeroRange.Both, 54);
            Add("Luna", "luna", HeroAttribute.Agility, HeroRange.Ranged, 55);
            Add("Medusa", "medusa", HeroAttribute.Agility, HeroRange.Ranged, 56);
            Add("Mirana", "mirana", HeroAttribute.Agility, HeroRange.Ranged, 58);
            Add("Monkey King", "monkey_king", HeroAttribute.Agility, HeroRange.Melee, 59);
            Add("Morphling", "morphling", HeroAttribute.Agility, HeroRange.Ranged, 60);
            Add("Naga Siren", "naga_siren", HeroAttribute.Agility, HeroRange.Melee, 61);
            Add("Phantom Assassin", "phantom_assassin", HeroAttribute.Agility, HeroRange.Melee, 64);
            Add("Phantom Lancer", "phantom_lancer", HeroAttribute.Agility, HeroRange.Melee, 65);
            Add("Razor", "razor", HeroAttribute.Agility, HeroRange.Ranged, 66);
            Add("Riki", "riki", HeroAttribute.Agility, HeroRange.Melee, 67);
            Add("Shadow Fiend", "nevermore", HeroAttribute.Agility, HeroRange.Ranged, 68);
            Add("Slark", "slark", HeroAttribute.Agility, HeroRange.Melee, 69);
            Add("Sniper", "sniper", HeroAttribute.Agility, HeroRange.Ranged, 70);
            Add("Spectre", "spectre", HeroAttribute.Agility, HeroRange.Melee, 71);
            Add("Templar Assassin", "templar_assassin", HeroAttribute.Agility, HeroRange.Ranged, 72);
            Add("Terrorblade", "terrorblade", HeroAttribute.Agility, HeroRange.Both, 73);
            Add("Troll Warlord", "troll_warlord", HeroAttribute.Agility, HeroRange.Both, 74);
            Add("Ursa", "ursa", HeroAttribute.Agility, HeroRange.Melee, 75);
            Add("Vengeful Spirit", "vengefulspirit", HeroAttribute.Agility, HeroRange.Ranged, 76);
            Add("Viper", "viper", HeroAttribute.Agility, HeroRange.Ranged, 78);
            Add("Weaver", "weaver", HeroAttribute.Agility, HeroRange.Ranged, 79);
            // Inteligencia
            Add("Ancient Apparition", "ancient_apparition", HeroAttribute.Intelligence, HeroRange.Ranged, 80);
            Add("Bex", "bex", HeroAttribute.Intelligence, HeroRange.Ranged, 123);
            Add("Chen", "chen", HeroAttribute.Intelligence, HeroRange.Ranged, 83);
            Add("Crystal Maiden", "crystal_maiden", HeroAttribute.Intelligence, HeroRange.Ranged, 84);
            Add("Dark Seer", "dark_seer", HeroAttribute.Intelligence, HeroRange.Melee, 85);
            Add("Dark Willow", "dark_willow", HeroAttribute.Intelligence, HeroRange.Ranged, 86);
            Add("Disruptor", "disruptor", HeroAttribute.Intelligence, HeroRange.Ranged, 89);
            Add("Enchantress", "enchantress", HeroAttribute.Intelligence, HeroRange.Ranged, 90);
            Add("Grimstroke", "grimstroke", HeroAttribute.Intelligence, HeroRange.Ranged, 92);
            Add("Invoker", "invoker", HeroAttribute.Intelligence, HeroRange.Ranged, 93);
            Add("Jakiro", "jakiro", HeroAttribute.Intelligence, HeroRange.Ranged, 94);
            Add("Keeper of the Light", "keeper_of_the_light", HeroAttribute.Intelligence, HeroRange.Ranged, 95);
            Add("Leshrac", "leshrac", HeroAttribute.Intelligence, HeroRange.Ranged, 96);
            Add("Lich", "lich", HeroAttribute.Intelligence, HeroRange.Ranged, 97);
            Add("Lina", "lina", HeroAttribute.Intelligence, HeroRange.Ranged, 98);
            Add("Lion", "lion", HeroAttribute.Intelligence, HeroRange.Ranged, 99);
            Add("Muerta", "muerta", HeroAttribute.Intelligence, HeroRange.Ranged, 126);
            Add("Necrophos", "necrolyte", HeroAttribute.Intelligence, HeroRange.Ranged, 101);
            Add("Oracle", "oracle", HeroAttribute.Intelligence, HeroRange.Ranged, 103);
            Add("Outworld Destroyer", "obsidian_destroyer", HeroAttribute.Intelligence, HeroRange.Ranged, 104);
            Add("Puck", "puck", HeroAttribute.Intelligence, HeroRange.Ranged, 105);
            Add("Pugna", "pugna", HeroAttribute.Intelligence, HeroRange.Ranged, 106);
            Add("Queen of Pain", "queenofpain", HeroAttribute.Intelligence, HeroRange.Ranged, 107);
            Add("Ringmaster", "ringmaster", HeroAttribute.Intelligence, HeroRange.Ranged, 128);
            Add("Rubick", "rubick", HeroAttribute.Intelligence, HeroRange.Ranged, 108);
            Add("Shadow Demon", "shadow_demon", HeroAttribute.Intelligence, HeroRange.Ranged, 109);
            Add("Shadow Shaman", "shadow_shaman", HeroAttribute.Intelligence, HeroRange.Ranged, 110);
            Add("Silencer", "silencer", HeroAttribute.Intelligence, HeroRange.Ranged, 111);
            Add("Skywrath Mage", "skywrath_mage", HeroAttribute.Intelligence, HeroRange.Ranged, 112);
            Add("Storm Spirit", "storm_spirit", HeroAttribute.Intelligence, HeroRange.Ranged, 113);
            Add("Tinker", "tinker", HeroAttribute.Intelligence, HeroRange.Ranged, 115);
            Add("Warlock", "warlock", HeroAttribute.Intelligence, HeroRange.Ranged, 118);
            Add("Winter Wyvern", "winter_wyvern", HeroAttribute.Intelligence, HeroRange.Ranged, 120);
            Add("Witch Doctor", "witch_doctor", HeroAttribute.Intelligence, HeroRange.Ranged, 121);
            Add("Zeus", "zuus", HeroAttribute.Intelligence, HeroRange.Ranged, 122);
            // Universales
            Add("Abaddon", "abaddon", HeroAttribute.Universal, HeroRange.Melee, 1);
            Add("Arc Warden", "arc_warden", HeroAttribute.Universal, HeroRange.Ranged, 43);
            Add("Bane", "bane", HeroAttribute.Universal, HeroRange.Ranged, 81);
            Add("Batrider", "batrider", HeroAttribute.Universal, HeroRange.Ranged, 82);
            Add("Beastmaster", "beastmaster", HeroAttribute.Universal, HeroRange.Melee, 4);
            Add("Brewmaster", "brewmaster", HeroAttribute.Universal, HeroRange.Melee, 5);
            Add("Dazzle", "dazzle", HeroAttribute.Universal, HeroRange.Ranged, 87);
            Add("Death Prophet", "death_prophet", HeroAttribute.Universal, HeroRange.Ranged, 88);
            Add("Enigma", "enigma", HeroAttribute.Universal, HeroRange.Ranged, 91);
            Add("Io", "wisp", HeroAttribute.Universal, HeroRange.Ranged, 17);
            Add("Magnus", "magnataur", HeroAttribute.Universal, HeroRange.Melee, 22);
            Add("Marci", "marci", HeroAttribute.Universal, HeroRange.Melee, 23);
            Add("Meepo", "meepo", HeroAttribute.Universal, HeroRange.Melee, 57);
            Add("Nature's Prophet", "furion", HeroAttribute.Universal, HeroRange.Ranged, 100);
            Add("Nyx Assassin", "nyx_assassin", HeroAttribute.Universal, HeroRange.Melee, 62);
            Add("Pangolier", "pangolier", HeroAttribute.Universal, HeroRange.Melee, 63);
            Add("Sand King", "sand_king", HeroAttribute.Universal, HeroRange.Melee, 29);
            Add("Snapfire", "snapfire", HeroAttribute.Universal, HeroRange.Ranged, 31);
            Add("Techies", "techies", HeroAttribute.Universal, HeroRange.Ranged, 114);
            Add("Venomancer", "venomancer", HeroAttribute.Universal, HeroRange.Ranged, 77);
            Add("Visage", "visage", HeroAttribute.Universal, HeroRange.Ranged, 116);
            Add("Void Spirit", "void_spirit", HeroAttribute.Universal, HeroRange.Melee, 117);
            Add("Windranger", "windrunner", HeroAttribute.Universal, HeroRange.Ranged, 119);
        }

        private static void Add(string name, string key, HeroAttribute attribute, HeroRange range, int picture)
        {
            Heroes.Add(new HeroInfo { Number = Heroes.Count + 1, Name = name, Key = key, Attribute = attribute, Range = range, Picture = picture });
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
