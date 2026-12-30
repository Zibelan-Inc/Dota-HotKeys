using System;
using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Items
{
    /// <summary>Una compra de una partida.</summary>
    public sealed class Purchase
    {
        public string Key { get; set; }
        /// <summary>Segundos del reloj de la partida; null si no se sabe.</summary>
        public int? At { get; set; }
    }

    /// <summary>Lo que compro un jugador en una partida, en orden.</summary>
    public sealed class BuildMatch
    {
        /// <summary>None si no se sabe.</summary>
        public Position Role { get; set; }
        public bool Won { get; set; }
        /// <summary>Lo de antes de empezar.</summary>
        public List<string> Start { get; set; }
        public List<Purchase> Bought { get; set; }
    }

    /// <summary>Las partidas de las que se aprende que comprar con un heroe.</summary>
    public sealed class HeroBuild
    {
        /// <summary>Con menos partidas, un rol no dice nada.</summary>
        public const int Enough = 8;

        /// <summary>El heroe, sin el "npc_dota_hero_".</summary>
        public string Hero { get; set; }
        /// <summary>
        /// Sacado de partidas de profesionales. Si no, es la guia que trae Dota, que no dice
        /// minutos ni roles.
        /// </summary>
        public bool FromMatches { get; set; }
        public DateTime TakenAt { get; set; }
        public List<BuildMatch> Matches { get; set; }
        /// <summary>Con que se compara el jugador al acabar; null si no se sabe.</summary>
        public HeroNorms Norms { get; set; }

        private static readonly Position[] Each = { Position.Carry, Position.Mid, Position.Offlane, Position.Support };

        /// <summary>Partidas de ese rol.</summary>
        public int Games(Position role)
        {
            return Matches.Count(m => (m.Role & role) != 0);
        }

        /// <summary>
        /// El rol del que hay que mirar las compras. Si puede ser mas de uno, el mas jugado
        /// de ellos; si de ese no hay bastantes partidas, el que mas tenga.
        /// </summary>
        public Position Best(Position role)
        {
            return Each.OrderByDescending(r => (r & role) != 0 && Games(r) >= Enough).ThenByDescending(r => Games(r)).First();
        }

        /// <summary>Las partidas de ese rol, o todas si no se sabe el de ninguna.</summary>
        public List<BuildMatch> Of(Position role)
        {
            List<BuildMatch> known = Matches.Where(m => (m.Role & role) != 0).ToList();
            return known.Count > 0 ? known : Matches;
        }
    }
}
