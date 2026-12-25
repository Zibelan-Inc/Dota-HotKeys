using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Class;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Como se le cuenta al jugador que falta un enemigo.</summary>
    public static class EnemyTexts
    {
        /// <summary>"en medio", "arriba", "abajo".</summary>
        private static string At(Lane lane)
        {
            switch (lane)
            {
                case Lane.Top: return Txt.Get("arriba", "top");
                case Lane.Bot: return Txt.Get("abajo", "bottom");
                default: return Txt.Get("en medio", "mid");
            }
        }

        private static string From(Lane lane)
        {
            return lane == Lane.Mid ? Txt.Get("de medio", "mid") : Txt.Get("de ", "") + At(lane);
        }

        public static string HeroName(string hero)
        {
            HeroInfo info = HeroCatalog.Find(hero);
            return info == null ? hero.Replace(HeroCatalog.Prefix, "") : info.Name;
        }

        public static string Title(EnemyNotice n)
        {
            return n.Kind == EnemyNoticeKind.Nobody ? Txt.Get("Nadie a la vista", "Nobody in sight") : HeroName(n.Hero);
        }

        public static string Detail(EnemyNotice n)
        {
            switch (n.Kind)
            {
                case EnemyNoticeKind.Missing: return Txt.Get("Falta ", "Missing ") + At(n.Home);
                case EnemyNoticeKind.Away: return Txt.Get("Salió ", "Left ") + From(n.Home);
                default: return Txt.Get("Ningún enemigo visible", "No visible enemies");
            }
        }

        public static string Value(EnemyNotice n)
        {
            if (n.Kind != EnemyNoticeKind.Away)
                return GameClock.Format(n.Seconds);
            return n.Place == Lane.Mid ? Txt.Get("medio", "mid") : At(n.Place);
        }

        /// <summary>Lo que se dice en voz alta; los que faltan a la vez van en una frase.</summary>
        public static List<string> Alerts(IList<EnemyNotice> notices)
        {
            List<string> texts = new List<string>();
            List<EnemyNotice> missing = notices.Where(n => n.Kind == EnemyNoticeKind.Missing).ToList();
            if (missing.Count == 1)
                texts.Add(Txt.Get("Falta " + HeroName(missing[0].Hero) + " " + At(missing[0].Home), HeroName(missing[0].Hero) + " is missing " + At(missing[0].Home)));
            else if (missing.Count > 1)
                texts.Add(Txt.Get("Faltan ", "Missing: ") + string.Join(", ", missing.Take(missing.Count - 1).Select(n => HeroName(n.Hero)))
                    + Txt.Get(" y ", " and ") + HeroName(missing[missing.Count - 1].Hero));
            foreach (EnemyNotice n in notices.Where(n => n.Kind == EnemyNoticeKind.Away))
                texts.Add(Txt.Get(HeroName(n.Hero) + " salió " + From(n.Home) + " y está " + At(n.Place), HeroName(n.Hero) + " left " + From(n.Home) + " and is " + At(n.Place)));
            if (notices.Any(n => n.Kind == EnemyNoticeKind.Nobody))
                texts.Add(Txt.Get("Ningún enemigo a la vista", "No enemies in sight"));
            return texts;
        }
    }
}
