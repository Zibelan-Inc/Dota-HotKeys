using System;
using Dota_HotKeys.Class;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Como se le cuentan al jugador sus muertes.</summary>
    public static class DeathTexts
    {
        /// <summary>"arriba, en su lado", "tu bosque"...</summary>
        /// <param name="radiant">El equipo del jugador.</param>
        public static string Place(DeathNote d, bool radiant)
        {
            MapPoint p = new MapPoint(d.X, d.Y);
            if (LaneMap.InBase(p, radiant))
                return Txt.Get("tu base", "your base");
            if (LaneMap.InBase(p, !radiant))
                return Txt.Get("base enemiga", "enemy base");
            bool mine = LaneMap.OnSide(p, radiant), river = LaneMap.NearRiver(p);
            Lane lane = LaneMap.At(p);
            if (lane == Lane.None)
                return river ? Txt.Get("río", "river") : mine ? Txt.Get("tu bosque", "your jungle") : Txt.Get("bosque enemigo", "enemy jungle");
            string name = lane == Lane.Top ? Txt.Get("arriba", "top") : lane == Lane.Bot ? Txt.Get("abajo", "bottom") : Txt.Get("medio", "mid");
            return river ? name : name + (mine ? Txt.Get(", en tu lado", ", your side") : Txt.Get(", en su lado", ", their side"));
        }

        /// <summary>"12:03  tu bosque".</summary>
        public static string Where(DeathNote d, bool radiant)
        {
            return GameClock.Format(d.At) + "  " + Place(d, radiant);
        }

        /// <summary>Murio con oro que pudo gastar.</summary>
        public static bool Wasted(DeathNote d)
        {
            return d.Unspent() >= DeathNote.MuchGold;
        }

        /// <summary>"1.250" o, si guardaba para el buyback, lo que le sobraba.</summary>
        public static string Gold(DeathNote d)
        {
            return d.Unspent().ToString("N0");
        }
    }
}
