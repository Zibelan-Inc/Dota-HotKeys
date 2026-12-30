using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>Controles con el aspecto del programa, para las paginas hechas a mano.</summary>
    internal static class Ui
    {
        public static readonly Color Back = Color.FromArgb(31, 32, 35);
        public static readonly Color Field = Color.FromArgb(44, 48, 49);
        public static readonly Color Accent = Color.FromArgb(100, 88, 255);
        public static readonly Color Muted = Color.FromArgb(150, 156, 160);
        public static readonly Color Bad = Color.FromArgb(255, 48, 49);
        public static readonly Color Good = Color.FromArgb(42, 171, 160);

        public static Label Label(Control parent, string text, int x, int y, float size, Color color, bool bold)
        {
            Label label = new Label
            {
                AutoSize = true,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = color,
                Location = new Point(x, y),
                Text = text
            };
            parent.Controls.Add(label);
            return label;
        }

        public static Label Heading(Control parent, string text, int x, int y)
        {
            return Label(parent, text, x, y, 9f, Accent, true);
        }

        public static Guna2Button Button(Control parent, string text, int x, int y, int width, Action click)
        {
            Guna2Button button = new Guna2Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 28),
                FillColor = Field,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f),
                BorderRadius = 4,
                Cursor = Cursors.Hand
            };
            button.HoverState.FillColor = Accent;
            if (click != null)
                button.Click += (s, e) => click();
            parent.Controls.Add(button);
            return button;
        }

        public static Guna2ToggleSwitch Toggle(Control parent, int x, int y, bool value, Action<bool> changed)
        {
            Guna2ToggleSwitch toggle = new Guna2ToggleSwitch
            {
                Location = new Point(x, y),
                Size = new Size(35, 20),
                Checked = value
            };
            toggle.CheckedState.FillColor = Accent;
            toggle.CheckedState.BorderColor = Accent;
            toggle.CheckedState.InnerColor = Color.White;
            toggle.CheckedState.InnerBorderColor = Color.White;
            toggle.UncheckedState.FillColor = Color.FromArgb(90, 94, 98);
            toggle.UncheckedState.BorderColor = Color.FromArgb(90, 94, 98);
            toggle.UncheckedState.InnerColor = Color.White;
            toggle.UncheckedState.InnerBorderColor = Color.White;
            toggle.CheckedChanged += (s, e) => changed(toggle.Checked);
            parent.Controls.Add(toggle);
            return toggle;
        }

        /// <summary>Interruptor con su texto al lado.</summary>
        public static Guna2ToggleSwitch Option(Control parent, string text, int x, int y, bool value, Action<bool> changed)
        {
            Guna2ToggleSwitch toggle = Toggle(parent, x, y, value, changed);
            Label label = Label(parent, text, x + 42, y + 1, 9f, Color.White, false);
            label.Click += (s, e) => toggle.Checked = !toggle.Checked;
            return toggle;
        }
    }
}
