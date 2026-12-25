using System;
using System.Collections.Generic;

namespace Dota_HotKeys.Timers
{
    /// <summary>
    /// Lo que el jugador lleva encima y se le puede olvidar: el oro del buyback y el TP.
    /// Solo usa sus propios datos, los que Dota manda de su heroe.
    /// </summary>
    public sealed class OwnWatch
    {
        public const string Buyback = "mybuyback";
        public const string Teleport = "tp";

        /// <summary>
        /// Desde cuando guardar el oro del buyback. Las guias dicen el 30 a los que farmean; a
        /// los supports, mas tarde y sin un minuto claro. Las partidas de Turbo duran 0,6 de
        /// lo que una normal.
        /// </summary>
        public const int BuybackFrom = 30 * 60, BuybackFromSupport = 40 * 60;
        private const double TurboLength = 0.6;
        /// <summary>Antes, en la fase de carriles, se gasta para volver y se repone cuando se puede.</summary>
        public const int TeleportFrom = 10 * 60;
        /// <summary>Lo que se puede estar sin TP: comprarlo y que llegue el mensajero.</summary>
        public const int TeleportGrace = 60;
        /// <summary>Con menos, el oro que falta se gana en un momento.</summary>
        private const int ShortGold = 200;
        /// <summary>Lo que se ve la fila tras una compra que deja sin buyback.</summary>
        private const int ShortShown = 60;
        private const int RepeatShort = 120, RepeatTeleport = 240;
        /// <summary>Con mas silencio no se sabe que paso mientras tanto.</summary>
        private const int Gap = 20;

        private int? _clock;
        // Lo que hay que tener para poder pagarlo despues de morir.
        private int _gold, _cost;
        private int? _backAt;
        private bool _could, _dead;
        private bool _shortNew;
        private int? _shortAt, _shortSaidAt;
        private int? _noTeleportSince, _stashSeen, _teleportSaidAt;
        private bool _inStash;

        public void Reset()
        {
            _clock = _backAt = _shortAt = _shortSaidAt = _noTeleportSince = _stashSeen = _teleportSaidAt = null;
            _gold = _cost = 0;
            _could = _dead = _shortNew = _inStash = false;
        }

        public static int KeepGoldFrom(bool turbo, Position role)
        {
            int from = (role & Position.Core) != 0 ? BuybackFrom : BuybackFromSupport;
            return turbo ? (int)(from * TurboLength) : from;
        }

        /// <summary>
        /// El oro que hay que llevar encima para poder pagar el buyback si se muere ahora. Al
        /// morir se pierde 1/40 de lo que vale el heroe, sin tocar el oro fiable, y ese valor
        /// sale del propio precio: 200 mas 1/13. En Turbo no se pierde nada.
        /// </summary>
        public static int GoldToKeep(GsiSnapshot s, bool turbo)
        {
            if (turbo || s.HeroDead)
                return s.BuybackCost;
            int lost = Math.Max(0, s.BuybackCost - 200) * 13 / 40;
            return s.BuybackCost + Math.Min(lost, s.UnreliableGold);
        }

        public void Observe(GsiSnapshot s, bool turbo)
        {
            int clock = s.ClockTime;
            if (_clock.HasValue && clock < _clock.Value - 5)
                Reset();
            else if (_clock.HasValue && clock > _clock.Value + Gap)
            {
                _could = false;
                _noTeleportSince = null;
            }
            _clock = clock;
            FollowBuyback(s, clock, turbo);
            FollowTeleport(s, clock);
        }

        private void FollowBuyback(GsiSnapshot s, int clock, bool turbo)
        {
            _gold = s.Gold;
            _cost = GoldToKeep(s, turbo);
            _backAt = s.BuybackCooldown > 0 ? clock + s.BuybackCooldown : (int?)null;
            bool changed = s.HeroDead != _dead;
            _dead = s.HeroDead;
            if (changed || _cost <= 0 || _backAt.HasValue)
            {
                // Al morir se pierde oro, y al volver hace falta mas: eso no es una compra. Lo que
                // compre estando muerto, si.
                _could = changed && _cost > 0 && !_backAt.HasValue && _gold >= _cost;
                _shortNew = false;
            }
            else if (_gold >= _cost)
            {
                _could = true;
                _shortNew = false;
                _shortAt = null;
            }
            else if (_could && _cost - _gold >= ShortGold)
            {
                _could = false;
                _shortNew = true;
                _shortAt = clock;
            }
        }

        private void FollowTeleport(GsiSnapshot s, int clock)
        {
            _inStash = s.TeleportInStash;
            if (_inStash)
                _stashSeen = clock;
            // Sin la lista de objetos no se sabe si lo lleva.
            if (!s.HasItems || s.CarriesTeleport || s.HeroDead)
                _noTeleportSince = null;
            else if (!_noTeleportSince.HasValue)
                _noTeleportSince = clock;
        }

        private bool LacksTeleport(int clock, bool turbo)
        {
            if (!_noTeleportSince.HasValue || clock < (turbo ? TeleportFrom / 2 : TeleportFrom) || clock - _noTeleportSince.Value < TeleportGrace)
                return false;
            // Salio del alijo hace un momento: lo trae el mensajero.
            return _inStash || !(clock - _stashSeen < TeleportGrace);
        }

        public List<ObjectiveStatus> Statuses(int clock, bool turbo, Position role)
        {
            List<ObjectiveStatus> rows = new List<ObjectiveStatus>();
            if (!_clock.HasValue)
                return rows;
            if (_cost > 0 && clock >= KeepGoldFrom(turbo, role))
            {
                ObjectiveStatus row = new ObjectiveStatus { Id = Buyback, Quiet = true };
                if (_backAt > clock)
                {
                    row.Phase = ObjectivePhase.Waiting;
                    row.At = _backAt;
                    row.SecondsLeft = _backAt.Value - clock;
                }
                else if (_gold >= _cost)
                {
                    row.Phase = ObjectivePhase.Up;
                }
                else
                {
                    row.Phase = ObjectivePhase.Maybe;
                    row.Count = _cost - _gold;
                    row.Quiet = !(clock - _shortAt < ShortShown);
                }
                rows.Add(row);
            }
            if (LacksTeleport(clock, turbo))
                rows.Add(new ObjectiveStatus { Id = Teleport, Phase = ObjectivePhase.Maybe, Count = clock - _noTeleportSince.Value, Stash = _inStash });
            return rows;
        }

        public List<ObjectiveAlert> TakeAlerts(int clock, bool turbo, Position role)
        {
            List<ObjectiveAlert> alerts = new List<ObjectiveAlert>();
            if (_shortNew)
            {
                _shortNew = false;
                if (clock >= KeepGoldFrom(turbo, role) && !(clock - _shortSaidAt < RepeatShort))
                {
                    _shortSaidAt = clock;
                    alerts.Add(new ObjectiveAlert { Id = Buyback, Kind = AlertKind.NoBuybackGold });
                }
            }
            if (LacksTeleport(clock, turbo) && !(clock - _teleportSaidAt < RepeatTeleport))
            {
                _teleportSaidAt = clock;
                alerts.Add(new ObjectiveAlert { Id = Teleport, Kind = _inStash ? AlertKind.TeleportInStash : AlertKind.NoTeleport });
            }
            return alerts;
        }
    }
}
