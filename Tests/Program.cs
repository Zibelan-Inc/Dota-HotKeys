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
using Dota_HotKeys.Draft;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Players;
using Dota_HotKeys.Timers;
using Dota_HotKeys.Trainer;

namespace Tests
{
    /// <summary>
    /// Pruebas sin paquetes: cada metodo publico de TestCases es una. Sale con codigo
    /// 1 si falla alguna.
    /// </summary>
    static class Program
    {
        static int Main(string[] args)
        {
            Txt.Spanish = true;
            if (args.Length == 2 && args[0] == "--dota-falso")
            {
                // Lo usa smoke.ps1: una carpeta de Dota con fotos y videos inventados.
                FakeDota.Create(args[1], File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "heroe.webm")));
                return 0;
            }
            if (args.Length == 2 && args[0] == "--opendota-falso")
            {
                FakeOpenDota.Serve(int.Parse(args[1]));
                return 0;
            }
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
        public static void Near(double expected, double actual, double margin, string what = "")
        {
            if (!(Math.Abs(expected - actual) <= margin))
                throw new Exception(what + " esperaba " + expected + " y salio " + actual);
        }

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

    static partial class TestCases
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

        // ---- Idioma ----

        public static void LanguageFollowsWindowsUnlessChosen()
        {
            try
            {
                Txt.Use("en");
                Check.Equal("yes", Txt.Get("si", "yes"));
                Txt.Use("es");
                Check.Equal("si", Txt.Get("si", "yes"));
                foreach (string none in new[] { "", null, "fr" })
                {
                    Txt.Use(none);
                    Check.Equal(Txt.WindowsSpanish, Txt.Spanish);
                }
            }
            finally { Txt.Spanish = true; }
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
                Check.True(!GsiInstaller.HasFile(dota), "sin archivo");
                string path = GsiInstaller.Install(dota, 47010, "abc", false);
                Check.True(path.EndsWith(Path.Combine("cfg", "gamestate_integration", "gamestate_integration_dotahotkeys.cfg")), path);
                string text = File.ReadAllText(path);
                Check.True(text.Contains("\"http://localhost:47010/\"") && text.Contains("\"abc\"") && text.Contains("\"events\""), text);
                Check.Equal(text.Count(c => c == '{'), text.Count(c => c == '}'));
                Check.True(GsiInstaller.IsInstalled(dota, 47010, "abc", false), "instalado");
                Check.True(!GsiInstaller.IsInstalled(dota, 47011, "abc", false), "otro puerto");
                Check.True(!text.Contains("minimap"), "apagado, el minimapa ni se pide");
                Check.True(!GsiInstaller.IsInstalled(dota, 47010, "abc", true), "falta pedir el minimapa");
                GsiInstaller.Install(dota, 47010, "abc", true);
                Check.True(File.ReadAllText(path).Contains("\"minimap\"  \"1\""), "pide el minimapa");
                Check.True(!GsiInstaller.NeedsRestart(dota), "Dota no esta abierto");
                Check.True(GsiInstaller.HasFile(dota) && GsiInstaller.IsInstalled(dota, 47010, "abc", true), "con minimapa");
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
                Check.Equal("roshan tormentor power water bounty wisdom siege stack glyph buyback mybuyback tp", string.Join(" ", s.Objectives));
                Check.Equal(45, s.WarnSeconds);
                Check.Equal(10, s.StackWarnSeconds);
                Check.Equal("roshan mybuyback", string.Join(" ", s.AlwaysVisible));
                Check.Equal("auto", s.Role);
                s.Role = "camarero";
                s.AlwaysVisible.Remove("mybuyback");
                s.Objectives.Remove("stack");
                s.Save();
                s = AppSettings.Load(folder, nothing, out notice);
                Check.Equal("roshan tormentor power water bounty wisdom siege glyph buyback mybuyback tp", string.Join(" ", s.Objectives), "lo apagado sigue apagado");
                Check.Equal("roshan", string.Join(" ", s.AlwaysVisible), "lo quitado de la vista, tambien");
                Check.Equal("auto", s.Role, "un rol que no existe no vale");
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void NewHotkeyDoesNotTakeAnotherOnesKey()
        {
            string folder = TempFolder();
            try
            {
                string notice, path = Path.Combine(folder, "settings.json");
                File.WriteAllText(path, "{\"AppKeys\":{\"" + AppSettings.ClockKey + "\":\"Alt+N\"}}");
                AppSettings s = AppSettings.Load(folder, "", out notice);
                Check.Equal("Alt+N|", s.AppKey(AppSettings.ClockKey) + "|" + s.AppKey(AppSettings.CardKey));
                File.WriteAllText(path, "{\"AppKeys\":{}}");
                Check.Equal("Alt+N", AppSettings.Load(folder, "", out notice).AppKey(AppSettings.CardKey));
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

        // ---- Heroes ----

        public static void CatalogHasEveryHero()
        {
            Check.Equal(128, HeroCatalog.All.Count);
            Check.Equal(null, HeroCatalog.Get(0));
            Check.Equal(null, HeroCatalog.Get(129));
            Check.Equal(128, HeroCatalog.All.Select(h => h.Name).Distinct().Count(), "nombres");
            Check.Equal(128, HeroCatalog.All.Select(h => h.Key).Distinct().Count(), "nombres internos");
            Check.True(HeroCatalog.All.Where((h, i) => h.Number != i + 1).Count() == 0, "numerados en orden");
            Check.Equal("36 34 35 23", string.Join(" ", HeroCatalog.All.GroupBy(h => h.Attribute).OrderBy(g => g.Key).Select(g => g.Count())));
            Check.Equal(string.Join(",", Enumerable.Range(1, 128)), string.Join(",", HeroCatalog.All.Select(h => h.Picture).OrderBy(p => p)), "cada foto, una vez");
            // Cuatro bloques de doce columnas y tres filas.
            Check.True(HeroCatalog.All.GroupBy(h => h.Attribute).All(g => g.Count() <= 36), "caben en la parrilla");
        }

        public static void HeroesAreFoundByTheirInternalName()
        {
            Check.Equal("Zeus", HeroCatalog.Find("npc_dota_hero_zuus").Name);
            Check.Equal("Shadow Fiend", HeroCatalog.Find("npc_dota_hero_nevermore").Name);
            Check.Equal("Muerta", HeroCatalog.Find("npc_dota_hero_muerta").Name);
            Check.Equal("Zeus", HeroCatalog.FindKey("zuus").Name);
            foreach (string wrong in new[] { null, "", "zuus", "npc_dota_hero_", "npc_dota_hero_nadie" })
                Check.Equal(null, HeroCatalog.Find(wrong), "" + wrong);
        }

        public static void PicturesComeOutOfTheGameFiles()
        {
            string dota = TempFolder(), cache = Path.Combine(dota, "cache");
            try
            {
                FakeDota.Create(dota, new byte[] { 1, 2, 3 });
                string index = Path.Combine(dota, "game", "dota", "pak01_dir.vpk");
                // El de otra carpeta y el que no se sabe leer no cuentan.
                Check.Equal(FakeDota.Cards.Length, HeroPictures.Extract(index, cache));
                foreach (string hero in FakeDota.Cards)
                {
                    using (var image = System.Drawing.Image.FromFile(Path.Combine(cache, hero + ".png")))
                        Check.Equal("142x188", image.Width + "x" + image.Height, hero);
                }
                string file = Path.Combine(cache, "axe.png");
                File.WriteAllText(file, "marca");
                HeroPictures.Extract(index, cache);
                Check.Equal("marca", File.ReadAllText(file), "si Dota no cambia, no se repite");
                File.SetLastWriteTimeUtc(index, new DateTime(2027, 1, 1));
                HeroPictures.Extract(index, cache);
                Check.True(new FileInfo(file).Length > 100, "tras una actualizacion se sacan otra vez");

                File.WriteAllBytes(index, new byte[40]);
                string error = null;
                try { HeroPictures.Extract(index, cache); }
                catch (InvalidDataException ex) { error = ex.Message; }
                Check.True(error != null, "un indice roto se nota");
            }
            finally { Directory.Delete(dota, true); }
        }

        /// <summary>Muerta va comprimida para la tarjeta grafica, como en el juego de verdad.</summary>
        public static void CompressedTexturesKeepTheirColors()
        {
            using (var image = new System.Drawing.Bitmap(new MemoryStream(DotaTexture.ToPng(FakeDota.Compressed(142, 188)))))
            {
                Check.Equal("142x188", image.Width + "x" + image.Height, "aunque no sea multiplo de 4");
                // Calculado a mano: rojo = luz + naranja - verdoso, verde = luz + verdoso, azul = luz - naranja - verdoso.
                Check.Equal("102,101,96", Rgb(image.GetPixel(0, 0)), "gris");
                Check.Equal("202,201,196", Rgb(image.GetPixel(4, 2)), "claro");
                Check.Equal("168,101,30", Rgb(image.GetPixel(8, 0)), "naranja");
                Check.Equal("68,100,131", Rgb(image.GetPixel(12, 3)), "azul, con los colores ampliados al doble");
                Check.Equal("122,121,116", Rgb(image.GetPixel(1, 0)), "luz intermedia de cinco");
                Check.Equal("187,186,181", Rgb(image.GetPixel(5, 0)), "luz intermedia de siete");
                Check.Equal("166,121,72", Rgb(image.GetPixel(9, 0)), "color intermedio");
                Check.Equal("168,101,30", Rgb(image.GetPixel(138, 0)), "penultimo cuadro");
                Check.Equal("68,100,131", Rgb(image.GetPixel(141, 187)), "ultimo punto");
            }
            // Con una copia pequena delante, la foto entera sigue siendo lo ultimo.
            byte[] one = FakeDota.Compressed(142, 188);
            byte[] two = one.Take(136).Concat(new byte[320]).Concat(one.Skip(136)).ToArray();
            Check.True(DotaTexture.ToPng(one).SequenceEqual(DotaTexture.ToPng(two)), "con copias mas pequenas");
            byte[] cut = FakeDota.Compressed(142, 188);
            Array.Resize(ref cut, cut.Length - 1);
            Check.Equal(null, DotaTexture.ToPng(cut), "cortada");
            for (int length = 0; length < 200; length++)
                Check.Equal(null, DotaTexture.ToPng(cut.Take(length).ToArray()), "solo " + length + " bytes");
        }

        /// <summary>Asi van catorce objetos, como Glimmer Cape.</summary>
        public static void PlainTexturesAreRead()
        {
            using (var image = new System.Drawing.Bitmap(new MemoryStream(DotaTexture.ToPng(FakeDota.Plain(86, 62)))))
            {
                Check.Equal("86x62", image.Width + "x" + image.Height);
                Check.Equal("200,0,10", Rgb(image.GetPixel(0, 0)));
                Check.Equal("200,85,10", Rgb(image.GetPixel(85, 61)));
            }
            byte[] cut = FakeDota.Plain(86, 62);
            Check.Equal(null, DotaTexture.ToPng(cut.Take(cut.Length - 200).ToArray()), "cortada");
        }

        private static string Rgb(System.Drawing.Color c)
        {
            return c.R + "," + c.G + "," + c.B;
        }

        // ---- Glifo y buyback del enemigo ----

        public static void EnemyGlyphChargesComeBackOneByOne()
        {
            MatchTracker t = NewTracker();
            Check.Equal(null, Status(t, "glyph", 1000), "con todas las cargas no hay nada que decir");
            Check.True(t.EnemyGlyph(1000, true), "primer uso");
            ObjectiveStatus s = Status(t, "glyph", 1010);
            Check.Equal("1 Waiting 350", s.Count + " " + s.Phase + " " + s.SecondsLeft);
            Check.True(!s.AtMost, "a los 16:40 ya las tenian todas seguro");
            t.EnemyGlyph(1100, true);
            s = Status(t, "glyph", 1100);
            Check.Equal("0 Chance 260", s.Count + " " + s.Phase + " " + s.SecondsLeft, "la segunda no reinicia la cuenta");
            Check.Equal("glyph:GlyphOut:0", Alerts(t, 1100));
            Check.Equal("", Alerts(t, 1101));
            Check.Equal(ObjectivePhase.Soon, Status(t, "glyph", 1340).Phase);
            t.Enabled.RemoveWhere(id => id != "glyph");
            Check.Equal("glyph:GlyphBack:0", Alerts(t, 1361));
            s = Status(t, "glyph", 1361);
            Check.Equal("1 Waiting 359", s.Count + " " + s.Phase + " " + s.SecondsLeft);
            Check.Equal("", Alerts(t, 1720), "de una a dos no se avisa");
            Check.Equal(null, Status(t, "glyph", 1720));
        }

        public static void EarlyGlyphIsNotPromised()
        {
            MatchTimings timings = MatchTimings.CreateDefault();
            MatchTracker t = new MatchTracker(timings);
            t.EnemyGlyph(400, true);
            Check.Equal("como mucho 1 carga", ObjectiveTexts.Detail(Status(t, "glyph", 400), timings));
            t.EnemyGlyph(420, true);
            Check.Equal("sin cargas", ObjectiveTexts.Detail(Status(t, "glyph", 420), timings));
            t = new MatchTracker(timings);
            t.EnemyGlyph(300, true);
            t.EnemyGlyph(2400, true);
            Check.True(!Status(t, "glyph", 2410).AtMost, "a los 17:00 ya las tenian todas otra vez");
            t = new MatchTracker(timings) { Since = 2000 };
            t.EnemyGlyph(2100, true);
            Check.True(Status(t, "glyph", 2100).AtMost, "al entrar tarde pudo gastarlas antes");
        }

        public static void EnemyBuybacksAreCountedByPlayer()
        {
            MatchTracker t = NewTracker();
            t.EnemyBuyback(7, 2000, true);
            t.EnemyBuyback(9, 2100, true);
            ObjectiveStatus s = Status(t, "buyback", 2100);
            Check.Equal("2 Chance 380", s.Count + " " + s.Phase + " " + s.SecondsLeft);
            t.Enabled.RemoveWhere(id => id != "buyback");
            Check.Equal("buyback:BuybackBack:0", Alerts(t, 2480));
            Check.Equal("1 100", Status(t, "buyback", 2480).Count + " " + Status(t, "buyback", 2480).SecondsLeft);
            Check.Equal(null, Status(t, "buyback", 2580));
            Check.Equal(ObjectivePhase.Chance, Status(t, "buyback", 2100).Phase, "al rebobinar vuelve");
            Check.Equal(null, Status(t, "buyback", 1990), "y antes de usarlo, no esta");
        }

        public static void HotkeyAndGameDoNotCountTwice()
        {
            MatchTracker t = NewTracker();
            t.EnemyBuyback(-1, 2005, false);
            t.EnemyBuyback(-1, 2006, false);
            Check.Equal(2, Status(t, "buyback", 2010).Count, "a mano, dos pulsaciones son dos enemigos");
            t.Reset();
            t.EnemyGlyph(2005, false);
            t.EnemyGlyph(2002, true);
            Check.Equal(1, Status(t, "glyph", 2010).Count, "manda la hora del juego");
            Check.Equal<int?>(352, Status(t, "glyph", 2010).SecondsLeft);
            Check.True(!t.EnemyGlyph(2011, false), "si el juego ya avisa, el atajo sobra");
        }

        public static void OnlyTheOtherTeamCounts()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            List<string> seen = new List<string>();
            session.EnemySeen += (id, clock) => seen.Add(id + "@" + clock);
            Func<string, int, int, string> generic = (type, player, time) =>
                "{\"game_time\":" + time + ",\"event_type\":\"generic_event\",\"data\":\"{\\\"type\\\":\\\"" + type + "\\\",\\\"playerid1\\\":" + player + ",\\\"value\\\":0}\"}";
            session.Apply(GsiSnapshot.Parse(Payload(2272, 2000, "")));
            string events = generic("CHAT_MESSAGE_GLYPH_USED", 2, 2300) + "," + generic("CHAT_MESSAGE_GLYPH_USED", 3, 2300)
                + "," + generic("CHAT_MESSAGE_BUYBACK", 4, 2310) + "," + generic("CHAT_MESSAGE_BUYBACK", 5, 2310) + "," + generic("CHAT_MESSAGE_BUYBACK", 8, 2310);
            for (int i = 0; i < 5; i++)
                session.Apply(GsiSnapshot.Parse(Payload(2320 + i, 2048 + i, events)));
            Check.Equal("glyph@2028 buyback@2038 buyback@2038", string.Join(" ", seen), "jugamos con Radiant");
            Check.Equal(2, Status(session.Tracker, "buyback", session.Clock.Seconds).Count);
        }

        public static void LostConnectionMakesGlyphsUncertain()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            session.Apply(GsiSnapshot.Parse(Payload(1272, 1000, "")));
            session.Tracker.Since = 0;
            session.Tracker.EnemyGlyph(1000, true);
            session.Apply(GsiSnapshot.Parse(Payload(1273, 1001, "")));
            Check.True(!Status(session.Tracker, "glyph", 1001).AtMost, "visto todo");
            session.Apply(GsiSnapshot.Parse(Payload(1453, 1181, "")));
            Check.True(Status(session.Tracker, "glyph", 1181).AtMost, "en el corte pudo usar la otra");
        }

        // ---- El rol del jugador ----

        private static RoleGuess Played(Position hero, MapPoint place, double lastHitsPerMinute, bool radiant = true, int until = 400)
        {
            RoleGuess role = new RoleGuess { Hero = hero };
            for (int clock = 0; clock <= until; clock += 2)
                role.Observe(clock, place, (int)(lastHitsPerMinute * clock / 60), radiant, false);
            return role;
        }

        public static void RoleComesFromLaneAndLastHits()
        {
            Position any = Position.None;
            Check.Equal(Position.Any, Played(any, BotLane, 6, until: 140).Now, "aun es pronto");
            Check.Equal(Position.Carry, Played(any, BotLane, 6).Now, "Radiant, abajo");
            Check.Equal(Position.Offlane, Played(any, BotLane, 6, radiant: false).Now, "Dire, abajo");
            Check.Equal(Position.Offlane, Played(any, TopLane, 4).Now);
            Check.Equal(Position.Carry, Played(any, TopLane, 4, radiant: false).Now);
            Check.Equal(Position.Support5, Played(any, BotLane, 0.8).Now);
            Check.Equal(Position.Support4, Played(any, TopLane, 0.8).Now);
            Check.Equal(Position.Mid, Played(any, MidLane, 7).Now);
            Check.Equal(Position.Any, Played(any, new MapPoint(-2000, -4500), 7).Now, "en el bosque no se sabe");
            Check.Equal("Support", Positions.Name(Played(any, TopLane, 0.8).Now));
            Check.Equal(null, Positions.Name(Position.Any));
        }

        public static void RoleRespectsTheHeroAndTheChoice()
        {
            Check.Equal(Position.Mid | Position.Carry, Played(Position.Mid | Position.Carry, BotLane, 6, until: 100).Now, "mientras tanto, lo que puede ser");
            Check.Equal(Position.Carry, Played(Position.Carry, BotLane, 1.5).Now, "un carry al que le va mal no es support");
            Check.Equal(Position.Support5, Played(Position.Carry, BotLane, 0.8).Now, "pero tambien se juega de support con un carry");
            Check.Equal(Position.Mid, Played(Position.Support, MidLane, 3.5).Now, "y de mid con un support");
            Check.Equal(Position.Support5, Played(Position.Support, BotLane, 2).Now, "un support que farmea algo sigue siendolo");
            Check.Equal(Position.Support, Played(Position.Support, MidLane, 1).Now, "ni es mid por pasar por ahi");
            Check.Equal(Position.Offlane, Played(Position.Offlane, BotLane, 6).Now, "carriles cambiados");
            RoleGuess role = Played(Position.None, BotLane, 6);
            role.Chosen = Position.Support;
            Check.Equal(Position.Support, role.Now, "manda el jugador");
            role.Chosen = Position.None;
            Check.Equal(Position.Carry, role.Now);
            role.Reset();
            Check.Equal(Position.Any, role.Now, "otra partida");
            // Un support que ayuda en medio, y un mid con mal principio.
            Check.Equal(Position.Support, Played(Position.Offlane | Position.Support, MidLane, 0.7).Now);
            Check.Equal(Position.Mid, Played(Position.Mid | Position.Support, MidLane, 1.5, until: 200).Now);
            // Con pocos last hits de diferencia no se decide hasta el 5:00.
            Check.Equal(Position.Offlane | Position.Support, Played(Position.Offlane | Position.Support, TopLane, 1.6, until: 280).Now);
            Check.Equal(Position.Support4, Played(Position.Offlane | Position.Support, TopLane, 1.6).Now);
            // Abierto a los 20:00.
            role = new RoleGuess { Hero = Position.Carry | Position.Support };
            role.Observe(1200, BotLane, 40, true, false);
            Check.Equal(Position.Carry | Position.Support, role.Now);
            role.Observe(1210, BotLane, 154, true, false);
            Check.Equal(Position.Carry, role.Now);
            // Va de un carril a otro: no se decide.
            role = new RoleGuess();
            for (int clock = 0; clock <= 400; clock += 5)
                role.Observe(clock, clock % 15 == 0 ? BotLane : clock % 15 == 5 ? MidLane : TopLane, 0, true, false);
            Check.Equal(Position.Any, role.Now);
        }

        public static void OnlyTheAlertsOfTheRoleAreGiven()
        {
            MatchTimings timings = MatchTimings.CreateDefault();
            timings.Find("power").Positions = new Dictionary<string, int> { { "mid", 1200 }, { "support", 600 } };
            MatchTracker t = new MatchTracker(timings);
            t.Enabled.Clear();
            t.Enabled.Add("power");
            Func<Position, int, string> said = (role, clock) =>
            {
                t.Reset();
                t.Roles = role;
                t.TakeAlerts(clock - 1);
                return string.Join(",", t.TakeAlerts(clock).Select(a => a.Id));
            };
            Check.Equal("power", said(Position.Mid, 6 * 60 - 30));
            Check.Equal("", said(Position.Carry, 6 * 60 - 30), "al carry no");
            Check.Equal(true, Status(t, "power", 6 * 60 - 30).OffRole);
            Check.Equal("power", said(Position.Carry | Position.Mid, 6 * 60 - 30), "si no se sabe, si");
            Check.Equal("power", said(Position.Support4, 10 * 60 - 30));
            Check.Equal("", said(Position.Support4, 12 * 60 - 30), "ya no le toca");
            Check.Equal("power", said(Position.Mid, 20 * 60 - 30));
            Check.Equal("", said(Position.Mid, 22 * 60 - 30));
            Check.Equal("power", said(Position.Any, 40 * 60 - 30), "Todo es todo");
            timings.Find("power").Positions["camarero"] = 5;
            Check.True(timings.Validate() != null, "una posicion mal escrita se avisa");
        }

        public static void EveryRoleHearsWhatItNeeds()
        {
            MatchTimings timings = MatchTimings.CreateDefault();
            Func<Position, int, int, string> hears = (role, from, to) =>
            {
                MatchTracker t = new MatchTracker(timings) { Roles = role };
                t.Enabled.Remove(MatchTracker.Roshan);
                t.Enabled.Remove(MatchTracker.Tormentor);
                List<string> ids = new List<string>();
                for (int clock = from; clock < to; clock++)
                    ids.AddRange(t.TakeAlerts(clock).Select(a => a.Id));
                return string.Join(" ", ids.GroupBy(id => id).Select(g => g.Key + g.Count()));
            };
            Check.Equal("lotus2 siege1", hears(Position.Carry, 0, 600 - 30), "los diez primeros minutos del carry");
            Check.Equal("water2 siege1 power2", hears(Position.Mid, 0, 600 - 30));
            Check.Equal("lotus3 siege1 wisdom1", hears(Position.Offlane, 0, 600 - 30));
            Check.Equal("stack8 lotus3 bounty2 power2 wisdom1", hears(Position.Support4, 0, 600 - 30));
            Check.Equal("bounty3 lotus3 wisdom1", hears(Position.Support5, 1800, 2400 - 30).Replace("wisdom2", "wisdom1").Replace("bounty2", "bounty3"));
            Check.Equal("siege3", hears(Position.Offlane, 1801, 2250));
        }

        public static void OldTimingsFilesLearnTheRoles()
        {
            string file = Path.Combine(TempFolder(), "timings.json");
            try
            {
                string error, json = File.ReadAllText(Data("timings.json"));
                File.WriteAllText(file, System.Text.RegularExpressions.Regex.Replace(json, ",\\s*\"Positions\": \\{[^}]*\\}", ""));
                MatchTimings old = MatchTimings.Load(file, out error);
                Check.Equal(null, error);
                Check.Equal(false, old.Find("water").IsFor(Position.Carry, 120));
                File.WriteAllText(file, json.Replace("{ \"mid\": 0 }", "{}"));
                old = MatchTimings.Load(file, out error);
                Check.Equal(null, error);
                Check.Equal(true, old.Find("water").IsFor(Position.Carry, 120), "vacio es para todos");
            }
            finally { Directory.Delete(Path.GetDirectoryName(file), true); }
        }

        public static void EveryHeroHasItsPositions()
        {
            Check.Equal("", string.Join(" ", HeroCatalog.All.Where(h => h.Positions == Position.None).Select(h => h.Name)));
            Check.Equal(Position.Offlane, Hero("axe").Positions);
            Check.Equal(Position.Offlane, Hero("mars").Positions);
            Check.Equal(Position.Mid, Hero("storm_spirit").Positions);
            foreach (Position p in new[] { Position.Carry, Position.Mid, Position.Offlane, Position.Support4, Position.Support5 })
                Check.True(HeroCatalog.All.Count(h => (h.Positions & p) != 0) >= 25, "hay donde elegir de " + p);
        }

        // ---- El buyback y el TP del jugador ----

        /// <summary>El jugador, con su oro, su buyback y sus objetos.</summary>
        private static string Mine(int clock, int gold, string items = "\"teleport0\":{\"name\":\"item_tpscroll\"}", int cooldown = 0, bool alive = true,
            int deaths = 2, string place = "-698,-642", int cost = 1500)
        {
            string[] at = place.Split(',');
            return Phase("GAME_IN_PROGRESS", clock, "npc_dota_hero_axe", Stats(50, 400).Replace("\"deaths\":2", "\"deaths\":" + deaths) + ",\"gold\":" + gold)
                .Replace("\"npc_dota_hero_axe\"", "\"npc_dota_hero_axe\",\"xpos\":" + at[0] + ",\"ypos\":" + at[1] + ",\"alive\":" + (alive ? "true" : "false")
                    + ",\"buyback_cost\":" + cost + ",\"buyback_cooldown\":" + cooldown)
                .Replace("\"events\"", (items == null ? "" : "\"items\":{" + items + "},") + "\"events\"");
        }

        private static string Own(MatchSession session, string body)
        {
            GsiSnapshot s = GsiSnapshot.Parse(body);
            session.Apply(s);
            MatchTimings timings = MatchTimings.CreateDefault();
            return string.Join(" + ", ObjectiveTexts.Alerts(session.TakeAlerts(s.ClockTime), timings)) + "|" + string.Join(" + ", session.Statuses(s.ClockTime)
                .Select(r => (ObjectiveTexts.Name(r.Id, timings) + " " + ObjectiveTexts.Detail(r, timings) + " " + ObjectiveTexts.Value(r)).Replace("  ", " ").TrimEnd() + (r.Quiet ? "" : " !")));
        }

        private static MatchSession OwnSession()
        {
            MatchSession session = NewSession(() => 0);
            session.Turbo = TurboMode.Off;
            session.Tracker.Enabled.Clear();
            session.Tracker.Enabled.UnionWith(new[] { OwnWatch.Buyback, OwnWatch.Teleport });
            return session;
        }

        public static void OwnBuybackIsFollowed()
        {
            MatchSession session = OwnSession();
            Check.Equal("|", Own(session, Mine(1790, 100)), "antes del 30 no se mira");
            Check.Equal("|Tu buyback oro que te falta " + 1400.ToString("N0"), Own(session, Mine(1800, 100)), "nunca lo tuvo: no se dice");
            Check.Equal("|Tu buyback Listo", Own(session, Mine(1810, 1600)));
            Check.Equal("|Tu buyback oro que te falta 100", Own(session, Mine(1812, 1400)), "por tan poco no se avisa");
            Check.Equal("|Tu buyback Listo", Own(session, Mine(1814, 1600)));
            Check.Equal("Te quedaste sin oro para el buyback|Tu buyback oro que te falta 700 !", Own(session, Mine(1816, 800)));
            Check.Equal("|Tu buyback oro que te falta 690 !", Own(session, Mine(1830, 810)), "una vez");
            Check.Equal("|Tu buyback oro que te falta 600", Own(session, Mine(1835, 900)).Replace(" !", ""));
            Check.Equal("|Tu buyback oro que te falta 500", Own(session, Mine(1845, 1000)).Replace(" !", ""));
            Check.Equal("|Tu buyback oro que te falta 400", Own(session, Mine(1880, 1100)), "al minuto deja de urgir");
            // Muere y pierde oro: no compro nada.
            Own(session, Mine(1990, 1600));
            Check.Equal("|Tu buyback oro que te falta 600", Own(session, Mine(1992, 900, alive: false, deaths: 3)));
            Check.Equal("|Tu buyback oro que te falta 600", Own(session, Mine(2010, 900, deaths: 3)));
            // Al morir se pierde oro: con lo justo no llega. 1500 cuesta; 422 se perderian.
            session.Tracker.Enabled.Remove(OwnWatch.Teleport);
            Check.Equal("|Tu buyback oro que te falta 322", Own(session, Mine(2012, 1600, deaths: 3).Replace("\"gold\":1600", "\"gold\":1600,\"gold_unreliable\":1500")));
            Check.Equal("|Tu buyback oro que te falta 50", Own(session, Mine(2014, 1600, deaths: 3).Replace("\"gold\":1600", "\"gold\":1600,\"gold_unreliable\":150")));
            Check.Equal("|Tu buyback Listo", Own(session, Mine(2016, 1600, alive: false, deaths: 4).Replace("\"gold\":1600", "\"gold\":1600,\"gold_unreliable\":1500")));
            // Compra estando muerto.
            Check.Equal("Te quedaste sin oro para el buyback|Tu buyback oro que te falta " + 1100.ToString("N0") + " !", Own(session, Mine(2017, 400, alive: false, deaths: 4)));
            session.Role.Chosen = Position.Support;
            Check.Equal("|", Own(session, Mine(2018, 1600, deaths: 4)), "a un support, desde el 40");
            session.Role.Chosen = Position.Any;
            // Lo usa.
            Check.Equal("|Tu buyback vuelve en 8:00", Own(session, Mine(2020, 100, cooldown: 480)));
            Check.Equal("|Tu buyback vuelve en 7:50", Own(session, Mine(2030, 100, cooldown: 470)));
        }

        public static void MissingTeleportIsCalled()
        {
            const string none = "\"slot0\":{\"name\":\"item_blink\"},\"teleport0\":{\"name\":\"empty\"}";
            MatchSession session = OwnSession();
            session.Tracker.Enabled.Remove(OwnWatch.Buyback);
            Check.Equal("|", Own(session, Mine(580, 0, none)));
            Check.Equal("|", Own(session, Mine(595, 0, none)));
            for (int clock = 610; clock < 640; clock += 10)
                Check.Equal("|", Own(session, Mine(clock, 0, none)), "aun no hace un minuto");
            Check.Equal("No llevas TP|Sin TP desde hace 1:00 !", Own(session, Mine(640, 0, none)));
            Check.Equal("|Sin TP desde hace 1:10 !", Own(session, Mine(650, 0, none)));
            Check.Equal("|", Own(session, Mine(660, 0, none, alive: false, deaths: 3)), "muerto no lo necesita");
            Check.Equal("|", Own(session, Mine(670, 0, deaths: 3)));
            for (int clock = 680; clock < 740; clock += 10)
                Own(session, Mine(clock, 0, none, deaths: 3));
            string stash = none + ",\"stash0\":{\"name\":\"item_tpscroll\"}";
            Check.Equal("|Sin TP lo tienes en el alijo !", Own(session, Mine(745, 0, stash, deaths: 3)), "no repite tan pronto");
            Check.Equal("|", Own(session, Mine(755, 0, none, deaths: 3)), "lo trae el mensajero");
            for (int clock = 765; clock < 880; clock += 10)
                Own(session, Mine(clock, 0, none, deaths: 3));
            Check.Equal("Tu TP está en el alijo|Sin TP lo tienes en el alijo !", Own(session, Mine(885, 0, stash, deaths: 3)));
            Check.Equal("|", Own(session, Mine(890, 0, none + ",\"slot3\":{\"name\":\"item_travel_boots_2\"}", deaths: 3)), "las botas valen");

            Check.Equal("|", Own(session, Mine(900, 0, none + ",\"slot7\":{\"name\":\"item_travel_boots\"}", deaths: 3)), "en la mochila no, pero acaba de quitarselas");
            for (int clock = 910; clock < 970; clock += 10)
                Own(session, Mine(clock, 0, none + ",\"slot7\":{\"name\":\"item_travel_boots\"}", deaths: 3));
            Check.Equal("|Sin TP desde hace 1:10 !", Own(session, Mine(970, 0, none + ",\"slot7\":{\"name\":\"item_travel_boots\"}", deaths: 3)));

            // Con el archivo de conexion de antes no vienen los objetos: no se inventa nada.
            session = OwnSession();
            session.Tracker.Enabled.Remove(OwnWatch.Buyback);
            for (int clock = 600; clock < 800; clock += 10)
                Check.Equal("|", Own(session, Mine(clock, 0, null)));
            Check.Equal<bool?>(false, session.SendsItems);
            Own(session, Mine(800, 0, none));
            Check.Equal<bool?>(true, session.SendsItems);
            // Nature's Prophet no lo necesita.
            session = OwnSession();
            session.Tracker.Enabled.Remove(OwnWatch.Buyback);
            for (int clock = 600; clock < 800; clock += 10)
                Check.Equal("|", Own(session, Mine(clock, 0, none).Replace("npc_dota_hero_axe", "npc_dota_hero_furion")));
        }

        // ---- Muertes ----

        public static void DeathsAreWrittenDown()
        {
            MatchSession session = NewSession(() => 0);
            List<MatchRecord> done = new List<MatchRecord>();
            session.Recorder.Finished += done.Add;
            Action<string> send = body => session.Apply(GsiSnapshot.Parse(body));
            send(Mine(700, 1800, place: "-698,-642"));
            send(Mine(701, 1100, place: "-698,-642", alive: false, deaths: 3));
            send(Mine(740, 1300, place: "-6000,-5500", deaths: 3));
            // La Egida: muerto, pero el contador no sube.
            send(Mine(900, 2000, place: "2500,5500", deaths: 3));
            send(Mine(901, 2000, place: "2500,5500", alive: false, deaths: 3));
            send(Mine(906, 2000, place: "2500,5500", deaths: 3));
            // Un corte: murio, pero no se vio.
            send(Mine(1000, 2000, place: "2500,5500", deaths: 4));
            // Tarde, el oro del buyback no es oro sin gastar.
            send(Mine(2000, 2100, place: "-2000,-4500", deaths: 4));
            send(Mine(2001, 900, place: "-2000,-4500", alive: false, deaths: 5));
            send(Mine(2100, 5000, place: "5300,4800", deaths: 5, cooldown: 300));
            send(Mine(2101, 5000, place: "5300,4800", alive: false, deaths: 6, cooldown: 299));
            send(Phase("POST_GAME", 2200, "npc_dota_hero_axe", Stats(240, 612).Replace("\"deaths\":2", "\"deaths\":6"), "dire"));
            MatchRecord r = done[0];
            Check.Equal("radiant", r.Team);
            Check.Equal("11:41  medio 1800, 33:21  tu bosque 600, 35:01  base enemiga 5000",
                string.Join(", ", r.DeathLog.Select(d => DeathTexts.Where(d, true) + " " + d.Unspent())));
            Check.Equal("medio base enemiga", DeathTexts.Place(r.DeathLog[0], false) + " " + DeathTexts.Place(new DeathNote { X = -5900, Y = -5300 }, false));
            Check.Equal("tu base", DeathTexts.Place(new DeathNote { X = 7408, Y = 6848 }, false), "la fuente");
            while (r.DeathLog.Count < 6)
                r.DeathLog.Add(new DeathNote { At = 2150 });
            Check.Equal("5 de tus 6 muertes; más, en PARTIDAS", Card.Summary(r, null, "").Lines.Find(l => l.Value == null).Label);
            r.DeathLog.RemoveRange(3, 3);
            Check.Equal("abajo, en tu lado/arriba, en su lado/río/bosque enemigo", string.Join("/", new[] { BotNear, TopFar, new MapPoint(-2300, 1900), new MapPoint(1200, 3800) }
                .Select(p => DeathTexts.Place(new DeathNote { X = (int)p.X, Y = (int)p.Y }, true))));
            Card card = Card.Summary(r, null, "");
            Check.Equal("3 de tus 6 muertes; el resto no se vio", card.Lines.Find(l => l.Value == null).Label);
            Check.Equal("False,,False", string.Join(",", card.Lines.Skip(card.Lines.FindIndex(l => l.Value == null) + 1).Select(l => l.Better.ToString())));
            Check.Equal(true, card.Lines.Count <= 12);
        }

        private static readonly MapPoint BotNear = new MapPoint(1000, -6200), TopFar = new MapPoint(-1000, 6000);

        public static void MatchesAreComparedWithTheSameHero()
        {
            string folder = TempFolder();
            try
            {
                string notice;
                MatchHistory h = new MatchHistory(folder, out notice);
                Func<string, int, string, MatchRecord> game = (id, gpm, hero) =>
                {
                    MatchRecord r = Record(id, gpm);
                    r.Hero = "npc_dota_hero_" + hero;
                    h.Add(r);
                    return r;
                };
                game("1", 300, "lion");
                game("2", 340, "lion");
                game("3", 700, "axe");
                MatchRecord mine = game("4", 330, "lion");
                Check.Equal("3 " + null, h.Usual(mine).Count + " " + h.Usual(mine).Hero, "dos con Lion son pocas: se compara con todas");
                game("5", 320, "lion");
                MatchAverages usual = h.Usual(mine);
                Check.Equal("3 320", usual.Count + " " + usual.GoldPerMinute, "solo las de Lion, sin esta");
                Card card = Card.Summary(mine, usual, "");
                Check.Equal("Comparado con tus últimas 3 partidas con Lion.", card.Footer);
                mine.Deaths = 5;
                CardLine deaths = Card.Summary(mine, usual, "").Lines.Find(l => l.Label == "Muertes tuyas");
                Check.Equal("5 media 2 False", deaths.Value + " " + deaths.Note + " " + deaths.Better, "morir mas es peor");
                // Lo que se guardo antes de la 2.5 no trae las muertes.
                h = new MatchHistory(folder, out notice);
                Check.Equal(null, h.Records[0].DeathLog);
            }
            finally { Directory.Delete(folder, true); }
        }

        // ---- Notas y resumen ----

        private static string Phase(string state, int clock, string hero, string stats, string winner = "none")
        {
            return Payload(clock + 272, clock, "").Replace("GAME_IN_PROGRESS", state).Replace("npc_dota_hero_invoker", hero)
                .Replace("\"win_team\":\"none\"", "\"win_team\":\"" + winner + "\"").Replace("\"activity\":\"playing\"", "\"activity\":\"playing\"" + stats);
        }

        private static string Stats(int lastHits, int gpm)
        {
            return ",\"kills\":4,\"deaths\":2,\"assists\":3,\"last_hits\":" + lastHits + ",\"denies\":5,\"gpm\":" + gpm + ",\"xpm\":700";
        }

        public static void PickingAHeroIsNoticedOncePerMatch()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            List<string> picked = new List<string>();
            session.HeroPicked += hero => picked.Add(hero.Substring(14));
            session.Apply(GsiSnapshot.Parse(Phase("HERO_SELECTION", 0, "", "")));
            Check.Equal(0, picked.Count, "aun no eligio");
            session.Apply(GsiSnapshot.Parse(Phase("HERO_SELECTION", 0, "npc_dota_hero_axe", "")));
            session.Apply(GsiSnapshot.Parse(Phase("STRATEGY_TIME", 0, "npc_dota_hero_axe", "")));
            session.Apply(GsiSnapshot.Parse("{\"auth\":{\"token\":\"clave\"}}"));
            session.Apply(GsiSnapshot.Parse(Phase("GAME_IN_PROGRESS", 5, "npc_dota_hero_axe", "")));
            Check.Equal("axe", string.Join(" ", picked));
            session.Apply(GsiSnapshot.Parse(Phase("HERO_SELECTION", 0, "npc_dota_hero_axe", "").Replace("8612345678", "8612349999")));
            Check.Equal("axe axe", string.Join(" ", picked), "el mismo heroe en otra partida");
            Check.Equal("npc_dota_hero_axe", session.Hero);
        }

