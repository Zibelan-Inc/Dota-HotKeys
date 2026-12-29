using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Class;
using Dota_HotKeys.Items;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Como se cuentan las compras.</summary>
    public static class ItemTexts
    {
        /// <summary>"Evasión: Phantom Assassin y Windranger".</summary>
        public static string Why(Answer answer)
        {
            List<string> names = answer.Rivals.Select(r => r.Name).ToList();
            string who = names.Count == 1 ? names[0]
                : string.Join(", ", names.Take(names.Count - 1)) + Txt.Get(" y ", " and ") + names[names.Count - 1];
            return answer.Threat.Name + ": " + who;
        }

        /// <summary>"Tango x2", con lo que cuestan todos.</summary>
        public static List<KeyValuePair<string, int>> Grouped(IEnumerable<GameItem> items)
        {
            return items.GroupBy(i => i.Key).Select(g => new KeyValuePair<string, int>(g.First().Name + (g.Count() > 1 ? " x" + g.Count() : ""), g.Sum(i => i.Cost))).ToList();
        }

        /// <summary>De donde sale el plan.</summary>
        public static string Source(ItemGuide guide)
        {
            if (guide.Build == null)
                return "";
            if (!guide.Build.FromMatches)
                return Txt.Get("Guía que trae Dota", "Dota's own guide");
            string role = Positions.Name(guide.Role);
            return guide.Games + Txt.Get(" partidas de profesionales", " pro matches") + (role == null ? "" : " · " + role);
        }

        /// <summary>"min 14 · 62 %": cuando lo tienen y cuantos lo hacen.</summary>
        public static string When(PlanStep step, ItemGuide guide)
        {
            string minute = !step.Minute.HasValue ? "" : step.Minute.Value < 1 ? Txt.Get("al empezar", "at the start") : "min " + step.Minute.Value;
            // La guia del juego es una sola: su parte seria siempre el 100 %.
            if (guide.Build == null || !guide.Build.FromMatches)
                return minute;
            return minute + (minute.Length > 0 ? " · " : "") + (100 * step.Share).ToString("0") + " %";
        }

        /// <summary>La fila del siguiente objeto, o null si no hay nada que decir.</summary>
        /// <param name="keep">Oro que conviene guardar para el buyback; 0 si aun no toca.</param>
        public static OverlayRow Row(ItemGuide guide, int gold, int keep)
        {
            PlanStep next = guide.Next;
            if (next == null)
                return null;
            int missing = guide.CostLeft - gold;
            bool ready = missing <= 0;
            return new OverlayRow
            {
                Id = "item",
                Title = next.Item.Name,
                Detail = !ready ? Txt.Get("oro que te falta", "gold to go")
                    : keep > 0 && gold - guide.CostLeft < keep ? Txt.Get("te deja sin buyback", "leaves you without buyback")
                    : Txt.Get("ya tienes el oro", "you have the gold"),
                Value = ready ? Txt.Get("¡Ya!", "Now!") : missing.ToString("N0"),
                Phase = ready ? ObjectivePhase.Now : ObjectivePhase.Waiting
            };
        }
    }
}
