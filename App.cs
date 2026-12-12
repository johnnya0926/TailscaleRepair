using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle(LocalRepair.Program.ToolName)]
[assembly: AssemblyDescription("Tailscale One-Click Repair (Unofficial) · 繁中 / 简中 / English")]
[assembly: AssemblyProduct(LocalRepair.Program.ToolName)]
[assembly: AssemblyCopyright("Copyright (c) 2026 johnnya0926")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace LocalRepair
{
    internal static class Program
    {
        internal const string ToolName = "Tailscale 一鍵修復工具（非官方）";

        internal static string Pick(UiLanguage language, string traditional, string simplified, string english)
        {
            return language == UiLanguage.English ? english : language == UiLanguage.Simplified ? simplified : traditional;
        }
        internal static string NameFor(UiLanguage language)
        {
            return Pick(language, ToolName, "Tailscale 一键修复工具（非官方）", "Tailscale One-Click Repair (Unofficial)");
        }
        [STAThread] public static int Main(string[] args)
        {
            UiLanguage initial = UiLanguage.English;
            try
            {
                if (args.Length == 1 && (args[0] == "--service-recovery" || args[0] == "--service-recovery-zh-Hans" ||
                                         args[0] == "--service-recovery-en"))
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    UiLanguage requested = args[0] == "--service-recovery-en" ? UiLanguage.English :
                        args[0] == "--service-recovery-zh-Hans" ? UiLanguage.Simplified : UiLanguage.Traditional;
                    return (int)WindowsHost.AdminRepair(requested);
                }
                if (args.Length == 1 && args[0] == "--check-only") return new Engine(new WindowsHost(), null, true).Run().ExitCode;
                if (args.Length != 0) return 64;
                string folder = LanguagePreference.Folder;
                initial = LanguagePreference.Load(folder, CultureInfo.CurrentUICulture);
                bool first;
                using (var mutex = new Mutex(true, @"Local\TsLocalRepairForm_65D7C6B2", out first))
                {
                    if (!first)
                    {
                        MessageBox.Show(Pick(initial, "這台電腦已開啟修復工具。請回到原視窗查看進度。",
                            "修复工具已打开。请返回原窗口查看进度。",
                            "The repair tool is already open. Return to its window to check progress."),
                            NameFor(initial), MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return 15;
                    }
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (var view = new RepairForm(initial, folder))
                    {
                        Application.Run(view);
                        mutex.ReleaseMutex();
                        return view.Current.ExitCode;
                    }
                }
            }
            catch
            {
                if (args.Length == 0) MessageBox.Show(Pick(initial, "工具無法啟動。請確認 Windows 已安裝 .NET Framework 4.8。",
                    "工具无法启动。请确认 Windows 已安装 .NET Framework 4.8。",
                    "Unable to start. Check that .NET Framework 4.8 is installed on this PC."),
                    NameFor(initial), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return (int)ActionCode.Failed;
            }
        }
    }

    internal sealed class RepairForm : Form
    {
        internal Display Current { get; private set; }
        private readonly string[] labels = new string[3];
        private readonly RadioButton[] languages = new RadioButton[3];
        private volatile UiLanguage language;
        private readonly string preferenceFolder;
        private static readonly Color Ink = Color.FromArgb(22, 45, 51), Muted = Color.FromArgb(75, 96, 103),
            Teal = Color.FromArgb(0, 109, 96), Divider = Color.FromArgb(221, 231, 231);
        private readonly float scale;
        private readonly Font heading, body, strong, small;
        private readonly Button copy, notice, retry, close;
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
        private string L(string traditional, string simplified, string english)
        {
            return Program.Pick(language, traditional, simplified, english);
        }
        private string DisplayText(string text) { return UiStrings.Translate(text, language); }
        internal RepairForm(UiLanguage initial, string folder)
        {
            language = initial;
            preferenceFolder = folder;
            AutoScaleMode = AutoScaleMode.None;
            using (Graphics g = CreateGraphics()) scale = Math.Max(1f, g.DpiX / 96f);
            ClientSize = new Size(Px(584), Px(468));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            DoubleBuffered = true;
            BackColor = Color.White;
            heading = Face(25, true); strong = Face(15, true); body = Face(15, false); small = Face(13, false);
            Current = new Display();
            languages[0] = LanguageButton("繁中", "繁體中文", 353, 60, UiLanguage.Traditional);
            languages[1] = LanguageButton("简中", "简体中文", 412, 60, UiLanguage.Simplified);
            languages[2] = LanguageButton("English", "English", 471, 86, UiLanguage.English);
            copy = MakeButton("", 27, 125, false);
            notice = MakeButton("", 162, 120, false);
            retry = MakeButton("", 331, 131, false);
            close = MakeButton("", 472, 85, true);
            copy.Click += delegate
            {
                try { Clipboard.SetText(Summary()); copy.Text = L("已複製", "已复制", "Copied"); }
                catch { copy.Text = L("複製失敗", "复制失败", "Copy failed"); }
            };
            notice.Click += delegate { ShowNotice(); };
            retry.Click += delegate { Inspect(); };
            close.Click += delegate { Close(); };
            AcceptButton = close;
            CancelButton = close;
            languages[(int)language].Checked = true;
            RefreshLanguage();
            pulse.Interval = 75;
            pulse.Tick += delegate { angle = (angle + 22) % 360; Invalidate(); };
            Shown += delegate { Inspect(); };
            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.UserClosing && !Current.Done && Current.Marks[1] == Mark.Working)
                { e.Cancel = true; WindowState = FormWindowState.Minimized; }
            };
        }
        private RadioButton LanguageButton(string caption, string name, int left, int width, UiLanguage choice)
        {
            var b = new RadioButton {
                Name = "language" + choice, AccessibleName = name, Text = caption,
                Appearance = Appearance.Button, AutoSize = false, Font = strong,
                TextAlign = ContentAlignment.MiddleCenter, FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false, Cursor = Cursors.Hand,
                Bounds = R(left, 10, width, 34), UseMnemonic = false
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(189, 206, 206);
            b.FlatAppearance.CheckedBackColor = Teal;
            b.CheckedChanged += delegate {
                if (!b.Checked || language == choice) return;
                language = choice;
                RefreshLanguage();
                LanguagePreference.Save(preferenceFolder, choice);
            };
            Controls.Add(b);
            return b;
        }
        // Repaint the existing result only. Do not change the timestamp, start a probe or request elevation.
        private void RefreshLanguage()
        {
            Text = Program.NameFor(language);
            for (int i = 0; i < languages.Length; i++)
            {
                RadioButton b = languages[i];
                bool active = (int)language == i;
                b.ForeColor = active ? Color.White : Ink;
                b.BackColor = active ? Teal : Color.White;
                b.FlatAppearance.MouseOverBackColor = active ? Teal : Color.FromArgb(233, 244, 242);
                b.FlatAppearance.MouseDownBackColor = active ? Teal : Color.FromArgb(213, 231, 228);
            }
            labels[0] = L("Windows 服務", "Windows 服务", "Windows service");
            labels[1] = L("修復動作", "修复操作", "Repair action");
            labels[2] = L("Tailscale 連線", "Tailscale 连接", "Tailscale status");
            copy.Text = L("複製結果", "复制结果", "Copy results");
            notice.Text = L("使用須知", "使用须知", "Usage notes");
            retry.Text = L("再檢查一次", "重新检查", "Check again");
            close.Text = L("完成", "完成", "Done");
            AccessibleDescription = DescribeResult(true);
            Invalidate();
        }
        private string Summary()
        {
            return DescribeResult(false);
        }
        private string DescribeResult(bool includeAddress)
        {
            string s = Text + "  " + stamp + Environment.NewLine + DisplayText(Current.Title);
            for (int i = 0; i < 3; i++)
            {
                string value = Current.Values[i];
                if (!includeAddress && i == 2 && Current.Marks[i] == Mark.Ok) value = "已上線";
                s += Environment.NewLine + labels[i] + "  " + DisplayText(value);
            }
            return s + Environment.NewLine + DisplayText(Current.Help);
        }
        private void ShowNotice()
        {
            var assembly = Assembly.GetExecutingAssembly();
            string license;
            using (var stream = assembly.GetManifestResourceStream("LICENSE"))
            {
                if (stream == null) license = L("找不到內嵌授權條款，請查閱原始碼隨附的 LICENSE。",
                    "找不到内嵌的许可条款，请查阅源代码随附的 LICENSE。",
                    "Embedded license unavailable. See LICENSE in the source archive.");
                else using (var reader = new StreamReader(stream)) license = reader.ReadToEnd();
            }
            using (var mono = new Font("Consolas", 14 * scale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var dialog = new Form())
            {
                dialog.AutoScaleMode = AutoScaleMode.None;
                dialog.Text = notice.Text + " · " + Text;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.ShowInTaskbar = false;
                dialog.ShowIcon = false;
                dialog.MinimizeBox = false;
                dialog.MaximizeBox = false;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.BackColor = Color.White;
                var area = Screen.FromControl(this).WorkingArea;
                int w = Math.Min(Px(664), area.Width - Px(48));
                int h = Math.Min(Px(588), area.Height - Px(80));
                dialog.ClientSize = new Size(w, h);
                var header = new Label {
                    Text = notice.Text, Font = heading, ForeColor = Ink,
                    BackColor = Color.FromArgb(239, 247, 246), TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(Px(21), 0, 0, 0), Bounds = new Rectangle(0, 0, w, Px(70))
                };
                var info = new RichTextBox {
                    AccessibleName = L("操作風險、免責聲明與 MIT 授權條款", "操作风险、免责声明与 MIT 许可条款", "Risks, disclaimer and MIT license"),
                    Font = body, ForeColor = Ink, BackColor = Color.White,
                    BorderStyle = BorderStyle.None, WordWrap = true, DetectUrls = false,
                    ScrollBars = RichTextBoxScrollBars.Vertical,
                    Bounds = new Rectangle(Px(25), Px(88), w - Px(42), h - Px(164))
                };
                var version = new Label {
                    Text = L("版本 ", "版本 ", "Version ") + assembly.GetName().Version.ToString(3) + "   ·   MIT License",
                    TextAlign = ContentAlignment.MiddleLeft, Font = small, ForeColor = Muted,
                    Bounds = new Rectangle(Px(21), h - Px(58), w - Px(168), Px(39))
                };
                dialog.Controls.AddRange(new Control[] { header, info, version });
                Action<string, Font, Color> append = delegate(string text, Font face, Color color)
                {
                    info.Select(info.TextLength, 0);
                    info.SelectionFont = face;
                    info.SelectionColor = color;
                    info.SelectedText = text;
                };
                append(L("操作前請確認", "操作前请确认", "Before you begin") + "\n", strong, Teal);
                append(L("請僅在您擁有或已獲授權管理的電腦與網路上使用。請先儲存工作、暫停檔案傳輸，並確認有其他方式可以登入這台電腦。",
                    "请仅在您拥有或有权管理的电脑和网络上使用。请先保存工作、暂停文件传输，并确认有其他方式可以登录这台电脑。",
                    "Use this tool only on computers and networks you own or have permission to manage. Save your work, pause file transfers and make sure you have another way to access this PC.") + "\n\n", body, Ink);
                append(L("連線可能中斷", "连接可能中断", "Connections may drop") + "\n", strong, Teal);
                append(L("工具可能啟動或重啟 Tailscale 服務，必要時會結束卡住的工作程序。遠端連線與檔案傳輸可能中斷，且不一定會自動恢復。請自行評估並承擔操作風險。",
                    "工具可能启动或重启 Tailscale 服务，必要时会结束卡住的工作进程。远程连接和文件传输可能中断，且不一定会自动恢复。请自行评估并承担操作风险。",
                    "The tool may start or restart the Tailscale service and end a stuck worker process if needed. Remote sessions and file transfers may stop and may not resume automatically. Consider these risks before you proceed.") + "\n\n", body, Ink);
                append(L("非官方工具與免責聲明", "非官方工具与免责声明", "Unofficial tool and disclaimer") + "\n", strong, Teal);
                append(L("本工具由第三方獨立開發，未獲 Tailscale Inc. 認可或背書。本工具按現狀提供，在法律允許的範圍內不提供任何保證。法律強制規定的權利與責任不受影響。",
                    "本工具由第三方独立开发，未获 Tailscale Inc. 认可或背书。本工具按现状提供，在法律允许的范围内不提供任何保证。法律强制规定的权利和责任不受影响。",
                    "This independent tool is not endorsed by Tailscale Inc. It is provided as is, without warranties to the extent permitted by law. Rights and obligations that cannot be waived by law remain in effect.") + "\n\n", body, Ink);
                append(L("授權條款原文", "许可条款原文", "License terms") + "\n\n", strong, Teal);
                append(license, mono, Muted);
                info.ReadOnly = true;
                info.Select(0, 0);
                info.ScrollToCaret();
                var dismiss = MakeButton(L("關閉", "关闭", "Close"), 0, 100, true, dialog);
                dismiss.Location = new Point(w - Px(124), h - Px(58));
                dismiss.Visible = true;
                dismiss.DialogResult = DialogResult.OK;
                dialog.CancelButton = dismiss;
                dialog.AcceptButton = dismiss;
                dialog.ActiveControl = dismiss;
                dialog.ShowDialog(this);
            }
        }
        private Button MakeButton(string caption, int left, int width, bool main, Control owner = null)
        {
            var b = new Button {
                Text = caption, Font = strong, Bounds = R(left, 407, width, 39), UseVisualStyleBackColor = false,
                FlatStyle = FlatStyle.Flat, BackColor = main ? Teal : Color.White, ForeColor = main ? Color.White : Ink,
                Cursor = Cursors.Hand, Visible = false, TabStop = true, UseMnemonic = false
            };
            b.FlatAppearance.BorderColor = main ? Teal : Color.FromArgb(189, 206, 206);
            b.FlatAppearance.MouseOverBackColor = main ? Color.FromArgb(0, 89, 79) : Color.FromArgb(240, 247, 247);
            b.FlatAppearance.MouseDownBackColor = main ? Color.FromArgb(0, 73, 67) : Color.FromArgb(226, 240, 239);
            (owner ?? this).Controls.Add(b);
            return b;
        }
        internal void Render(Display d)
        {
            if (IsDisposed || Disposing) return;
            Current = d;
            if (d.Done)
            {
                pulse.Stop(); watch.Stop(); stamp = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss");
                copy.Visible = notice.Visible = retry.Visible = close.Visible = true;
                close.Select();
            }
            AccessibleDescription = DescribeResult(true);
            Invalidate();
        }
        private async void Inspect()
        {
            if (watch.IsRunning) return;
            retry.Visible = close.Visible = copy.Visible = notice.Visible = false;
            stamp = "";
            copy.Text = L("複製結果", "复制结果", "Copy results");
            watch.Restart(); pulse.Start(); Render(new Display());
            try
            {
                var machine = new WindowsHost(() => language);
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
            Words(g, Text, strong, Ink, R(27, 0, 317, 54), false, false);
            using (var tint = new SolidBrush(Color.FromArgb(16, Tone(d.Level)))) g.FillRectangle(tint, R(0, 54, 584, 131));
            DrawMark(g, 28, 90, d.Level, true);
            Words(g, DisplayText(d.Title), heading, Ink, R(102, 71, 456, 38), false, false);
            Words(g, DisplayText(d.Help), body, Muted, R(103, 114, 454, 66), false, true);
            using (var line = new Pen(Divider, Math.Max(1f, scale)))
            {
                for (int i = 0; i < 3; ++i)
                {
                    int top = 197 + i*58;
                    DrawMark(g, 29, top + 18, d.Marks[i], false);
                    Words(g, labels[i], strong, Ink, R(64, top, 156, 58), false, false);
                    Words(g, DisplayText(d.Values[i]), body, d.Marks[i] == Mark.Ok ? Muted : Tone(d.Marks[i]), R(222, top, 333, 58), true, false);
                    if (i < 2) g.DrawLine(line, Px(29), Px(top+58), Px(555), Px(top+58));
                }
                g.DrawLine(line, 0, Px(383), Px(584), Px(383));
            }
            if (!d.Done)
            {
                Words(g, L("正在檢查這台電腦，請稍候", "正在检查这台电脑，请稍候", "Checking this computer…"), body, Muted, R(29, 404, 405, 43), false, false);
                Words(g, ((int)watch.Elapsed.TotalSeconds).ToString() + L(" 秒", " 秒", " s"), body, Muted, R(455, 404, 100, 43), true, false);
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
