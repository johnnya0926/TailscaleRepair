// Static parser tests only. No service, CLI, process enumeration, or UAC calls.
using System;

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
        public static int Main()
        {
            CheckStatus();
            CheckCommands();
            foreach (var state in new [] { ServiceState.Stopped, ServiceState.Stopping, ServiceState.Running })
            {
                string notice = WindowsHost.RepairNotice(state);
                Test("authorization " + state, notice.Contains("有權管理"));
                Test("disruption " + state, notice.Contains("中斷") && notice.Contains("無法自行恢復"));
                Test("specific action " + state, state == ServiceState.Stopped ?
                    notice.Contains("重新連上") && !notice.Contains("強制結束") : notice.Contains("強制結束"));
            }
            Console.WriteLine("Static parser tests: {0} of {1} passed.", count - failures, count);
            return failures == 0 ? 0 : 1;
        }
    }
}
