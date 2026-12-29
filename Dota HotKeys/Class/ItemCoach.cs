using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Dota_HotKeys.Items;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Une lo que lleva el jugador, contra quien juega y lo que compran otros, y dice que
    /// objeto toca. Todo en el hilo de la ventana.
    /// </summary>
    public sealed class ItemCoach : IDisposable
    {
        private readonly AppSettings _settings;
        private readonly ItemWatch _watch;
        private readonly ItemGuide _guide;
        private bool _playing;

        public ItemCoach(AppSettings settings, ItemTable table, string folder, SynchronizationContext ui, Func<string> dota)
        {
            _settings = settings;
            Table = table;
            Store = new ItemStore(folder, table, settings.MatchupService, ui, dota, address => Web.Get(address, 25)) { Online = settings.ItemsOnline };
            _watch = new ItemWatch(table);
            _guide = new ItemGuide(table);
        }

        public ItemTable Table { get; private set; }
        public ItemStore Store { get; private set; }
        /// <summary>El plan de la partida; sin partida, el del ultimo heroe elegido.</summary>
        public ItemGuide Guide { get { return _guide; } }
        /// <summary>Lo que lleva encima en la partida en curso, o null si no se sabe.</summary>
        public ItemWatch Watch { get { return _playing && _watch.Known ? _watch : null; } }

        /// <summary>Lo que se busca, hecho a la vista del jugador: null si ya hay plan.</summary>
        public string Note(HeroInfo hero)
        {
            if (Store.Get(hero) != null)
                return null;
            if (Store.Searching(hero))
                return Txt.Get("Buscando qué compran los profesionales...", "Looking up what pros buy...");
            if (!Store.Online)
                return Txt.Get("No hay compras guardadas de este héroe. Enciende \"Mirar en OpenDota\" en la pestaña OBJETOS.", "No saved purchases for this hero. Turn on \"Look up at OpenDota\" in the ITEMS tab.");
            return Store.Problem ?? Txt.Get("Todavía no hay partidas de este héroe en el parche actual.", "There are no matches on this hero in the current patch yet.");
        }

        /// <summary>Con cada mensaje del juego, o mas a menudo.</summary>
        /// <param name="live">Hay una partida en marcha, y es del jugador.</param>
        /// <returns>El objeto que ya se puede pagar y hay que decirlo; null casi siempre.</returns>
        public GameItem Follow(GsiSnapshot s, bool live, HeroInfo hero, Position role, IList<HeroInfo> rivals, bool turbo)
        {
            _playing = live && s != null && hero != null && s.Team.Length > 0;
            if (_playing)
                _watch.Observe(s);
            if (hero == null)
                return null;
            _guide.Update(hero, Store.Get(hero), role, rivals, Watch);
            if (Watch == null || !_settings.ItemVoice)
                return null;
            return _guide.TakeAffordable(s.Gold, ToKeep(s, role, turbo));
        }

        /// <summary>Lo que conviene guardar para el buyback; 0 si aun no toca o esta gastado.</summary>
        private static int ToKeep(GsiSnapshot s, Position role, bool turbo)
        {
            return s.BuybackCost > 0 && s.BuybackCooldown == 0 && s.ClockTime >= OwnWatch.KeepGoldFrom(turbo, role) ? OwnWatch.GoldToKeep(s, turbo) : 0;
        }

        /// <summary>La fila del aviso, o null.</summary>
        public OverlayRow Row(GsiSnapshot s, Position role, bool turbo)
        {
            return !_settings.ItemRow || Watch == null || s == null ? null : ItemTexts.Row(_guide, s.Gold, ToKeep(s, role, turbo));
        }

        /// <summary>Empezo otra partida.</summary>
        public void Forget()
        {
            _guide.Forget();
        }

        public void Dispose()
        {
            Store.Dispose();
        }
    }
}
