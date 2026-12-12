using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Tailscale 一鍵修復")]
[assembly: AssemblyDescription("檢查與修復這台電腦上的 Tailscale 服務")]
[assembly: AssemblyProduct("Tailscale 一鍵修復（非官方工具）")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace LocalRepair
{
    internal static class Program
    {
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                if (args.Length == 1 && args[0] == "--service-recovery") return (int)WindowsHost.AdminRepair();
                if (args.Length == 1 && args[0] == "--check-only") return new Engine(new WindowsHost(), null, true).Run().ExitCode;
                if (args.Length != 0) return 64;
                bool first;
                using (var mutex = new Mutex(true, @"Local\TsLocalRepairForm_65D7C6B2", out first))
                {
                    if (!first)
                    {
                        MessageBox.Show("這台電腦已開啟修復工具。請回到原視窗查看進度。", "Tailscale 一鍵修復", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return 15;
                    }
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (var view = new RepairForm())
                    {
                        Application.Run(view);
                        mutex.ReleaseMutex();
                        return view.Current.ExitCode;
                    }
                }
            }
            catch
            {
                if (args.Length == 0) MessageBox.Show("工具無法啟動。請確認 Windows 已安裝 .NET Framework 4.8。", "Tailscale 一鍵修復", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return (int)ActionCode.Failed;
            }
        }
    }

    internal sealed class RepairForm : Form
    {
        internal Display Current { get; private set; }
        private readonly string[] labels = { "Windows 服務", "修復動作", "Tailscale 連線" };
        private static readonly Color Ink = Color.FromArgb(22, 45, 51), Muted = Color.FromArgb(75, 96, 103),
            Teal = Color.FromArgb(0, 109, 96), Divider = Color.FromArgb(221, 231, 231);
        private readonly float scale;
        private readonly Font heading, body, strong, small;
        private readonly Button copy, retry, close;
        private readonly System.Windows.Forms.Timer pulse = new System.Windows.Forms.Timer();
        private readonly Stopwatch watch = new Stopwatch();
        private int angle;
        private string stamp = "";
        private int Px(int v) { return (int)Math.Round(v * scale); }
        private Rectangle R(int x, int y, int w, int h) { return new Rectangle(Px(x), Px(y), Px(w), Px(h)); }
        private Font Face(float size, bool bold)
        {
            return new Font("Microsoft JhengHei UI", size * scale, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }
        internal RepairForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            using (Graphics g = CreateGraphics()) scale = Math.Max(1f, g.DpiX / 96f);
            ClientSize = new Size(Px(548), Px(414));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Tailscale 一鍵修復";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            DoubleBuffered = true;
            BackColor = Color.White;
            heading = Face(25, true); strong = Face(15, true); body = Face(15, false); small = Face(13, false);
            Current = new Display();
            copy = MakeButton("複製結果", 23, 100, false);
            retry = MakeButton("再檢查一次", 290, 119, false);
            close = MakeButton("完成", 420, 100, true);
            copy.Click += delegate
            {
                try { Clipboard.SetText(Summary()); copy.Text = "已複製"; }
                catch { copy.Text = "複製失敗"; }
            };
            retry.Click += delegate { Inspect(); };
            close.Click += delegate { Close(); };
            AcceptButton = close;
            CancelButton = close;
            pulse.Interval = 75;
            pulse.Tick += delegate { angle = (angle + 22) % 360; Invalidate(); };
            Shown += delegate { Inspect(); };
            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.UserClosing && !Current.Done && Current.Marks[1] == Mark.Working)
                { e.Cancel = true; WindowState = FormWindowState.Minimized; }
            };
        }
        private string Summary()
        {
            string s = "Tailscale 一鍵修復  " + stamp + Environment.NewLine + Current.Title;
            for (int i = 0; i < 3; i++) s += Environment.NewLine + labels[i] + "　" + Current.Values[i];
            return s + Environment.NewLine + Current.Help;
        }
        private Button MakeButton(string caption, int left, int width, bool main)
        {
            var b = new Button {
                Text = caption, Font = strong, Bounds = R(left, 353, width, 39), UseVisualStyleBackColor = false,
                FlatStyle = FlatStyle.Flat, BackColor = main ? Teal : Color.White, ForeColor = main ? Color.White : Ink,
                Cursor = Cursors.Hand, Visible = false, TabStop = true, UseMnemonic = false
            };
            b.FlatAppearance.BorderColor = main ? Teal : Color.FromArgb(189, 206, 206);
            b.FlatAppearance.MouseOverBackColor = main ? Color.FromArgb(0, 89, 79) : Color.FromArgb(240, 247, 247);
            b.FlatAppearance.MouseDownBackColor = main ? Color.FromArgb(0, 73, 67) : Color.FromArgb(226, 240, 239);
            Controls.Add(b);
            return b;
        }
        internal void Render(Display d)
        {
            if (IsDisposed || Disposing) return;
            Current = d;
            if (d.Done)
            {
                pulse.Stop(); watch.Stop(); stamp = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss");
                copy.Visible = retry.Visible = close.Visible = true;
                close.Select();
            }
            AccessibleDescription = Summary();
            Invalidate();
        }
        private async void Inspect()
        {
            if (watch.IsRunning) return;
            retry.Visible = close.Visible = copy.Visible = false; copy.Text = "複製結果";
            watch.Restart(); pulse.Start(); Render(new Display());
            try
            {
                var machine = new WindowsHost();
                var result = await Task.Run(() => new Engine(machine, d =>
                {
                    if (IsDisposed || Disposing || !IsHandleCreated) throw new OperationCanceledException();
                    Invoke(new Action<Display>(Render), d);
                }, false).Run());
                if (!IsDisposed) Render(result);
            }
            catch
            {
                if (!IsDisposed) Render(new Display { Done = true, Level = Mark.Error, Title = "無法完成檢查",
                    Help = "請關閉本工具，稍後重新開啟。", ExitCode = 3 });
            }
        }
        private static Color Tone(Mark m)
        {
            if (m == Mark.Ok) return Teal;
            if (m == Mark.Error) return Color.FromArgb(171, 49, 47);
            if (m == Mark.Attention) return Color.FromArgb(154, 84, 10);
            return m == Mark.Working ? Color.FromArgb(30, 99, 163) : Color.FromArgb(124, 141, 148);
        }
        private void DrawMark(Graphics g, int x, int y, Mark m, bool large)
        {
            int size = large ? 54 : 22;
            Color color = Tone(m);
            var r = R(x, y, size, size);
            float s = r.Width;
            if (m == Mark.Working || m == Mark.Waiting)
            {
                r.Inflate(-Px(2), -Px(2));
                using (var ring = new Pen(Color.FromArgb(45, color), s * .09f)) g.DrawEllipse(ring, r);
                if (m == Mark.Working)
                    using (var arc = new Pen(color, s * .09f)) { arc.StartCap = arc.EndCap = LineCap.Round; g.DrawArc(arc, r, angle, 240); }
                return;
            }
            using (var bg = new SolidBrush(large ? color : Color.FromArgb(25, color))) g.FillEllipse(bg, r);
            Color fg = large ? Color.White : color;
            using (var pen = new Pen(fg, s * (large ? .078f : .09f)))
            {
                pen.LineJoin = LineJoin.Round; pen.StartCap = pen.EndCap = LineCap.Round;
                var save = g.Save();
                g.TranslateTransform(r.X, r.Y);
                if (m == Mark.Ok)
                    g.DrawLines(pen, new[] { new PointF(s*.26f,s*.51f), new PointF(s*.43f,s*.68f), new PointF(s*.75f,s*.33f) });
                else
                {
                    g.DrawLine(pen,s*.5f,s*.23f,s*.5f,s*.54f);
                    using (var dot = new SolidBrush(fg)) g.FillEllipse(dot, s*.445f,s*.66f,s*.11f,s*.11f);
                }
                g.Restore(save);
            }
        }
        private void Words(Graphics g, string words, Font face, Color fill, Rectangle bounds, bool right, bool wrap)
        {
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            flags |= wrap ? TextFormatFlags.WordBreak | TextFormatFlags.Top : TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
            if (right) flags |= TextFormatFlags.Right;
            TextRenderer.DrawText(g, words, face, bounds, fill, flags);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            Display d = Current;
            using (var tint = new SolidBrush(Color.FromArgb(16, Tone(d.Level)))) g.FillRectangle(tint, R(0, 0, 548, 131));
            DrawMark(g, 28, 36, d.Level, true);
            Words(g, d.Title, heading, Ink, R(102, 21, 428, 38), false, false);
            Words(g, d.Help, body, Muted, R(103, 66, 422, 57), false, true);
            using (var line = new Pen(Divider, Math.Max(1f, scale)))
            {
                for (int i = 0; i < 3; ++i)
                {
                    int top = 143 + i*58;
                    DrawMark(g, 29, top + 18, d.Marks[i], false);
                    Words(g, labels[i], strong, Ink, R(64, top, 136, 58), false, false);
                    Words(g, d.Values[i], body, d.Marks[i] == Mark.Ok ? Muted : Tone(d.Marks[i]), R(200, top, 319, 58), true, false);
                    if (i < 2) g.DrawLine(line, Px(29), Px(top+58), Px(519), Px(top+58));
                }
                g.DrawLine(line, 0, Px(329), Px(548), Px(329));
            }
            if (d.Done)
                Words(g, stamp.Length >= 8 ? stamp.Substring(stamp.Length-8) + " 完成" : "", small, Muted, R(137, 353, 138, 39), false, false);
            else
            {
                Words(g, "正在檢查這台電腦，請稍候", body, Muted, R(29, 350, 392, 43), false, false);
                Words(g, ((int)watch.Elapsed.TotalSeconds).ToString() + " 秒", body, Muted, R(432, 350, 88, 43), true, false);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                pulse.Dispose(); heading.Dispose(); strong.Dispose(); body.Dispose(); small.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
