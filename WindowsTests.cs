// Parser and in-memory dialog tests. No service, CLI, process enumeration, or UAC calls.
using System;
using System.Reflection;
using System.Windows.Forms;

namespace LocalRepair
{
    internal static class WindowsTests
    {
        private static int count, failures;

        private static void Test(string label, bool ok)
        {
            ++count;
            if (!ok) { Console.Error.WriteLine("FAIL  " + label); ++failures; }
        }

        private static void Parse(string label, string json, Link state, string address = "", int alerts = 0)
        {
            Probe probe = StatusReader.Parse(json);
            Test(label, probe != null && probe.State == state && probe.Address == address && probe.Alerts == alerts);
        }

        private static void CheckStatus()
        {
            const string healthy = @"{
                ""Version"": ""1.104.7"",
                ""TUN"": true,
                ""BackendState"": ""Running"",
                ""TailscaleIPs"": [""fd7a:115c:a1e0::1"", ""100.64.0.1""],
                ""Self"": {""Online"": true, ""OS"": ""windows""},
                ""Health"": [],
                ""Peer"": null,
                ""OtherProperty"": {""a"": ""b""}
            }";
            Parse("online IPv4 preferred", healthy, Link.Healthy, "100.64.0.1");
            Parse("null health", healthy.Replace("[]", "null"), Link.Healthy, "100.64.0.1");
            Parse("health warnings", healthy.Replace("[]", "[\"warning\",\"無法查詢 DNS\"]"),
                  Link.Warnings, "100.64.0.1", 2);
            Parse("IPv6 only", healthy.Replace(", \"100.64.0.1\"", ""), Link.Healthy, "fd7a:115c:a1e0::1");
            Parse("not online", healthy.Replace("\"Online\": true", "\"Online\": false"), Link.Offline);
            Parse("no self", healthy.Replace("\"Self\"", "\"Unknown\""), Link.Offline);
            Parse("tunnel down", healthy.Replace("\"TUN\": true", "\"TUN\": false"), Link.Offline);
            Parse("missing tunnel", healthy.Replace("\"TUN\"", "\"Unknown\""), Link.Offline);
            Parse("missing addresses", healthy.Replace("\"TailscaleIPs\"", "\"Unknown\""), Link.Offline);
            Parse("invalid addresses", healthy.Replace("fd7a:115c:a1e0::1", "bad-ip").Replace("100.64.0.1", ""),
                  Link.Offline);
            Parse("logout", "{\"BackendState\":\"NeedsLogin\"}", Link.Login);
            Parse("admin approval", "{\"BackendState\":\"NeedsMachineAuth\"}", Link.Approval);
            Parse("disconnected", "{\"BackendState\":\"Stopped\"}", Link.Disconnected);
            Parse("no state", "{\"BackendState\":\"NoState\"}", Link.Initializing);
            Parse("starting", "{\"BackendState\":\"Starting\"}", Link.Initializing);
            Parse("new backend state", healthy.Replace("Running", "UnknownState"), Link.Failed);
            Parse("empty input", "", Link.Failed);
            Parse("not JSON", "failed to connect to local tailscaled", Link.Failed);
            Parse("truncated", "{\"BackendState\":", Link.Failed);
            Parse("empty JSON", "{}", Link.Failed);
            Parse("JSON null", "null", Link.Failed);
            Parse("null input", null, Link.Failed);
        }

        private static void CheckCommands()
        {
            string exe = "\"" + WindowsHost.Daemon + "\"";
            const string id = "abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789";
            const string suffix = " /subproc " + id;
            Test("standard quoted worker", WindowsHost.IsWorkerCommand(exe + suffix));
            Test("case insensitive path", WindowsHost.IsWorkerCommand(exe.ToUpperInvariant() + suffix));
            Test("fallback ID", WindowsHost.IsWorkerCommand(exe + " /subproc none"));
            Test("tab separator", WindowsHost.IsWorkerCommand(exe + "\t/subproc\t" + id));

            string[] invalid = {
                null, "", "  ", exe, exe + " /firewall " + id, exe + " /subprocess " + id,
                exe + " /subproc2 " + id, exe + " /subproc", exe + " /subproc  ", exe + "/subproc " + id,
                exe + suffix + " /firewall", exe + " /firewall" + suffix,
                exe + " /subproc /firewall", exe + " /subproc --other", exe + " /subproc \"\"",
                exe + " /subproc abc", exe + " /subproc " + id.Substring(1), exe + suffix + "0",
                exe + " /subproc z" + id.Substring(1), exe + " /subproc " + id + "\r\n",
                exe + " /subproc none2", exe + " /subproc \"none\"",
                "tailscaled.exe" + suffix, "\"C:\\Temp\\tailscaled.exe\"" + suffix,
                exe.Replace("tailscaled.exe", "tailscale.exe") + suffix,
                exe.Replace("tailscaled.exe", "tailscaled.exe.bak") + suffix,
                exe + ".bak" + suffix, "other.exe " + exe + suffix,
                "\"" + WindowsHost.Daemon + suffix
            };
            for (int i = 0; i < invalid.Length; ++i)
                Test("reject candidate " + i + " " + invalid[i], !WindowsHost.IsWorkerCommand(invalid[i]));
        }
        private static void ClickHidden(Button button)
        {
            // PerformClick requires a visible control. Raise the same event without opening a window.
            typeof(Button).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(button, new object[] { EventArgs.Empty });
        }

