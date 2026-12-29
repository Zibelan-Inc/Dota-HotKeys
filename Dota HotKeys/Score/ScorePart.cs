namespace Dota_HotKeys.Score
{
    /// <summary>Una de las cosas que cuentan para la nota de una partida, tal como se guarda.</summary>
    public sealed class ScorePart
    {
        /// <summary>Una de las constantes de <see cref="MatchScore"/>.</summary>
        public string Id { get; set; }
        /// <summary>Lo que hizo el jugador.</summary>
        public double Value { get; set; }
        /// <summary>Lo normal con ese heroe o, si no se sabe, en ese rol.</summary>
        public double Usual { get; set; }
        /// <summary>De 0 a 100; 50 es lo normal.</summary>
        public double Points { get; set; }
        /// <summary>Cuanto pesa en la nota.</summary>
        public double Weight { get; set; }
    }
}