        public static void PickSeesTheClockOfItsOwnMatch()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            List<string> picked = new List<string>();
            session.HeroPicked += hero => picked.Add((session.Live ? session.Clock.Seconds : -999).ToString());
            session.Apply(GsiSnapshot.Parse(Phase("GAME_IN_PROGRESS", 2400, "npc_dota_hero_axe", "")));
            Check.True(session.Playing, "jugando");
            session.Apply(GsiSnapshot.Parse(Phase("PRE_GAME", -80, "npc_dota_hero_lina", "").Replace("8612345678", "8612349999")));
            Check.Equal("2400 -80", string.Join(" ", picked), "la hora de la partida nueva, no la de la anterior");

            // Un reloj a mano que quedo en marcha no cuenta en la siguiente partida.
            session = NewSession(() => now);
            session.HeroPicked += hero => picked.Add((session.Live ? session.Clock.Seconds : -999).ToString());
            session.StartManual(500);
            session.Apply(GsiSnapshot.Parse(Phase("HERO_SELECTION", 0, "npc_dota_hero_axe", "")));
            Check.Equal("2400 -80 -999", string.Join(" ", picked));
            Check.True(session.Playing && !session.Manual, "eligiendo");
            session.Apply(GsiSnapshot.Parse("{\"auth\":{\"token\":\"clave\"}}"));
            Check.True(!session.Playing, "partida anulada: de vuelta al menu");
        }

        public static void FinishedMatchIsRecordedOnce()
        {
            double now = 0;
            MatchSession session = NewSession(() => now);
            List<MatchRecord> done = new List<MatchRecord>();
            session.Recorder.Finished += done.Add;
            session.Apply(GsiSnapshot.Parse(Phase("GAME_IN_PROGRESS", 599, "npc_dota_hero_axe", Stats(61, 400))));
            session.Apply(GsiSnapshot.Parse(Phase("GAME_IN_PROGRESS", 600, "npc_dota_hero_axe", Stats(62, 400))));
            session.Apply(GsiSnapshot.Parse(Phase("GAME_IN_PROGRESS", 602, "npc_dota_hero_axe", Stats(64, 400))));
            session.Apply(GsiSnapshot.Parse(Phase("POST_GAME", 1800, "npc_dota_hero_axe", Stats(240, 612))));
            Check.Equal(0, done.Count, "espera a saber quien gano");
            for (int i = 0; i < 5; i++)
                session.Apply(GsiSnapshot.Parse(Phase("POST_GAME", 1800, "npc_dota_hero_axe", Stats(240, 612), "radiant")));
            Check.Equal(1, done.Count);
            MatchRecord r = done[0];
            Check.Equal<bool?>(true, r.Won);
            Check.Equal("1800 240 62 612 8.0 70", r.Duration + " " + r.LastHits + " " + r.LastHitsAt10 + " " + r.GoldPerMinute + " "
                + r.LastHitsPerMinute().ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " " + (int)Math.Round(100 * r.KillParticipation().Value));

            // El programa se abre ya en el resumen: vale, pero el minuto 10 no se vio.
            session = NewSession(() => now);
            session.Recorder.Finished += done.Add;
            session.Apply(GsiSnapshot.Parse(Phase("POST_GAME", 1800, "npc_dota_hero_axe", Stats(240, 612), "dire")));
            Check.Equal(2, done.Count);
            Check.Equal<bool?>(false, done[1].Won);
            Check.Equal<int?>(null, done[1].LastHitsAt10);
        }

        private static MatchRecord Record(string id, int gpm, bool turbo = false, int? at10 = 50, bool? won = true)
        {
            return new MatchRecord { MatchId = id, EndedAt = "2026-12-25T05:14:25Z", Hero = "npc_dota_hero_axe", Won = won, Turbo = turbo, Duration = 1800,
                Kills = 4, Deaths = 2, Assists = 3, TeamKills = 10, LastHits = 180, GoldPerMinute = gpm, XpPerMinute = 600, LastHitsAt10 = at10 };
        }

        public static void HistoryIsKeptAndAveraged()
        {
            string folder = TempFolder();
            try
            {
                string notice;
                MatchHistory h = new MatchHistory(folder, out notice);
                Check.Equal(null, h.Average(false, null), "sin partidas no hay media");
                Check.True(h.Add(Record("1", 400, at10: null)), "nueva");
                Check.True(h.Add(Record("2", 500, won: false)), "nueva");
                Check.True(!h.Add(Record("2", 999)), "la misma no se repite");
                h.Add(Record("3", 900, turbo: true));
                h.Add(Record("0", 5000));
                h.Add(Record("0", 5000));
                h = new MatchHistory(folder, out notice);
                Check.Equal(null, notice);
                Check.Equal("0 0 3 2 1", string.Join(" ", h.Records.Select(r => r.MatchId)), "la nueva, primero");
                Check.Equal<bool?>(false, h.Records[3].Won);
                Check.Equal<int?>(null, h.Records[4].LastHitsAt10);
                MatchAverages a = h.Average(false, null);
                Check.Equal("2 1 450 6 50", a.Count + " " + a.Wins + " " + a.GoldPerMinute + " " + a.LastHitsPerMinute + " " + a.LastHitsAt10, "Turbo va aparte y las de bots no cuentan");
                File.WriteAllText(Path.Combine(folder, "matches.json"), new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(Enumerable.Range(10, 1000).Select(i => Record(i.ToString(), 100)).ToList()));
                h = new MatchHistory(folder, out notice);
                h.Add(Record("9999", 100));
                Check.Equal(1000, h.Records.Count, "tope");
                Check.Equal(100.0, h.Average(false, null).GoldPerMinute, "solo las 20 ultimas");
                File.WriteAllText(Path.Combine(folder, "matches.json"), "{ roto");
                h = new MatchHistory(folder, out notice);
                Check.True(notice != null && h.Records.Count == 0, "avisa y empieza de cero");
                Check.Equal("{ roto", File.ReadAllText(Path.Combine(folder, "matches.json.bad")));
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void SummaryComparesWithTheAverage()
        {
            string folder = TempFolder();
            try
            {
                string notice;
                MatchHistory h = new MatchHistory(folder, out notice);
                MatchRecord mine = Record("9", 612);
                Card first = Card.Summary(mine, h.Average(false, mine), "Alt+N");
                Check.Equal("Primera partida normal guardada: la próxima se compara con esta. Alt+N la quita.", first.Footer);
                Check.Equal("Victoria · Axe", first.Title);
                Check.Equal("30:00 · 4/2/3", first.Subtitle);
                Check.True(first.Lines.All(l => l.Note == "" && l.Better == null), "nada con que comparar");
                MatchRecord bots = Record("0", 612);
                Check.Equal("Partida de práctica o con bots: no cuenta para tu media.", Card.Summary(bots, h.Average(false, bots), "").Footer);
                h.Add(Record("1", 500));
                h.Add(mine);
                Card card = Card.Summary(mine, h.Average(false, mine), "");
                Check.Equal("612 media 500 True", card.Lines[0].Value + " " + card.Lines[0].Note + " " + card.Lines[0].Better);
                Check.Equal<bool?>(null, card.Lines[1].Better, "igual no es mejor ni peor");
                Check.Equal("Comparado con tu partida anterior.", card.Footer);
                using (var small = CardRenderer.Render(Card.Notes(HeroCatalog.Get(1), "una linea", "Alt+N"), 1, 600))
                using (var cut = CardRenderer.Render(Card.Notes(HeroCatalog.Get(1), string.Join("\n", Enumerable.Range(1, 200)), "Alt+N"), 1, 600))
                    Check.True(small.Height < 140 && cut.Height > 500 && cut.Height <= 600, "unas notas largas se cortan: " + small.Height + " " + cut.Height);
            }
            finally { Directory.Delete(folder, true); }
        }

        // ---- Entrenador de Invoker ----

        private static TrainerStep Type(InvokerTrainer t, string keys)
        {
            TrainerStep last = TrainerStep.None;
            foreach (char key in keys)
                last = t.Press((InvokerKey)"QWERDF".IndexOf(key));
            return last;
        }

        public static void EveryOrbMixIsASpell()
        {
            HashSet<InvokerSpell> seen = new HashSet<InvokerSpell>();
            foreach (char a in "QWE")
                foreach (char b in "QWE")
                    foreach (char c in "QWE")
                        seen.Add(InvokerSpell.From(new[] { a, b, c }));
            Check.Equal(10, seen.Count);
            Check.Equal("Tornado", InvokerSpell.From("WQW").Name);
            Check.Equal("Deafening Blast", InvokerSpell.From("EWQ").Name);
        }

        public static void TrainerSlotsWorkLikeInvoker()
        {
            double now = 0;
            InvokerTrainer t = new InvokerTrainer(() => now, new Random(1));
            t.StartCombo(InvokerCombo.All.First(c => c.Id == "tornado-emp"));
            Type(t, "QWWR");
            Check.Equal("Tornado", t.Slot1.Name);
            Type(t, "WWWR");
            Check.Equal("EMP Tornado", t.Slot1.Name + " " + t.Slot2.Name);
            Type(t, "R");
            Check.Equal("EMP Tornado", t.Slot1.Name + " " + t.Slot2.Name, "invocar el mismo no cambia nada");
            Type(t, "QWWR");
            Check.Equal("Tornado EMP", t.Slot1.Name + " " + t.Slot2.Name, "se cambian de sitio");
            Check.Equal("QWW", string.Concat(t.Orbs));
        }

        public static void TrainerTimesTheComboAndCountsMistakes()
        {
            double now = 50;
            InvokerTrainer t = new InvokerTrainer(() => now, new Random(1));
            t.StartCombo(InvokerCombo.All.First(c => c.Id == "tornado-emp"));
            now = 60;
            Check.Equal(0.0, t.Seconds, "aun no empezo");
            Check.Equal(TrainerStep.Wrong, Type(t, "D"), "la ranura esta vacia");
            Check.Equal(TrainerStep.None, Type(t, "WWWRQWWR"));
            now = 63;
            Check.Equal(TrainerStep.Wrong, Type(t, "F"), "toca Tornado, no EMP");
            Check.Equal(TrainerStep.Right, Type(t, "D"));
            Check.Equal(TrainerStep.Done, Type(t, "F"));
            now = 99;
            Check.Equal("3 2 True", t.Seconds + " " + t.Errors + " " + t.Finished);
            Check.Equal(TrainerStep.None, Type(t, "D"), "acabado, no cuenta mas");
            t.Restart();
            Check.Equal("0 0 False", t.Seconds + " " + t.Errors + " " + t.Finished);
        }

        public static void SeriesNeverRepeatsASpellInARow()
        {
            double now = 0;
            for (int seed = 0; seed < 50; seed++)
            {
                InvokerTrainer t = new InvokerTrainer(() => now, new Random(seed));
                Check.Equal(10, t.Targets.Count);
                for (int i = 1; i < 10; i++)
                    Check.True(t.Targets[i] != t.Targets[i - 1], "dos iguales seguidos");
                TrainerStep last = TrainerStep.None;
                foreach (InvokerSpell spell in t.Targets.ToArray())
                    last = Type(t, spell.Orbs + "R");
                Check.Equal(TrainerStep.Done, last);
                Check.Equal(0, t.Errors);
            }
        }

        public static void HeroDrillsAreWellMade()
        {
            bool spanish = Txt.Spanish;
            foreach (bool es in new[] { true, false })
            {
                Txt.Spanish = es;
                IList<HeroDrill> drills = HeroDrill.All();
                Check.Equal(15, drills.Count);
                List<HeroCombo> combos = drills.SelectMany(d => d.Combos).ToList();
                Check.Equal(70, combos.Count);
                IEnumerable<string> ids = combos.Select(c => c.Id).Concat(drills.Select(d => d.SeriesId))
                    .Concat(InvokerCombo.All.Select(c => c.Id)).Concat(new[] { InvokerTrainer.SeriesId });
                Check.Equal(15 + 70 + 6, ids.Distinct().Count(), "cada marca se guarda aparte");
                foreach (HeroDrill drill in drills)
                {
                    Check.True(HeroCatalog.FindKey(drill.HeroKey) != null, drill.HeroKey);
                    Check.True(drill.Combos.Count >= 3 && drill.Combos.Count <= 5, drill.HeroKey + ": caben en la lista");
                }
                foreach (HeroCombo combo in combos)
                {
                    Check.True(combo.Steps.Count >= 3 && combo.Steps.Count <= 9, combo.Id + ": caben en dos filas");
                    Check.True(combo.Name.Length <= 29, combo.Name + ": cabe en el boton");
                    Check.True(combo.When.Length > 0, combo.Id);
                    foreach (ComboStep step in combo.Steps)
                        Check.True(step.Name.Length > 2 && step.Name.IndexOfAny("{|}".ToCharArray()) < 0, combo.Id + ": " + step.Name);
                }
            }
            Txt.Spanish = spanish;
            HeroCombo wraiths = HeroDrill.All()[0].Combos.First(c => c.Id == "arc_double_flux");
            Check.Equal("Ability1 Ability6 Others Ability1 Ability3 Hero Ability3", string.Join(" ", wraiths.Steps.Select(s => s.Key)));
        }

        public static void ComboTrainerFollowsTheOrder()
        {
            double now = 50;
            HeroDrill arc = HeroDrill.All().First(d => d.HeroKey == "arc_warden");
            ComboTrainer t = new ComboTrainer(() => now, new Random(1), arc);
            t.StartCombo(arc.Combos.First(c => c.Id == "arc_flux_spark"));
            Check.Equal(TrainerStep.None, t.Press(new GameKey[0]), "una tecla que no es del juego no cuenta");
            Check.True(!t.Running, "ni pone en marcha el reloj");
            Check.Equal(TrainerStep.Wrong, t.Press(new[] { GameKey.Ability3 }));
            now += 1;
            Check.Equal(TrainerStep.Right, t.Press(new[] { GameKey.Ability1 }));
            Check.Equal(TrainerStep.Right, t.Press(new[] { GameKey.Item1, GameKey.Ability3 }), "una tecla con dos usos");
            now += 1;
            Check.Equal(TrainerStep.Done, t.Press(new[] { GameKey.Attack }));
            now += 5;
            Check.Equal("arc_flux_spark 2 1 True", t.ExerciseId + " " + t.Seconds + " " + t.Errors + " " + t.Finished);
            Check.Equal(TrainerStep.None, t.Press(new[] { GameKey.Attack }), "acabado, no cuenta mas");
            t.Restart();
            Check.Equal("arc_flux_spark 0 0 0", t.ExerciseId + " " + t.Seconds + " " + t.Errors + " " + t.Progress);

            foreach (HeroDrill drill in HeroDrill.All())
            {
                t = new ComboTrainer(() => now, new Random(7), drill);
                Check.Equal(drill.SeriesId + " 10", t.ExerciseId + " " + t.Count);
                for (int i = 1; i < t.Count; i++)
                    Check.True(t.Steps[i].Key != t.Steps[i - 1].Key, "la misma tecla dos veces");
            }
        }

        public static void TrainerUsesThePlayersKeys()
        {
            AppSettings s = new AppSettings();
            Check.Equal("Q W E D F R Z X C A F1 2 Tab 1", string.Join(" ", Enum.GetValues(typeof(GameKey)).Cast<GameKey>().Select(k => PlayerKeys.Text(s, k))), "sin ajustes");
            s.Keys["Keys1"] = "Alt+T";
            s.Keys["Keys7"] = "MOUSE4";
            s.Keys["Keys22"] = "5";
            Check.Equal("Alt+T Z 5", PlayerKeys.Text(s, GameKey.Ability1) + " " + PlayerKeys.Text(s, GameKey.Item1) + " " + PlayerKeys.Text(s, GameKey.All));
            s.Keys["Keys14"] = "Space";
            Check.Equal("All", string.Join(" ", PlayerKeys.Find(s, "Space")));
            s.Keys["Keys15"] = "W";
            Check.Equal("Ability2 Attack", string.Join(" ", PlayerKeys.Find(s, "W")), "repetida");
            Check.Equal(0, PlayerKeys.Find(s, "Q").Length, "ya no es suya");
        }

        // ---- Elegir heroe ----

        /// <summary>Descarga del servicio falso; el reloj solo avanza al esperar y al contestar.</summary>
        private static MatchupDownload Download(FakeOpenDota fake, double answer = 1, List<double> waits = null)
        {
            double now = 0;
            MatchupDownload download = new MatchupDownload("http://x/", address => { now += answer; return fake.Reply(address); }, () => now,
                seconds => { now += seconds; if (waits != null) waits.Add(seconds); return true; });
            download.Run(new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc), () => { });
            return download;
        }

        private static HeroInfo Hero(string key)
        {
            HeroInfo hero = HeroCatalog.FindKey(key);
            Check.Equal(true, hero != null, key);
            return hero;
        }

        public static void HeroIdsAreUnique()
        {
            Check.Equal(128, HeroCatalog.All.Select(h => h.Id).Distinct().Count());
            Check.Equal("axe", HeroCatalog.FindId(2).Key);
            Check.Equal("bex", HeroCatalog.FindId(150).Key);
            Check.Equal(true, HeroCatalog.FindId(9999) == null);
        }

        public static void DownloadReachesTheTarget()
        {
            FakeOpenDota fake = new FakeOpenDota();
            MatchupDownload download = Download(fake);
            Check.Equal(null, download.Problem);
            Check.Equal(true, download.Table.Matches >= MatchupDownload.Target, "partidas " + download.Table.Matches);
            Check.Equal(true, fake.Windows[1] == 2 * fake.Windows[0], "si va rapido, tramos mas largos");
        }

        public static void DownloadRespectsThePace()
        {
            FakeOpenDota fake = new FakeOpenDota { Slowest = 200000, Density = 5 };
            double now = 0;
            List<double> asked = new List<double>();
            MatchupDownload download = new MatchupDownload("http://x/", a => { asked.Add(now); now += 3; return fake.Reply(a); }, () => now, s => { now += s; return true; });
            download.Run(DateTime.UtcNow, () => { });
            Check.Equal(MatchupDownload.MostQueries, asked.Count);
            Check.Equal(true, asked[4] < 20, "las cinco primeras, seguidas");
            for (int i = 0; i + 5 < asked.Count; i++)
                Check.Equal(true, asked[i + 5] - asked[i] >= 60, "nunca seis en un minuto");
        }

        public static void DownloadStopsAtTheMonth()
        {
            FakeOpenDota fake = new FakeOpenDota { Month = 3000000 };
            MatchupDownload download = Download(fake);
            Check.Equal(null, download.Problem);
            Check.Equal(true, download.Table.Matches > 50000 && download.Table.Matches <= 60000, "partidas " + download.Table.Matches);
        }

        public static void DownloadShortensSlowWindows()
        {
            FakeOpenDota fake = new FakeOpenDota { Slowest = 100000 };
            MatchupDownload download = Download(fake);
            Check.Equal("OpenDota va lento: solo se contó una parte", download.Problem);
            Check.Equal(true, download.Table.Matches > 10000 && fake.Windows.All(w => w <= 100000), "partidas " + download.Table.Matches);
            Check.Equal(true, fake.Windows.Count < MatchupDownload.MostQueries, "no pasa del limite de consultas");

            fake = new FakeOpenDota { Slowest = 0 };
            download = Download(fake);
            Check.Equal(0, download.Table.Matches);
            Check.Equal("OpenDota va demasiado lento ahora", download.Problem);
        }

        public static void DownloadWaitsWhenRefused()
        {
            FakeOpenDota fake = new FakeOpenDota();
            fake.First.Enqueue(new WebReply { Status = 503, Body = "{\"error\":\"busy\"}" });
            fake.First.Enqueue(new WebReply { Status = 429, Body = "{\"error\":\"minute rate limit exceeded\"}" });
            fake.First.Enqueue(new WebReply { Status = 502, Body = "<html>" });
            fake.First.Enqueue(new WebReply { Body = "sin red" });
            List<double> waits = new List<double>();
            MatchupDownload download = Download(fake, 1, waits);
            Check.Equal(null, download.Problem);
            Check.Equal(true, waits.Contains(60), "espera el minuto");
            Check.Equal(true, download.Table.Matches >= MatchupDownload.Target);
        }

        public static void DownloadExplainsFailures()
        {
            FakeOpenDota fake = new FakeOpenDota();
            fake.First.Enqueue(new WebReply { Status = 429, Body = "{\"error\":\"daily api limit exceeded\"}" });
            Check.Equal("OpenDota no deja hacer más consultas hoy", Download(fake).Problem);

            fake = new FakeOpenDota();
            fake.First.Enqueue(new WebReply { Status = 400, Body = "{\"err\":\"error: permission denied\",\"rows\":[]}" });
            Check.Equal("OpenDota no responde bien (HTTP 400, error: permission denied)", Download(fake).Problem);

            fake = new FakeOpenDota();
            for (int i = 0; i < 9; i++)
                fake.First.Enqueue(new WebReply { Body = "No se puede resolver el nombre" });
            Check.Equal("OpenDota no responde bien (No se puede resolver el nombre)", Download(fake).Problem);
        }

        public static void DownloadKeepsWhatItCounted()
        {
            // Se corta la conexion a mitad: lo contado hasta ahi sirve.
            FakeOpenDota fake = new FakeOpenDota();
            int calls = 0;
            double now = 0;
            MatchupDownload download = new MatchupDownload("http://x/", a => ++calls > 4 ? new WebReply { Body = "sin red" } : fake.Reply(a),
                () => now, s => { now += s; return true; });
            int seen = 0;
            download.Run(DateTime.UtcNow, () => seen++);
            Check.Equal(3, seen);
            Check.Equal(true, download.Problem != null && download.Table.Matches > 20000, "partidas " + download.Table.Matches);
        }

        /// <summary>Un sitio donde guardar los datos, contra un servicio que nadie atiende.</summary>
        private static MatchupStore Store(string path, out Action<string, object> call)
        {
            MatchupStore store = new MatchupStore(path, "http://localhost:1/", new SynchronizationContext());
            call = (method, table) => typeof(MatchupStore).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(store, method == "Finish" ? new[] { table, "a medias" } : new[] { table });
            return store;
        }

        public static void HalfDownloadsDoNotReplaceBetterData()
        {
            string folder = TempFolder();
            string path = Path.Combine(folder, "matchups.json");
            try
            {
                MatchupTable big = Download(new FakeOpenDota()).Table;
                MatchupTable small = Download(new FakeOpenDota { Month = 4000000 }).Table;
                big.TakenAt = small.TakenAt.AddDays(-8);
                big.Save(path);
                Action<string, object> call;
                MatchupStore store = Store(path, out call);
                call("Finish", small);
                Check.Equal(big.Matches, store.Table.Matches, "sigue la buena");
                Check.Equal(big.Matches, MatchupTable.Load(path).Matches, "y en el disco");

                big.TakenAt = small.TakenAt.AddDays(-40);
                big.Save(path);
                store = Store(path, out call);
                call("Finish", small);
                Check.Equal(small.Matches, MatchupTable.Load(path).Matches, "la buena era de hace mas de un mes");

                // Cerrar el programa a media descarga no pierde lo que ya se veia.
                File.Delete(path);
                store = Store(path, out call);
                call("Progress", small);
                store.Dispose();
                Check.Equal(small.Matches, MatchupTable.Load(path).Matches);
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void AdvantageFindsTheTruth()
        {
            MatchupTable table = Download(new FakeOpenDota { Density = 200 }).Table;
            HeroInfo axe = Hero("axe");
            double worst = 0;
            foreach (HeroInfo other in HeroCatalog.All.Where(h => h != axe))
            {
                Check.Near(-table.Advantage(axe, other), table.Advantage(other, axe), 1e-9, "simetrica con " + other.Name);
                // La duda acerca la ventaja a cero: se deshace para comparar.
                int games = table.Games(axe, other);
                double found = table.Advantage(axe, other) * (games + MatchupTable.PairDoubt) / games;
                worst = Math.Max(worst, Math.Abs(found - FakeOpenDota.Edge(axe.Id, other.Id)));
            }
            Check.Equal(true, worst < 0.015, "peor error " + worst);
        }

        public static void FewMatchesSayLittle()
        {
            MatchupTable table = new MatchupTable();
            HeroInfo axe = Hero("axe"), pudge = Hero("pudge");
            Check.Equal(0.0, table.Advantage(axe, pudge), "sin partidas");
            Check.Near(0.5, table.WinRate(axe), 1e-9);
            table.Add(axe.Id, pudge.Id, 10, 10);
            Check.Equal(true, table.Advantage(axe, pudge) > 0 && table.Advantage(axe, pudge) < 0.01, "diez partidas ganadas no son un counter");
        }

        public static void TableIgnoresNonsense()
        {
            MatchupTable table = new MatchupTable();
            table.Add(2, 14, 5, 6);
            table.Add(2, 14, -5, 0);
            table.Add(2, 2, 5, 3);
            Check.Equal(0, table.Games(Hero("axe"), Hero("pudge")));
            // Un heroe que aun no conocemos cuenta para el total de partidas y nada mas.
            table.Add(2, 9999, 250, 100);
            Check.Equal(10, table.Matches);
            Check.Near(0.5, table.WinRate(Hero("axe")), 1e-9);
        }

        public static void TableSurvivesTheFile()
        {
            string folder = TempFolder();
            string path = Path.Combine(folder, "matchups.json");
            try
            {
                Check.Equal(true, MatchupTable.Load(path) == null, "no hay archivo");
                MatchupTable table = Download(new FakeOpenDota()).Table;
                table.Save(path);
                MatchupTable back = MatchupTable.Load(path);
                Check.Equal(table.Matches, back.Matches);
                Check.Equal(table.TakenAt, back.TakenAt);
                Check.Equal(DateTimeKind.Utc, back.TakenAt.Kind);
                foreach (HeroInfo hero in HeroCatalog.All)
                {
                    Check.Near(table.WinRate(hero), back.WinRate(hero), 1e-9, hero.Name);
                    Check.Near(table.Advantage(hero, Hero("lina")), back.Advantage(hero, Hero("lina")), 1e-9, hero.Name);
                }
                foreach (string broken in new[] { "", "{", "[1]", "{\"TakenAt\":\"ayer\",\"Rows\":[]}", "{}" })
                {
                    File.WriteAllText(path, broken);
                    Check.Equal(true, MatchupTable.Load(path) == null, "roto: " + broken);
                }
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void BoardMovesHeroes()
        {
            DraftBoard board = new DraftBoard();
            int changes = 0;
            board.Changed += () => changes++;
            HeroInfo axe = Hero("axe");
            Check.Equal(true, board.ToggleEnemy(axe));
            Check.Equal(false, board.IsFree(axe));
            board.ToggleGone(axe);
            Check.Equal(0, board.Enemies.Count, "pasa a no disponible");
            Check.Equal(true, board.IsGone(axe));
            Check.Equal(true, board.ToggleEnemy(axe));
            Check.Equal(false, board.IsGone(axe));
            foreach (HeroInfo hero in HeroCatalog.All.Where(h => h != axe).Take(4))
                board.ToggleEnemy(hero);
            Check.Equal(false, board.ToggleEnemy(Hero("zuus")), "el sexto no cabe");
            Check.Equal(5, board.Enemies.Count);
            board.ToggleEnemy(axe);
            Check.Equal(true, board.IsFree(axe));
            int before = changes;
            board.Clear();
            board.Clear();
            Check.Equal(before + 1, changes, "vaciar lo vacio no avisa");
        }

        public static void AdvisorPicksCounters()
        {
            MatchupTable table = Download(new FakeOpenDota { Density = 200 }).Table;
            DraftBoard board = new DraftBoard();
            HeroInfo axe = Hero("axe"), lina = Hero("lina");
            List<Suggestion> general = DraftAdvisor.Rank(table, board, Position.None);
            Check.Equal(128, general.Count);
            Check.Equal(0.0, general[0].Edge);
            Check.Equal(general.Max(s => s.WinRate), general[0].WinRate, "sin rivales, el que mas gana");

            board.ToggleEnemy(axe);
            board.ToggleEnemy(lina);
            board.ToggleGone(Hero("pudge"));
            List<Suggestion> picks = DraftAdvisor.Rank(table, board, Position.None);
            Check.Equal(125, picks.Count);
            Check.Equal(false, picks.Any(s => s.Hero == axe || s.Hero == lina || s.Hero.Key == "pudge"));
            Suggestion best = picks[0];
            Check.Equal(2, best.Against.Length);
            Check.Near(100 * table.Advantage(best.Hero, axe), best.Against[0], 1e-9);
            Check.Near(best.Against.Sum() + best.WinRate - 50, best.Score, 1e-9);
            Check.Equal(true, picks.Zip(picks.Skip(1), (a, b) => a.Score >= b.Score).All(ok => ok), "del mejor al peor");
            Check.Equal(true, DraftAdvisor.Rank(table, board, Position.Support).All(s => (s.Hero.Positions & Position.Support) != 0));
        }

        public static void MissingTimerCounts()
        {
            MissingTimer timer = new MissingTimer();
            Check.Equal(false, timer.Seconds(100).HasValue);
            timer.Toggle(100);
            Check.Equal(0, timer.Seconds(100).Value);
            Check.Equal(false, timer.TakeWarning(114));
            Check.Equal(true, timer.TakeWarning(116));
            Check.Equal(false, timer.TakeWarning(117), "una sola vez");
            timer.Toggle(120);
            Check.Equal(false, timer.Seconds(121).HasValue, "aparecio");
            timer.Toggle(130);
            Check.Equal(true, timer.TakeWarning(145), "la siguiente vuelve a avisar");
            Check.Equal(false, timer.Seconds(130 + MissingTimer.Longest + 1).HasValue, "se quita sola");
            timer.Toggle(300);
            Check.Equal(300, 300 + timer.Seconds(300).Value);
            Check.Equal(false, timer.Seconds(20).HasValue, "otra partida");
            timer.Toggle(300);
            timer.Shift(60);
            Check.Equal(3, timer.Seconds(363).Value, "el reloj iba un minuto atrasado");
            timer.Clear();
            timer.Shift(60);
            Check.Equal(false, timer.Seconds(400).HasValue);
        }

        // ---- Enemigos perdidos, automatico ----

        private static readonly MapPoint MidLane = new MapPoint(-698, -642), BotLane = new MapPoint(5503, -5384), TopLane = new MapPoint(-6347, 2800);

        private static EnemySight At(string hero, MapPoint place)
        {
            return new EnemySight { Hero = "npc_dota_hero_" + hero, Place = place };
        }

        private static void Watch(EnemyWatch watch, int clock, MapPoint me, int kills, params EnemySight[] sights)
        {
            watch.Observe(clock, sights, new MapPoint[0], kills, me);
        }

        /// <summary>Pudge en medio y Lina abajo, con el jugador abajo, hasta esa hora.</summary>
        private static EnemyWatch Laned(int until)
        {
            EnemyWatch watch = new EnemyWatch();
            for (int clock = 0; clock <= until; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", MidLane), At("lina", BotLane));
            return watch;
        }

        private static string Texts(EnemyWatch watch, int clock)
        {
            return string.Join("; ", EnemyTexts.Alerts(watch.TakeAlerts(clock)));
        }

        public static void LanesMatchTheRealMap()
        {
            // Posiciones de partidas de verdad.
            foreach (int[] p in new[] { new[] { -6336, 1856 }, new[] { -6347, 2800 }, new[] { -6875, 2087 }, new[] { -5274, 6036 }, new[] { -1409, 5848 }, new[] { -5360, 5609 }, new[] { 3552, 5776 } })
                Check.Equal(Lane.Top, LaneMap.At(new MapPoint(p[0], p[1])), p[0] + ", " + p[1]);
            foreach (int[] p in new[] { new[] { -4640, -4144 }, new[] { -698, -642 }, new[] { 524, 652 }, new[] { 608, -1100 }, new[] { 4272, 3759 } })
                Check.Equal(Lane.Mid, LaneMap.At(new MapPoint(p[0], p[1])), p[0] + ", " + p[1]);
            foreach (int[] p in new[] { new[] { 4859, -6379 }, new[] { 6191, -4415 }, new[] { 5152, -4064 }, new[] { 5272, -5603 }, new[] { 6269, -2240 }, new[] { -360, -6256 } })
                Check.Equal(Lane.Bot, LaneMap.At(new MapPoint(p[0], p[1])), p[0] + ", " + p[1]);
            // Bosque, rio y las dos bases.
            foreach (int[] p in new[] { new[] { -3823, 3810 }, new[] { 1299, -1860 }, new[] { -7100, -6600 }, new[] { 7300, 6100 } })
                Check.Equal(Lane.None, LaneMap.At(new MapPoint(p[0], p[1])), p[0] + ", " + p[1]);
        }

        public static void OnlyVisibleEnemiesAreRead()
        {
            Check.True(GsiSnapshot.Parse(Payload(799, 527, "")).EnemiesInSight == null, "sin minimapa no se sabe nada");
            Func<string, string, int, int, int, string> icon = (image, unit, team, x, y) => "{\"image\":\"" + image + "\",\"unitname\":\"" + unit
                + "\",\"team\":" + team + ",\"xpos\":" + x + ",\"ypos\":" + y + ",\"yaw\":26,\"visionrange\":800}";
            string[] icons =
            {
                icon("minimap_enemyicon", "npc_dota_hero_lina", 3, -698, -642),
                icon("minimap_enemyicon", "npc_dota_hero_legion_commander", 3, 0, 0),
                icon("minimap_plaincircle", "npc_dota_hero_muerta", 3, 0, 0),
                icon("minimap_plaincircle", "npc_dota_hero_kez", 3, 500, 500),
                icon("minimap_herocircle", "npc_dota_hero_undying", 2, 5272, -5603),
                icon("minimap_creep", "npc_dota_creep_badguys_melee", 3, 5000, -5603),
                icon("minimap_enemyicon", "npc_dota_hero_zuus", 2, 100, 100),
                icon("minimap_enemyicon", "npc_dota_hero_axe", 3, 5272, -5603).Replace("\"visionrange\":800", "\"visionrange\":0"),
                "{\"xpos\":5272,\"ypos\":-5600,\"remainingtime\":3.08,\"eventduration\":4,\"image\":\"minimap_death\"}",
                "null"
            };
            string minimap = "\"minimap\":{" + string.Join(",", icons.Select((text, i) => "\"o" + i + "\":" + text)) + "},\"events\"";
            string body = Payload(799, 527, "").Replace("\"events\"", minimap).Replace("\"npc_dota_hero_invoker\"", "\"npc_dota_hero_invoker\",\"xpos\":6191,\"ypos\":-4419");
            GsiSnapshot s = GsiSnapshot.Parse(body);
            Check.Equal("npc_dota_hero_lina, npc_dota_hero_axe muerto", string.Join(", ", s.EnemiesInSight.Select(e => e.Hero + (e.Dead ? " muerto" : ""))));
            Check.Equal(1, s.DeathMarks.Count);
            Check.Equal(5272, (int)s.DeathMarks[0].X);
            Check.Equal(Lane.Mid, LaneMap.At(s.EnemiesInSight[0].Place));
            Check.Equal(Lane.Bot, LaneMap.At(s.Place.Value));
            Check.True(GsiSnapshot.Parse(body.Replace("\"team_name\":\"radiant\"", "\"team_name\":\"spectator\"")).EnemiesInSight == null, "de espectador no hay rival");
            Check.True(!s.HeroDead && GsiSnapshot.Parse(body.Replace("\"xpos\":6191", "\"alive\":false,\"xpos\":6191")).HeroDead, "muerto");

            double now = 0;
            MatchSession session = NewSession(() => now);
            session.Apply(GsiSnapshot.Parse(Payload(799, 527, "")));
            Check.Equal<bool?>(false, session.SendsMinimap);
            session.Apply(s);
            Check.Equal<bool?>(true, session.SendsMinimap);
            Check.Equal(2, session.Enemies.Known);
            session.Apply(GsiSnapshot.Parse(body.Replace("8612345678", "8612349999").Replace(minimap, "\"events\"")));
            Check.Equal<bool?>(false, session.SendsMinimap, "otra partida, sin minimapa");
            Check.Equal(0, session.Enemies.Known);
            session.Apply(GsiSnapshot.Parse(body.Replace("\"team_name\":\"radiant\"", "\"team_name\":\"spectator\"")));
            Check.Equal<bool?>(null, session.SendsMinimap, "de espectador no hay nada que arreglar");
            session.Apply(s);
            now = 60;
            Check.Equal<bool?>(null, session.SendsMinimap, "Dota se cerro");
        }

        public static void MissingEnemiesAreAnnouncedOnce()
        {
            EnemyWatch watch = Laned(200);
            Check.Equal(0, watch.Notices(200).Count);
            List<string> said = new List<string>();
            for (int clock = 201; clock <= 300; clock++)
            {
                Watch(watch, clock, BotLane, 0, At("lina", BotLane));
                said.AddRange(EnemyTexts.Alerts(watch.TakeAlerts(clock)));
                Check.Equal(clock >= 215 && clock <= 290 ? 1 : 0, watch.Notices(clock).Count, "a los " + clock);
            }
            Check.Equal("Falta Pudge en medio", string.Join("; ", said));
            EnemyNotice notice = watch.Notices(230).Count == 0 ? null : watch.Notices(230)[0];
            Check.True(notice == null, "una hora anterior no se contesta");

            // Asoma un momento y se va: la fila sale otra vez y la voz espera su turno.
            watch = Laned(200);
            Check.Equal("Falta Pudge en medio", Gone(watch, 201, 216));
            Watch(watch, 217, BotLane, 0, At("pudge", MidLane), At("lina", BotLane));
            Check.Equal("", Gone(watch, 218, 240));
            Check.Equal(1, watch.Notices(240).Count);
            Check.Equal("Falta Pudge en medio", Gone(watch, 241, 300));

            // Con el jugador muerto se calla; si al volver sigue perdido, lo dice.
            watch = Laned(200);
            for (int clock = 201; clock <= 230; clock++)
            {
                watch.Observe(clock, new[] { At("lina", BotLane) }, new MapPoint[0], 0, BotLane, true);
                Check.Equal(0, watch.Notices(clock).Count + watch.TakeAlerts(clock).Count, "muerto, a los " + clock);
            }
            Check.Equal("Falta Pudge en medio", Gone(watch, 231, 240));
        }

        /// <summary>Solo se ve a Lina entre esas horas; devuelve lo que se dice.</summary>
        private static string Gone(EnemyWatch watch, int from, int to)
        {
            List<string> said = new List<string>();
            for (int clock = from; clock <= to; clock++)
            {
                Watch(watch, clock, BotLane, 0, At("lina", BotLane));
                said.AddRange(EnemyTexts.Alerts(watch.TakeAlerts(clock)));
            }
            return string.Join("; ", said);
        }

        public static void OnlyLanesThatMatterAreAnnounced()
        {
            // El jugador esta arriba: que falte la de abajo no le dice nada; el de medio, si.
            EnemyWatch watch = new EnemyWatch();
            for (int clock = 0; clock <= 200; clock++)
                Watch(watch, clock, TopLane, 0, At("pudge", MidLane), At("lina", BotLane), At("axe", TopLane));
            string said = "";
            for (int clock = 201; clock <= 216; clock++)
            {
                Watch(watch, clock, TopLane, 0, At("axe", TopLane));
                said += Texts(watch, clock);
            }
            Check.Equal("Falta Pudge en medio", said);

            // Pero si la de abajo aparece en el carril del jugador, se avisa.
            for (int clock = 217; clock <= 219; clock++)
                Watch(watch, clock, TopLane, 0, At("axe", TopLane), At("lina", TopLane));
            Check.Equal("Lina salió de abajo y está arriba", Texts(watch, 219));
            EnemyNotice first = watch.Notices(219)[0];
            Check.Equal("Lina|Salió de abajo|arriba", EnemyTexts.Title(first) + "|" + EnemyTexts.Detail(first) + "|" + EnemyTexts.Value(first));
            Check.Equal("Pudge|Falta en medio|0:19", string.Join("|", watch.Notices(219).Skip(1).Select(n => EnemyTexts.Title(n) + "|" + EnemyTexts.Detail(n) + "|" + EnemyTexts.Value(n))));
            Check.Equal("", Texts(watch, 220), "una sola vez");
        }

        public static void DeadEnemiesAreNotMissing()
        {
            EnemyWatch watch = Laned(200);
            // Se le deja de ver un momento antes de que suba el marcador.
            Watch(watch, 201, BotLane, 0, At("lina", BotLane));
            for (int clock = 202; clock <= 230; clock++)
                Watch(watch, clock, BotLane, 1, At("lina", BotLane));
            Check.Equal(0, watch.Notices(230).Count, "murio Pudge");
            // Y al reves: el marcador sube con el heroe todavia en el mapa.
            Watch(watch, 231, BotLane, 2, At("lina", BotLane));
            for (int clock = 232; clock <= 260; clock++)
                Watch(watch, clock, BotLane, 2);
            Check.Equal(0, watch.Notices(260).Count, "muertos los dos: no falta nadie");
            // Al volver a verlos, cuentan otra vez.
            Watch(watch, 261, BotLane, 2, At("pudge", MidLane));
            for (int clock = 262; clock <= 280; clock++)
                Watch(watch, clock, BotLane, 2);
            Check.Equal("Falta Pudge en medio", Texts(watch, 280));
        }

        public static void TheRightEnemyIsDead()
        {
            // Los dos se pierden de vista a la vez y muere uno: la cruz dice cual.
            EnemyWatch watch = Laned(200);
            Watch(watch, 201, BotLane, 0);
            watch.Observe(202, new EnemySight[0], new[] { new MapPoint(5600, -5300) }, 1, BotLane);
            for (int clock = 203; clock <= 216; clock++)
                Watch(watch, clock, BotLane, 1);
            Check.Equal("Falta Pudge en medio", Texts(watch, 216));

            // Muere en la niebla, seis segundos despues de verle por ultima vez.
            watch = Laned(200);
            Gone(watch, 201, 205);
            watch.Observe(206, new[] { At("lina", BotLane) }, new[] { new MapPoint(-1200, 800) }, 1, BotLane);
            for (int clock = 207; clock <= 230; clock++)
                Watch(watch, clock, BotLane, 1, At("lina", BotLane));
            Check.Equal(0, watch.Notices(230).Count, "murio en la niebla");

            // La cruz de un aliado, sin que suba el marcador, no mata a nadie.
            watch = Laned(200);
            watch.Observe(201, new[] { At("lina", BotLane) }, new[] { MidLane }, 0, BotLane);
            Check.Equal("Falta Pudge en medio", Gone(watch, 202, 216));

            // Muerte en otra parte del mapa, de uno al que no se seguia.
            watch = Laned(200);
            Gone(watch, 201, 210);
            for (int clock = 211; clock <= 214; clock++)
                Watch(watch, clock, BotLane, 1, At("lina", BotLane));
            Watch(watch, 215, BotLane, 1, At("lina", BotLane));
            Check.Equal("Falta Pudge en medio", Texts(watch, 215));

            // El juego sigue ensenando un rato al muerto.
            watch = Laned(200);
            for (int clock = 201; clock <= 206; clock++)
                Watch(watch, clock, BotLane, 1, At("lina", BotLane), new EnemySight { Hero = "npc_dota_hero_pudge", Place = MidLane, Dead = true });
            for (int clock = 207; clock <= 230; clock++)
                Watch(watch, clock, BotLane, 1, At("lina", BotLane));
            Check.Equal(0, watch.Notices(230).Count, "el muerto no falta");
        }

        public static void ArrivalsComeFirstAndEveryTime()
        {
            // Los dos rivales de abajo faltan y llega el de medio: eso es lo que hay que ver.
            EnemyWatch watch = new EnemyWatch();
            for (int clock = 0; clock <= 200; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", MidLane), At("lina", BotLane), At("axe", BotLane));
            for (int clock = 201; clock <= 220; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", MidLane));
            Check.Equal("Faltan Axe y Lina", Texts(watch, 220));
            for (int clock = 221; clock <= 224; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", BotLane));
            Check.Equal("Pudge salió de medio y está abajo", Texts(watch, 224));
            Check.Equal("npc_dota_hero_pudge", watch.Notices(224)[0].Hero);

            // Se va a otro carril sin pasar por el suyo, y luego vuelve: se dice cada vez.
            for (int clock = 225; clock <= 240; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", new MapPoint(1299, -2200)));
            for (int clock = 241; clock <= 243; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", TopLane));
            Check.Equal("Pudge salió de medio y está arriba", Texts(watch, 243));
            for (int clock = 244; clock <= 270; clock++)
                Watch(watch, clock, BotLane, 0, At("axe", BotLane));
            Check.Equal("", Texts(watch, 270), "lo ultimo fue verle arriba: no falta de medio");
            for (int clock = 271; clock <= 273; clock++)
                Watch(watch, clock, BotLane, 0, At("axe", BotLane), At("pudge", TopLane));
            Check.Equal("Pudge salió de medio y está arriba", Texts(watch, 273));
        }

        public static void LaneSwapsAreLearned()
        {
            // Desde los 7:00 Lina juega arriba, y Axe ocupa su sitio abajo.
            EnemyWatch watch = Laned(420);
            Texts(watch, 420);
            for (int clock = 421; clock <= 560; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", MidLane), At("lina", TopLane), At("axe", BotLane));
            string said = "";
            for (int clock = 561; clock <= 576; clock++)
            {
                Watch(watch, clock, BotLane, 0, At("pudge", MidLane));
                said += Texts(watch, clock);
            }
            Check.Equal("Falta Axe abajo", said);
        }

        public static void NobodyInSight()
        {
            EnemyWatch watch = Laned(200);
            for (int clock = 201; clock <= EnemyWatch.LanesEnd + 10; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", BotLane));
            int start = EnemyWatch.LanesEnd + 10;
            string said = "";
            for (int clock = start + 1; clock <= start + 60; clock++)
            {
                Watch(watch, clock, BotLane, 0);
                said += Texts(watch, clock);
            }
            Check.Equal("Ningún enemigo a la vista", said);
            Check.Equal("Nadie a la vista|1:00", EnemyTexts.Title(watch.Notices(start + 60)[0]) + "|" + EnemyTexts.Value(watch.Notices(start + 60)[0]));
            Check.Equal(0, watch.Notices(start + 60 + 13).Count, "el juego dejo de mandar datos");

            // Tras un corte no se sabe si se les vio mientras tanto.
            Watch(watch, start + 200, BotLane, 0);
            Check.Equal(0, watch.Notices(start + 200).Count);
            Check.Equal(0, new EnemyWatch().Notices(100).Count);
        }

        public static void IllusionsDoNotLookLikeLeaving()
        {
            EnemyWatch watch = Laned(200);
            for (int clock = 201; clock <= 210; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", MidLane), At("pudge", BotLane), At("lina", BotLane));
            Check.Equal(0, watch.Notices(210).Count);
            // Cruzar el bosque o pasar un segundo por el borde tampoco es irse a otro carril.
            for (int clock = 211; clock <= 220; clock++)
                Watch(watch, clock, BotLane, 0, At("pudge", new MapPoint(1299, -2200)), At("lina", BotLane));
            Check.Equal(0, watch.Notices(220).Count);
        }

        public static void DraftStartsOncePerSelection()
        {
            double now = 0;
            MatchSession session = new MatchSession(MatchTimings.CreateDefault(), new GameClock(() => now), () => now);
            int drafts = 0;
            bool another = false;
            session.DraftStarted += a => { drafts++; another = a; };
            Func<string, string, GsiSnapshot> at = (state, match) => GsiSnapshot.Parse("{\"map\":{\"matchid\":\"" + match
                + "\",\"clock_time\":0,\"game_time\":10,\"game_state\":\"DOTA_GAMERULES_STATE_" + state + "\",\"customgamename\":\"\"}}");
            session.Apply(at("HERO_SELECTION", "1"));
            session.Apply(at("HERO_SELECTION", "1"));
            Check.Equal(1, drafts);
            session.Apply(at("STRATEGY_TIME", "1"));
            session.Apply(at("GAME_IN_PROGRESS", "1"));
            Check.Equal(1, drafts);
            session.Apply(at("HERO_SELECTION", "2"));
            Check.Equal(2, drafts);
            Check.Equal(true, another);
            session.Apply(at("WAIT_FOR_PLAYERS_TO_LOAD", "2"));
            session.Apply(at("HERO_SELECTION", "2"));
            Check.Equal(3, drafts, "al volver a entrar se ensena la pagina");
            Check.Equal(false, another, "pero es la misma partida: lo marcado se queda");
        }

        public static void NewHotkeyDoesNotStealKeys()
        {
            string folder = TempFolder();
            try
            {
                string notice;
                AppSettings s = AppSettings.Load(folder, "no-existe", out notice);
                Check.Equal("Alt+T", s.AppKey(AppSettings.MissingKey));
                Check.Equal(MatchupDownload.Service, s.MatchupService);
                Check.Equal(true, s.MyHeroes == null);
                Check.Equal(false, s.WatchEnemies, "tiene riesgo: lo enciende el jugador");
                File.WriteAllText(Path.Combine(folder, "settings.json"), "{\"Keys\":{\"Keys7\":\"Alt+T\"},\"AppKeys\":{\"Card\":\"Alt+N\"}}");
                s = AppSettings.Load(folder, "no-existe", out notice);
                Check.Equal("", s.AppKey(AppSettings.MissingKey), "ya la usaba un objeto");
                Check.Equal("Alt+N", s.AppKey(AppSettings.CardKey));
            }
            finally { Directory.Delete(folder, true); }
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

        // ---- Rachas ----

        private static string Temp()
        {
            string folder = Path.Combine(Path.GetTempPath(), "dhk-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            return folder;
        }

        private static void WriteLobby(string steam, long account, string connect)
        {
            string path = LobbyFile.PathIn(steam, account);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "\"lobby\"\n{\n\t\"version\"\t\t\"1\"\n\t\"timestamp\"\t\t\"1797760000\"\n\t\"connect\"\t\t\"" + connect + "\"\n}\n");
        }

        public static void LobbyFileSaysTheServer()
        {
            string text = "\"lobby\"\n{\n\t\"version\"\t\t\"1\"\n\t\"connect\"\t\t\"=[A:1:123:1]\"\n}";
            Check.Equal(FakePlayers.Server, LobbyFile.Server(text));
            Check.Equal(FakePlayers.Server, LobbyFile.Server(text.Replace("=[", "[")), "sin el signo igual");
            Check.Equal("90071996842377216", LobbyFile.Server(text.Replace("123", "0")), "mismo servidor, cuenta 0");
            foreach (string bad in new[] { null, "", "\"connect\" \"\"", text.Replace("A:1", "U:1"), text.Replace("123:1", "123:1048576"), text.Replace("123", "9999999999"), text.Replace("123:1", "123") })
                Check.Equal(null, LobbyFile.Server(bad), "malo: " + bad);
        }

        public static void LobbyFileOfTheNewestSteam()
        {
            string old = Temp(), good = Temp(), empty = Temp();
            try
            {
                WriteLobby(old, 1003, "=[A:1:7:1]");
                File.SetLastWriteTimeUtc(LobbyFile.PathIn(old, 1003), DateTime.UtcNow.AddDays(-3));
                WriteLobby(good, 1003, "=[A:1:123:1]");
                Check.Equal(FakePlayers.Server, LobbyFile.Find(new[] { empty, old, good }, 1003));
                Check.Equal(FakePlayers.Server, LobbyFile.Find(new[] { good, old }, 1003));
                Check.Equal(null, LobbyFile.Find(new[] { empty, good }, 1004), "otra cuenta");
            }
            finally
            {
                foreach (string folder in new[] { old, good, empty })
                    Directory.Delete(folder, true);
            }
        }

        public static void SteamIsWhereDotaIsToo()
        {
            string steam = Temp();
            try
            {
                string dota = Path.Combine(steam, "steamapps", "common", "dota 2 beta");
                Check.Equal(true, GsiInstaller.SteamFolders(dota).Contains(steam));
                Check.Equal(false, GsiInstaller.SteamFolders(null).Contains(steam));
                GsiInstaller.SteamFolders("x").ToList();
            }
            finally { Directory.Delete(steam, true); }
        }

        public static void GsiSaysWhenPicksAreOver()
        {
            string[] over = { "STRATEGY_TIME", "TEAM_SHOWCASE", "WAIT_FOR_MAP_TO_LOAD", "PRE_GAME", "GAME_IN_PROGRESS" };
            string[] not = { "INIT", "WAIT_FOR_PLAYERS_TO_LOAD", "CUSTOM_GAME_SETUP", "PLAYER_DRAFT", "HERO_SELECTION", "POST_GAME", "DISCONNECT", "ALGO_NUEVO" };
            foreach (string state in over)
                Check.Equal(true, Picks(state, "1").PicksOver, state);
            foreach (string state in not)
                Check.Equal(false, Picks(state, "1").PicksOver, state);
            Check.Equal(FakePlayers.Self, Picks("HERO_SELECTION", "1").Account);
            Check.Equal(0L, GsiSnapshot.Parse("{\"player\":{\"accountid\":\"x\"}}").Account);
        }

        private static GsiSnapshot Picks(string state, string match, long account = FakePlayers.Self, string team = "radiant", string custom = "")
        {
            return GsiSnapshot.Parse("{\"map\":{\"matchid\":\"" + match + "\",\"clock_time\":-60,\"game_time\":200,\"customgamename\":\"" + custom + "\",\"game_state\":\"DOTA_GAMERULES_STATE_" + state
                + "\"},\"player\":{\"accountid\":\"" + account + "\",\"team_name\":\"" + team + "\"}}");
        }

        public static void SteamTellsThePlayersOnlyAfterPicks()
        {
            FakePlayers fake = new FakePlayers { Picking = true };
            string address = "http://x/IDOTA2MatchStats_570/GetRealtimeStats/v1/?key=" + FakePlayers.Key + "&server_steam_id=" + FakePlayers.Server;
            LiveMatch match = LiveMatch.Parse(fake.Reply(address).Body);
            Check.Equal("8600000001", match.MatchId);
            Check.Equal(0, match.Players.Count);
            fake.Picking = false;
            match = LiveMatch.Parse(fake.Reply(address).Body);
            Check.Equal("1001 1002 1003 1004 1005 1006 1007 1008 1009 1010", string.Join(" ", match.Players.Select(p => p.Account)));
            Check.Equal(5, match.Players.Count(p => p.Radiant));
            Check.Equal("Jugador 3", match.Players[2].Name);
            Check.Equal(0, match.Players[2].HeroId);
            Check.Equal(FakePlayers.HeroOf(1003), LiveMatch.Parse(fake.Reply(address).Body).Players[2].HeroId);
            foreach (string bad in new[] { null, "", "<html>", "[]", "{}", "{\"match\":3,\"teams\":{\"a\":1}}", "{\"teams\":[null,7,{\"team_number\":2,\"players\":null}]}" })
                Check.Equal(0, LiveMatch.Parse(bad).Players.Count, "malo: " + bad);
        }

        public static void StreakFromRecentMatches()
        {
            Func<int, bool, bool?, int, string> row = (hour, radiant, radiantWon, lobby) => FakePlayers.Row(9000 + hour, radiant, radiantWon, 1797000000 + hour * 3600, lobby);
            // Desordenadas; la de bots, la de practica y la que no se sabe no cuentan.
            PlayerForm form = PlayerForm.FromRecent("[" + string.Join(",", row(1, true, false, 0), row(5, false, false, 7), row(6, true, false, 4), row(7, true, false, 1),
                row(4, true, true, 7), row(8, true, null, 7), row(2, false, true, 7), row(3, true, true, 0)) + "]");
            Check.Equal(5, form.Recent.Count);
            Check.Equal(3, form.Streak);
            Check.Equal(3, form.Wins);
            Check.Equal(false, form.Longer);
            Check.Equal("3-2", PlayerTexts.Score(form));
            Check.Equal("3 victorias seguidas", PlayerTexts.Streak(form, true));
            Check.Equal<bool?>(true, PlayerTexts.Mood(form));

            form = PlayerForm.FromRecent("[" + string.Join(",", Enumerable.Range(0, 25).Select(i => row(i, true, false, 7))) + "]");
            Check.Equal(-20, form.Streak);
            Check.Equal("20 o más derrotas seguidas", PlayerTexts.Streak(form, true));
            Check.Equal("20+ perdidas", PlayerTexts.Short(form));

            form = PlayerForm.FromRecent("[]");
            Check.Equal(true, form.Empty);
            Check.Equal(0, form.Streak);
            Check.Equal("Sin partidas recientes", PlayerTexts.Streak(form, true));
            foreach (string bad in new[] { null, "", "{\"error\":\"x\"}", "<html>" })
                Check.True(PlayerForm.FromRecent(bad) == null && PlayerForm.ReadHeroes(bad) == null, "malo: " + bad);
            Check.Equal(0, PlayerForm.FromRecent("[null,3,{}]").Recent.Count);
        }

        public static void StreakTextsForOneMatch()
        {
            PlayerForm won = PlayerForm.FromRecent("[" + FakePlayers.Row(1, true, true, 1797000000, 7) + "]"), lost = PlayerForm.FromRecent("[" + FakePlayers.Row(1, true, false, 1797000000, 7) + "]");
            Check.Equal("Ganaste la última / Ganó la última / 1 ganada", PlayerTexts.Streak(won, true) + " / " + PlayerTexts.Streak(won, false) + " / " + PlayerTexts.Short(won));
            Check.Equal("Perdiste la última / Perdió la última / 1 perdida", PlayerTexts.Streak(lost, true) + " / " + PlayerTexts.Streak(lost, false) + " / " + PlayerTexts.Short(lost));
            Check.Equal<bool?>(null, PlayerTexts.Mood(won));
        }

        public static void HeroesOfAPlayer()
        {
            List<HeroForm> heroes = PlayerForm.ReadHeroes("[{\"hero_id\":\"74\",\"games\":10,\"win\":4},{\"hero_id\":14,\"games\":200,\"win\":110},{\"hero_id\":2,\"games\":0,\"win\":0},{\"hero_id\":99999,\"games\":50,\"win\":0}]");
            PlayerForm form = PlayerForm.FromRecent("[]").WithHeroes(heroes);
            Check.Equal(false, form.Empty);
            Check.Equal("Pudge 200 (55 %) · Invoker 10 (40 %)", PlayerTexts.Heroes(form, 0, 3));
            Check.Equal("Con Invoker: 10 partidas, gana el 40 %", PlayerTexts.Heroes(form, 74, 3));
            Check.Equal("Con Axe: primera partida que se le ve", PlayerTexts.Heroes(form, 2, 3));
            Check.Equal("", PlayerTexts.Heroes(PlayerForm.FromRecent("[]"), 74, 3), "aun no se sabe");
        }

        private static MatchRecord Record(string id, string hero, bool? won, DateTime ended, bool turbo = false)
        {
            return new MatchRecord { MatchId = id, Hero = "npc_dota_hero_" + hero, Won = won, Duration = 1800, EndedAt = ended.ToString("o", System.Globalization.CultureInfo.InvariantCulture), Turbo = turbo };
        }

        public static void OwnStreakAddsWhatOpenDotaLacks()
        {
            DateTime last = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(1797000000);
            MatchRecord[] saved =
            {
                Record("9003", "axe", true, last.AddHours(5)), Record("0", "axe", false, last.AddHours(4)), Record("9002", "axe", null, last.AddHours(3)),
                Record("9001", "axe", true, last.AddHours(1)), Record("8000", "pudge", false, last.AddDays(-40))
            };
            PlayerForm local = PlayerForm.Own(null, saved, 0);
            Check.Equal(2, local.Streak, "solo con lo guardado");
            Check.Equal("Axe 2 (100 %) · Pudge 1 (0 %)", PlayerTexts.Heroes(local, 0, 3));

            // OpenDota ya tiene la 9001, y la de hace 40 dias no es nueva.
            PlayerForm known = PlayerForm.FromRecent("[" + FakePlayers.Row(9001, true, true, 1797000000, 7) + "," + FakePlayers.Row(8999, true, false, 1796990000, 7) + "]")
                .WithHeroes(PlayerForm.ReadHeroes("[{\"hero_id\":14,\"games\":200,\"win\":110}]"));
            PlayerForm both = PlayerForm.Own(known, saved, 0);
            Check.Equal(3, both.Recent.Count);
            Check.Equal(2, both.Streak);
            Check.Equal("Pudge 200 (55 %)", PlayerTexts.Heroes(both, 0, 3));
            Check.Equal(true, PlayerForm.Own(null, new MatchRecord[0], 0).Empty);
            // Con el historial oculto en OpenDota valen las guardadas.
            Check.Equal(2, PlayerForm.Own(PlayerForm.FromRecent("[]").WithHeroes(new List<HeroForm>()), saved, 0).Streak);
        }

        public static void OwnStreakKeepsAccountsApart()
        {
            DateTime last = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(1797000000);
            MatchRecord[] saved = { Record("9003", "axe", false, last.AddHours(5)), Record("9002", "axe", false, last.AddHours(4)), Record("9001", "pudge", true, last.AddHours(3)) };
            saved[0].Account = saved[1].Account = 1001;
            PlayerForm known = PlayerForm.FromRecent("[" + FakePlayers.Row(9000, true, true, 1797000000, 7) + "]").WithHeroes(PlayerForm.ReadHeroes("[{\"hero_id\":14,\"games\":5,\"win\":3}]"));
            Check.Equal(1, PlayerForm.Own(known, saved, 1003).Streak, "las de otra cuenta no cuentan, ni las que no dicen de cual son");
            Check.Equal(-2, PlayerForm.Own(known, saved, 1001).Streak);
            Check.Equal(1, PlayerForm.Own(null, saved, 1003).Recent.Count, "sin nada mejor valen las antiguas");
        }

        public static void OwnStreakLeavesOutBotsWithANumber()
        {
            DateTime last = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(1797000000);
            MatchRecord[] saved = { Record("9003", "axe", true, last.AddHours(5)) };
            PlayerForm known = PlayerForm.FromRecent("[" + FakePlayers.Row(9003, true, true, 1797015000, 4) + "," + FakePlayers.Row(9002, true, false, 1797000000, 7) + "]");
            Check.Equal(-1, PlayerForm.Own(known, saved, 0).Streak, "la 9003 era contra bots");
            Check.Equal("", PlayerTexts.Heroes(PlayerForm.Own(known, saved, 0), 2, 3), "sus heroes aun no se saben");
            Check.Equal(0, PlayerForm.Own(known.WithHeroes(new List<HeroForm>()), saved, 0).Heroes.Count);
            // Con 5 de bots y 15 perdidas no se sabe cuando empezo la racha.
            string body = "[" + string.Join(",", Enumerable.Range(0, 20).Select(i => FakePlayers.Row(9000 - i, true, false, 1797000000 - i * 3600, i < 5 ? 1 : 7))) + "]";
            Check.Equal("15 o más derrotas seguidas", PlayerTexts.Streak(PlayerForm.FromRecent(body).WithHeroes(new List<HeroForm>()), true));
        }

        public static void SavedStreakByModeAndHero()
        {
            string folder = Temp();
            try
            {
                string notice;
                MatchHistory history = new MatchHistory(folder, out notice);
                DateTime day = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
                Check.Equal(0, history.Streak(false, null));
                history.Add(Record("1", "pudge", true, day));
                history.Add(Record("2", "axe", false, day.AddHours(1)));
                history.Add(Record("3", "axe", false, day.AddHours(2)));
                history.Add(Record("4", "axe", true, day.AddHours(3), true));
                Check.Equal(-2, history.Streak(false, null));
                Check.Equal(1, history.Streak(true, null));
                Check.Equal(1, history.Streak(false, "npc_dota_hero_pudge"));
                // Otra cuenta en el mismo PC: ni en la racha ni en la media.
                MatchRecord other = Record("5", "axe", true, day.AddHours(4)), mine = Record("6", "axe", false, day.AddHours(5));
                other.Account = 2000;
                mine.Account = 1003;
                history.Add(mine);
                history.Add(other);
                Check.Equal(-3, history.Streak(false, null, 1003));
                Check.Equal(1, history.Streak(false, null, 2000));
                Check.Equal(4, history.Average(false, null, null, 1003).Count);
                Check.Equal(3, history.Usual(mine).Count);
            }
            finally { Directory.Delete(folder, true); }
        }

        /// <summary>Una busqueda con reloj inventado. Deja en "seen" cada cosa que fue diciendo.</summary>
        private static RosterSearch Look(FakePlayers fake, List<Roster> seen, Func<string> server = null, Func<double, bool> also = null, string key = FakePlayers.Key)
        {
            double now = 0;
            Func<double, bool> wait = seconds => { now += seconds; return also == null || also(now); };
            RosterSearch search = new RosterSearch("8600000001", FakePlayers.Self, server ?? (() => FakePlayers.Server),
                s => "http://x/IDOTA2MatchStats_570/GetRealtimeStats/v1/?key=" + key + "&server_steam_id=" + s, new PlayerSource("http://y/api/", fake.Reply, wait), fake.Reply, () => now, wait);
            search.Run(seen.Add);
            return search;
        }

        public static void RosterFillsInSteps()
        {
            FakePlayers fake = new FakePlayers { NotReady = 3, WithoutHeroes = 2 };
            List<Roster> seen = new List<Roster>();
            Check.Equal(null, Look(fake, seen).Problem);
            Check.Equal(10, seen[0].Players.Count);
            Check.True(seen[0].Players.All(p => p.Form == null && !p.Failed), "lo primero son los nombres");
            Roster last = seen.Last();
            Check.Equal(true, last.Radiant);
            Check.Equal("1001 1002 1003 1004 1005", string.Join(" ", last.Side(true).Select(p => p.Player.Account)));
            Check.Equal("1003", string.Join(" ", last.Players.Where(p => p.Self).Select(p => p.Player.Account)));
            foreach (ScoutedPlayer p in last.Players)
            {
                Check.Equal(p.Player.Account == FakePlayers.Hidden, p.Form.Empty, "oculto " + p.Player.Account);
                Check.Equal(p.Form.Empty ? 0 : FakePlayers.StreakOf(p.Player.Account), p.Form.Streak, "racha " + p.Player.Account);
                Check.Equal(FakePlayers.HeroOf(p.Player.Account), p.Player.HeroId, "heroe " + p.Player.Account);
            }
            Check.True(last.WinRate(true) > 30 && last.WinRate(false) < 70, "porcentajes");
            Check.Equal(20, fake.Asked.Count(a => a.Contains("players/")), "dos preguntas por jugador");
            Check.True(!ReferenceEquals(seen[0].Players[0], last.Players[0]) && seen[0].Players[0].Form == null, "lo ya contado no cambia");
        }

        public static void RosterOfThePreviousMatchIsNotShown()
        {
            FakePlayers fake = new FakePlayers { MatchId = "8500000000" };
            List<Roster> seen = new List<Roster>();
            RosterSearch search = Look(fake, seen, null, now => { if (now > 30) fake.MatchId = "8600000001"; return true; });
            Check.Equal(null, search.Problem);
            Check.True(seen.All(r => r.MatchId == "8600000001"), "es de otra partida");
            Check.True(seen.Count > 0, "al final sale la buena");

            fake = new FakePlayers { MatchId = "8500000000" };
            seen.Clear();
            Check.Equal("Steam no dice quién juega esta partida", Look(fake, seen).Problem);
            Check.Equal(0, seen.Count);
            Check.True(fake.Asked.Count < 90, "no insiste sin fin: " + fake.Asked.Count);
        }

        public static void RosterProblemsAreExplained()
        {
            List<Roster> seen = new List<Roster>();
            FakePlayers fake = new FakePlayers();
            Check.Equal("Steam no acepta tu clave", Look(fake, seen, null, null, "mala").Problem);
            Check.Equal(1, fake.Asked.Count, "una clave mala no se repite");
            Check.Equal("Dota no ha apuntado en qué servidor juegas", Look(new FakePlayers(), seen, () => null).Problem);
            Check.Equal("Steam no responde bien (HTTP 400)", Look(new FakePlayers { NotReady = 1000 }, seen).Problem);
            Check.Equal(0, seen.Count);

            fake = new FakePlayers { Down = new WebReply { Status = 500 } };
            Check.Equal("OpenDota no responde bien (HTTP 500)", Look(fake, seen).Problem);
            Check.True(seen.Last().Players.All(p => p.Failed), "todos sin datos");
            Check.Equal(9, fake.Asked.Count(a => a.Contains("players/")), "tres intentos con tres jugadores");
            fake = new FakePlayers { Down = new WebReply { Status = 429, Body = "{\"error\":\"daily api limit exceeded\"}" } };
            Check.Equal("OpenDota no deja hacer más consultas hoy", Look(fake, seen).Problem);
            Check.Equal(1, fake.Asked.Count(a => a.Contains("players/")));
            fake = new FakePlayers { Down = new WebReply { Status = 200, Body = "<html>" } };
            Check.Equal("OpenDota no responde bien (HTTP 200)", Look(fake, seen).Problem);
        }

        public static void RosterSearchCanBeCancelled()
        {
            FakePlayers fake = new FakePlayers { NotReady = 1000 };
            List<Roster> seen = new List<Roster>();
            Check.Equal(null, Look(fake, seen, null, now => now < 10).Problem);
            Check.True(fake.Asked.Count <= 5, "sigue preguntando");
            // Y tambien cuando todo contesta bien.
            fake = new FakePlayers();
            Look(fake, seen, null, now => fake.Asked.Count(a => a.Contains("players/")) < 3);
            Check.Equal(3, fake.Asked.Count(a => a.Contains("players/")));
        }

        /// <summary>El hilo de la ventana, para las pruebas: hace lo que le mandan cuando se le dice.</summary>
        private sealed class Queue : SynchronizationContext
        {
            private readonly Queue<Action> _work = new Queue<Action>();

            public override void Post(SendOrPostCallback d, object state)
            {
                lock (_work) _work.Enqueue(() => d(state));
            }

            public void RunUntil(Func<bool> done, string what)
            {
                for (int i = 0; i < 1000; i++)
                {
                    Action next = null;
                    lock (_work)
                        if (_work.Count > 0)
                            next = _work.Dequeue();
                    if (next != null)
                        next();
                    else if (done())
                        return;
                    else
                        Thread.Sleep(10);
                }
                throw new Exception("No llego: " + what);
            }
        }

        private static void WithScout(Action<PlayerScout, AppSettings, FakePlayers, Queue> test, string key = FakePlayers.Key)
        {
            string folder = Temp();
            try
            {
                WriteLobby(folder, FakePlayers.Self, "=[A:1:123:1]");
                string notice;
                AppSettings settings = AppSettings.Load(folder, "", out notice);
                Check.Equal(false, settings.Streaks, "apagado de fabrica");
                settings.Streaks = true;
                settings.WriteSteamKey(key);
                Queue ui = new Queue();
                FakePlayers fake = new FakePlayers { WithoutHeroes = 0 };
                using (PlayerScout scout = new PlayerScout(settings, ui, () => new[] { folder }, fake.Reply))
                    test(scout, settings, fake, ui);
            }
            finally { Directory.Delete(folder, true); }
        }

        public static void NobodyElseIsLookedUpDuringPicks()
        {
            WithScout((scout, settings, fake, ui) =>
            {
                // Aunque Steam los diera, durante la seleccion no se pregunta mas que por uno mismo.
                foreach (string state in new[] { "WAIT_FOR_PLAYERS_TO_LOAD", "HERO_SELECTION", "HERO_SELECTION" })
                    scout.Follow(Picks(state, "8600000001"));
                ui.RunUntil(() => scout.Own != null, "la racha propia");
                scout.Follow(Picks("HERO_SELECTION", "8600000001"));
                Thread.Sleep(50);
                Check.Equal("api/players/1003/recentMatches api/players/1003/heroes?significant=0", string.Join(" ", fake.Asked));
                Check.Equal(FakePlayers.StreakOf(1003), scout.Own.Streak);
                Check.True(scout.Roster == null && !scout.Busy, "aun no hay jugadores");
                Check.Equal(1003L, settings.AccountId);

                scout.Follow(Picks("STRATEGY_TIME", "8600000001"));
                Check.Equal(true, scout.Busy);
                ui.RunUntil(() => !scout.Busy, "los de la partida");
                Check.Equal(null, scout.Problem);
                Check.Equal(10, scout.Roster.Players.Count);
                int asked = fake.Asked.Count;
                foreach (string state in new[] { "PRE_GAME", "GAME_IN_PROGRESS", "POST_GAME" })
                    scout.Follow(Picks(state, "8600000001"));
                Check.True(scout.Roster != null && !scout.Busy && fake.Asked.Count == asked, "una busqueda por partida, y al acabar siguen a la vista");

                scout.Follow(Picks("HERO_SELECTION", "8600000002"));
                Check.True(scout.Roster == null, "los de antes no se ven en la seleccion siguiente");
            });
        }

        public static void StreaksAreNotForBotsSpectatorsOrArcade()
        {
            WithScout((scout, settings, fake, ui) =>
            {
                settings.AccountId = FakePlayers.Self;
                scout.Follow(Picks("GAME_IN_PROGRESS", "0"));
                scout.Follow(Picks("GAME_IN_PROGRESS", "8600000001", FakePlayers.Self, "spectator"));
                scout.Follow(Picks("GAME_IN_PROGRESS", "8600000001", FakePlayers.Self, "radiant", "overthrow"));
                scout.Follow(Picks("GAME_IN_PROGRESS", "8600000001", 0));
                scout.Follow(null);
                Check.Equal(false, scout.Busy);
                Check.Equal(0, fake.Asked.Count);
            });
        }

        public static void StreaksOffAskNothingAndForget()
        {
            WithScout((scout, settings, fake, ui) =>
            {
                scout.Follow(Picks("PRE_GAME", "8600000001"));
                ui.RunUntil(() => !scout.Busy && scout.Own != null, "todo");
                settings.Streaks = false;
                scout.Stop();
                int asked = fake.Asked.Count;
                Check.True(scout.Roster == null && scout.Own == null, "se olvida");
                scout.Follow(Picks("PRE_GAME", "8600000003"));
                scout.RefreshOwn();
                Thread.Sleep(50);
                Check.Equal(asked, fake.Asked.Count);
            });
        }

        public static void StreaksWithoutAKeySaySo()
        {
            WithScout((scout, settings, fake, ui) =>
            {
                scout.Follow(Picks("PRE_GAME", "8600000001"));
                Check.Equal("Falta la clave de Steam", scout.Problem);
                ui.RunUntil(() => scout.Own != null, "la racha propia no necesita clave");
                settings.WriteSteamKey(FakePlayers.Key);
                scout.Retry();
                scout.Follow(Picks("PRE_GAME", "8600000001"));
                ui.RunUntil(() => !scout.Busy, "con clave ya sale");
                Check.Equal(10, scout.Roster.Players.Count);
            }, "");
        }

        public static void LeavingAMatchStopsTheSearch()
        {
            WithScout((scout, settings, fake, ui) =>
            {
                fake.NotReady = 1000;
                scout.Follow(Picks("PRE_GAME", "8600000001"));
                Check.Equal(true, scout.Busy);
                scout.Follow(Picks("POST_GAME", "8600000001"));
                Check.Equal(false, scout.Busy);
                fake.NotReady = 0;
                scout.Follow(Picks("PRE_GAME", "8600000004"));
                fake.MatchId = "8600000004";
                ui.RunUntil(() => scout.Roster != null, "la siguiente");
                Check.Equal("8600000004", scout.Roster.MatchId);
            });
        }

        public static void ComingBackToTheMatchSearchesAgain()
        {
            WithScout((scout, settings, fake, ui) =>
            {
                fake.NotReady = 1000;
                scout.Follow(Picks("PRE_GAME", "8600000001"));
                Check.Equal(true, scout.Busy);
                scout.Follow(GsiSnapshot.Parse("{\"provider\":{\"appid\":570},\"player\":{\"accountid\":\"1003\"}}"));
                Check.Equal(false, scout.Busy, "en el menu");
                fake.NotReady = 0;
                scout.Follow(Picks("PRE_GAME", "8600000001"));
                ui.RunUntil(() => !scout.Busy, "al volver");
                Check.Equal(10, scout.Roster.Players.Count);
                int asked = fake.Asked.Count;
                scout.Follow(GsiSnapshot.Parse("{\"provider\":{\"appid\":570}}"));
                scout.Follow(Picks("PRE_GAME", "8600000001"));
                Check.True(!scout.Busy && fake.Asked.Count == asked, "lo que ya se encontro no se busca dos veces");
            });
        }

        public static void AccountIsLearnedWithStreaksOff()
        {
            WithScout((scout, settings, fake, ui) =>
            {
                settings.Streaks = false;
                scout.Follow(Picks("PRE_GAME", "8600000001"));
                Check.Equal(FakePlayers.Self, settings.AccountId);
                Check.Equal(0, fake.Asked.Count);
                settings.Streaks = true;
                scout.RefreshOwn();
                ui.RunUntil(() => scout.Own != null, "al encenderlo ya sale");
            });
        }

        public static void StreakCardLeavesRoomForTheTimers()
        {
            System.Drawing.Rectangle screen = new System.Drawing.Rectangle(0, 0, 1920, 1080);
            Func<double, double, float, string> place = (x, y, zoom) =>
            {
                int left = 19, most = 648;
                CardRenderer.Avoid(screen, x, y, zoom, 108, ref left, ref most);
                return left + " " + most;
            };
            AppSettings s = new AppSettings();
            int rows = OverlayRenderer.Measure(5, 1).Height;
            Check.Equal("19 " + ((int)(s.OverlayY * 1080) - rows - 8 - 108), place(s.OverlayX, s.OverlayY, 1), "de fabrica acaba encima de las filas");
            Check.True(place(s.OverlayX, s.OverlayY, 1.5f).StartsWith(((int)(s.OverlayX * 1920) + OverlayRenderer.Measure(5, 1.5f).Width + 12) + " "), "en grande se pone al lado");
            Check.Equal("19 648", place(0.8, 0.72, 1), "el aviso esta al otro lado");
            Check.Equal("19 648", place(0, 0.99, 1), "el aviso esta mas abajo");
        }

        public static void SteamKeyIsCheckedAndNeverWritten()
        {
            WithScout((scout, settings, fake, ui) =>
            {
                Check.Equal(FakePlayers.Key, settings.ReadSteamKey());
                settings.Save();
                Check.Equal(false, File.ReadAllText(settings.FilePath).Contains(FakePlayers.Key), "la clave esta sin cifrar");
                string notice;
                Check.Equal(FakePlayers.Key, AppSettings.Load(Path.GetDirectoryName(settings.FilePath), "", out notice).ReadSteamKey());
                string answer = null;
                bool bad = false;
                scout.CheckKey(FakePlayers.Key, (rejected, text) => { bad = rejected; answer = text; });
                ui.RunUntil(() => answer != null, "la prueba");
                Check.Equal("False La clave funciona", bad + " " + answer);
                answer = null;
                scout.CheckKey("ffffffffffffffffffffffffffffffff", (rejected, text) => { bad = rejected; answer = text; });
                ui.RunUntil(() => answer != null, "la prueba mala");
                Check.Equal("True Steam no acepta esa clave", bad + " " + answer);
                settings.SteamKey = "no es base64";
                Check.Equal("", settings.ReadSteamKey());
                settings.SteamKey = Convert.ToBase64String(new byte[64]);
                Check.Equal("", settings.ReadSteamKey());
                settings.WriteSteamKey("");
                Check.Equal("", settings.SteamKey);
            });
        }

        public static void WebAnswersWithoutTheAddress()
        {
            WebReply reply = Web.Get("http://localhost:1/x?key=" + FakePlayers.Key, 2);
            Check.Equal(0, reply.Status);
            Check.Equal(false, reply.Body.Contains(FakePlayers.Key));
        }

        public static void StreakCardsFitOnScreen()
        {
            List<Roster> seen = new List<Roster>();
            Look(new FakePlayers(), seen);
            Card card = Card.Players(seen.Last(), "Alt+P");
            Check.Equal(12, card.Lines.Count);
            Check.True(card.Lines[0].Label == "TU EQUIPO" && card.Lines[6].Label == "RIVALES", "titulos");
            Check.Equal("Tú", card.Lines[3].Label);
            Check.Equal("5 ganadas", card.Lines[4].Note);
            Check.Equal("oculto", card.Lines[8].Note);
            Check.True(card.Footer.EndsWith("Alt+P la quita."), card.Footer);
            foreach (float scale in new[] { 0.6f, 1f, 2f })
                using (System.Drawing.Bitmap image = CardRenderer.Render(card, scale, 648))
                    Check.True(image.Height <= 649, "alto " + image.Height + " a " + scale);
            Check.True(Card.Players(seen[0], "").Lines.All(l => l.Value == null || l.Note == "buscando..."), "mientras se busca");

            Card own = Card.Own(seen.Last().Players[2].Form, "Alt+P");
            Check.Equal("4 derrotas seguidas", own.Title);
            Check.Equal(6, own.Lines.Count);
            Check.True(Card.Own(PlayerForm.Own(null, new MatchRecord[0], 0), "").Body.Length > 0, "sin datos");
        }
    }
}
