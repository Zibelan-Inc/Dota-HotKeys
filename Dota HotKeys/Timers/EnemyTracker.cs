using System;
using System.Collections.Generic;
using System.Linq;

namespace Dota_HotKeys.Timers
{
    /// <summary>
    /// El glifo y los buybacks del otro equipo. El juego dice cuando los usan; aqui se
    /// calcula cuando vuelven a tenerlos.
    /// </summary>
    public sealed class EnemyTracker
    {
        public const string Glyph = "glyph";
        public const string Buyback = "buyback";
        /// <summary>Lo que puede tardar el jugador en apuntar a mano lo que el juego tambien dice.</summary>
        private const int SameUse = 20;

        private sealed class Use
        {
            public int Clock;
            public int Player;
            public bool ByHand;
        }

        /// <summary>Cargas del glifo a una hora.</summary>
        private sealed class GlyphState
        {
            public int Charges;
            public int? NextAt;
            /// <summary>La ultima vez que se quedo sin cargas, y cuando recupero la primera.</summary>
            public int? EmptyAt;
            public int? BackAt;
        }

        private readonly List<Use> _glyphs = new List<Use>();
        private readonly List<Use> _buybacks = new List<Use>();
        private bool _gameTellsGlyph;
        private bool _gameTellsBuyback;
        private int _byHand;

        public void Reset()
        {
            _glyphs.Clear();
            _buybacks.Clear();
            _gameTellsGlyph = _gameTellsBuyback = false;
        }

        public void Shift(int seconds)
        {
            foreach (Use use in _glyphs.Concat(_buybacks))
                use.Clock += seconds;
        }

        public void DropFuture(int clock)
        {
            _glyphs.RemoveAll(u => u.Clock > clock);
            _buybacks.RemoveAll(u => u.Clock > clock);
        }

        /// <summary>El enemigo uso el glifo. Falso si ya estaba apuntado.</summary>
        public bool GlyphUsed(int clock, bool fromGame)
        {
            return Add(_glyphs, ref _gameTellsGlyph, clock, 0, fromGame);
        }

        /// <summary>Un enemigo hizo buyback. A mano no se sabe quien.</summary>
        public bool BoughtBack(int player, int clock, bool fromGame)
        {
            return Add(_buybacks, ref _gameTellsBuyback, clock, fromGame ? player : --_byHand, fromGame);
        }

        private static bool Add(List<Use> uses, ref bool gameTells, int clock, int player, bool fromGame)
        {
            if (fromGame)
            {
                gameTells = true;
                // Si el jugador ya lo habia apuntado a mano, manda la hora del juego.
                uses.RemoveAll(u => u.ByHand && Math.Abs(u.Clock - clock) <= SameUse);
            }
            else if (gameTells)
            {
                return false;
            }
            uses.Add(new Use { Clock = clock, Player = player, ByHand = !fromGame });
            uses.Sort((a, b) => a.Clock.CompareTo(b.Clock));
            return true;
        }

        /// <summary>
        /// Repasa los usos en orden. La cuenta atras corre mientras falte alguna carga, y
        /// vuelve a empezar con cada una que llega.
        /// </summary>
        /// <param name="emptyAt">Si se da, se cuenta como si a esa hora no tuvieran ninguna.</param>
        private GlyphState GlyphAt(int clock, MatchTimings timings, int? emptyAt = null)
        {
            GlyphState s = new GlyphState { Charges = emptyAt.HasValue ? 0 : timings.GlyphCharges, NextAt = emptyAt + timings.GlyphRecharge };
            foreach (Use use in _glyphs)
            {
                if (use.Clock > clock)
                    break;
                if (use.Clock < emptyAt)
                    continue;
                Recharge(s, use.Clock, timings);
                // Si lo usan cuando creiamos que no tenian, la cuenta iba tarde: empieza ahora.
                if (s.Charges == 0 || !s.NextAt.HasValue)
                    s.NextAt = use.Clock + timings.GlyphRecharge;
                s.Charges = Math.Max(0, s.Charges - 1);
                if (s.Charges == 0)
                    s.EmptyAt = use.Clock;
            }
            Recharge(s, clock, timings);
            return s;
        }

        private static void Recharge(GlyphState s, int clock, MatchTimings timings)
        {
            while (s.NextAt.HasValue && s.NextAt.Value <= clock)
            {
                if (s.Charges == 0)
                    s.BackAt = s.NextAt;
                s.Charges++;
                s.NextAt = s.Charges < timings.GlyphCharges ? s.NextAt + timings.GlyphRecharge : null;
            }
        }

        /// <summary>Hora a la que recupera el buyback cada enemigo que lo gasto.</summary>
        private IEnumerable<int> BuybackReturns(MatchTimings timings)
        {
            return _buybacks.GroupBy(u => u.Player).Select(g => g.Max(u => u.Clock) + timings.BuybackCooldown);
        }

        /// <summary>
        /// Las filas que tienen algo que decir: si el enemigo tiene todas las cargas y
        /// todos los buybacks, ninguna.
        /// </summary>
        /// <param name="since">Hora desde la que se ve la partida sin cortes.</param>
        public IEnumerable<ObjectiveStatus> Statuses(int clock, int since, int warn, MatchTimings timings)
        {
            GlyphState glyph = GlyphAt(clock, timings);
            if (glyph.NextAt.HasValue)
            {
                int left = glyph.NextAt.Value - clock;
                yield return new ObjectiveStatus
                {
                    Id = Glyph,
                    At = glyph.NextAt,
                    SecondsLeft = left,
                    Count = glyph.Charges,
                    // Se cuenta desde el maximo, pero Valve no dice con cuantas se empieza, y lo
                    // que paso sin verlo pudo gastar alguna. Si aun empezando de cero salen las
                    // mismas, son esas seguro.
                    AtMost = GlyphAt(clock, timings, Math.Max(0, since)).Charges < glyph.Charges,
                    Phase = glyph.Charges > 0 ? ObjectivePhase.Waiting : left <= warn ? ObjectivePhase.Soon : ObjectivePhase.Chance
                };
            }

            List<int> returns = BuybackReturns(timings).Where(at => at > clock).ToList();
            if (returns.Count > 0)
            {
                int at = returns.Min();
                yield return new ObjectiveStatus
                {
                    Id = Buyback,
                    At = at,
                    SecondsLeft = at - clock,
                    Count = returns.Count,
                    Phase = at - clock <= warn ? ObjectivePhase.Soon : ObjectivePhase.Chance
                };
            }
        }

        /// <summary>Los momentos que se avisan, con su hora.</summary>
        public IEnumerable<KeyValuePair<AlertKind, int>> Moments(int clock, MatchTimings timings)
        {
            GlyphState glyph = GlyphAt(clock, timings);
            if (glyph.EmptyAt.HasValue)
                yield return new KeyValuePair<AlertKind, int>(AlertKind.GlyphOut, glyph.EmptyAt.Value);
            if (glyph.BackAt.HasValue)
                yield return new KeyValuePair<AlertKind, int>(AlertKind.GlyphBack, glyph.BackAt.Value);
            foreach (int at in BuybackReturns(timings))
                yield return new KeyValuePair<AlertKind, int>(AlertKind.BuybackBack, at);
        }
    }
}
