using System.Collections.Generic;

namespace Dota_HotKeys.Items
{
    /// <summary>
    /// Los numeros de quienes juegan un heroe, segun OpenDota: de cada cosa, que valor supera
    /// a que parte de la gente. "core/gold_per_min": [[0.1, 428], [0.2, 513]...].
    /// </summary>
    public sealed class HeroNorms
    {
        public Dictionary<string, List<double[]>> Values { get; set; }

        /// <summary>A que parte de la gente supera, de 0 a 1; null si no se sabe.</summary>
        public double? Beats(bool support, string what, double value)
        {
            List<double[]> steps = Find(support, what);
            if (steps == null)
                return null;
            double atValue = 0, atShare = 0;
            foreach (double[] step in steps)
            {
                if (value < step[1])
                    return atShare + (step[0] - atShare) * (step[1] > atValue ? (value - atValue) / (step[1] - atValue) : 0);
                atShare = step[0];
                atValue = step[1];
            }
            return atShare;
        }

        /// <summary>Lo normal: el valor de en medio.</summary>
        public double? Usual(bool support, string what)
        {
            List<double[]> steps = Find(support, what);
            double[] middle = steps == null ? null : steps.Find(s => s[0] > 0.49 && s[0] < 0.51);
            return middle == null ? (double?)null : middle[1];
        }

        private List<double[]> Find(bool support, string what)
        {
            List<double[]> steps;
            return Values != null && Values.TryGetValue((support ? "support/" : "core/") + what, out steps) && steps != null && steps.Count > 4 ? steps : null;
        }
    }
}
