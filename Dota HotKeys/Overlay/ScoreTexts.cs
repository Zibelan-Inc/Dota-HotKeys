using System.Drawing;
using Dota_HotKeys.Class;
using Dota_HotKeys.Score;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Overlay
{
    /// <summary>Como se cuenta la nota de una partida.</summary>
    public static class ScoreTexts
    {
        public static Color ColorOf(int score)
        {
            return score >= 60 ? Color.FromArgb(68, 200, 186) : score <= 40 ? Color.FromArgb(255, 128, 104) : Color.FromArgb(255, 193, 64);
        }

        /// <summary>Lo que hizo bien.</summary>
        public static string Good(ScorePart p)
        {
            switch (p.Id)
            {
                case MatchScore.Gold: return Txt.Get("Ganaste mucho oro", "You earned a lot of gold");
                case MatchScore.Xp: return Txt.Get("Subiste rápido de nivel", "You levelled up fast");
                case MatchScore.LastHits: return Txt.Get("Farmeaste sin parar", "You farmed non-stop");
                case MatchScore.LastHitsAt10: return Txt.Get("Buena fase de carriles", "Good laning phase");
                case MatchScore.Deaths: return Txt.Get("Moriste poco", "You died little");
                case MatchScore.Fights: return Txt.Get("Estuviste en las peleas", "You were there in the fights");
                default: return p.Id;
            }
        }

        /// <summary>Que hacer distinto la proxima vez.</summary>
        public static string Improve(ScorePart p, bool support)
        {
            switch (p.Id)
            {
                case MatchScore.Gold: return support
                    ? Txt.Get("Coge las oleadas que nadie coge", "Take the waves nobody is taking")
                    : Txt.Get("Entre pelea y pelea, limpia oleadas", "Clear waves between fights");
                case MatchScore.Xp: return Txt.Get("Quédate cerca de las oleadas", "Stay close to creep waves");
                case MatchScore.LastHits: return Txt.Get("Pasa de un campamento a otro", "Chain camps without stopping");
                case MatchScore.LastHitsAt10: return Txt.Get("Practica el último golpe", "Practise last hitting");
                case MatchScore.Deaths: return Txt.Get("Muere menos: vuelve antes", "Die less: back off sooner");
                case MatchScore.Fights: return Txt.Get("Ve más con tu equipo", "Join your team more often");
                case MatchScore.Unspent: return Txt.Get("Gasta el oro antes de pelear", "Spend your gold before fighting");
                default: return p.Id;
            }
        }

        /// <summary>"612 de oro por minuto; lo normal, 540".</summary>
        public static string Numbers(ScorePart p)
        {
            string format = p.Id == MatchScore.LastHits || p.Id == MatchScore.Deaths ? "0.0" : "0";
            string value = p.Value.ToString(format), usual = Txt.Get("; lo normal, ", "; usual is ") + p.Usual.ToString(format);
            switch (p.Id)
            {
                case MatchScore.Gold: return value + Txt.Get(" de oro por minuto", " gold per minute") + usual;
                case MatchScore.Xp: return value + Txt.Get(" de experiencia por minuto", " experience per minute") + usual;
                case MatchScore.LastHits: return value + Txt.Get(" last hits por minuto", " last hits per minute") + usual;
                case MatchScore.LastHitsAt10: return value + Txt.Get(" last hits al 10:00", " last hits at 10:00") + usual;
                case MatchScore.Deaths: return value + Txt.Get(" muertes cada 10 minutos", " deaths every 10 minutes") + usual;
                case MatchScore.Fights: return Txt.Get("Estuviste en el ", "You were in ") + value + " %" + usual + " %";
                case MatchScore.Unspent: return p.Value == 1
                    ? Txt.Get("Una muerte con más de " + DeathNote.MuchGold + " de oro sin gastar", "One death with over " + DeathNote.MuchGold + " unspent gold")
                    : Txt.Get(value + " muertes con más de " + DeathNote.MuchGold + " de oro sin gastar", value + " deaths with over " + DeathNote.MuchGold + " unspent gold");
                default: return value;
            }
        }
    }
}