        private static void CheckConfirmation(ServiceState state)
        {
            string en = WindowsHost.RepairNotice(state, UiLanguage.English);
            string cn = WindowsHost.RepairNotice(state, UiLanguage.Simplified);
            Test("traditional default " + state, WindowsHost.RepairNotice(state) == WindowsHost.RepairNotice(state, UiLanguage.Traditional));
            Test("English disruption " + state, en.Contains("interrupted") && en.Contains("may not recover automatically"));
            Test("English permission " + state, en.Contains("authorized") && en.Contains("Choose No") && en.Contains("updated"));
            Test("English action " + state, state == ServiceState.Stopped ?
                en.Contains("reconnect") && !en.Contains("force") : en.Contains("force") && en.Contains("verifying its identity"));
            Test("Simplified disruption " + state, cn.Contains("文件传输可能中断") && cn.Contains("无法自动恢复"));
            Test("Simplified permission " + state, cn.Contains("有权管理") && cn.Contains("安装或更新") && cn.Contains("选择“否”"));
            Test("Simplified action " + state, state == ServiceState.Stopped ?
                cn.Contains("重新连接") && !cn.Contains("强制结束") : cn.Contains("强制结束已核实身份的 Tailscale 子进程"));
            using (var dialog = new RepairConfirmation(state, UiLanguage.Traditional))
            {
                var yes = (Button)dialog.Controls["yes"];
                var no = (Button)dialog.Controls["no"];
                Test("initial No " + state, dialog.ActiveControl == no && dialog.AcceptButton == no &&
                    dialog.CancelButton == no && no.DialogResult == DialogResult.No && !dialog.Confirmed);
                foreach (UiLanguage language in new[] { UiLanguage.Simplified, UiLanguage.English, UiLanguage.Traditional })
                {
                    dialog.ActiveControl = yes;
                    var selector = (Button)dialog.Controls[language.ToString().ToLowerInvariant()];
                    ClickHidden(selector);
                    Test("switch restores No " + state + language, dialog.ActiveControl == no &&
                        dialog.DialogResult == DialogResult.None && dialog.AcceptButton == no && dialog.CancelButton == no && !dialog.Confirmed);
                    Test("localized choices " + state + language, yes.Text == (language == UiLanguage.English ? "Yes" : "是") &&
                        no.Text == (language == UiLanguage.English ? "No" : "否"));
                    var a = dialog.Controls.Find("action", true)[0];
                    var b = dialog.Controls.Find("warning", true)[0];
                    var c = dialog.Controls.Find("question", true)[0];
                    Test("complete notice " + state + language, a.Text + "\r\n\r\n" + b.Text + "\r\n\r\n" + c.Text ==
                        WindowsHost.RepairNotice(state, language));
                    Test("nonoverlapping paragraphs " + state + language, a.Height > 0 && b.Top > a.Bottom && c.Top > b.Bottom);
                }
                ClickHidden(no);
                Test("decline " + state, dialog.DialogResult == DialogResult.No && !dialog.Confirmed);
            }
            using (var dialog = new RepairConfirmation(state, UiLanguage.English))
            {
                Test("English initial No " + state, dialog.ActiveControl == dialog.Controls["no"] && dialog.Controls["no"].Text == "No");
                dialog.DialogResult = DialogResult.Cancel;
                Test("cancel " + state, !dialog.Confirmed);
                dialog.DialogResult = DialogResult.Yes;
                Test("requires explicit choice " + state, !dialog.Confirmed);
            }
            using (var dialog = new RepairConfirmation(state, UiLanguage.Simplified))
            {
                Test("Simplified initial No " + state, dialog.ActiveControl == dialog.Controls["no"] && dialog.Text.Contains("一键修复"));
                ClickHidden((Button)dialog.Controls["yes"]);
                Test("explicit Yes " + state, dialog.Confirmed);
            }
        }

        [STAThread]
        public static int Main()
        {
            CheckStatus();
            CheckCommands();
            Test("fixed Traditional argument", WindowsHost.RecoveryArgument(UiLanguage.Traditional) == "--service-recovery");
            Test("fixed Simplified argument", WindowsHost.RecoveryArgument(UiLanguage.Simplified) == "--service-recovery-zh-Hans");
            Test("fixed English argument", WindowsHost.RecoveryArgument(UiLanguage.English) == "--service-recovery-en");
            bool rejected = false;
            try { WindowsHost.RecoveryArgument((UiLanguage)100); }
            catch (ArgumentOutOfRangeException) { rejected = true; }
            Test("unknown helper language", rejected);
            foreach (var state in new [] { ServiceState.Stopped, ServiceState.Stopping, ServiceState.Running })
            {
                string notice = WindowsHost.RepairNotice(state);
                Test("authorization " + state, notice.Contains("有權管理"));
                Test("disruption " + state, notice.Contains("中斷") && notice.Contains("無法自行恢復"));
                Test("specific action " + state, state == ServiceState.Stopped ?
                    notice.Contains("重新連上") && !notice.Contains("強制結束") : notice.Contains("強制結束"));
                CheckConfirmation(state);
            }
            Console.WriteLine("Parser and confirmation tests: {0} of {1} passed.", count - failures, count);
            return failures == 0 ? 0 : 1;
        }
    }
}
