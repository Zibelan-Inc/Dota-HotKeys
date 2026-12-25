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
            ScheduledObjective o = timings.Find(id);
            if (o == null)
                return id;
            return Txt.Get(o.NameEs, o.NameEn) ?? id;
        }

        /// <summary>Lo que va a la derecha de la fila.</summary>
        public static string Value(ObjectiveStatus s)
        {
            if (s.Phase == ObjectivePhase.Up)
                return Txt.Get("Vivo", "Alive");
            if (s.Phase == ObjectivePhase.Unknown)
                return "?";
            return s.SecondsLeft.HasValue ? GameClock.Format(s.SecondsLeft.Value) : "";
        }

        /// <summary>Letra pequena de la fila; puede ir vacia.</summary>
        public static string Detail(ObjectiveStatus s)
        {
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

        public static string Alert(ObjectiveAlert a, MatchTimings timings)
        {
            switch (a.Kind)
            {
                case AlertKind.RoshanMaybe: return Txt.Get("Roshan puede estar vivo", "Roshan may be alive");
                case AlertKind.RoshanUp: return Txt.Get("Roshan está vivo", "Roshan is alive");
                case AlertKind.AegisEnding:
                    return Txt.Get("La Égida caduca en " + a.SecondsLeft + " segundos", "Aegis expires in " + a.SecondsLeft + " seconds");
                default:
                    string name = Name(a.Id, timings);
                    if (a.Id == MatchTracker.Roshan)
                        return Txt.Get("Roshan puede salir en " + a.SecondsLeft + " segundos", "Roshan may spawn in " + a.SecondsLeft + " seconds");
                    return Txt.Get(name + " en " + a.SecondsLeft + " segundos", name + " in " + a.SecondsLeft + " seconds");
            }
        }
    }
}
