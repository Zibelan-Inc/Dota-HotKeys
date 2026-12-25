using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Timers;

namespace Tests
{
    /// <summary>
    /// Pruebas sin paquetes: cada metodo publico de TestCases es una. Sale con codigo
    /// 1 si falla alguna.
    /// </summary>
    static class Program
    {
        static int Main()
        {
            Txt.Spanish = true;
            int failed = 0, total = 0;
            foreach (MethodInfo test in typeof(TestCases).GetMethods(BindingFlags.Static | BindingFlags.Public))
            {
                total++;
                try
                {
                    test.Invoke(null, null);
                    Console.WriteLine("ok    " + test.Name);
                }
                catch (TargetInvocationException ex)
                {
                    failed++;
                    Console.WriteLine("FALLA " + test.Name + ": " + ex.InnerException);
                }
            }
            Console.WriteLine();
            Console.WriteLine((total - failed) + " de " + total + " pruebas bien");
            return failed == 0 ? 0 : 1;
        }
    }

    static class Check
    {
        public static void Equal<T>(T expected, T actual, string what = "")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception(what + " esperaba <" + expected + "> y salio <" + actual + ">");
        }

        public static void True(bool value, string what)
        {
            if (!value)
                throw new Exception(what);
        }
    }

    static class TestCases
    {
        private static MatchTracker NewTracker()
        {
            return new MatchTracker(MatchTimings.CreateDefault());
        }

        private static ObjectiveStatus Status(MatchTracker tracker, string id, int clock)
        {
            return tracker.GetStatuses(clock).Find(s => s.Id == id);
        }

        private static string Alerts(MatchTracker tracker, int clock)
        {
            return string.Join(" ", tracker.TakeAlerts(clock).Select(a => a.Id + ":" + a.Kind + ":" + a.SecondsLeft));
        }

        // ---- Tiempos ----

        public static void PowerRunesFromMinuteSixEveryTwo()
        {
            ScheduledObjective power = MatchTimings.CreateDefault().Find("power");
            Check.Equal<int?>(360, power.NextSpawn(-90, false));
            Check.Equal<int?>(360, power.NextSpawn(360, false));
            Check.Equal<int?>(480, power.NextSpawn(361, false));
            Check.Equal<int?>(3600, power.NextSpawn(3599, false));
        }

        public static void WaterRunesOnlyAtTwoAndFour()
        {
            ScheduledObjective water = MatchTimings.CreateDefault().Find("water");
            Check.Equal<int?>(120, water.NextSpawn(0, false));
            Check.Equal<int?>(240, water.NextSpawn(121, false));
            Check.Equal<int?>(null, water.NextSpawn(241, false));
        }

        public static void LotusTwiceAsFastInTurbo()
        {
            ScheduledObjective lotus = MatchTimings.CreateDefault().Find("lotus");
            Check.Equal<int?>(180, lotus.NextSpawn(100, false));
            Check.Equal<int?>(180, lotus.NextSpawn(100, true));
            Check.Equal<int?>(90, lotus.NextSpawn(10, true));
        }

        public static void SiegeWavesTwiceAsOftenFromMinuteThirty()
        {
            ScheduledObjective siege = MatchTimings.CreateDefault().Find("siege");
            int[] clocks = { -90, 300, 301, 1499, 1501, 1800, 1801, 1950, 1951, 3600, 3601 };
            int[] nexts = { 300, 300, 600, 1500, 1800, 1800, 1950, 1950, 2100, 3600, 3750 };
            for (int i = 0; i < clocks.Length; i++)
                Check.Equal<int?>(nexts[i], siege.NextSpawn(clocks[i], false), "a los " + clocks[i]);
            // Aunque la primera serie no caiga justo en el cambio, el cambio cuenta.
            ScheduledObjective odd = new ScheduledObjective { First = 100, Interval = 70, LaterFrom = 200, LaterInterval = 50 };
            Check.Equal<int?>(170, odd.NextSpawn(101, false));
            Check.Equal<int?>(200, odd.NextSpawn(171, false));
            Check.Equal<int?>(250, odd.NextSpawn(201, false));
            ScheduledObjective once = new ScheduledObjective { First = 300, LaterFrom = 1800, LaterInterval = 150 };
            Check.Equal<int?>(1800, once.NextSpawn(301, false), "una vez, y luego cada 2:30");
            Check.Equal<int?>(1950, once.NextSpawn(1801, false));
            Check.Equal<int?>(null, new ScheduledObjective { First = 300 }.NextSpawn(301, false), "solo una vez");
        }

        public static void StackIsCalledEveryMinuteFromTheSecond()
        {
            MatchTracker t = NewTracker();
            t.Enabled.RemoveWhere(id => id != "stack");
            Check.Equal(ObjectivePhase.Waiting, Status(t, "stack", 53).Phase, "a los 0:53 aun no hay campamentos");
            Check.Equal(ObjectivePhase.Waiting, Status(t, "stack", 102).Phase);
            Check.Equal("", Alerts(t, 102));
            Check.Equal(ObjectivePhase.Soon, Status(t, "stack", 103).Phase);
            Check.Equal("stack:Soon:10", Alerts(t, 103));
            Check.Equal("", Alerts(t, 104));
            foreach (int now in new[] { 113, 114, 115 })
                Check.Equal(ObjectivePhase.Now, Status(t, "stack", now).Phase, "a los " + now);
            Check.Equal(ObjectivePhase.Waiting, Status(t, "stack", 116).Phase);
            Check.Equal<int?>(57, Status(t, "stack", 116).SecondsLeft);
            t.StackWarnSeconds = 5;
            Check.Equal("", Alerts(t, 163));
            Check.Equal("stack:Soon:5", Alerts(t, 168));
        }

        public static void AlertsAtTheSameTimeShareOneSentence()
        {
            MatchTimings timings = MatchTimings.CreateDefault();
            MatchTracker t = new MatchTracker(timings);
            Check.Equal("Runa de poder y catapulta en 30 segundos", Said(t, timings, 570));
            Check.Equal("Prepara el stack", Said(t, timings, 583));
            Check.Equal("Runa de poder, runa de recompensa, lotos curativos y catapulta en 30 segundos", Said(t, timings, 3570));
            t.RoshanKilled(3600, true);
            t.Enabled.Remove("lotus");
            t.Enabled.Remove("bounty");
            Check.Equal("Runa de poder en 30 segundos|Roshan puede salir en 30 segundos", Said(t, timings, 4050));
        }

        public static void LongWarningsAreStillJoined()
        {
            MatchTimings timings = MatchTimings.CreateDefault();
            MatchTracker t = new MatchTracker(timings) { WarnSeconds = 120 };
            t.Enabled.RemoveWhere(id => id != "power" && id != "bounty" && id != "siege" && id != "lotus");
            Said(t, timings, 1079);
            Check.Equal("Runa de poder, runa de recompensa y catapulta en 120 segundos", Said(t, timings, 1080));
            t = new MatchTracker(timings) { WarnSeconds = 120, Turbo = true };
            t.Enabled.RemoveWhere(id => id != "siege" && id != "lotus");
            Said(t, timings, 779);
            Check.Equal("Lotos curativos y catapulta en 120 segundos", Said(t, timings, 780));
        }

        public static void RewindingRepeatsTheAlerts()
        {
            MatchTimings timings = MatchTimings.CreateDefault();
            MatchTracker t = new MatchTracker(timings);
            List<string> first = new List<string>(), second = new List<string>();
            for (int clock = 1000; clock < 1200; clock++)
                first.Add(Said(t, timings, clock));
            Check.Equal("", Said(t, timings, 1197), "una correccion pequena no repite nada");
            for (int clock = 1000; clock < 1200; clock++)
                second.Add(Said(t, timings, clock));
            Check.True(first.Any(s => s == "Prepara el stack"), "hay avisos");
            Check.Equal(string.Join("/", first), string.Join("/", second));
        }

        public static void ObjectivesWithoutNameUseTheirId()
        {
            MatchTimings timings = MatchTimings.CreateDefault();
            timings.Objectives.Add(new ScheduledObjective { Id = "x", NameEs = "", NameEn = "", First = 600 });
            Check.Equal("Runa de poder, catapulta y x en 30 segundos", Said(new MatchTracker(timings), timings, 570));
        }

        private static string Said(MatchTracker tracker, MatchTimings timings, int clock)
        {
            return string.Join("|", ObjectiveTexts.Alerts(tracker.TakeAlerts(clock), timings));
        }

        public static void RoshanWindowShrinksDownToFive()
        {
            BossTimings normal = MatchTimings.CreateDefault().Normal;
            int[] mins = { 480, 420, 360, 300, 300, 300 };
            for (int kill = 1; kill <= mins.Length; kill++)
            {
                int min, max;
                normal.RoshanWindow(kill, out min, out max);
                Check.Equal(mins[kill - 1], min, "minimo de la muerte " + kill);
                Check.Equal(min + 180, max, "maximo de la muerte " + kill);
            }
        }

        public static void TimingsFileMatchesBuiltInValues()
        {
            string error;
            MatchTimings file = MatchTimings.Load(Data("timings.json"), out error);
            Check.Equal(null, error);
            Check.Equal(Json(MatchTimings.CreateDefault()), Json(file));
        }

        public static void BrokenTimingsFileFallsBack()
        {
            string path = Path.GetTempFileName();
            try
            {
                foreach (string text in new[] { "{ esto no es json", "", "{}", "{\"Patch\":\"9.99\",\"DayLength\":300}" })
                {
                    File.WriteAllText(path, text);
                    string error;
                    MatchTimings timings = MatchTimings.Load(path, out error);
                    Check.True(error != null, "debe avisar con: " + text);
                    Check.Equal(480, timings.Normal.RoshanRespawnMin);
                }
            }
            finally { File.Delete(path); }
        }

        // ---- Seguimiento ----

        public static void RoshanGoesThroughItsPhases()
        {
            MatchTracker t = NewTracker();
            Check.Equal(ObjectivePhase.Up, Status(t, MatchTracker.Roshan, 600).Phase);
            Check.True(t.RoshanKilled(1000, true), "primera muerte");
            Check.True(!t.RoshanKilled(1002, false), "la misma muerte marcada dos veces");
            ObjectiveStatus s = Status(t, MatchTracker.Roshan, 1001);
            Check.Equal(ObjectivePhase.Waiting, s.Phase);
            Check.Equal<int?>(479, s.SecondsLeft);
            Check.Equal<int?>(299, s.AegisLeft);
            Check.Equal(ObjectivePhase.Soon, Status(t, MatchTracker.Roshan, 1460).Phase);
            s = Status(t, MatchTracker.Roshan, 1480);
            Check.Equal(ObjectivePhase.Maybe, s.Phase);
            Check.Equal<int?>(180, s.SecondsLeft);
            Check.Equal(ObjectivePhase.Up, Status(t, MatchTracker.Roshan, 1660).Phase);
            Check.True(t.RoshanKilled(1700, true), "segunda muerte");
            Check.Equal<int?>(420, Status(t, MatchTracker.Roshan, 1700).SecondsLeft);
            Check.True(t.UndoRoshan(), "deshacer");
            Check.Equal(ObjectivePhase.Up, Status(t, MatchTracker.Roshan, 1700).Phase);
        }

        public static void AegisCountsFromPickup()
        {
            MatchTracker t = NewTracker();
            t.RoshanKilled(1000, true);
            t.AegisPickedUp(1010);
            Check.Equal<int?>(300, Status(t, MatchTracker.Roshan, 1010).AegisLeft);
            Check.Equal("roshan:AegisEnding:30", Alerts(t, 1280));
        }

        public static void GameTimeWinsOverTheHotkey()
        {
            MatchTracker t = NewTracker();
            t.RoshanKilled(1010, false);
            Check.True(t.RoshanKilled(1000, true), "el juego corrige la hora");
            Check.Equal(1, t.RoshanKills);
            Check.Equal<int?>(470, Status(t, MatchTracker.Roshan, 1010).SecondsLeft);
        }

        public static void TormentorSpawnsAndRespawns()
        {
            MatchTracker t = NewTracker();
            Check.True(!t.TormentorKilled(100, false), "aun no ha salido");
            Check.Equal<int?>(900, Status(t, MatchTracker.Tormentor, 0).SecondsLeft);
            Check.Equal(ObjectivePhase.Up, Status(t, MatchTracker.Tormentor, 900).Phase);
            Check.True(t.TormentorKilled(1000, false), "muerte");
            Check.Equal<int?>(600, Status(t, MatchTracker.Tormentor, 1000).SecondsLeft);
            Check.Equal(ObjectivePhase.Up, Status(t, MatchTracker.Tormentor, 1600).Phase);
        }

        public static void TurboUsesItsOwnTimes()
        {
            MatchTracker t = NewTracker();
            t.Turbo = true;
            Check.Equal<int?>(450, Status(t, MatchTracker.Tormentor, 0).SecondsLeft);
            t.RoshanKilled(1000, true);
            ObjectiveStatus s = Status(t, MatchTracker.Roshan, 1000);
            Check.Equal<int?>(240, s.SecondsLeft);
            Check.Equal<int?>(240, s.AegisLeft);
            Check.Equal<bool?>(null, s.Top, "en Turbo no se promete el lado");
        }

        public static void PitsFollowDayAndNight()
        {
            MatchTimings t = MatchTimings.CreateDefault();
            Check.True(t.RoshanIsTop(400), "antes de 15:00 no se mueve");
            Check.True(!t.RoshanIsTop(900), "a las 15:00 es de noche: abajo");
            Check.True(t.RoshanIsTop(1200), "a las 20:00 es de dia: arriba");
            Check.True(t.TormentorIsTop(900), "Tormentor, al otro lado");
            Check.True(!t.TormentorIsTop(1200), "Tormentor de dia, abajo");
        }

        public static void AlertsFireOnce()
        {
            MatchTracker t = NewTracker();
            Check.Equal("", Alerts(t, 325));
            Check.Equal("power:Soon:30 lotus:Soon:30", Alerts(t, 330));
            Check.Equal("", Alerts(t, 331));
            Check.Equal("", Alerts(t, 360));
            t.Enabled.Remove("power");
            Check.Equal("bounty:Soon:30", Alerts(t, 450));
        }

        public static void JoiningLateDoesNotInventAnswers()
        {
            MatchTracker t = NewTracker();
            t.Since = 1500;
            Check.Equal(ObjectivePhase.Unknown, Status(t, MatchTracker.Roshan, 1500).Phase);
            Check.Equal(ObjectivePhase.Unknown, Status(t, MatchTracker.Tormentor, 1500).Phase);
            Check.Equal(ObjectivePhase.Up, Status(t, MatchTracker.Roshan, 1500 + 660).Phase);
            Check.Equal(ObjectivePhase.Up, Status(t, MatchTracker.Tormentor, 1500 + 600).Phase);
            t.RoshanKilled(2200, true);
            Check.Equal<int?>(300, Status(t, MatchTracker.Roshan, 2200).SecondsLeft, "minimo posible, no sabemos cuantas van");
            Check.Equal<int?>(360, Status(t, MatchTracker.Roshan, 2500).SecondsLeft, "maximo posible");
        }

        public static void FixedRowsStayPutWhenOthersComeAndGo()
        {
            var area = new System.Drawing.Rectangle(0, 0, 1920, 1080);
            foreach (double y in new[] { 0.72, 122 / 1080.0, 0.15 })
            {
                IList<OverlayRow> few = new List<OverlayRow> { new OverlayRow { Id = "roshan" }, new OverlayRow { Id = "power" } };
                IList<OverlayRow> many = new List<OverlayRow>(few);
                many.Insert(0, new OverlayRow { Id = "stack", Passing = true });
                many.Insert(0, new OverlayRow { Id = "siege", Passing = true });
                Check.Equal(RoshanTop(few, area, y), RoshanTop(many, area, y), "altura " + y);
            }
        }

        private static int RoshanTop(IList<OverlayRow> rows, System.Drawing.Rectangle area, double y)
        {
            int top = OverlayRenderer.Place(ref rows, area, 0.005, y, 1).Y;
            int row = rows.IndexOf(rows.First(r => r.Id == "roshan"));
            return top + row * (OverlayRenderer.Measure(2, 1).Height - OverlayRenderer.Measure(1, 1).Height);
        }

        // ---- Reloj ----

        public static void ClockRunsBetweenMessagesAndPauses()
        {
            double now = 100;
            GameClock clock = new GameClock(() => now);
            clock.Sync(50, true);
            now += 0.9;
            Check.Equal(50, clock.Seconds);
            now += 0.2;
            Check.Equal(51, clock.Seconds);
            clock.Sync(51, true);
            now += 0.95;
            Check.Equal(52, clock.Seconds);
            clock.Sync(52, false);
            now += 60;
            Check.Equal(52, clock.Seconds, "en pausa");
        }

        public static void ClockFormat()
        {
            Check.Equal("8:00", GameClock.Format(480));
            Check.Equal("-1:30", GameClock.Format(-90));
            Check.Equal("65:07", GameClock.Format(3907));
        }

        // ---- Datos del juego ----

        private static string Payload(int gameTime, int clock, string events, string extraMap = "", string token = "clave")
        {
            return "{\"provider\":{\"name\":\"Dota 2\",\"appid\":570,\"version\":48,\"timestamp\":1766600000},"
                + "\"map\":{\"name\":\"start\",\"matchid\":\"8612345678\",\"game_time\":" + gameTime + ",\"clock_time\":" + clock
                + ",\"daytime\":true,\"nightstalker_night\":false,\"radiant_score\":10,\"dire_score\":12,"
                + "\"game_state\":\"DOTA_GAMERULES_STATE_GAME_IN_PROGRESS\",\"paused\":false,\"win_team\":\"none\","
                + "\"customgamename\":\"\",\"ward_purchase_cooldown\":0" + extraMap + "},"
                + "\"player\":{\"activity\":\"playing\",\"team_name\":\"radiant\",\"gold_from_income\":" + (int)(Math.Max(0, clock) * 1.5) + "},"
                + "\"hero\":{\"name\":\"npc_dota_hero_invoker\"},\"events\":[" + events + "],\"auth\":{\"token\":\"" + token + "\"}}";
        }

        private static MatchSession NewSession(Func<double> now)
        {
            return new MatchSession(MatchTimings.CreateDefault(), new GameClock(now), now);
        }

        public static void PayloadIsParsed()
        {
            GsiSnapshot s = GsiSnapshot.Parse(Payload(799, 527,
                "{\"game_time\":791,\"event_type\":\"generic_event\",\"data\":\"{\\\"type\\\":\\\"CHAT_MESSAGE_SENTRY_WARD_KILLED\\\",\\\"value\\\":0,\\\"time\\\":519.800049}\"},"
                + "{\"game_time\":780,\"event_type\":\"roshan_killed\",\"killed_by_team\":\"radiant\",\"killer_player_id\":3}"));
            Check.True(s.InMatch, "partida en curso");
            Check.Equal("clave", s.Token);
            Check.Equal(527, s.ClockTime);
            Check.Equal("roshan_killed", s.Events[0].Type, "primero lo mas antiguo");
            Check.Equal("CHAT_MESSAGE_SENTRY_WARD_KILLED", s.Events[1].Type);
            Check.Equal(519, s.ToClock(791));
            Check.Equal<bool?>(false, s.LooksTurbo);
        }

        public static void ArcadeMenuAndEmptyEventsAreHarmless()
        {
            Check.True(!GsiSnapshot.Parse(Payload(799, 527, "").Replace("\"customgamename\":\"\"", "\"customgamename\":\"dota_auto_chess\"")).InMatch, "arcade");
            Check.True(!GsiSnapshot.Parse("{\"provider\":{},\"player\":{},\"events\":{},\"auth\":{\"token\":\"x\"}}").InMatch, "menu");
            Check.True(!GsiSnapshot.Parse("{}").InMatch, "vacio");
        }

        public static void SessionFollowsAMatch()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            List<string> kills = new List<string>();
            session.KillSeen += (id, clock) => kills.Add(id + "@" + clock);
            session.Apply(GsiSnapshot.Parse(Payload(272, 0, "")));
            Check.True(session.Live, "en vivo");

            string roshan = "{\"game_time\":1472,\"event_type\":\"roshan_killed\",\"killed_by_team\":\"dire\",\"killer_player_id\":6}";
            string aegis = "{\"game_time\":1478,\"event_type\":\"aegis_picked_up\",\"player_id\":6,\"snatched\":false}";
            string tormentor = "{\"game_time\":1480,\"event_type\":\"generic_event\",\"data\":\"{\\\"type\\\":\\\"CHAT_MESSAGE_MINIBOSS_KILL\\\",\\\"playerid1\\\":-1}\"}";
            for (int i = 0; i < 20; i++)
            {
                now += 0.5;
                session.Apply(GsiSnapshot.Parse(Payload(1485 + i / 2, 1213 + i / 2, tormentor + "," + aegis + "," + roshan)));
            }
            Check.Equal("roshan@1200 tormentor@1208", string.Join(" ", kills), "cada muerte una vez");
            ObjectiveStatus s = Status(session.Tracker, MatchTracker.Roshan, session.Clock.Seconds);
            Check.Equal<int?>(1200 + 480 - session.Clock.Seconds, s.SecondsLeft);
            Check.Equal<int?>(1206 + 300 - session.Clock.Seconds, s.AegisLeft);

            now += 31;
            Check.True(!session.Live, "sin datos no hay partida");
        }

        public static void NewMatchStartsClean()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            session.Apply(GsiSnapshot.Parse(Payload(2272, 2000, "")));
            session.Tracker.RoshanKilled(1990, false);
            session.Apply(GsiSnapshot.Parse(Payload(200, -72, "").Replace("8612345678", "8612349999")));
            Check.Equal(0, session.Tracker.RoshanKills);
            Check.Equal(ObjectivePhase.Up, Status(session.Tracker, MatchTracker.Roshan, 0).Phase);
        }

        public static void TurboIsGuessedFromPassiveGold()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            session.Apply(GsiSnapshot.Parse(Payload(572, 300, "").Replace("\"gold_from_income\":450", "\"gold_from_income\":900")));
            Check.True(session.Tracker.Turbo, "3 de oro por segundo es Turbo");
            session.Turbo = TurboMode.Off;
            Check.True(!session.Tracker.Turbo, "manda lo que diga el jugador");
        }

        public static void ManualClockCanBeCorrected()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            session.StartManual(0);
            now = 1000;
            session.Tracker.RoshanKilled(1000, false);
            session.AdjustManual(-60);
            Check.Equal(940, session.Clock.Seconds);
            Check.Equal<int?>(480, Status(session.Tracker, MatchTracker.Roshan, 940).SecondsLeft, "la muerte se corre con el reloj");
        }

        public static void RoshanHotkeyWorksWithoutAMatch()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            session.StartRoshanOnly();
            Check.True(session.Live && session.RoshanOnly, "solo Roshan");
            Check.Equal<int?>(300, Status(session.Tracker, MatchTracker.Roshan, 0).SecondsLeft, "no se sabe que muerte es");
        }

        public static void ServerAcceptsOnlyItsToken()
        {
            const int port = 47999;
            List<int> clocks = new List<int>();
            List<string> failures = new List<string>();
            using (GsiServer server = new GsiServer(port, "clave"))
            {
                server.Received += s => { lock (clocks) clocks.Add(s.ClockTime); };
                server.Failed += m => { lock (clocks) failures.Add(m); };
                server.Start();
                string url = "http://localhost:" + port + "/";
                Check.Equal(200, Post(url, Payload(772, 500, "")));
                Check.Equal(200, Post(url, Payload(773, 501, "", token: "otra")));
                Check.Equal(200, Post(url, "{ roto"));
                Check.Equal(200, Post(url, Payload(774, 502, "")));
                for (int i = 0; i < 100 && clocks.Count < 2; i++)
                    Thread.Sleep(20);
            }
            Check.Equal("500 502", string.Join(" ", clocks));
            Check.Equal(1, failures.Count);
        }

        private static int Post(string url, string body)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.Proxy = null;
            request.ContentType = "application/json";
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            using (Stream stream = request.GetRequestStream())
                stream.Write(bytes, 0, bytes.Length);
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                return (int)response.StatusCode;
        }

        public static void ConfigIsWrittenAndRemoved()
        {
            string dota = TempFolder();
            try
            {
                Check.True(!GsiInstaller.IsDota(dota), "carpeta cualquiera");
                Directory.CreateDirectory(GsiInstaller.CfgFolder(dota));
                Check.True(GsiInstaller.IsDota(dota), "carpeta de Dota");
                string path = GsiInstaller.Install(dota, 47010, "abc");
                Check.True(path.EndsWith(Path.Combine("cfg", "gamestate_integration", "gamestate_integration_dotahotkeys.cfg")), path);
                string text = File.ReadAllText(path);
                Check.True(text.Contains("\"http://localhost:47010/\"") && text.Contains("\"abc\"") && text.Contains("\"events\""), text);
                Check.Equal(text.Count(c => c == '{'), text.Count(c => c == '}'));
                Check.True(GsiInstaller.IsInstalled(dota, 47010, "abc"), "instalado");
                Check.True(!GsiInstaller.IsInstalled(dota, 47011, "abc"), "otro puerto");
                GsiInstaller.Uninstall(dota);
                Check.True(!File.Exists(path), "quitado");
            }
            finally { Directory.Delete(dota, true); }
        }

        public static void SteamLibrariesOnOtherDrives()
        {
            List<string> folders = GsiInstaller.ParseLibraries(
                "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"\n\t\t\"label\"\t\t\"\"\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"D:\\\\Juegos\"\n\t}\n}");
            Check.Equal(@"C:\Program Files (x86)\Steam|D:\Juegos", string.Join("|", folders));
        }

        // ---- Teclas ----

        public static void HotkeyTexts()
        {
            foreach (string text in new[] { "Q", "9", "Alt+Q", "Ctrl+1", "Ctrl+Alt+Shift+F5", "Space", "Alt+Home", "PageDown", "Ctrl++", "," })
            {
                Hotkey hotkey;
                Check.True(HotkeyText.TryParse(text, out hotkey), text);
                Check.Equal(text, hotkey.ToString());
            }
            foreach (string text in new[] { "", " ", null, "MOUSE4", "Alt+", "77", "Raton", "Win+Q", "None" })
            {
                Hotkey hotkey;
                Check.True(!HotkeyText.TryParse(text, out hotkey), "no deberia valer: " + text);
            }
            Check.True(HotkeyText.AreSame("Ctrl + 1", "ctrl+1"), "formato antiguo");
            Check.True(HotkeyText.AreSame("MOUSE4", "mouse4"), "raton");
            Check.True(!HotkeyText.AreSame("", ""), "dos vacias no chocan");
            Check.Equal("9", HotkeyText.FromKeyEvent(Keys.NumPad9, false, false, false));
            Check.Equal(null, HotkeyText.FromKeyEvent(Keys.ControlKey, true, false, false));
        }

        // ---- Ajustes ----

        public static void OldSettingsAreImported()
        {
            string folder = TempFolder();
            try
            {
                string notice;
                AppSettings s = AppSettings.Load(folder, Data("Settings.dat"), out notice);
                Check.True(notice != null && notice.Contains("Settings.dat"), "avisa: " + notice);
                Check.Equal("Q", s.Key(1));
                Check.Equal("F5", s.Key(19));
                Check.Equal("F3", s.Key(18));
                Check.Equal("Ctrl + 5", s.Key(46));
                Check.True(s.AutoDelivery, "Auto Delivery estaba encendido");
                Check.True(s.MacrosEnabled, "los macros vienen encendidos");
                s.Keys["Keys1"] = "T";
                s.MacrosEnabled = false;
                s.HeroNotes["Invoker"] = "comprar botas ñ";
                s.AlwaysVisible.Clear();
                s.Save();
                s.Save();
                AppSettings again = AppSettings.Load(folder, Data("Settings.dat"), out notice);
                Check.Equal(null, notice);
                Check.Equal("T", again.Key(1));
                Check.True(!again.MacrosEnabled, "se quedan apagados");
                Check.Equal("comprar botas ñ", again.HeroNotes["Invoker"]);
                Check.Equal(0, again.AlwaysVisible.Count, "una lista vacia se respeta");
                Check.Equal(s.GsiToken, again.GsiToken);
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void NewObjectivesTurnOnByThemselvesOnce()
        {
            string folder = TempFolder();
            try
            {
                string notice, nothing = Path.Combine(folder, "nada.dat");
                // Ajustes de la 2.0, con los lotos apagados por el jugador.
                File.WriteAllText(Path.Combine(folder, "settings.json"),
                    "{\"Objectives\":[\"roshan\",\"tormentor\",\"power\",\"water\",\"bounty\",\"wisdom\"],\"AlwaysVisible\":[\"roshan\"],\"WarnSeconds\":45}");
                AppSettings s = AppSettings.Load(folder, nothing, out notice);
                Check.Equal("roshan tormentor power water bounty wisdom siege stack", string.Join(" ", s.Objectives));
                Check.Equal(45, s.WarnSeconds);
                Check.Equal(10, s.StackWarnSeconds);
                s.Objectives.Remove("stack");
                s.Save();
                s = AppSettings.Load(folder, nothing, out notice);
                Check.Equal("roshan tormentor power water bounty wisdom siege", string.Join(" ", s.Objectives), "lo apagado sigue apagado");
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void DamagedSettingsAreKeptAside()
        {
            foreach (string text in new[] { "", "{ esto no es json" })
            {
                string folder = TempFolder();
                try
                {
                    string path = Path.Combine(folder, "settings.json");
                    File.WriteAllText(path, text);
                    string notice;
                    AppSettings s = AppSettings.Load(folder, Path.Combine(folder, "nada.dat"), out notice);
                    Check.True(notice != null, "debe avisar con: " + text);
                    Check.Equal(text, File.ReadAllText(path + ".bad"), "copia");
                    Check.Equal("Q", s.Key(1));
                }
                finally { Directory.Delete(folder, true); }
            }
        }

        public static void DefaultKeysDoNotClash()
        {
            string folder = TempFolder();
            try
            {
                string notice;
                AppSettings s = AppSettings.Load(folder, Path.Combine(folder, "nada.dat"), out notice);
                foreach (KeyValuePair<string, string> pair in s.Keys.Concat(s.AppKeys))
                    Check.Equal(null, s.FindConflict(pair.Key, pair.Value), pair.Key + "=" + pair.Value);
                Check.Equal("Keys1", s.FindConflict("Roshan", "q"));
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void InvokerScriptGetsBothKeyParts()
        {
            string folder = TempFolder();
            try
            {
                string notice;
                AppSettings s = AppSettings.Load(folder, Path.Combine(folder, "nada.dat"), out notice);
                s.Keys["Keys7"] = "Alt+Q";
                string[] lines = MacroRunner.InvokerConfig(s).Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
                Check.Equal("[Keys]|item1=Alt|item2=X|item3=C|item4=V|item5=B|item6=N|[Keys2]|item1=Q|item2=|item3=|item4=|item5=|item6=", string.Join("|", lines));
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void CatalogMatchesTheGrid()
        {
            Check.Equal(122, HeroCatalog.Count);
            Check.Equal("Abaddon", HeroCatalog.Get(1).Name);
            Check.Equal("Zeus", HeroCatalog.Get(122).Name);
            Check.Equal(null, HeroCatalog.Get(0));
            Check.Equal(null, HeroCatalog.Get(123));
            Check.Equal(122, Enumerable.Range(1, 122).Select(n => HeroCatalog.Get(n).Name).Distinct().Count());
        }

        // ---- Ayudas ----

        private static string Data(string file)
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", file);
        }

        private static string TempFolder()
        {
            string folder = Path.Combine(Path.GetTempPath(), "dhk-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            return folder;
        }

        /// <summary>El objeto en texto, con las propiedades siempre en el mismo orden.</summary>
        private static string Json(object value)
        {
            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
            return Sorted(serializer.DeserializeObject(serializer.Serialize(value)));
        }

        private static string Sorted(object value)
        {
            Dictionary<string, object> map = value as Dictionary<string, object>;
            if (map != null)
                return "{" + string.Join(",", map.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + Sorted(p.Value))) + "}";
            object[] list = value as object[];
            return list != null ? "[" + string.Join(",", list.Select(Sorted)) + "]" : Convert.ToString(value);
        }
    }
}
