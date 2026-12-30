using System;

namespace Dota_HotKeys.Timers
{
    /// <summary>
    /// El rol del jugador en la partida, para callar lo que no le toca. Dota no lo dice: sale
    /// de donde se suele jugar su heroe, del carril en el que esta y de sus last hits.
    /// Mientras no este claro valen todos los que puede ser.
    /// </summary>
    public sealed class RoleGuess
    {
        private const int LaneFrom = 60, LaneUntil = 6 * 60, SampleEvery = 5, SamplesNeeded = 12;
        /// <summary>
        /// Desde el 2:30 se decide lo que esta claro, desde el 5:00 lo demas, y hasta el 10:00 se
        /// puede corregir.
        /// </summary>
        private const int DecideFrom = 150, SureFrom = 5 * 60, DecideUntil = 10 * 60;

        // Muestras de arriba, medio y abajo.
        private readonly int[] _lanes = new int[4];
        private int? _sampled;
        private Position _read;

        /// <summary>El que eligio el jugador; None para deducirlo.</summary>
        public Position Chosen { get; set; }
        /// <summary>Donde se suele jugar su heroe; None si no se sabe.</summary>
        public Position Hero { get; set; }

        /// <summary>El rol, o los que puede ser.</summary>
        public Position Now
        {
            get
            {
                if (Chosen != Position.None)
                    return Chosen;
                if (_read != Position.None)
                    return _read;
                return Hero != Position.None ? Hero : Position.Any;
            }
        }

        /// <summary>Otra partida.</summary>
        public void Reset()
        {
            Array.Clear(_lanes, 0, _lanes.Length);
            _sampled = null;
            _read = Position.None;
            Hero = Position.None;
        }

        /// <param name="place">Donde esta el heroe, si se sabe.</param>
        /// <param name="radiant">Radiant tiene su carril seguro abajo; Dire, arriba.</param>
        public void Observe(int clock, MapPoint? place, int lastHits, bool radiant, bool dead)
        {
            if (clock > DecideUntil)
            {
                // Abierto a mitad de partida no se vio el carril, pero quien ha farmeado tanto no
                // es support. Al reves no vale: a un carry le puede ir mal.
                if (_read == Position.None && (Hero & Position.Support) != 0 && lastHits * 60.0 / clock >= 4)
                    _read = Hero & Position.Core;
                return;
            }
            if (clock < LaneFrom || dead || !place.HasValue)
                return;
            // Un salto atras (una repeticion) vuelve a contar desde ahi.
            if (_sampled.HasValue && Math.Abs(clock - _sampled.Value) < SampleEvery)
                return;
            _sampled = clock;
            if (clock <= LaneUntil)
                _lanes[(int)LaneMap.At(place.Value)]++;
            if (clock >= DecideFrom)
                Decide(clock, lastHits * 60.0 / clock, radiant);
        }

        private void Decide(int clock, double pace, bool radiant)
        {
            Lane lane = Lane.None;
            int seen = 0;
            foreach (Lane l in new[] { Lane.Top, Lane.Mid, Lane.Bot })
            {
                seen += _lanes[(int)l];
                if (_lanes[(int)l] > _lanes[(int)lane] || lane == Lane.None)
                    lane = l;
            }
            // El que va de carril en carril se queda con lo que diga su heroe.
            if (seen < SamplesNeeded || _lanes[(int)lane] * 2 <= seen)
                return;

            bool onlySupport = Hero != Position.None && (Hero & Position.Core) == 0;
            bool onlyCore = Hero != Position.None && (Hero & Position.Support) == 0;
            bool sure = clock >= SureFrom;
            // En medio, un heroe que se juega ahi casi siempre es el mid.
            bool ownMid = lane == Lane.Mid && (Hero == Position.None || (Hero & Position.Mid) != 0);
            // Con pocos last hits de diferencia y poco tiempo, aun puede ser cualquiera de los dos.
            if (!sure && !ownMid && !onlyCore && !onlySupport && pace >= 1 && pace < 3)
                return;
            // Last hits por minuto de quien farmea. Contra lo que dice su heroe hacen falta mas
            // pruebas: a un carry le puede ir mal el principio.
            double need = onlySupport ? (sure ? 3 : 4) : onlyCore ? (sure ? 1.5 : 0) : ownMid ? 1 : 2;
            // Y para cambiar de idea, mas diferencia que para decidirse.
            if ((_read & Position.Core) != 0)
                need -= 0.5;
            bool farms = pace >= need;
            if (lane == Lane.Mid)
            {
                // Un support que ayuda en medio no es el mid.
                _read = farms || onlyCore ? Position.Mid : Hero == Position.None ? Position.Support : Hero & Position.Support;
                return;
            }
            bool safe = lane == (radiant ? Lane.Bot : Lane.Top);
            if (!farms)
            {
                _read = safe ? Position.Support5 : Position.Support4;
                return;
            }
            // Con los carriles cambiados, manda donde se juega el heroe.
            Position here = safe ? Position.Carry : Position.Offlane, there = safe ? Position.Offlane : Position.Carry;
            _read = (Hero & here) == 0 && (Hero & there) != 0 ? there : here;
        }
    }
}
