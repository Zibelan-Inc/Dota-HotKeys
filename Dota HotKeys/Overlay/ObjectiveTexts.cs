using System.Collections.Generic;
using Dota_HotKeys.Class;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Como se le cuenta al jugador cada estado y cada aviso.</summary>
    public static class ObjectiveTexts
    {
        public static string Name(string id, MatchTimings timings)
        {
            if (id == MatchTracker.Roshan)
                return "Roshan";
            if (id == MatchTracker.Tormentor)
                return "Tormentor";
            if (id == EnemyTracker.Glyph)
                return Txt.Get("Glifo enemigo", "Enemy glyph");
            if (id == EnemyTracker.Buyback)
                return Txt.Get("Buyback enemigo", "Enemy buyback");
            if (id == OwnWatch.Buyback)
                return Txt.Get("Tu buyback", "Your buyback");
            if (id == OwnWatch.Teleport)
                return Txt.Get("Sin TP", "No TP scroll");
            ScheduledObjective o = timings.Find(id);
            if (o == null)
                return id;
            string name = Txt.Get(o.NameEs, o.NameEn);
            return string.IsNullOrWhiteSpace(name) ? id : name;
        }

        /// <summary>Lo que va a la derecha de la fila.</summary>
        public static string Value(ObjectiveStatus s)
        {
            if (s.Id == OwnWatch.Buyback && s.Phase == ObjectivePhase.Up)
                return Txt.Get("Listo", "Ready");
            if (s.Id == OwnWatch.Buyback && s.Phase == ObjectivePhase.Maybe)
                return s.Count.ToString("N0");
            if (s.Id == OwnWatch.Teleport)
                return s.Stash ? "" : GameClock.Format(s.Count);
            if (s.Phase == ObjectivePhase.Up)
                return Txt.Get("Vivo", "Alive");
            if (s.Phase == ObjectivePhase.Unknown)
                return "?";
            if (s.Phase == ObjectivePhase.Now)
                return Txt.Get("¡Ya!", "Now!");
            return s.SecondsLeft.HasValue ? GameClock.Format(s.SecondsLeft.Value) : "";
        }

        /// <summary>Letra pequena de la fila; puede ir vacia.</summary>
        public static string Detail(ObjectiveStatus s, MatchTimings timings)
        {
            ScheduledObjective o = timings.Find(s.Id);
            if (o != null)
                return Txt.Get(o.NoteEs, o.NoteEn) ?? "";
            if (s.Id == EnemyTracker.Glyph)
                return Charges(s);
            if (s.Id == EnemyTracker.Buyback)
                return Txt.Get(s.Count + " sin buyback", s.Count + " without buyback");
            if (s.Id == OwnWatch.Buyback)
                return s.Phase == ObjectivePhase.Up ? "" : s.Phase == ObjectivePhase.Maybe ? Txt.Get("oro que te falta", "gold missing") : Txt.Get("vuelve en", "back in");
            if (s.Id == OwnWatch.Teleport)
                return s.Stash ? Txt.Get("lo tienes en el alijo", "it is in your stash") : Txt.Get("desde hace", "for");
            string text = "";
            if (s.Phase == ObjectivePhase.Unknown)
                text = Txt.Get("pudo morir antes", "may have died before");
            else if (s.Phase == ObjectivePhase.Maybe)
                text = Txt.Get("puede estar vivo", "may be alive");
            else if (s.AegisLeft.HasValue)
                text = Txt.Get("Égida ", "Aegis ") + GameClock.Format(s.AegisLeft.Value);
            if (s.Top.HasValue)
            {
                string side = s.Top.Value ? Txt.Get("arriba", "top") : Txt.Get("abajo", "bottom");
                text = text.Length == 0 ? side : text + " · " + side;
            }
            return text;
        }

        private static string Charges(ObjectiveStatus s)
        {
            if (s.Count == 0)
                return Txt.Get("sin cargas", "no charges");
            string count = s.Count == 1 ? Txt.Get("1 carga", "1 charge") : Txt.Get(s.Count + " cargas", s.Count + " charges");
            return s.AtMost ? Txt.Get("como mucho ", "at most ") + count : Txt.Get("le queda ", "has ") + count;
        }

        /// <summary>
        /// Las frases que hay que decir. Lo que sale a la vez va junto: "Runa de poder
        /// y catapulta en 30 segundos", en vez de dos frases en cola.
        /// </summary>
        public static List<string> Alerts(IList<ObjectiveAlert> alerts, MatchTimings timings)
        {
            List<string> texts = new List<string>();
            HashSet<int> joined = new HashSet<int>();
            foreach (ObjectiveAlert a in alerts)
            {
                if (!CanJoin(a))
                {
                    texts.Add(Alert(a, timings));
                    continue;
                }
                if (!joined.Add(a.SecondsLeft))
                    continue;
                List<string> names = new List<string>();
                foreach (ObjectiveAlert b in alerts)
                {
                    if (CanJoin(b) && b.SecondsLeft == a.SecondsLeft)
                        names.Add(Name(b.Id, timings));
                }
                texts.Add(Spawning(Join(names), a.SecondsLeft));
            }
            return texts;
        }

        /// <summary>Roshan y el stack llevan su propia frase.</summary>
        private static bool CanJoin(ObjectiveAlert a)
        {
            return a.Kind == AlertKind.Soon && a.Id != MatchTracker.Roshan && a.Id != MatchTracker.Stack;
        }

        private static string Join(List<string> names)
        {
            string text = names[0];
            for (int i = 1; i < names.Count; i++)
            {
                // Dentro de la frase va en minuscula, salvo el Tormentor, que es un nombre.
                string name = names[i] == "Tormentor" ? names[i] : char.ToLower(names[i][0]) + names[i].Substring(1);
                text += (i == names.Count - 1 ? Txt.Get(" y ", " and ") : ", ") + name;
            }
            return text;
        }

        private static string Spawning(string name, int seconds)
        {
            return Txt.Get(name + " en " + seconds + " segundos", name + " in " + seconds + " seconds");
        }

        private static string Alert(ObjectiveAlert a, MatchTimings timings)
        {
            switch (a.Kind)
            {
                case AlertKind.RoshanMaybe: return Txt.Get("Roshan puede estar vivo", "Roshan may be alive");
                case AlertKind.RoshanUp: return Txt.Get("Roshan está vivo", "Roshan is alive");
                case AlertKind.AegisEnding:
                    return Txt.Get("La Égida caduca en " + a.SecondsLeft + " segundos", "Aegis expires in " + a.SecondsLeft + " seconds");
                case AlertKind.GlyphOut: return Txt.Get("El enemigo se quedó sin glifo", "Enemy is out of glyph");
                case AlertKind.GlyphBack: return Txt.Get("El enemigo ya tiene glifo", "Enemy glyph is back");
                case AlertKind.NoBuybackGold: return Txt.Get("Te quedaste sin oro para el buyback", "You no longer have gold for buyback");
                case AlertKind.NoTeleport: return Txt.Get("No llevas TP", "You have no TP scroll");
                case AlertKind.TeleportInStash: return Txt.Get("Tu TP está en el alijo", "Your TP scroll is in the stash");
                case AlertKind.BuybackBack: return Txt.Get("Un enemigo recupera el buyback", "An enemy has buyback again");
                default:
                    if (a.Id == MatchTracker.Stack)
                        return Txt.Get("Prepara el stack", "Get ready to stack");
                    if (a.Id == MatchTracker.Roshan)
                        return Txt.Get("Roshan puede salir en " + a.SecondsLeft + " segundos", "Roshan may spawn in " + a.SecondsLeft + " seconds");
                    return Spawning(Name(a.Id, timings), a.SecondsLeft);
            }
        }
    }
}
