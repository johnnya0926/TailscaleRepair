using System;
using System.Drawing;
using System.Windows.Forms;

namespace LocalRepair
{
    // The helper can run on its own. Language selection here is local to this prompt.
    internal sealed class RepairConfirmation : Form
    {
        private static readonly Color Ink = Color.FromArgb(22, 45, 51),
            Teal = Color.FromArgb(0, 109, 96), Pale = Color.FromArgb(239, 247, 246);
        private readonly float scale;
        private readonly ServiceState state;
        private readonly Font heading, body, strong, small;
        private readonly Label title, action, warning, question;
        private readonly Panel content;
        private readonly Button traditional, simplified, english, yes, no;
        private bool explicitYes;

        internal bool Confirmed { get { return explicitYes && DialogResult == DialogResult.Yes; } }

        private int Px(int value) { return (int)Math.Round(value * scale); }
        private Font Face(int size, bool bold)
        {
            return new Font("Microsoft JhengHei UI", Px(size),
                bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }
        private Button MakeButton(string name, string text, int left, int top, int width, int height, int order)
        {
            var button = new Button {
                Name = name, Text = text, Font = order < 2 ? strong : small,
                Bounds = new Rectangle(left, top, Px(width), Px(height)), TabIndex = order,
                FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, UseMnemonic = false,
                DialogResult = DialogResult.None, Cursor = Cursors.Hand
            };
            Tint(button, false);
            Controls.Add(button);
            return button;
        }
        private static void Tint(Button button, bool selected)
        {
            button.BackColor = selected ? Teal : Color.White;
            button.ForeColor = selected ? Color.White : Ink;
            button.FlatAppearance.BorderColor = selected ? Teal : Color.FromArgb(189, 206, 206);
            button.FlatAppearance.MouseOverBackColor = selected ? Color.FromArgb(0, 89, 79) : Pale;
            button.FlatAppearance.MouseDownBackColor = selected ? Color.FromArgb(0, 73, 67) : Color.FromArgb(226, 240, 239);
        }
        private Label Paragraph(string name, Font face, Color color)
        {
            var label = new Label {
                Name = name, Font = face, ForeColor = color, AutoSize = true, UseMnemonic = false,
                MaximumSize = new Size(content.Width - Px(48) - SystemInformation.VerticalScrollBarWidth, 0)
            };
            content.Controls.Add(label);
            return label;
        }
        internal RepairConfirmation(ServiceState state, UiLanguage language)
        {
            this.state = state;
            AutoScaleMode = AutoScaleMode.None;
            using (Graphics g = CreateGraphics()) scale = Math.Max(1f, g.DpiX / 96f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = ShowIcon = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            var area = Screen.FromControl(this).WorkingArea;
            int w = Math.Min(Px(580), area.Width - Px(40));
            int h = Math.Min(Px(412), area.Height - Px(72));
            ClientSize = new Size(w, h);
            heading = Face(22, true); strong = Face(15, true); body = Face(15, false); small = Face(14, true);

            title = new Label {
                Name = "title", Font = heading, ForeColor = Ink, BackColor = Pale,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(Px(22), 0, 0, 0),
                Bounds = new Rectangle(0, 0, w - Px(246), Px(72))
            };
            Controls.Add(title);
            traditional = MakeButton("traditional", "繁中", w - Px(244), Px(19), 60, 34, 2);
            simplified = MakeButton("simplified", "简中", w - Px(176), Px(19), 60, 34, 3);
            english = MakeButton("english", "English", w - Px(108), Px(19), 84, 34, 4);
            traditional.Click += delegate { SetLanguage(UiLanguage.Traditional); };
            simplified.Click += delegate { SetLanguage(UiLanguage.Simplified); };
            english.Click += delegate { SetLanguage(UiLanguage.English); };

            content = new Panel {
                AutoScroll = true, Bounds = new Rectangle(0, Px(72), w, h - Px(150)),
                AutoScrollMargin = new Size(0, Px(12))
            };
            Controls.Add(content);
            action = Paragraph("action", body, Ink);
            warning = Paragraph("warning", body, Color.FromArgb(134, 70, 6));
            question = Paragraph("question", strong, Teal);
            Controls.Add(new Panel { BackColor = Color.FromArgb(221, 231, 231),
                Bounds = new Rectangle(0, h - Px(77), w, Px(1)) });

            yes = MakeButton("yes", "", w - Px(248), h - Px(59), 106, 39, 1);
            no = MakeButton("no", "", w - Px(130), h - Px(59), 106, 39, 0);
            Tint(no, true);
            no.DialogResult = DialogResult.No;
            yes.Click += delegate { explicitYes = true; DialogResult = DialogResult.Yes; };
            AcceptButton = CancelButton = no;
            SetLanguage(language);
            Shown += delegate { no.Select(); };
        }

        internal void SetLanguage(UiLanguage language)
        {
            string[] text = WindowsHost.RepairNotice(state, language)
                .Split(new[] { "\r\n\r\n" }, StringSplitOptions.None);
            if (text.Length != 3) throw new InvalidOperationException();
            bool en = language == UiLanguage.English, cn = language == UiLanguage.Simplified;
            Text = en ? "Tailscale One-Click Repair (Unofficial)" : cn ? "Tailscale 一键修复工具（非官方）" : "Tailscale 一鍵修復工具（非官方）";
            title.Text = en ? "Confirm repair" : cn ? "确认修复" : "確認修復";
            Tint(traditional, !en && !cn); Tint(simplified, cn); Tint(english, en);
            no.Text = en ? "No" : "否";
            yes.Text = en ? "Yes" : "是";
            content.AutoScrollPosition = Point.Empty;
            content.SuspendLayout();
            action.Text = text[0]; warning.Text = text[1]; question.Text = text[2];
            action.Location = new Point(Px(22), Px(18));
            warning.Location = new Point(Px(22), action.Bottom + Px(16));
            question.Location = new Point(Px(22), warning.Bottom + Px(16));
            content.ResumeLayout(true);
            // A language switch is never an affirmative response, even if Yes had focus.
            explicitYes = false;
            ActiveControl = no;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            using (var fill = new SolidBrush(Pale)) e.Graphics.FillRectangle(fill, 0, 0, ClientSize.Width, Px(72));
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                heading.Dispose(); body.Dispose(); strong.Dispose(); small.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
