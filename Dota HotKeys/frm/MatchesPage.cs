using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Dota_HotKeys.Overlay;
using Dota_HotKeys.Score;
using Dota_HotKeys.Timers;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>Pestana MATCHES: las partidas guardadas y las medias.</summary>
    public sealed class MatchesPage : UserControl
    {
        private readonly AppCore _core = AppCore.Current;
        private readonly List<Label> _values = new List<Label>();
        private readonly Label _sample;
        private readonly Guna2Button _mode;
        private readonly MatchList _list;
        private readonly ScoreList _score;
        private readonly DeathList _deaths;
        private bool _turbo;

        // Con una partida elegida, la lista deja sitio debajo para su nota y sus muertes.
        private const int FullList = 408, ShortList = 26 + 38 * 6;

        public MatchesPage()
        {
            BackColor = Ui.Back;
            Size = new Size(1044, 547);
            // Se empieza por el modo de la ultima partida.
            _turbo = _core.History.Records.Count > 0 && _core.History.Records[0].Turbo;

            Ui.Heading(this, Txt.Get("TUS PARTIDAS", "YOUR MATCHES"), 40, 24);
            _sample = Ui.Label(this, "", 160, 24, 8.25f, Ui.Muted, false);
            _mode = Ui.Button(this, "", 894, 16, 110, () => { _turbo = !_turbo; RefreshAll(); });
            Ui.Option(this, Txt.Get("Mostrar el resumen al acabar", "Show the summary at the end"), 640, 20, _core.Settings.SummaryAtEnd, on =>
            {
                _core.Settings.SummaryAtEnd = on;
                _core.SaveSettings();
            });

            string[] names =
            {
                Txt.Get("Victorias", "Wins"), Txt.Get("Oro por minuto", "Gold per minute"), Txt.Get("Last hits por minuto", "Last hits per minute"),
                Txt.Get("Last hits al 10:00", "Last hits at 10:00"), Txt.Get("Experiencia por minuto", "XP per minute"), Txt.Get("Participación en muertes", "Kill participation")
            };
            for (int i = 0; i < names.Length; i++)
            {
                _values.Add(Ui.Label(this, "", 36 + i * 162, 52, 18f, Color.White, true));
                Ui.Label(this, names[i], 40 + i * 162, 86, 8.25f, Ui.Muted, false);
            }
            _list = new MatchList(_core.Pictures) { Location = new Point(40, 122), Size = new Size(964, FullList) };
            _list.SelectionChanged += RefreshChosen;
            Controls.Add(_list);
            _score = new ScoreList { Location = new Point(40, 122 + ShortList + 10), Size = new Size(536, FullList - ShortList - 10), Visible = false };
            Controls.Add(_score);
            _deaths = new DeathList { Location = new Point(592, 122 + ShortList + 10), Size = new Size(412, FullList - ShortList - 10), Visible = false };
            Controls.Add(_deaths);

            _core.MatchSaved += RefreshAll;
            _core.Pictures.Changed += _list.Invalidate;
            RefreshAll();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _core.MatchSaved -= RefreshAll;
                _core.Pictures.Changed -= _list.Invalidate;
            }
            base.Dispose(disposing);
        }

        private void RefreshAll()
        {
            _mode.Text = _turbo ? "Turbo" : Txt.Get("Normales", "Normal");
            _list.Show(_core.History.Records.Where(r => r.Turbo == _turbo).ToList());
            RefreshChosen();
        }

        private void RefreshChosen()
        {
            MatchRecord chosen = _list.Selected;
            _list.Height = chosen == null ? FullList : ShortList;
            _score.Visible = _deaths.Visible = chosen != null;
            _score.Show(chosen);
            _deaths.Show(chosen);

            long account = chosen == null || chosen.Account <= 0 ? _core.Settings.AccountId : chosen.Account;
            MatchAverages a = _core.History.Average(_turbo, null, chosen == null ? null : chosen.Hero, account);
            HeroInfo hero = chosen == null ? null : HeroCatalog.Find(chosen.Hero);
            string with = chosen == null ? "" : Txt.Get(" con ", " as ") + (hero == null ? chosen.Hero : hero.Name);
            _sample.Text = a == null ? "" : (a.Count == 1 ? Txt.Get("1 partida", "1 match")
                : Txt.Get("Media de las últimas " + a.Count, "Average of the last " + a.Count)) + with + (a.Score == null ? "" : Txt.Get(", nota ", ", score ") + a.Score.Value.ToString("0")) + Streak(_core.History.Streak(_turbo, chosen == null ? null : chosen.Hero, account))
                + (chosen == null ? Txt.Get(". Pulsa una para ver su nota y sus muertes.", ". Click one to see its score and deaths.") : "");
            _values[0].Text = a == null || a.Decided == 0 ? "-" : (100.0 * a.Wins / a.Decided).ToString("0") + " %";
            _values[1].Text = a == null ? "-" : a.GoldPerMinute.ToString("0");
            _values[2].Text = a == null ? "-" : a.LastHitsPerMinute.ToString("0.0");
            _values[3].Text = a == null || a.LastHitsAt10 == null ? "-" : a.LastHitsAt10.Value.ToString("0");
            _values[4].Text = a == null ? "-" : a.XpPerMinute.ToString("0");
            _values[5].Text = a == null || a.KillParticipation == null ? "-" : (100 * a.KillParticipation.Value).ToString("0") + " %";
        }

        /// <summary>Una sola no es una racha.</summary>
        private static string Streak(int n)
        {
            if (n > 1)
                return Txt.Get(". Llevas " + n + " victorias seguidas", ". " + n + " wins in a row");
            return n < -1 ? Txt.Get(". Llevas " + -n + " derrotas seguidas", ". " + -n + " losses in a row") : "";
        }
    }

    /// <summary>Tabla de partidas; se mueve con la rueda del raton.</summary>
    internal sealed class MatchList : Control
    {
        private const int RowHeight = 38, HeadHeight = 26;
        private static readonly int[] ColumnAt = { 0, 48, 204, 288, 338, 416, 510, 588, 664, 742, 846 };

        private readonly HeroPictures _pictures;
        private List<MatchRecord> _records = new List<MatchRecord>();
        private int _first;

        /// <summary>La que eligio el jugador, o null.</summary>
        public MatchRecord Selected { get; private set; }
        public event Action SelectionChanged;

        public MatchList(HeroPictures pictures)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            _pictures = pictures;
        }

        private int VisibleRows { get { return (Height - HeadHeight) / RowHeight; } }

        public void Show(List<MatchRecord> records)
        {
            _records = records;
            _first = 0;
            Selected = null;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int row = (e.Y - HeadHeight) / RowHeight;
            if (e.Y < HeadHeight || row >= VisibleRows || _first + row >= _records.Count)
                return;
            int index = _first + row;
            Selected = _records[index] == Selected ? null : _records[index];
            Action changed = SelectionChanged;
            if (changed != null)
                changed();
            // Al encogerse la lista, la elegida podia quedar debajo del borde.
            if (Selected != null)
                _first = Math.Max(_first, index - VisibleRows + 1);
            _first = Math.Max(0, Math.Min(_first, _records.Count - VisibleRows));
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            // La rueda va al control que tiene el foco. Con otra ventana delante, cogerlo la taparia.
            if (Form.ActiveForm != null && Form.ActiveForm == FindForm())
                Focus();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int last = Math.Max(0, _records.Count - VisibleRows);
            _first = Math.Max(0, Math.Min(last, _first - Math.Sign(e.Delta) * 3));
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
            using (SolidBrush good = new SolidBrush(Ui.Good))
            using (SolidBrush bad = new SolidBrush(Color.FromArgb(255, 110, 96)))
            using (SolidBrush stripe = new SolidBrush(Color.FromArgb(37, 39, 42)))
            using (SolidBrush chosen = new SolidBrush(Color.FromArgb(58, 54, 112)))
            using (SolidBrush bar = new SolidBrush(Color.FromArgb(70, 74, 78)))
            using (StringFormat middle = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            {
                if (_records.Count == 0)
                {
                    g.DrawString(Txt.Get("Todavía no hay partidas de este modo. Juega una con Dota conectado (pestaña TIEMPOS) y aparecerá aquí al acabar.",
                                         "No matches in this mode yet. Play one with Dota connected (TIMERS tab) and it will show up here when it ends."), text, muted, 0, 10);
                    return;
                }
                string[] heads = { "", Txt.Get("Héroe", "Hero"), Txt.Get("Resultado", "Result"), Txt.Get("Nota", "Score"), Txt.Get("Duración", "Length"), "K / D / A",
                    Txt.Get("Oro/min", "Gold/min"), "XP/min", "LH/min", "LH 10:00", Txt.Get("Fecha", "Date") };
                for (int i = 0; i < heads.Length; i++)
                    g.DrawString(heads[i], small, muted, new RectangleF(ColumnAt[i], 0, 120, HeadHeight), middle);

                for (int row = 0; row < VisibleRows && _first + row < _records.Count; row++)
                {
                    MatchRecord r = _records[_first + row];
                    int y = HeadHeight + row * RowHeight;
                    if (r == Selected)
                        g.FillRectangle(chosen, 0, y, Width - 12, RowHeight);
                    else if (row % 2 == 0)
                        g.FillRectangle(stripe, 0, y, Width - 12, RowHeight);
                    HeroInfo hero = HeroCatalog.Find(r.Hero);
                    if (hero != null)
                        HeroPainter.Draw(g, hero, _pictures.Get(hero), new Rectangle(8, y + 2, 26, 34));
                    string[] cells =
                    {
                        "", hero == null ? r.Hero : hero.Name,
                        r.Won == null ? "-" : r.Won.Value ? Txt.Get("Victoria", "Won") : Txt.Get("Derrota", "Lost"),
                        r.Score.HasValue ? r.Score.Value.ToString() : "-", GameClock.Format(r.Duration), r.Kills + " / " + r.Deaths + " / " + r.Assists,
                        r.GoldPerMinute.ToString(), r.XpPerMinute.ToString(), r.LastHitsPerMinute().ToString("0.0"),
                        r.LastHitsAt10.HasValue ? r.LastHitsAt10.Value.ToString() : "-", Day(r.EndedAt)
                    };
                    for (int i = 1; i < cells.Length; i++)
                    {
                        float width = (i + 1 < ColumnAt.Length ? ColumnAt[i + 1] : Width - 12) - ColumnAt[i] - 4;
                        using (SolidBrush mark = new SolidBrush(i == 3 && r.Score.HasValue ? ScoreTexts.ColorOf(r.Score.Value) : Color.White))
                            g.DrawString(cells[i], i == 1 || i == 3 ? bold : text, i == 2 && r.Won.HasValue ? (r.Won.Value ? good : bad) : i == 10 ? muted : mark,
                                new RectangleF(ColumnAt[i], y, width, RowHeight), middle);
                    }
                }

                if (_records.Count > VisibleRows)
                {
                    float track = Height - HeadHeight, size = Math.Max(24, track * VisibleRows / _records.Count);
                    g.FillRectangle(bar, Width - 6, HeadHeight + (track - size) * _first / (_records.Count - VisibleRows), 4, size);
                }
            }
        }

        private static string Day(string utc)
        {
            DateTime day;
            if (!DateTime.TryParse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out day))
                return "";
            return day.ToLocalTime().ToString("dd/MM HH:mm");
        }
    }

    /// <summary>La nota de la partida elegida: lo que se hizo bien y lo que se puede mejorar.</summary>
    internal sealed class ScoreList : Control
    {
        private const int HeadHeight = 24, RowHeight = 38;
        private MatchRecord _match;

        public ScoreList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void Show(MatchRecord match)
        {
            _match = match;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Ui.Back);
            if (_match == null)
                return;
            using (Font head = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (Font text = new Font("Segoe UI", 9f))
            using (Font small = new Font("Segoe UI", 8.25f))
            using (Font big = new Font("Segoe UI", 30f, FontStyle.Bold))
            using (SolidBrush accent = new SolidBrush(Ui.Accent))
            using (SolidBrush muted = new SolidBrush(Ui.Muted))
            using (StringFormat left = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            using (StringFormat center = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Center })
            {
                g.DrawString(Txt.Get("NOTA", "SCORE"), head, accent, new RectangleF(0, 0, 80, HeadHeight), left);
                if (_match.Score == null)
                {
                    g.DrawString(_match.Practice() ? Txt.Get("Las partidas de práctica o con bots no llevan nota.", "Practice and bot matches get no score.")
                        : _match.Duration < 600 ? Txt.Get("Fue demasiado corta para ponerle nota.", "It was too short to score.")
                        : Txt.Get("Se guardó antes de la versión 2.7, que es la que pone la nota.", "It was saved before version 2.7, the first one to give a score."),
                        text, muted, new RectangleF(0, HeadHeight, Width, 24), left);
                    return;
                }
                using (SolidBrush color = new SolidBrush(ScoreTexts.ColorOf(_match.Score.Value)))
                    g.DrawString(_match.Score.Value.ToString(), big, color, new RectangleF(0, HeadHeight, 76, 52), center);
                g.DrawString(_match.Role ?? "", small, muted, new RectangleF(0, HeadHeight + 52, 76, 18), center);
                const int x = 86;
                int width = (Width - x) / 2;
                Column(g, Txt.Get("LO QUE HICISTE BIEN", "WHAT YOU DID WELL"), MatchScore.Good(_match), p => ScoreTexts.Good(p), x, width, head, text, small, accent, muted, left);
                Column(g, Txt.Get("LO QUE PUEDES MEJORAR", "WHAT YOU CAN IMPROVE"), MatchScore.Improve(_match), p => ScoreTexts.Improve(p, _match.Role == "Support"), x + width, width, head, text, small, accent, muted, left);
            }
        }

        private static void Column(Graphics g, string title, List<ScorePart> parts, Func<ScorePart, string> say, int x, int width,
            Font head, Font text, Font small, Brush accent, Brush muted, StringFormat left)
        {
            g.DrawString(title, head, accent, new RectangleF(x, 0, width, HeadHeight), left);
            if (parts.Count == 0)
                g.DrawString(Txt.Get("Nada que destacar.", "Nothing stands out."), text, muted, new RectangleF(x, HeadHeight, width, 20), left);
            for (int i = 0; i < parts.Count; i++)
            {
                int y = HeadHeight + i * RowHeight;
                g.DrawString(say(parts[i]), text, Brushes.White, new RectangleF(x, y, width - 6, 19), left);
                g.DrawString(ScoreTexts.Numbers(parts[i]), small, muted, new RectangleF(x, y + 17, width - 6, 17), left);
            }
        }
    }

    /// <summary>Las muertes de la partida elegida: cuando, donde y con cuanto oro sin gastar.</summary>
    internal sealed class DeathList : Control
    {
        private const int HeadHeight = 24, RowHeight = 20, Columns = 2;
        private MatchRecord _match;

        public DeathList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void Show(MatchRecord match)
        {
            _match = match;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Ui.Back);
            if (_match == null)
                return;
            using (Font head = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (Font text = new Font("Segoe UI", 9f))
            using (SolidBrush accent = new SolidBrush(Ui.Accent))
            using (SolidBrush muted = new SolidBrush(Ui.Muted))
            using (SolidBrush bad = new SolidBrush(Color.FromArgb(255, 110, 96)))
            using (StringFormat left = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            using (StringFormat right = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Far })
            {
                string title = Txt.Get("DÓNDE MORISTE Y EL ORO SIN GASTAR", "WHERE YOU DIED AND UNSPENT GOLD");
                g.DrawString(title, head, accent, new RectangleF(0, 0, Width, HeadHeight), left);
                using (Font small = new Font("Segoe UI", 8.25f))
                    g.DrawString(Note(), small, muted, new RectangleF(0, Height - 18, Width, 18), left);
                if (_match.DeathLog == null)
                    return;
                int rows = (Height - HeadHeight - 18) / RowHeight, width = Width / Columns;
                for (int i = 0; i < _match.DeathLog.Count && i < rows * Columns; i++)
                {
                    DeathNote d = _match.DeathLog[i];
                    int x = i / rows * width, y = HeadHeight + i % rows * RowHeight;
                    g.DrawString(DeathTexts.Where(d, _match.Team != "dire"), text, Brushes.White, new RectangleF(x, y, width - 72, RowHeight), left);
                    g.DrawString(DeathTexts.Gold(d), text, DeathTexts.Wasted(d) ? bad : muted, new RectangleF(x + width - 72, y, 48, RowHeight), right);
                }
            }
        }

        private string Note()
        {
            if (_match.DeathLog == null)
                return Txt.Get("Se guardó antes de la versión 2.5, que es la que lo apunta.", "This match was saved before version 2.5, the first one to record it.");
            if (_match.Deaths == 0)
                return Txt.Get("No moriste ninguna vez.", "You never died.");
            int missed = _match.Deaths - _match.DeathLog.Count;
            if (missed > 0)
                return Txt.Get("De " + _match.Deaths + " muertes, " + missed + (missed == 1 ? " no se pudo seguir." : " no se pudieron seguir."), missed + " of " + _match.Deaths + " deaths could not be followed.");
            string from = GameClock.Format(OwnWatch.KeepGoldFrom(_match.Turbo, Position.Core));
            return Txt.Get("Desde el " + from + " no cuenta lo que se guarda para el buyback.", "From " + from + " on, gold kept for buyback is not counted.");
        }
    }
}
