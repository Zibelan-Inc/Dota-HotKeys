using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Class;
using Dota_HotKeys.Players;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Como se cuentan las rachas y los heroes de un jugador.</summary>
    public static class PlayerTexts
    {
        /// <summary>Desde cuantas seguidas se pinta de color.</summary>
        private const int Notable = 3;

        /// <summary>"4 victorias seguidas".</summary>
        public static string Streak(PlayerForm form, bool self)
        {
            int n = form.Streak;
            if (n == 0)
                return Txt.Get("Sin partidas recientes", "No recent matches");
            if (n == 1)
                return self ? Txt.Get("Ganaste la última", "You won the last one") : Txt.Get("Ganó la última", "Won the last one");
            if (n == -1)
                return self ? Txt.Get("Perdiste la última", "You lost the last one") : Txt.Get("Perdió la última", "Lost the last one");
            string more = form.Longer ? Txt.Get(" o más", " or more") : "";
            return n > 0 ? Txt.Get(n + more + " victorias seguidas", n + more + " wins in a row") : Txt.Get(-n + more + " derrotas seguidas", -n + more + " losses in a row");
        }

        /// <summary>Lo mismo donde hay poco sitio: "4 ganadas".</summary>
        public static string Short(PlayerForm form)
        {
            int n = form.Streak;
            if (n == 0)
                return "";
            string count = System.Math.Abs(n) + (form.Longer ? "+" : "");
            return n > 0 ? count + Txt.Get(n == 1 ? " ganada" : " ganadas", n == 1 ? " win" : " wins")
                : count + Txt.Get(n == -1 ? " perdida" : " perdidas", n == -1 ? " loss" : " losses");
        }

        /// <summary>Viene ganando (true) o perdiendo (false) varias; null si no llama la atencion.</summary>
        public static bool? Mood(PlayerForm form)
        {
            return form.Streak >= Notable ? true : form.Streak <= -Notable ? false : (bool?)null;
        }

        /// <summary>"12-8".</summary>
        public static string Score(PlayerForm form)
        {
            return form.Recent.Count == 0 ? "" : form.Wins + "-" + (form.Recent.Count - form.Wins);
        }

        /// <summary>
        /// Como le va con el heroe que lleva o, si aun no se sabe cual es, los que mas juega.
        /// </summary>
        public static string Heroes(PlayerForm form, int heroId, int most)
        {
            if (form.Heroes == null)
                return "";
            HeroInfo hero = HeroCatalog.FindId(heroId);
            if (hero != null)
            {
                HeroForm with = form.With(heroId);
                return Txt.Get("Con ", "As ") + hero.Name + ": " + (with == null
                    ? Txt.Get("primera partida que se le ve", "first match on record")
                    : Games(with.Games) + ", " + Txt.Get("gana el ", "wins ") + Percent(with));
            }
            List<string> played = form.Heroes.Where(h => HeroCatalog.FindId(h.HeroId) != null).Take(most)
                .Select(h => HeroCatalog.FindId(h.HeroId).Name + " " + h.Games + " (" + Percent(h) + ")").ToList();
            return played.Count == 0 ? "" : string.Join(" · ", played);
        }

        public static string Games(int count)
        {
            return count == 1 ? Txt.Get("1 partida", "1 match") : count + Txt.Get(" partidas", " matches");
        }

        public static string Percent(HeroForm hero)
        {
            return hero.WinRate.ToString("0") + " %";
        }

        public static string Hidden
        {
            get { return Txt.Get("Sin historial público", "No public history"); }
        }
    }
}
