using System;

namespace Dota_HotKeys.Timers
{
    /// <summary>Posiciones de un equipo; varias a la vez si el heroe se juega en mas de una.</summary>
    [Flags]
    public enum Position
    {
        None = 0,
        Carry = 1,
        Mid = 2,
        Offlane = 4,
        Support4 = 8,
        Support5 = 16,
        Core = Carry | Mid | Offlane,
        Support = Support4 | Support5,
        Any = Core | Support
    }

    public static class Positions
    {
        /// <summary>Como se escriben en timings.json y en los ajustes. None si no es ninguna.</summary>
        public static Position Parse(string name)
        {
            switch (name)
            {
                case "carry": return Position.Carry;
                case "mid": return Position.Mid;
                case "offlane": return Position.Offlane;
                case "support": return Position.Support;
                case "support4": return Position.Support4;
                case "support5": return Position.Support5;
                case "all": return Position.Any;
                default: return Position.None;
            }
        }

        /// <summary>"Carry", "Support"...; null si puede ser mas de un rol.</summary>
        public static string Name(Position position)
        {
            if (position == Position.None)
                return null;
            if ((position & ~Position.Support) == 0)
                return "Support";
            switch (position)
            {
                case Position.Carry: return "Carry";
                case Position.Mid: return "Mid";
                case Position.Offlane: return "Offlane";
                default: return null;
            }
        }
    }
}
