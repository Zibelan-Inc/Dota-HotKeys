using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Players;

namespace Dota_HotKeys.frm
{
    /// <summary>Lo que comparten los dos dibujos de esta pestana.</summary>
    internal static class FormPainter
    {
        public static readonly Color Won = Color.FromArgb(68, 200, 186), Lost = Color.FromArgb(255, 110, 96);
        private const int Side = 9, Step = 11;

        /// <summary>Un cuadro por partida, la mas nueva a la izquierda.</summary>
        public static void Squares(Graphics g, PlayerForm form, int x, int y)
        {
            using (SolidBrush won = new SolidBrush(Won))
            using (SolidBrush lost = new SolidBrush(Lost))
            {
                for (int i = 0; i < form.Recent.Count; i++)
                    g.FillRectangle(form.Recent[i].Won ? won : lost, x + i * Step, y, Side, Side);
            }
        }

        public static Color Tint(PlayerForm form)
        {
            bool? mood = PlayerTexts.Mood(form);
            return mood == null ? Color.White : mood.Value ? Won : Lost;
        }
    }

    /// <summary>La racha del propio jugador.</summary>
    internal sealed class OwnFormView : Control
    {
        /// <summary>Hueco a la izquierda: la letra grande empieza un poco antes que lo demas.</summary>
        public const int Inset = 6;
        private PlayerForm _form;

        public OwnFormView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void Show(PlayerForm form)
        {
            _form = form;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Ui.Back);
            if (_form == null)
                return;
            using (Font big = new Font("Segoe UI", 18f, FontStyle.Bold))
            using (Font text = new Font("Segoe UI", 9f))
            using (SolidBrush muted = new SolidBrush(Ui.Muted))
            using (StringFormat line = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            {
                if (_form.Empty)
                {
                    g.DrawString(Txt.Get("Todavía no hay partidas tuyas. Enciende las rachas aquí al lado, o juega con el programa abierto y Dota conectado (pestaña TIEMPOS).",
                        "None of your matches yet. Turn streaks on next to this, or play with the program open and Dota connected (TIMERS tab)."), text, muted, new RectangleF(Inset, 8, Width - Inset, 60));
                    return;
                }
                using (SolidBrush tint = new SolidBrush(FormPainter.Tint(_form)))
                    g.DrawString(PlayerTexts.Streak(_form, true), big, tint, new RectangleF(1, 0, Width, 36), line);
                if (_form.Recent.Count > 0)
                {
                    FormPainter.Squares(g, _form, Inset, 46);
                    g.DrawString(PlayerTexts.Score(_form) + Txt.Get(" en las últimas ", " in the last ") + _form.Recent.Count, text, Brushes.White,
                        new RectangleF(Inset + PlayerForm.Sample * 11 + 6, 40, 240, 20), line);
                }
                // Los que quepan enteros.
                for (int most = 4; most > 0; most--)
                {
                    string heroes = PlayerTexts.Heroes(_form, 0, most);
                    if (heroes.Length == 0)
                        break;
                    heroes = Txt.Get("Los que más juegas: ", "Your most played: ") + heroes;
                    if (most > 1 && g.MeasureString(heroes, text).Width > Width - Inset)
                        continue;
                    g.DrawString(heroes, text, muted, new RectangleF(Inset - 2, 64, Width - Inset, 20), line);
                    break;
                }
            }
        }
    }

    /// <summary>Los cinco de un equipo.</summary>
    internal sealed class TeamView : Control
    {
        public const int RowHeight = 62;
        private readonly HeroPictures _pictures;
        private List<ScoutedPlayer> _players = new List<ScoutedPlayer>();
        private string _message = "";

        public TeamView(HeroPictures pictures)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            _pictures = pictures;
            _pictures.Changed += Invalidate;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _pictures.Changed -= Invalidate;
            base.Dispose(disposing);
        }

        /// <param name="message">Lo que se dice si no hay jugadores.</param>
        public void Show(List<ScoutedPlayer> players, string message)
        {
            _players = players;
            _message = message;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Ui.Back);
            using (Font small = new Font("Segoe UI", 8.25f))
            using (Font text = new Font("Segoe UI", 9f))
            using (Font bold = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (SolidBrush muted = new SolidBrush(Ui.Muted))
            using (SolidBrush stripe = new SolidBrush(Color.FromArgb(37, 39, 42)))
            using (SolidBrush blank = new SolidBrush(Ui.Field))
            using (StringFormat line = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            using (StringFormat right = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Far })
            {
                if (_players.Count == 0)
                {
                    g.DrawString(_message, text, muted, new RectangleF(0, 4, Width, Height));
                    return;
                }
                for (int i = 0; i < _players.Count; i++)
                {
                    ScoutedPlayer p = _players[i];
                    int y = i * RowHeight;
                    if (i % 2 == 0)
                        g.FillRectangle(stripe, 0, y, Width, RowHeight);
                    HeroInfo hero = HeroCatalog.FindId(p.Player.HeroId);
                    Rectangle picture = new Rectangle(8, y + 7, 36, 48);
                    if (hero == null)
                        g.FillRectangle(blank, picture);
                    else
                        HeroPainter.Draw(g, hero, _pictures.Get(hero), picture);
                    const int x = 52;
                    int width = Width - x - 10;
                    g.DrawString(p.Player.Name + (p.Self ? Txt.Get(" (tú)", " (you)") : ""), bold, Brushes.White, new RectangleF(x, y + 5, width - 170, 18), line);
                    string state = p.Failed ? Txt.Get("Sin datos", "No data") : p.Form == null ? Txt.Get("Buscando...", "Searching...") : p.Form.Empty ? PlayerTexts.Hidden : null;
                    if (state != null)
                    {
                        g.DrawString(state, text, muted, new RectangleF(x, y + 5, width, 18), right);
                        continue;
                    }
                    using (SolidBrush tint = new SolidBrush(FormPainter.Tint(p.Form)))
                        g.DrawString(PlayerTexts.Streak(p.Form, p.Self), text, tint, new RectangleF(x, y + 5, width, 18), right);
                    FormPainter.Squares(g, p.Form, x + 3, y + 27);
                    g.DrawString(PlayerTexts.Score(p.Form), small, Brushes.White, new RectangleF(x + PlayerForm.Sample * 11 + 6, y + 23, 60, 17), line);
                    g.DrawString(PlayerTexts.Heroes(p.Form, p.Player.HeroId, 3), small, muted, new RectangleF(x, y + 40, width, 17), line);
                }
            }
        }
    }
}
