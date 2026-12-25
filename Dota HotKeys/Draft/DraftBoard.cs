using System;
using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Class;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Draft
{
    /// <summary>
    /// Lo que se ha marcado de la seleccion de heroes. Lo apunta el jugador: Dota no le
    /// manda a un programa lo que eligen los demas.
    /// </summary>
    public sealed class DraftBoard
    {
        public const int TeamSize = 5;
        private readonly List<HeroInfo> _enemies = new List<HeroInfo>();
        private readonly HashSet<HeroInfo> _gone = new HashSet<HeroInfo>();

        /// <summary>Los del rival, en el orden en que se marcaron.</summary>
        public IList<HeroInfo> Enemies { get { return _enemies.AsReadOnly(); } }

        public event Action Changed;

        /// <summary>Elegido por un companero o baneado.</summary>
        public bool IsGone(HeroInfo hero)
        {
            return _gone.Contains(hero);
        }

        /// <summary>Aun se puede elegir.</summary>
        public bool IsFree(HeroInfo hero)
        {
            return !_gone.Contains(hero) && !_enemies.Contains(hero);
        }

        public bool Empty { get { return _enemies.Count == 0 && _gone.Count == 0; } }

        /// <summary>Marca o desmarca a un rival. Falso si ya hay cinco.</summary>
        public bool ToggleEnemy(HeroInfo hero)
        {
            if (!_enemies.Remove(hero))
            {
                if (_enemies.Count == TeamSize)
                    return false;
                _gone.Remove(hero);
                _enemies.Add(hero);
            }
            Notify();
            return true;
        }

        public void ToggleGone(HeroInfo hero)
        {
            if (!_gone.Remove(hero))
            {
                _enemies.Remove(hero);
                _gone.Add(hero);
            }
            Notify();
        }

        public void Clear()
        {
            if (Empty)
                return;
            _enemies.Clear();
            _gone.Clear();
            Notify();
        }

        private void Notify()
        {
            Action changed = Changed;
            if (changed != null)
                changed();
        }
    }

    /// <summary>Un heroe que se puede elegir, con lo que se sabe de el.</summary>
    public sealed class Suggestion
    {
        public HeroInfo Hero { get; internal set; }
        /// <summary>Puntos de ventaja contra cada rival, en su orden.</summary>
        public double[] Against { get; internal set; }
        /// <summary>La suma de los anteriores.</summary>
        public double Edge { get; internal set; }
        /// <summary>Lo que gana en general, en tanto por ciento.</summary>
        public double WinRate { get; internal set; }
        /// <summary>Por lo que se ordenan: la ventaja y lo bueno que es en general.</summary>
        public double Score { get { return Edge + WinRate - 50; } }
    }

    public static class DraftAdvisor
    {
        /// <summary>Los que aun se pueden elegir, del mejor al peor contra los rivales marcados.</summary>
        /// <param name="position">Solo los que se juegan ahi; None para todos.</param>
        public static List<Suggestion> Rank(MatchupTable table, DraftBoard board, Position position)
        {
            return HeroCatalog.All
                .Where(h => board.IsFree(h) && (position == Position.None || (h.Positions & position) != 0))
                .Select(h =>
                {
                    double[] against = board.Enemies.Select(e => 100 * table.Advantage(h, e)).ToArray();
                    return new Suggestion { Hero = h, Against = against, Edge = against.Sum(), WinRate = 100 * table.WinRate(h) };
                })
                .OrderByDescending(s => s.Score).ThenBy(s => s.Hero.Number)
                .ToList();
        }
    }
}
