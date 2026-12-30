using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Dota_HotKeys.Class;
using Dota_HotKeys.Items;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Score;
using Dota_HotKeys.Timers;

namespace Tests
{
    /// <summary>Los objetos y la nota de la partida.</summary>
    static partial class TestCases
    {
        private static ItemTable Table()
        {
            string error;
            ItemTable table = ItemTable.Load(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "items.json"), out error);
            Check.Equal(null, error);
            return table;
        }

        private static HeroBuild Pros(string hero = "axe", FakeBuilds fake = null)
        {
            BuildSource source = new BuildSource("http://x/", (fake ?? new FakeBuilds()).Reply, seconds => true);
            return source.Read(HeroCatalog.FindKey(hero), 0, new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc));
        }

        private static string ItemKeys(IEnumerable<PlanStep> steps)
        {
            return string.Join(" ", steps.Select(s => s.Item.Key));
        }

        private static HeroInfo[] Heroes(params string[] keys)
        {
            return keys.Select(HeroCatalog.FindKey).ToArray();
        }

        public static void ItemTableIsConsistent()
        {
            ItemTable t = Table();
            Check.Equal("7.42a", t.Patch);
            Check.True(t.Items.Count > 150, "faltan objetos");
            foreach (GameItem item in t.Items)
            {
                // Una pieza de menos o un precio viejo dan un papel de receta imposible.
                foreach (string[] recipe in item.Recipes)
                {
                    int paper = item.Cost - recipe.Sum(p => t.Find(p).Cost);
                    Check.True(paper >= 0 && paper <= 2100, item.Key + ": la receta costaria " + paper);
                }
            }
            foreach (Threat threat in t.Threats)
            {
                Check.True(threat.NameEs.Length > 0 && threat.NameEn.Length > 0, threat.Id);
                foreach (string key in (threat.Core + " " + threat.Support).Split(' '))
                    Check.True(t.Find(key) != null, threat.Id + ": " + key);
            }
            foreach (KeyValuePair<string, string> hero in t.Heroes)
            {
                Check.True(HeroCatalog.FindKey(hero.Key) != null, "no hay heroe " + hero.Key);
                foreach (string part in hero.Value.Split(' '))
                    Check.True(t.Threats.Exists(x => x.Id == part.Split(':')[0]) && int.Parse(part.Split(':')[1]) > 0, hero.Key + ": " + part);
            }
        }

        public static void EveryItemHasAnIcon()
        {
            string icons = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "Icons"), folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            using (ItemPictures pictures = new ItemPictures(folder, icons, Table(), new SynchronizationContext()))
            {
                foreach (GameItem item in Table().Items)
                    Check.True(pictures.Get(item.Key) != null, "falta el de " + item.Key);
                Check.Equal(null, pictures.Get("no_existe"));
                // Cada fila que puede salir en el aviso.
                List<string> rows = MatchTimings.CreateDefault().Objectives.Select(o => o.Id).ToList();
                rows.AddRange(new[] { MatchTracker.Roshan, MatchTracker.Tormentor, MatchTracker.Stack, EnemyTracker.Glyph, EnemyTracker.Buyback, OwnWatch.Buyback, OwnWatch.Teleport, TimerIcons.Missing });
                foreach (string row in rows)
                    Check.True(pictures.Get(TimerIcons.Key(row)) != null, "falta el del aviso " + row);
            }
            // El de Dota manda sobre el del programa.
            Directory.CreateDirectory(folder);
            try
            {
                using (System.Drawing.Bitmap other = new System.Drawing.Bitmap(5, 5))
                    other.Save(Path.Combine(folder, "blink.png"));
                using (ItemPictures pictures = new ItemPictures(folder, icons, Table(), new SynchronizationContext()))
                    Check.Equal(5, pictures.Get("blink").Width);
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void CostLeftCountsEveryPieceOnce()
        {
            ItemTable t = Table();
            GameItem manta = t.Find("manta"), skadi = t.Find("skadi"), wand = t.Find("magic_wand");
            Check.Equal(4550, new Bag(new string[0]).CostLeft(manta, t));
            Check.Equal(2550, new Bag(new[] { "yasha" }).CostLeft(manta, t));
            Check.Equal(4550 - 1000 - t.Find("boots_of_elves").Cost, new Bag(new[] { "diadem", "boots_of_elves" }).CostLeft(manta, t), "una pieza de una pieza");
            Check.Equal(skadi.Cost - t.Find("ultimate_orb").Cost, new Bag(new[] { "ultimate_orb" }).CostLeft(skadi, t), "lleva dos y hay una");
            Check.Equal(skadi.Cost - 2 * t.Find("ultimate_orb").Cost, new Bag(new[] { "ultimate_orb", "ultimate_orb", "ultimate_orb" }).CostLeft(skadi, t));
            int paper = 4550 - 2000 - 1000;
            Check.Equal(4550 - paper, new Bag(new[] { "recipe_manta" }).CostLeft(manta, t), "el papel");
            Check.Equal(460 - 200 - 55, new Bag(new[] { "magic_stick", "branches" }).CostLeft(wand, t));
            // Las treads valen con cualquiera de tres piezas.
            Check.Equal(1400 - 500 - t.Find("robe").Cost, new Bag(new[] { "boots", "robe" }).CostLeft(t.Find("power_treads"), t));
        }

        public static void ProMatchesAreReadByRole()
        {
            FakeBuilds fake = new FakeBuilds();
            HeroBuild build = Pros("axe", fake);
            Check.Equal(20, build.Games(Position.Carry));
            Check.Equal(20, build.Games(Position.Offlane));
            Check.Equal(20, build.Games(Position.Support), "los dos con menos valor, vayan al carril que vayan");
            Check.Equal(0, build.Games(Position.Mid));
            Check.Equal(Position.Support, build.Best(Position.Support5));
            Check.True(build.Best(Position.Mid) != Position.Mid, "de mid no hay partidas");
            Check.Equal<double?>(520, build.Norms.Usual(false, "gold_per_min"));
            Check.Equal(3, fake.Asked.Count);
            string sql = Uri.UnescapeDataString(fake.Asked[0]);
            Check.True(sql.Contains("hero_id = " + HeroCatalog.FindKey("axe").Id + " ") && !sql.Contains("account"), "solo el heroe");
        }

        public static void ItemSearchGivesUpPolitely()
        {
            foreach (WebReply down in new[] { new WebReply { Status = 500, Body = "x" }, new WebReply { Status = 200, Body = "<html>" }, new WebReply { Status = 0, Body = "sin red" },
                new WebReply { Status = 200, Body = "{\"err\":\"busy\"}" }, new WebReply { Status = 400, Body = "{\"err\":\"canceling statement due to statement timeout\"}" } })
            {
                FakeBuilds fake = new FakeBuilds { Down = down };
                BuildSource source = new BuildSource("http://x/", fake.Reply, seconds => true);
                Check.Equal(null, source.Read(HeroCatalog.FindKey("axe"), 0, DateTime.UtcNow));
                Check.True(source.Problem.Length > 0, "dice por que");
                Check.Equal(3, fake.Asked.Count, "insiste");
            }
            FakeBuilds daily = new FakeBuilds { Down = new WebReply { Status = 429, Body = "daily api limit exceeded" } };
            BuildSource once = new BuildSource("http://x/", daily.Reply, seconds => true);
            Check.Equal(null, once.Read(HeroCatalog.FindKey("axe"), 0, DateTime.UtcNow));
            Check.Equal(1, daily.Asked.Count, "hoy ya no");
        }

        public static void PlanFollowsWhatThePlayerHas()
        {
            ItemTable t = Table();
            HeroBuild build = Pros();
            ItemPlan plan = new ItemPlan(build.Of(Position.Carry), t, new Answer[0]);
            Check.Equal("magic_wand power_treads bfury manta black_king_bar abyssal_blade butterfly", ItemKeys(plan.Steps(new string[0], null)));
            // Sin botas basicas, yasha ni basher: son piezas.
            Check.Equal("bfury manta black_king_bar abyssal_blade butterfly", ItemKeys(plan.Steps(new[] { "magic_wand", "power_treads" }, null)));
            Check.Equal("black_king_bar monkey_king_bar satanic", ItemKeys(plan.Steps(new[] { "magic_wand", "phase_boots" }, null)), "sigue el otro camino");
            Check.Equal("manta", plan.Steps(new[] { "magic_wand", "power_treads", "yasha" }, new Bag(new[] { "power_treads", "yasha" }))[0].Item.Key, "lo que ya empezo");
            string[] noWand = { "blink", "power_treads" };
            Check.Equal("magic_wand", plan.Steps(noWand, new Bag(noWand), 8 * 60)[0].Item.Key, "aun esta a tiempo");
            Check.Equal("bfury", plan.Steps(noWand, new Bag(noWand), 31 * 60)[0].Item.Key, "a los 31 minutos ya no se compra la varita");
            Check.Equal(0, plan.Steps(t.Items.Select(i => i.Key), null).Count, "lo tiene todo");
            PlanStep manta = plan.Steps(new[] { "magic_wand", "power_treads", "bfury" }, null)[0];
            Check.Near(0.75, manta.Share, 0.001);
            Check.Near(22, manta.Minute.Value, 1);
        }

        public static void StartingItemsFitTheGold()
        {
            ItemTable t = Table();
            HeroBuild build = Pros();
            BuildMatch wand = new BuildMatch { Start = new List<string> { "tango", "magic_stick", "branches", "branches", "branches", "magic_wand" }, Bought = new List<Purchase>() };
            List<GameItem> start = new ItemPlan(new List<BuildMatch> { wand }, t, new Answer[0]).Start(700);
            Check.Equal("magic_wand tango branches", string.Join(" ", start.Select(i => i.Key)), "la varita, y no tambien sus piezas");
            foreach (Position role in new[] { Position.Carry, Position.Offlane, Position.Support })
            {
                start = new ItemPlan(build.Of(role), t, new Answer[0]).Start(600);
                Check.True(start.Count > 0 && start.Sum(i => i.Cost) <= 600, "cabe en 600");
            }
            Check.Equal(0, new ItemPlan(build.Of(Position.Carry), t, new Answer[0]).Start(100).Count);
        }

        public static void AnswersNeedEnoughOfTheSame()
        {
            ItemTable t = Table();
            Check.Equal(0, Answers.For(t, new HeroInfo[0], false).Count);
            Check.Equal(0, Answers.For(t, Heroes("axe"), false).Count, "por poco no se cambia nada");
            List<Answer> core = Answers.For(t, Heroes("phantom_assassin", "windrunner"), false);
            Answer mkb = core.Find(a => a.Item.Key == "monkey_king_bar");
            Check.Equal("Evasión: Phantom Assassin y Windranger", ItemTexts.Why(mkb));
            Check.True(Answers.For(t, Heroes("phantom_assassin", "windrunner"), true).All(a => a.Item.Key != "monkey_king_bar"), "un support no lo hace");
            Check.Equal(core.Count, core.Select(a => a.Item.Key).Distinct().Count());
        }

        public static void GuideOnlyAdvisesWhatTheHeroCanUse()
        {
            ItemTable t = Table();
            ItemGuide guide = new ItemGuide(t);
            // Contra ilusiones sirve Battle Fury, pero no a quien dispara de lejos.
            HeroInfo[] rivals = Heroes("phantom_lancer", "chaos_knight");
            guide.Update(HeroCatalog.FindKey("sniper"), new HeroBuild { Hero = "sniper", Matches = new List<BuildMatch> { new BuildMatch { Start = new List<string>(), Bought = new List<Purchase> { new Purchase { Key = "maelstrom" } } } } }, Position.Carry, rivals, null);
            Check.True(guide.Against(new string[0], 9).All(a => a.Item.Key != "bfury") && guide.Against(new string[0], 9).Count > 0, "Sniper con Battle Fury");
            guide.Update(HeroCatalog.FindKey("axe"), Pros(), Position.Carry, rivals, null);
            Check.Equal("bfury", string.Join(" ", guide.Against(new string[0], 9).Select(a => a.Item.Key)), "solo lo que los profesionales compran con el");
            Check.Equal(0, guide.Against(new[] { "bfury" }, 9).Count, "ya lo tiene");
        }

        private static GsiSnapshot Bagged(int clock, int gold, string items, string match = "1", string hero = "\"aghanims_shard\":false")
        {
            return GsiSnapshot.Parse("{\"map\":{\"matchid\":\"" + match + "\",\"clock_time\":" + clock + ",\"game_time\":" + (clock + 90) + ",\"customgamename\":\"\",\"game_state\":\"DOTA_GAMERULES_STATE_GAME_IN_PROGRESS\"},"
                + "\"player\":{\"team_name\":\"radiant\",\"gold\":" + gold + "},\"hero\":{\"name\":\"npc_dota_hero_axe\",\"alive\":true,\"buyback_cost\":1000,\"buyback_cooldown\":0," + hero + "},"
                + "\"items\":{" + string.Join(",", items.Split(' ').Where(i => i.Length > 0).Select(i => "\"" + i.Split('=')[0] + "\":{\"name\":\"item_" + i.Split('=')[1] + "\"}")) + (items.Length > 0 ? "," : "") + "\"slot8\":{\"name\":\"empty\"},\"neutral0\":{\"name\":\"item_trusty_shovel\"},\"teleport0\":{\"name\":\"empty\"}}}");
        }

        public static void BagRemembersWhatTheCourierCarries()
        {
            ItemTable t = Table();
            ItemWatch w = new ItemWatch(t);
            w.Observe(Bagged(100, 10, "slot0=boots stash0=ogre_axe"));
            Check.Equal(1, w.Bag.Count("ogre_axe"));
            Check.Equal(0, w.Bag.Count("trusty_shovel"), "los neutrales no se compran");
            w.Observe(Bagged(110, 10, "slot0=boots"));
            Check.Equal(1, w.Bag.Count("ogre_axe"), "va en el mensajero");
            w.Observe(Bagged(130, 10, "slot0=boots slot1=ogre_axe"));
            Check.Equal(1, w.Bag.Count("ogre_axe"), "llego: no hay dos");
            w.Observe(Bagged(140, 10, "slot0=boots slot1=ogre_axe stash0=mithril_hammer"));
            w.Observe(Bagged(150, 10, "slot0=boots slot1=ogre_axe"));
            w.Observe(Bagged(170, 10, "slot0=boots slot1=black_king_bar"));
            Check.Equal(0, w.Bag.Count("mithril_hammer"), "se junto al llegar");
            Check.True(w.Done.Contains("black_king_bar"), "ya lo hizo");
            w.Observe(Bagged(180, 10, "slot0=boots slot1=black_king_bar stash0=claymore"));
            w.Observe(Bagged(181, 10, "slot0=boots slot1=black_king_bar"));
            w.Observe(Bagged(300, 10, "slot0=boots slot1=black_king_bar"));
            Check.Equal(0, w.Bag.Count("claymore"), "no llego nunca: lo vendio");
            w.Observe(Bagged(310, 10, "slot0=boots", "1", "\"aghanims_shard\":true"));
            Check.True(w.Done.Contains(ItemTable.Shard), "el shard usado");
            w.Observe(Bagged(0, 10, "", "2"));
            Check.Equal(0, w.Done.Count, "otra partida");
        }

        public static void GuideTellsTheGoldLeftAndSpeaksOnce()
        {
            ItemTable t = Table();
            ItemWatch w = new ItemWatch(t);
            ItemGuide guide = new ItemGuide(t);
            HeroInfo axe = HeroCatalog.FindKey("axe");
            HeroBuild build = Pros();
            Action<int, int, string> see = (clock, gold, items) =>
            {
                w.Observe(Bagged(clock, gold, items));
                guide.Update(axe, build, Position.Offlane, new HeroInfo[0], w);
            };
            see(300, 400, "slot0=boots");
            Check.Equal("phase_boots", guide.Next.Item.Key);
            Check.Equal(950, guide.CostLeft);
            OverlayRow row = ItemTexts.Row(guide, 400, 0);
            Check.Equal("Phase Boots|oro que te falta|" + 550.ToString("N0"), row.Title + "|" + row.Detail + "|" + row.Value);
            Check.Equal(null, guide.TakeAffordable(400, 0));
            Check.Equal("phase_boots", guide.TakeAffordable(960, 0).Key);
            Check.Equal(null, guide.TakeAffordable(970, 0), "una vez");
            see(700, 2300, "slot0=phase_boots");
            Check.Equal("blink", guide.Next.Item.Key);
            row = ItemTexts.Row(guide, 2300, 1000);
            Check.Equal("te deja sin buyback|¡Ya!", row.Detail + "|" + row.Value);
            Check.Equal(null, guide.TakeAffordable(2300, 1000), "con el buyback por medio, callado");
            Check.Equal("blink", guide.TakeAffordable(3300, 1000).Key);
            guide.Forget();
            Check.Equal("blink", guide.TakeAffordable(3300, 0).Key, "en la siguiente partida, otra vez");
        }

        private static void WithStore(FakeBuilds fake, Action<ItemStore, Queue, string> test)
        {
            string folder = Temp();
            try
            {
                Directory.CreateDirectory(Path.Combine(folder, "game", "dota", "itembuilds"));
                File.WriteAllText(Path.Combine(folder, "game", "dota", "itembuilds", "default_axe.txt"),
                    "\"itembuilds/default_axe.txt\"\n{\n \"Items\"\n {\n \"#DOTA_Item_Build_Starting_Items\"\n {\n \"item\" \"item_tango\"\n \"item\" \"item_quelling_blade\"\n \"item\" \"item_circlet\"\n }\n"
                    + "\"#DOTA_Item_Build_Core_Items\"\n {\n \"item\" \"item_blink\"\n \"item\" \"item_travel_boots_1\"\n \"item\" \"item_blade_mail\"\n }\n }\n}\n");
                Queue ui = new Queue();
                using (ItemStore store = new ItemStore(Path.Combine(folder, "Builds"), Table(), "http://x/", ui, () => folder, fake.Reply))
                    test(store, ui, folder);
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void ItemsAreKeptForAWeek()
        {
            FakeBuilds fake = new FakeBuilds();
            HeroInfo axe = HeroCatalog.FindKey("axe"), lina = HeroCatalog.FindKey("lina");
            WithStore(fake, (store, ui, folder) =>
            {
                Check.Equal(false, store.Get(axe).FromMatches, "mientras llega, la guia del juego");
                Check.True(store.Searching(axe), "buscando");
                ui.RunUntil(() => !store.Searching(axe), "las compras");
                Check.Equal(60, store.Get(axe).Matches.Count);
                Check.Equal(3, fake.Asked.Count);
                store.Get(axe);
                using (ItemStore again = new ItemStore(Path.Combine(folder, "Builds"), Table(), "http://x/", ui, () => null, fake.Reply))
                {
                    Check.True(again.Get(axe).FromMatches && again.Get(axe).Norms != null, "guardado");
                    Check.Equal(20, again.Get(axe).Games(Position.Support));
                    Check.True(!again.Searching(axe) && fake.Asked.Count == 3, "no vuelve a preguntar");
                    again.Online = false;
                    Check.Equal(null, again.Get(lina));
                    Thread.Sleep(30);
                    Check.Equal(3, fake.Asked.Count, "apagado no pregunta");
                }
                File.WriteAllText(Path.Combine(folder, "Builds", "axe.json"), "{\"Matches\":[null");
                using (ItemStore broken = new ItemStore(Path.Combine(folder, "Builds"), Table(), "http://x/", ui, () => null, fake.Reply))
                {
                    Check.Equal(null, broken.Get(axe), "roto: se vuelve a bajar");
                    ui.RunUntil(() => !broken.Searching(axe), "otra vez");
                    Check.True(broken.Get(axe).FromMatches, "arreglado");
                }
            });
        }

        public static void WithoutOpenDotaTheGameGuideIsUsed()
        {
            HeroInfo axe = HeroCatalog.FindKey("axe");
            WithStore(new FakeBuilds { Down = new WebReply { Status = 404, Body = "" } }, (store, ui, folder) =>
            {
                store.Get(axe);
                ui.RunUntil(() => !store.Searching(axe), "el fallo");
                Check.True(store.Problem != null && !store.Get(axe).FromMatches && !store.Searching(axe), "no insiste sin fin");
                ItemGuide guide = new ItemGuide(Table());
                guide.Update(axe, store.Get(axe), Position.Offlane, new HeroInfo[0], null);
                Check.Equal("blink blade_mail", ItemKeys(guide.Steps), "lo que no conoce lo salta");
                Check.Equal(3, guide.Start.Count);
                Check.Equal("Guía que trae Dota", ItemTexts.Source(guide));
            });
            // Un heroe recien salido: contesta, pero apenas hay partidas.
            WithStore(new FakeBuilds { Each = 1 }, (store, ui, folder) =>
            {
                store.Get(axe);
                ui.RunUntil(() => !store.Searching(axe), "pocas");
                Check.True(!store.Get(axe).FromMatches && store.Get(axe).Norms != null, "la guia, con los numeros de la gente");
            });
        }

        public static void ItemCardShowsPlanAndReasons()
        {
            ItemGuide guide = new ItemGuide(Table());
            HeroInfo axe = HeroCatalog.FindKey("axe");
            guide.Update(axe, Pros(), Position.Offlane, Heroes("lina", "lion"), null);
            Card card = Card.Items(axe, guide, new string[0], false, null, "Alt+I");
            Check.Equal("20 partidas de profesionales · Offlane", card.Subtitle);
            Check.True(card.Lines.Exists(l => l.Label == "COMPRA INICIAL") && card.Lines.Exists(l => l.Label == "Blink Dagger" && l.Note.StartsWith("min 1")), "el plan");
            Check.True(card.Lines.Exists(l => l.Label == "Black King Bar" && l.Under == "Daño mágico: Lina y Lion"), "por que");
            Check.True(!Card.Items(axe, guide, new string[0], true, null, "").Lines.Exists(l => l.Label == "COMPRA INICIAL"), "empezada sobra");
            using (System.Drawing.Bitmap image = CardRenderer.Render(card, 1, 648))
                Check.True(image.Height <= 648, "cabe");
            // Cada objeto, con su icono delante.
            List<string> asked = new List<string>();
            using (System.Drawing.Bitmap icon = new System.Drawing.Bitmap(88, 64))
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(icon))
                    g.Clear(System.Drawing.Color.Lime);
                using (System.Drawing.Bitmap image = CardRenderer.Render(card, 1, 648, key => { asked.Add(key); return icon; }))
                    Check.True(Enumerable.Range(0, image.Height).Any(y => Rgb(image.GetPixel(30, y)) == "0,255,0"), "se ve");
            }
            Check.True(asked.Contains("tango") && asked.Contains("blink") && asked.Contains("black_king_bar"), "todos lo piden");
            Check.True(Card.Notes(axe, "", "Alt+N", guide).Lines.Count > 2, "al elegir");
            guide.Update(axe, null, Position.Offlane, new HeroInfo[0], null);
            Check.Equal("nada", Card.Items(axe, guide, new string[0], false, "nada", "").Body);
        }

        // ---- Nota ----

        private static MatchRecord Played(int gpm, int xpm, int hits10, double hitsPerMinute, int deaths, double fights, bool? won, bool turbo = false, int minutes = 38)
        {
            return new MatchRecord { MatchId = "5", Hero = "npc_dota_hero_axe", Team = "radiant", Duration = minutes * 60, GoldPerMinute = gpm, XpPerMinute = xpm, LastHitsAt10 = hits10, LastHits = (int)(hitsPerMinute * minutes),
                Deaths = deaths, TeamKills = 40, Kills = (int)(fights * 20), Assists = (int)(fights * 20), Won = won, Turbo = turbo, DeathLog = new List<DeathNote>() };
        }

        private static int GradeOf(MatchRecord r, Position role, HeroNorms norms = null)
        {
            MatchScore.Grade(r, role, norms);
            return r.Score.Value;
        }

        public static void ScoreOrdersMatchesSensibly()
        {
            int usual = GradeOf(Played(560, 650, 50, 6.3, 6, 0.47, true), Position.Carry), usualLost = GradeOf(Played(560, 650, 50, 6.3, 6, 0.47, false), Position.Carry);
            int great = GradeOf(Played(780, 850, 80, 9, 2, 0.65, true), Position.Carry), awful = GradeOf(Played(330, 400, 22, 3, 13, 0.25, false), Position.Carry);
            int greatLost = GradeOf(Played(780, 850, 80, 9, 2, 0.65, false), Position.Carry);
            Check.Near(55, usual, 5, "corriente ganada");
            Check.Near(47, usualLost, 5, "corriente perdida");
            Check.True(great >= 85 && great <= 100, "muy buena: " + great);
            Check.True(awful >= 1 && awful <= 20, "muy mala: " + awful);
            Check.True(greatLost > usual, "jugar bien y perder vale mas que ganar sin mas");
            // Un support no farmea, y no se le mide por eso.
            Check.Near(55, GradeOf(Played(315, 430, 8, 1.4, 8, 0.57, true), Position.Support5), 6, "support corriente");
            Check.Near(55, GradeOf(Played(950, 1040, 50, 6.3, 6, 0.47, true, true), Position.Carry), 6, "Turbo corriente");
        }

        public static void ScoreSaysWhatWentWellAndWhatDidNot()
        {
            MatchRecord r = Played(720, 640, 74, 8, 12, 0.3, true);
            r.DeathLog.Add(new DeathNote { At = 1900, Gold = 3000, Kept = 500 });
            r.DeathLog.Add(new DeathNote { At = 2000, Gold = 900 });
            GradeOf(r, Position.Carry);
            Check.Equal("gold lh10", string.Join(" ", MatchScore.Good(r).Select(p => p.Id)));
            Check.Equal("deaths fights unspent", string.Join(" ", MatchScore.Improve(r).Select(p => p.Id)));
            Check.Equal("Una muerte con más de 1000 de oro sin gastar", ScoreTexts.Numbers(r.Parts.Find(p => p.Id == MatchScore.Unspent)));
            Card card = Card.Summary(r, null, "");
            Check.Equal("Tu nota · Carry", card.Lines[0].Label);
            Check.True(card.Lines.Exists(l => l.Label == "LO QUE PUEDES MEJORAR"), "que mejorar");
            using (System.Drawing.Bitmap image = CardRenderer.Render(card, 1, 648))
                Check.True(image.Height <= 648, "cabe");
        }

        public static void ScoreUsesTheHeroNumbers()
        {
            HeroNorms norms = Pros().Norms;
            Check.Near(0.5, norms.Beats(false, "gold_per_min", 520).Value, 0.001);
            Check.Near(0.55, norms.Beats(false, "gold_per_min", 520 * 1.04).Value, 0.001, "entre dos");
            Check.Near(0, norms.Beats(false, "gold_per_min", 0).Value, 0.001);
            Check.Near(0.99, norms.Beats(false, "gold_per_min", 5000).Value, 0.001);
            Check.Equal(null, norms.Beats(false, "otra", 1));
            MatchRecord r = Played(520, 620, 50, 5.6, 6, 0.47, null);
            GradeOf(r, Position.Carry, norms);
            Check.Near(520, r.Parts.Find(p => p.Id == MatchScore.Gold).Usual, 0.1);
            Check.Near(1.7, r.Parts.Find(p => p.Id == MatchScore.Deaths).Usual, 0.01, "de por minuto a cada diez");
            Check.Near(50, r.Score.Value, 5);
            r = Played(520, 620, 50, 5.6, 6, 0.47, null, true);
            GradeOf(r, Position.Carry, norms);
            Check.True(r.Parts.Find(p => p.Id == MatchScore.Gold).Usual > 800, "en Turbo no valen los de las normales");
        }

        public static void SomeMatchesGetNoScore()
        {
            MatchRecord practice = Played(500, 500, 40, 5, 5, 0.5, true), brief = Played(500, 500, 40, 5, 5, 0.5, true, false, 9);
            practice.MatchId = "0";
            MatchScore.Grade(practice, Position.Carry, null);
            MatchScore.Grade(brief, Position.Carry, null);
            Check.True(practice.Score == null && brief.Score == null && MatchScore.Good(practice).Count == 0, "sin nota");
            Check.Equal(Position.Support, MatchScore.RoleFor(Played(300, 400, 5, 1, 5, 0.5, true), Position.Any));
            Check.Equal(Position.Offlane, MatchScore.RoleFor(Played(300, 400, 5, 5, 5, 0.5, true), Position.Offlane | Position.Support4));
            MatchRecord bare = new MatchRecord { MatchId = "6", Duration = 1800 };
            MatchScore.Grade(bare, Position.Any, null);
            Check.True(bare.Score >= 1, "con lo minimo tampoco falla");
        }
    }
}
