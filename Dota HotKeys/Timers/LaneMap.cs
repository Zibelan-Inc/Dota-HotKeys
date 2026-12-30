using System;

namespace Dota_HotKeys.Timers
{
    public enum Lane { None, Top, Mid, Bot }

    /// <summary>Un sitio del mapa, en las unidades del juego: el centro es 0, 0.</summary>
    public struct MapPoint
    {
        public readonly double X;
        public readonly double Y;

        public MapPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public static double Distance(MapPoint a, MapPoint b)
        {
            return Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        }
    }

    /// <summary>Que carril es cada sitio del mapa.</summary>
    public static class LaneMap
    {
        /// <summary>Hasta aqui del camino de los creeps se cuenta como estar en el carril.</summary>
        private const double Width = 1500;

        // Cada camino pasa por sus torres. Las posiciones son las que manda el juego en la
        // 7.41 y la 7.42; la esquina es por donde van los creeps.
        private static readonly MapPoint[] Top =
        {
            new MapPoint(-6592, -3408), new MapPoint(-6501, -872), new MapPoint(-6336, 1856),
            new MapPoint(-6200, 4700), new MapPoint(-5274, 5800), new MapPoint(-128, 6016), new MapPoint(3552, 5776)
        };
        private static readonly MapPoint[] Mid =
        {
            new MapPoint(-4640, -4144), new MapPoint(-3190, -2926), new MapPoint(-1544, -1408),
            new MapPoint(524, 652), new MapPoint(2496, 2112), new MapPoint(4272, 3759)
        };
        private static readonly MapPoint[] Bot =
        {
            new MapPoint(-3952, -6112), new MapPoint(-360, -6256), new MapPoint(4859, -6200),
            new MapPoint(6100, -5000), new MapPoint(6269, -2240), new MapPoint(6400, 384), new MapPoint(6336, 3032)
        };

        private static readonly MapPoint RadiantAncient = new MapPoint(-5920, -5352), DireAncient = new MapPoint(5528, 5000);
        private static readonly MapPoint RadiantFountain = new MapPoint(-7456, -6938), DireFountain = new MapPoint(7408, 6848);

        /// <summary>Dentro de la base, contando sus torres de la entrada y la fuente.</summary>
        public static bool InBase(MapPoint p, bool radiant)
        {
            return MapPoint.Distance(p, radiant ? RadiantAncient : DireAncient) < 2400
                || MapPoint.Distance(p, radiant ? RadiantFountain : DireFountain) < 1500;
        }

        /// <summary>El rio va de la esquina de arriba a la izquierda a la de abajo a la derecha.</summary>
        public static bool NearRiver(MapPoint p)
        {
            return Math.Abs(p.X + p.Y) < 1500;
        }

        /// <summary>En la mitad del mapa de ese equipo.</summary>
        public static bool OnSide(MapPoint p, bool radiant)
        {
            return p.X + p.Y < 0 == radiant;
        }

        /// <summary>El carril de ese sitio, o None si es bosque, rio o base.</summary>
        public static Lane At(MapPoint p)
        {
            double top = Distance(p, Top), mid = Distance(p, Mid), bot = Distance(p, Bot);
            double nearest = Math.Min(mid, Math.Min(top, bot));
            if (nearest > Width)
                return Lane.None;
            return nearest == mid ? Lane.Mid : nearest == top ? Lane.Top : Lane.Bot;
        }

        private static double Distance(MapPoint p, MapPoint[] path)
        {
            double nearest = double.MaxValue;
            for (int i = 1; i < path.Length; i++)
                nearest = Math.Min(nearest, Distance(p, path[i - 1], path[i]));
            return nearest;
        }

        private static double Distance(MapPoint p, MapPoint a, MapPoint b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y;
            double t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / (dx * dx + dy * dy);
            t = Math.Max(0, Math.Min(1, t));
            return MapPoint.Distance(p, new MapPoint(a.X + t * dx, a.Y + t * dy));
        }
    }
}
