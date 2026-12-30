using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Text;
using Dota_HotKeys.Class;
using Dota_HotKeys.Items;
using Dota_HotKeys.Players;
using Dota_HotKeys.Score;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Overlay
{
    /// <summary>
    /// Una linea de la tarjeta: "Oro por minuto   612   media 540". Sin valor, es el titulo
    /// de las que van debajo.
    /// </summary>
    public sealed class CardLine
    {
        public string Label;
        public string Value;
        public string Note;
        /// <summary>Texto pequeno debajo, a todo lo ancho; null si no hay.</summary>
        public string Under;
        /// <summary>El objeto cuyo icono va delante; null si no lleva.</summary>
        public string Item;
        /// <summary>Mejor (true) o peor (false) que la media; null si no se compara.</summary>
        public bool? Better;
    }

    /// <summary>Tarjeta con texto que se ensena un rato encima del juego.</summary>
    public sealed class Card
    {
        public string Title;
        public string Subtitle;
        public Color Accent = Color.FromArgb(100, 88, 255);
        /// <summary>Texto libre; puede ser largo.</summary>
        public string Body;
        public List<CardLine> Lines = new List<CardLine>();
        public string Footer;

        /// <summary>Dos tarjetas con la misma huella se pintan igual.</summary>
        public string Fingerprint
        {
            get
            {
                StringBuilder s = new StringBuilder();
                s.Append(Title).Append('\n').Append(Subtitle).Append('\n').Append(Body).Append('\n').Append(Footer);
                foreach (CardLine line in Lines)
                    s.Append('\n').Append(line.Label).Append('|').Append(line.Value).Append('|').Append(line.Note).Append('|').Append(line.Under);
                return s.ToString();
            }
        }

        /// <param name="guide">Las compras de ese heroe, para ensenar con que se empieza; null si no.</param>
        public static Card Notes(HeroInfo hero, string notes, string key, ItemGuide guide = null)
        {
            bool start = guide != null && guide.Start.Count > 0;
            Card card = new Card
            {
                Title = hero.Name,
                Body = string.IsNullOrWhiteSpace(notes)
                    ? start ? null : Txt.Get("Sin notas todavía. Escríbelas en la página del héroe.", "No notes yet. Write them on the hero page.")
                    : notes.Trim(),
                Footer = CloseHint(key)
            };
            if (start)
                card.AddStart(guide);
            return card;
        }

        private void AddStart(ItemGuide guide)
        {
            Lines.Add(new CardLine { Label = Txt.Get("COMPRA INICIAL", "STARTING ITEMS") });
            foreach (IGrouping<string, GameItem> same in guide.Start.GroupBy(i => i.Key))
                Lines.Add(new CardLine { Item = same.Key, Label = ItemTexts.Several(same.ToList()), Value = "", Note = same.Sum(i => i.Cost).ToString() });
        }

        private const int MostSteps = 6, MostAnswers = 4;

        /// <summary>Lo que conviene comprar con ese heroe y contra esos rivales.</summary>
        /// <param name="done">Lo que ya se tiene.</param>
        /// <param name="begun">La partida ya empezo: la compra inicial sobra.</param>
        /// <param name="note">Lo que se esta haciendo si aun no hay plan.</param>
        public static Card Items(HeroInfo hero, ItemGuide guide, ICollection<string> done, bool begun, string note, string key)
        {
            Card card = new Card { Title = Txt.Get("Objetos · ", "Items · ") + hero.Name, Subtitle = ItemTexts.Source(guide), Footer = CloseHint(key) };
            if (guide.Build == null)
            {
                card.Body = note;
                return card;
            }
            if (!begun && guide.Start.Count > 0)
                card.AddStart(guide);
            card.Lines.Add(new CardLine { Label = guide.Steps.Count == 0 ? Txt.Get("YA TIENES TODO LO HABITUAL", "YOU HAVE ALL THE USUAL ITEMS") : Txt.Get("LO SIGUIENTE", "NEXT") });
            foreach (PlanStep step in guide.Steps.Take(MostSteps))
                card.Lines.Add(new CardLine { Item = step.Item.Key, Label = step.Item.Name, Value = "", Note = ItemTexts.When(step, guide), Better = step.Against == null ? (bool?)null : true });
            List<Answer> answers = guide.Against(done, MostAnswers);
            if (answers.Count > 0)
                card.Lines.Add(new CardLine { Label = Txt.Get("CONTRA TUS RIVALES", "AGAINST YOUR ENEMIES") });
            foreach (Answer answer in answers)
                card.Lines.Add(new CardLine { Item = answer.Item.Key, Label = answer.Item.Name, Value = "", Note = answer.Item.Cost.ToString("N0"), Under = ItemTexts.Why(answer) });
            return card;
        }

        /// <param name="average">Media de las partidas anteriores del mismo modo, o null.</param>
        public static Card Summary(MatchRecord r, MatchAverages average, string key)
        {
            HeroInfo hero = HeroCatalog.Find(r.Hero);
            string name = hero == null ? "" : " · " + hero.Name, played = hero == null ? r.Hero : hero.Name;
            string result = r.Won == null ? Txt.Get("Fin de la partida", "Match over")
                : r.Won.Value ? Txt.Get("Victoria", "Victory") : Txt.Get("Derrota", "Defeat");
            Card card = new Card
            {
                Title = result + name,
                Subtitle = GameClock.Format(r.Duration) + (r.Turbo ? " · Turbo" : "") + " · " + r.Kills + "/" + r.Deaths + "/" + r.Assists,
                Accent = r.Won == null ? Color.FromArgb(100, 88, 255) : r.Won.Value ? Color.FromArgb(42, 171, 160) : Color.FromArgb(225, 74, 62)
            };
            if (r.Score.HasValue)
                card.Lines.Add(new CardLine
                {
                    Label = Txt.Get("Tu nota", "Your score") + (r.Role == null ? "" : " · " + r.Role),
                    Value = r.Score + " / 100",
                    Note = average == null || average.Score == null ? "" : Txt.Get("media ", "avg ") + average.Score.Value.ToString("0"),
                    Better = average == null || average.Score == null || average.Score.Value.ToString("0") == r.Score.ToString() ? (bool?)null : r.Score > average.Score
                });
            card.Add(Txt.Get("Oro por minuto", "Gold per minute"), r.GoldPerMinute, average == null ? (double?)null : average.GoldPerMinute, "0");
            card.Add(Txt.Get("Last hits por minuto", "Last hits per minute"), r.LastHitsPerMinute(), average == null ? (double?)null : average.LastHitsPerMinute, "0.0");
            if (r.LastHitsAt10.HasValue)
                card.Add(Txt.Get("Last hits al 10:00", "Last hits at 10:00"), r.LastHitsAt10.Value, average == null ? null : average.LastHitsAt10, "0");
            card.Add(Txt.Get("Experiencia por minuto", "Experience per minute"), r.XpPerMinute, average == null ? (double?)null : average.XpPerMinute, "0");
            if (r.KillParticipation().HasValue)
                card.Add(Txt.Get("Muertes en las que estuviste", "Kill participation"), r.KillParticipation().Value * 100,
                    average == null ? null : average.KillParticipation * 100, "0", " %");
            card.Add(Txt.Get("Muertes tuyas", "Your deaths"), r.Deaths, average == null ? (double?)null : average.Deaths, "0.#", lessIsBetter: true);
            card.AddScore(r);
            card.AddDeaths(r);
            card.Footer = (r.Practice()
                ? Txt.Get("Partida de práctica o con bots: no cuenta para tu media.", "Practice or bot match: it does not count for your average.")
                : average == null
                ? r.Turbo
                    ? Txt.Get("Primera partida de Turbo guardada: la próxima se compara con esta.", "First Turbo match saved: the next one is compared with it.")
                    : Txt.Get("Primera partida normal guardada: la próxima se compara con esta.", "First regular match saved: the next one is compared with it.")
                : average.Hero != null
                    ? Txt.Get("Comparado con tus últimas " + average.Count + " partidas con " + played + ".", "Compared with your last " + average.Count + " matches as " + played + ".")
                : average.Count == 1
                    ? Txt.Get("Comparado con tu partida anterior.", "Compared with your previous match.")
                    : Txt.Get("Comparado con tus últimas " + average.Count + " partidas, con cualquier héroe.", "Compared with your last " + average.Count + " matches, on any hero."))
                + (string.IsNullOrEmpty(key) ? "" : " " + CloseHint(key));
            return card;
        }

        /// <summary>En la tarjeta, dos de cada; en MATCHES salen todas.</summary>
        private const int MostNotes = 2;

        private void AddScore(MatchRecord r)
        {
            List<ScorePart> good = MatchScore.Good(r), improve = MatchScore.Improve(r);
            if (good.Count > 0)
                Lines.Add(new CardLine { Label = Txt.Get("LO QUE HICISTE BIEN", "WHAT YOU DID WELL") });
            foreach (ScorePart p in good.Take(MostNotes))
                Lines.Add(new CardLine { Label = ScoreTexts.Good(p), Value = "", Note = "", Under = ScoreTexts.Numbers(p) });
            if (improve.Count > 0)
                Lines.Add(new CardLine { Label = Txt.Get("LO QUE PUEDES MEJORAR", "WHAT YOU CAN IMPROVE") });
            foreach (ScorePart p in improve.Take(MostNotes))
                Lines.Add(new CardLine { Label = ScoreTexts.Improve(p, r.Role == "Support"), Value = "", Note = "", Under = ScoreTexts.Numbers(p) });
        }

        /// <summary>Las muertes que caben: si hay mas, las que costaron mas oro.</summary>
        private const int MostDeaths = 5;

        private void AddDeaths(MatchRecord r)
        {
            if (r.DeathLog == null || r.DeathLog.Count == 0)
                return;
            List<DeathNote> shown = r.DeathLog.OrderByDescending(d => d.Unspent()).Take(MostDeaths).OrderBy(d => d.At).ToList();
            Lines.Add(new CardLine
            {
                Label = shown.Count == r.Deaths
                    ? Txt.Get("Dónde moriste y el oro sin gastar", "Where you died and unspent gold")
                    : r.DeathLog.Count > shown.Count
                    ? Txt.Get(shown.Count + " de tus " + r.Deaths + " muertes; más, en PARTIDAS", shown.Count + " of your " + r.Deaths + " deaths; more in MATCHES")
                    : Txt.Get(shown.Count + " de tus " + r.Deaths + " muertes; el resto no se vio", shown.Count + " of your " + r.Deaths + " deaths; the rest were not seen")
            });
            foreach (DeathNote d in shown)
                Lines.Add(new CardLine
                {
                    Label = DeathTexts.Where(d, r.Team != "dire"),
                    Value = "",
                    Note = DeathTexts.Gold(d) + Txt.Get(" de oro", " gold"),
                    Better = DeathTexts.Wasted(d) ? false : (bool?)null
                });
        }

        /// <summary>Las rachas de los diez de la partida.</summary>
        public static Card Players(Roster roster, string key)
        {
            Card card = new Card
            {
                Title = Txt.Get("Rachas de la partida", "Match streaks"),
                Subtitle = WinRates(roster),
                Footer = (Txt.Get("Ganadas y perdidas de sus últimas " + PlayerForm.Sample + ", según OpenDota. ", "Won and lost of their last " + PlayerForm.Sample + ", from OpenDota. ") + CloseHint(key)).Trim()
            };
            foreach (bool own in new[] { true, false })
            {
                card.Lines.Add(new CardLine { Label = own ? Txt.Get("TU EQUIPO", "YOUR TEAM") : Txt.Get("RIVALES", "ENEMIES") });
                foreach (ScoutedPlayer p in roster.Side(own))
                    card.Lines.Add(PlayerLine(p));
            }
            return card;
        }

        private static string WinRates(Roster roster)
        {
            double? own = roster.WinRate(true), enemy = roster.WinRate(false);
            return own == null || enemy == null ? "" : Txt.Get("Tu equipo gana el " + own.Value.ToString("0") + " %; el rival, el " + enemy.Value.ToString("0") + " %",
                "Your team wins " + own.Value.ToString("0") + " %, the enemy " + enemy.Value.ToString("0") + " %");
        }

        private static CardLine PlayerLine(ScoutedPlayer p)
        {
            CardLine line = new CardLine { Label = p.Self ? Txt.Get("Tú", "You") : p.Player.Name, Value = "", Under = "" };
            if (p.Failed)
                line.Note = Txt.Get("sin datos", "no data");
            else if (p.Form == null)
                line.Note = Txt.Get("buscando...", "searching...");
            else if (p.Form.Empty)
                line.Note = Txt.Get("oculto", "hidden");
            else
            {
                line.Value = PlayerTexts.Score(p.Form);
                line.Note = PlayerTexts.Short(p.Form);
                line.Better = PlayerTexts.Mood(p.Form);
                line.Under = PlayerTexts.Heroes(p.Form, p.Player.HeroId, 2);
            }
            return line;
        }

        /// <summary>La racha del propio jugador y los heroes que mas juega.</summary>
        public static Card Own(PlayerForm form, string key)
        {
            Card card = new Card { Title = Txt.Get("Tu racha", "Your streak"), Footer = CloseHint(key) };
            if (form.Empty)
            {
                card.Body = Txt.Get("Todavía no hay partidas tuyas guardadas.", "None of your matches are saved yet.");
                return card;
            }
            card.Title = PlayerTexts.Streak(form, true);
            card.Subtitle = form.Recent.Count == 0 ? "" : Txt.Get("Últimas " + form.Recent.Count + ": ", "Last " + form.Recent.Count + ": ") + PlayerTexts.Score(form);
            List<HeroForm> played = form.Heroes == null ? new List<HeroForm>() : form.Heroes.Where(h => HeroCatalog.FindId(h.HeroId) != null).Take(5).ToList();
            if (played.Count > 0)
                card.Lines.Add(new CardLine { Label = Txt.Get("LOS QUE MÁS JUEGAS", "YOUR MOST PLAYED") });
            foreach (HeroForm h in played)
                card.Lines.Add(new CardLine { Label = HeroCatalog.FindId(h.HeroId).Name, Value = PlayerTexts.Percent(h), Note = PlayerTexts.Games(h.Games) });
            return card;
        }

        private void Add(string label, double value, double? average, string format, string unit = "", bool lessIsBetter = false)
        {
            // Se compara lo que se lee: 6,04 y 6,01 son el mismo 6,0.
            string mine = value.ToString(format), usual = average.HasValue ? average.Value.ToString(format) : null;
            Lines.Add(new CardLine
            {
                Label = label,
                Value = mine + unit,
                Note = usual == null ? "" : Txt.Get("media ", "avg ") + usual + unit,
                Better = usual == null || usual == mine ? (bool?)null : value > average.Value != lessIsBetter
            });
        }

        private static string CloseHint(string key)
        {
            return string.IsNullOrEmpty(key) ? "" : Txt.Get(key + " la quita.", key + " hides it.");
        }
    }

    /// <summary>Pinta la tarjeta en una imagen transparente.</summary>
    public static class CardRenderer
    {
        private const float Width = 330, Padding = 16, LineHeight = 25, UnderHeight = 15, IconWidth = 28, IconHeight = 20.4f;
        private static readonly Color Good = Color.FromArgb(68, 200, 186), Bad = Color.FromArgb(255, 128, 104);

        private static float HeightOf(CardLine line)
        {
            return line.Under == null ? LineHeight : LineHeight + UnderHeight;
        }

        /// <summary>
        /// Hace sitio al aviso de los tiempos, que esta en la misma columna y crece hacia arriba:
        /// la tarjeta acaba antes o, si asi quedaria muy pequena, se pone a su derecha.
        /// </summary>
        /// <param name="x">Donde esta el aviso, de 0 a 1: su lado izquierdo y su borde de abajo.</param>
        /// <param name="left">Donde va la tarjeta.</param>
        /// <param name="most">Lo alta que puede ser.</param>
        public static void Avoid(Rectangle area, double x, double y, float zoom, int top, ref int left, ref int most)
        {
            // Cinco filas: las tres fijas, la del objeto y una de paso.
            Size rows = OverlayRenderer.Measure(5, zoom);
            int rowsLeft = Math.Min(area.Right - rows.Width, area.Left + (int)(x * area.Width)), bottom = area.Top + (int)(y * area.Height), gap = (int)(8 * zoom);
            bool sameColumn = rowsLeft < left + Width * zoom && rowsLeft + rows.Width > left;
            if (!sameColumn || bottom <= top || bottom - rows.Height >= top + most)
                return;
            int room = bottom - rows.Height - gap - top;
            // Diez jugadores piden unos 570 de alto.
            if (room >= 440 * zoom)
                most = Math.Min(most, room);
            else
                left = rowsLeft + rows.Width + gap;
        }

        /// <param name="maxHeight">En pixeles: un texto mas largo se corta con puntos suspensivos, y si no caben las lineas se encoge todo.</param>
        /// <param name="pictures">De donde salen los iconos de los objetos; null para no ponerlos.</param>
        public static Bitmap Render(Card card, float scale, int maxHeight, Func<string, Image> pictures = null)
        {
            using (Font title = new Font("Segoe UI", 17f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font body = new Font("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font value = new Font("Segoe UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font small = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat wrap = new StringFormat { Trimming = StringTrimming.EllipsisWord })
            using (StringFormat single = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center })
            using (StringFormat right = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                float inner = Width - 2 * Padding;
                bool hasSubtitle = !string.IsNullOrEmpty(card.Subtitle);
                float head = 12 + 24 + (hasSubtitle ? 20 : 0) + 8;
                float footer = 0, text = 0, lines = card.Lines.Sum(l => HeightOf(l));
                using (Bitmap probe = new Bitmap(1, 1))
                using (Graphics g = Graphics.FromImage(probe))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    if (!string.IsNullOrEmpty(card.Footer))
                        footer = 8 + (float)Math.Ceiling(g.MeasureString(card.Footer, small, (int)inner, wrap).Height);
                    if (!string.IsNullOrEmpty(card.Body))
                    {
                        float room = maxHeight / scale - head - footer - lines - 12;
                        float line = body.GetHeight(g);
                        // Lineas enteras: media linea se veria cortada.
                        room = Math.Max(line, (float)Math.Floor(room / line) * line);
                        text = Math.Min(room, (float)Math.Ceiling(g.MeasureString(card.Body, body, (int)inner, wrap).Height));
                    }
                }
                float height = head + text + lines + footer + 12;
                if (card.Lines.Count > 0)
                    scale = Math.Min(scale, maxHeight / height);

                Bitmap bitmap = new Bitmap((int)Math.Ceiling(Width * scale), (int)Math.Ceiling(height * scale), PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bitmap))
                using (GraphicsPath box = OverlayRenderer.Rounded(new RectangleF(0, 0, Width, height), 8))
                using (SolidBrush back = new SolidBrush(OverlayRenderer.Back))
                using (SolidBrush accent = new SolidBrush(card.Accent))
                using (SolidBrush white = new SolidBrush(Color.White))
                using (SolidBrush muted = new SolidBrush(OverlayRenderer.Muted))
                using (SolidBrush good = new SolidBrush(Good))
                using (SolidBrush bad = new SolidBrush(Bad))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.ScaleTransform(scale, scale);
                    g.FillPath(back, box);
                    Region previous = g.Clip;
                    g.SetClip(box, CombineMode.Intersect);
                    g.FillRectangle(accent, 0, 0, Width, 4);
                    g.Clip = previous;

                    float y = 12;
                    g.DrawString(card.Title, title, white, new RectangleF(Padding, y, inner, 24), single);
                    y += 24;
                    if (hasSubtitle)
                    {
                        g.DrawString(card.Subtitle, body, muted, new RectangleF(Padding, y, inner, 20), single);
                        y += 20;
                    }
                    y += 8;
                    if (text > 0)
                    {
                        g.DrawString(card.Body, body, white, new RectangleF(Padding, y, inner, text + 1), wrap);
                        y += text;
                    }
                    foreach (CardLine line in card.Lines)
                    {
                        if (line.Value == null)
                        {
                            g.DrawString(line.Label, small, muted, new RectangleF(Padding, y + 4, inner, LineHeight - 4), single);
                            y += LineHeight;
                            continue;
                        }
                        Image icon = line.Item == null || pictures == null ? null : pictures(line.Item);
                        float indent = icon == null ? 0 : IconWidth + 8;
                        if (icon != null)
                            OverlayRenderer.DrawItem(g, icon, new RectangleF(Padding, y + (HeightOf(line) - IconHeight) / 2, IconWidth, IconHeight));
                        // Sin nada a la derecha, todo el ancho es suyo.
                        float room = line.Value.Length > 0 ? 190 : string.IsNullOrEmpty(line.Note) ? inner : inner - g.MeasureString(line.Note, small).Width - 4;
                        g.DrawString(line.Label, body, white, new RectangleF(Padding + indent, y, room - indent, LineHeight), single);
                        g.DrawString(line.Value, value, white, new RectangleF(Padding, y, 230, LineHeight), right);
                        g.DrawString(line.Note, small, line.Better == null ? muted : line.Better.Value ? good : bad, new RectangleF(Padding, y, inner, LineHeight), right);
                        if (line.Under != null)
                            g.DrawString(line.Under, small, muted, new RectangleF(Padding + indent, y + LineHeight - 4, inner - indent, UnderHeight + 2), single);
                        y += HeightOf(line);
                    }
                    if (footer > 0)
                        g.DrawString(card.Footer, small, muted, new RectangleF(Padding, y + 8, inner, footer), wrap);
                }
                return bitmap;
            }
        }
    }
}
