using System;
using System.Drawing;
using System.Windows.Forms;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.frm
{
    /// <summary>Pestana LOG: lo que ha ido pasando, lo ultimo abajo.</summary>
    public sealed class Log : UserControl
    {
        private readonly TextBox _text;

        public Log()
        {
            BackColor = Ui.Back;
            Size = new Size(1044, 547);
            Ui.Heading(this, Txt.Get("REGISTRO", "LOG"), 40, 24);
            Ui.Button(this, Txt.Get("Vaciar", "Clear"), 904, 16, 100, () => { AppLog.Clear(); _text.Clear(); });
            _text = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                BackColor = Ui.Field,
                ForeColor = Color.White,
                Font = new Font("Consolas", 9.75f),
                Location = new Point(40, 52),
                Size = new Size(964, 460),
                Text = string.Join(Environment.NewLine, AppLog.Snapshot())
            };
            Controls.Add(_text);
            AppLog.Added += LineAdded;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _text.SelectionStart = _text.TextLength;
            _text.ScrollToCaret();
        }

        protected override void Dispose(bool disposing)
        {
            AppLog.Added -= LineAdded;
            base.Dispose(disposing);
        }

        private void LineAdded(string line)
        {
            if (!IsHandleCreated || IsDisposed)
                return;
            try
            {
                BeginInvoke(new Action(() => _text.AppendText((_text.TextLength > 0 ? Environment.NewLine : "") + line)));
            }
            catch (InvalidOperationException)
            {
                // La pestana se cerro entre la comprobacion y la llamada.
            }
        }
    }
}
