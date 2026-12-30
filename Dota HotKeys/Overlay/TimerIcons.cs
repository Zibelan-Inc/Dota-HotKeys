using System.Collections.Generic;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Que icono del juego lleva cada aviso.</summary>
    public static class TimerIcons
    {
        public const string Missing = "missing";
        private const string Images = "panorama/images/", Prefix = "aviso_";

        /// <summary>Donde estan en el archivo del juego y como se guardan aqui.</summary>
        public static readonly Dictionary<string, string> Sources = new Dictionary<string, string>
        {
            { Images + "hud/reborn/roshan_timer_roshan_psd", Prefix + MatchTracker.Roshan },
            { Images + "hud/tormentor_timer_icon_radiant_png", Prefix + MatchTracker.Tormentor },
            { Images + "hud/timer/bounty_rune_png", Prefix + "bounty" },
            { Images + "emoticons/water_rune_png", Prefix + "water" },
            { Images + "hud/timer/power_rune_png", Prefix + "power" },
            // En el juego esta escrito asi.
            { Images + "hud/timer/widsom_rune_png", Prefix + "wisdom" },
            { Images + "hud/timer/lotus_png", Prefix + "lotus" },
            { Images + "hud/timer/camps_stacked_png", Prefix + MatchTracker.Stack },
            { Images + "heroes/npc_dota_goodguys_siege_png", Prefix + "siege" },
            { Images + "hud/reborn/icon_glyph_on_psd", Prefix + EnemyTracker.Glyph },
            { Images + "onstage_pods/buyback_noglow_png", Prefix + "buyback" },
            { Images + "events/aghanim/question_mark_icon_png", Prefix + Missing }
        };

        /// <summary>Como se llama el icono de una fila en la carpeta de iconos.</summary>
        public static string Key(string id)
        {
            if (id == OwnWatch.Teleport)
                return "tpscroll";
            return Prefix + (id == OwnWatch.Buyback || id == EnemyTracker.Buyback ? "buyback" : id);
        }
    }
}
