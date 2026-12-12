using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace LocalRepair
{
    internal static class StatusReader
    {
        [DataContract] private sealed class Node
        {
            [DataMember] public bool Online { get; set; }
        }
        [DataContract] private sealed class Status
        {
            [DataMember] public string BackendState { get; set; }
            [DataMember] public Node Self { get; set; }
            [DataMember] public string[] TailscaleIPs { get; set; }
            [DataMember] public bool TUN { get; set; }
            [DataMember] public string[] Health { get; set; }
        }
        public static Probe Parse(string json)
        {
            try
            {
                Status status;
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    status = (Status)new DataContractJsonSerializer(typeof(Status)).ReadObject(stream);
                switch (status.BackendState)
                {
                    case "Stopped": return new Probe(Link.Disconnected);
                    case "NeedsLogin": return new Probe(Link.Login);
                    case "NeedsMachineAuth": return new Probe(Link.Approval);
                    case "NoState": case "Starting": return new Probe(Link.Initializing);
                    case "Running":
                        if (status.Self == null || !status.Self.Online || !status.TUN) return new Probe(Link.Offline);
                        var ip = (status.TailscaleIPs ?? new string[0]).Select(s =>
                        {
                            IPAddress addr;
                            return IPAddress.TryParse(s, out addr) ? addr : null;
                        }).Where(a => a != null).OrderBy(a => a.GetAddressBytes().Length).FirstOrDefault();
                        if (ip == null) return new Probe(Link.Offline);
                        int n = status.Health == null ? 0 : status.Health.Length;
                        return new Probe(n == 0 ? Link.Healthy : Link.Warnings, ip.ToString(), n);
                    default: return new Probe(Link.Failed);
                }
            }
            catch { return new Probe(Link.Failed); }
        }
    }

    internal static class LocalService
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct ServiceStatus
        {
            public uint Type, State, Controls, Win32Exit, ServiceExit, Checkpoint, WaitHint, Pid, Flags;
        }
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr OpenSCManager(string machine, string db, uint access);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr OpenService(IntPtr manager, string name, uint access);
        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool QueryServiceStatusEx(IntPtr service, int level, out ServiceStatus status, int size, out int needed);
        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool ControlService(IntPtr service, int control, out ServiceStatus status);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool StartService(IntPtr service, int count, IntPtr args);
        [DllImport("advapi32.dll")] private static extern bool CloseServiceHandle(IntPtr handle);
        private const uint ReadOnly = 4, StartAccess = 16, StopAccess = 32;
        internal static Snapshot Query() { return Access(ReadOnly); }
        internal static void Start() { Access(StartAccess); }
        internal static void Stop() { Access(StopAccess); }
        private static Snapshot Access(uint permission)
        {
            IntPtr manager = OpenSCManager(null, null, 1);
            if (manager == IntPtr.Zero) throw new Win32Exception();
            IntPtr svc = IntPtr.Zero;
            try
            {
                svc = OpenService(manager, "Tailscale", permission);
                if (svc == IntPtr.Zero)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err == 1060 && permission == ReadOnly) return new Snapshot(ServiceState.Missing);
                    throw new Win32Exception(err);
                }
                ServiceStatus st;
                if (permission != ReadOnly)
                {
                    bool ok = permission == StartAccess ? StartService(svc, 0, IntPtr.Zero) : ControlService(svc, 1, out st);
                    if (!ok) throw new Win32Exception();
                    return null;
                }
                int needed;
                if (!QueryServiceStatusEx(svc, 0, out st, Marshal.SizeOf(typeof(ServiceStatus)), out needed)) throw new Win32Exception();
                var state = st.State == 1 ? ServiceState.Stopped : st.State == 2 ? ServiceState.Starting :
                    st.State == 3 ? ServiceState.Stopping : st.State == 4 ? ServiceState.Running : ServiceState.Other;
                if (Convert.ToInt32(Registry.GetValue(WindowsHost.RegKey, "Start", -1)) == 4) state = ServiceState.Disabled;
                return new Snapshot(state, checked((int)st.Pid));
            }
            finally
            {
                if (svc != IntPtr.Zero) CloseServiceHandle(svc);
                CloseServiceHandle(manager);
            }
        }
    }

    internal sealed class WindowsHost : IMachine
    {
        internal const string RegKey = @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\Tailscale";
        internal static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Tailscale");
        internal static readonly string Daemon = Path.Combine(Folder, "tailscaled.exe");
        private static readonly string Cli = Path.Combine(Folder, "tailscale.exe");
        private readonly Func<UiLanguage> getLanguage;
        internal WindowsHost() : this(delegate { return UiLanguage.Traditional; }) { }
        internal WindowsHost(Func<UiLanguage> getLanguage)
        {
            if (getLanguage == null) throw new ArgumentNullException("getLanguage");
            this.getLanguage = getLanguage;
        }
        private static bool SamePath(string a, string b) { return String.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        public bool Installed
        {
            get
            {
                string path = Convert.ToString(Registry.GetValue(RegKey, "ImagePath", "")).Trim();
                return (SamePath(path, "\"" + Daemon + "\"") || SamePath(path, Daemon)) &&
                    File.Exists(Cli) && File.Exists(Daemon) && Path.IsPathRooted(Folder);
            }
        }
        public void Pause(int ms) { Thread.Sleep(ms); }
        public Snapshot ReadService() { return LocalService.Query(); }
        internal static string RepairNotice(ServiceState state)
        {
            return RepairNotice(state, UiLanguage.Traditional);
        }
        internal static string RepairNotice(ServiceState state, UiLanguage language)
        {
            string action;
            if (language == UiLanguage.English)
            {
                if (state == ServiceState.Stopped)
                    action = "The Windows service has stopped. Starting it may reconnect this PC to its existing Tailscale network.";
                else if (state == ServiceState.Running || state == ServiceState.Stopping)
                    action = (state == ServiceState.Running ? "Tailscale is not responding. The tool will try to restart the service normally." :
                        "The service is stuck while stopping. The tool will wait for it to stop, then try to start it.") +
                        "\r\nIf it stays stuck, the tool may force the Tailscale worker process to exit after verifying its identity.";
                else throw new InvalidOperationException();
                return action + "\r\n\r\nRemote sessions and file transfers may be interrupted. Your connection may not recover automatically." +
                    "\r\nSave your work and make sure you have another way to access this PC. Choose No if Tailscale is being installed or updated." +
                    "\r\n\r\nAre you authorized to manage this PC and ready to proceed?";
            }
            if (language == UiLanguage.Simplified)
            {
                if (state == ServiceState.Stopped)
                    action = "Windows 服务已停止。启动后，这台电脑可能会重新连接到原有的 Tailscale 网络。";
                else if (state == ServiceState.Running || state == ServiceState.Stopping)
                    action = (state == ServiceState.Running ? "本机服务持续无响应。工具会尝试正常重启服务。" :
                        "服务卡在“正在停止”状态。工具会等待服务停止，再尝试启动。") +
                        "\r\n如果服务仍然卡住，工具可能会强制结束已核实身份的 Tailscale 子进程。";
                else throw new InvalidOperationException();
                return action + "\r\n\r\n远程操作或文件传输可能中断，连接也可能无法自动恢复。" +
                    "\r\n请先保存工作，并确认有其他方式可以重新连接这台电脑。如果正在安装或更新，请选择“否”。" +
                    "\r\n\r\n你有权管理这台电脑，并要继续修复吗？";
            }
            if (language != UiLanguage.Traditional) throw new ArgumentOutOfRangeException("language");
            if (state == ServiceState.Stopped)
                action = "Windows 服務已停止。啟動後，這台電腦可能會重新連上原有的 Tailscale 網路。";
            else if (state == ServiceState.Running || state == ServiceState.Stopping)
                action = (state == ServiceState.Running ? "本機服務持續未回應。工具會嘗試正常重啟服務。" :
                    "服務停在「正在停止」。工具會等候服務停止，再嘗試啟動。") +
                    "\r\n若服務仍卡住，工具可能會強制結束已核對身分的 Tailscale 子程序。";
            else throw new InvalidOperationException();
            return action + "\r\n\r\n遠端操作或檔案傳輸可能中斷，連線也可能無法自行恢復。" +
                "\r\n請先儲存工作，並確認有其他方式連回電腦。若正在安裝或更新，請選「否」。" +
                "\r\n\r\n你有權管理這台電腦，並要繼續修復嗎？";
        }
        public bool ConfirmRepair(ServiceState state)
        {
            if (!Environment.UserInteractive) return false;
            using (var dialog = new RepairConfirmation(state, getLanguage()))
                return dialog.ShowDialog() == System.Windows.Forms.DialogResult.Yes && dialog.Confirmed;
        }
        public void Start() { if (!Installed) throw new InvalidOperationException(); LocalService.Start(); }
        public void Stop() { if (!Installed) throw new InvalidOperationException(); LocalService.Stop(); }
        public Probe Check(int ms)
        {
            try
            {
                var info = new ProcessStartInfo(Cli, "status --json --peers=false") {
                    WorkingDirectory = Folder, UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                };
                using (Process p = Process.Start(info))
                {
                    var stdout = p.StandardOutput.ReadToEndAsync();
                    var stderr = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(ms))
                    {
                        // Only the short-lived status query that we created here, never a PID by name.
                        try { if (!p.HasExited) p.Kill(); p.WaitForExit(800); } catch { }
                        return new Probe(Link.Timeout);
                    }
                    if (!Task.WaitAll(new Task[] { stdout, stderr }, 1500)) return new Probe(Link.Failed);
                    if (p.ExitCode == 0) return StatusReader.Parse(stdout.Result);
                    return new Probe(stderr.Result.Contains("local tailscaled") && stderr.Result.Contains("context deadline exceeded")
                        ? Link.Timeout : Link.Failed);
                }
            }
            catch { return new Probe(Link.Failed); }
        }
        internal static bool IsWorkerCommand(string line)
        {
            if (String.IsNullOrWhiteSpace(line)) return false;
            string quoted = "\"" + Daemon + "\"";
            string prefix = line.StartsWith(quoted, StringComparison.OrdinalIgnoreCase) ? quoted : Daemon;
            if (!line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                line.Length <= prefix.Length || !Char.IsWhiteSpace(line[prefix.Length])) return false;
            var args = line.Substring(prefix.Length).Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return args.Length == 2 && args[0] == "/subproc" &&
                (args[1] == "none" || (args[1].Length == 64 && args[1].All(Uri.IsHexDigit)));
        }
        private static bool CurrentParent(int pid)
        {
            Snapshot now = LocalService.Query();
            return now.State == ServiceState.Stopping && now.Pid == pid;
        }
        private static bool ValidImage(Process p)
        {
            return !p.HasExited && p.SessionId == 0 && SamePath(p.MainModule.FileName, Daemon);
        }
        public bool EndVerifiedWorker(int pid)
        {
            // The Tailscale Windows service supervises a single /subproc worker.
            // No raw PID is ever accepted from a caller, file, network or command line.
            try
            {
                if (!Installed || pid <= 0 || !CurrentParent(pid)) return false;
                using (Process parent = Process.GetProcessById(pid))
                {
                    IntPtr first = parent.Handle; // Keep a stable process handle while checking identity.
                    if (first == IntPtr.Zero || !ValidImage(parent)) return false;
                    var scope = new ManagementScope(@"\\.\root\cimv2", new ConnectionOptions { Timeout = TimeSpan.FromSeconds(5) });
                    var query = new ObjectQuery("SELECT ProcessId,ParentProcessId,CreationDate,CommandLine,ExecutablePath FROM Win32_Process WHERE Name='tailscaled.exe' AND ParentProcessId=" + pid);
                    var opts = new EnumerationOptions { Timeout = TimeSpan.FromSeconds(6), ReturnImmediately = true };
                    int candidate = 0; DateTime created = DateTime.MinValue;
                    using (var lookup = new ManagementObjectSearcher(scope, query, opts))
                    using (var found = lookup.Get())
                    {
                        foreach (ManagementObject child in found)
                        using (child)
                        {
                            if (Convert.ToInt32(child["ParentProcessId"]) != pid || !SamePath(child["ExecutablePath"] as string, Daemon) ||
                                !IsWorkerCommand(child["CommandLine"] as string)) continue;
                            if (candidate != 0) return false;
                            candidate = Convert.ToInt32(child["ProcessId"]);
                            created = ManagementDateTimeConverter.ToDateTime((string)child["CreationDate"]).ToUniversalTime();
                        }
                    }
                    if (candidate <= 0 || candidate == pid) return false;
                    using (Process worker = Process.GetProcessById(candidate))
                    {
                        IntPtr pinned = worker.Handle;
                        if (pinned == IntPtr.Zero || !ValidImage(worker) || worker.StartTime < parent.StartTime ||
                            Math.Abs((worker.StartTime.ToUniversalTime() - created).Ticks) >= 10 ||
                            parent.HasExited || !CurrentParent(pid) || worker.HasExited) return false;
                        worker.Kill();
                        worker.WaitForExit(3000);
                        return true;
                    }
                }
            }
            catch { return false; }
        }
        internal static bool IsAdmin()
        {
            using (var id = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }
        internal static ActionCode AdminRepair()
        {
            return AdminRepair(UiLanguage.Traditional);
        }
        internal static ActionCode AdminRepair(UiLanguage language)
        {
            if (!IsAdmin()) return ActionCode.NotAdmin;
            if (!Environment.UserInteractive) return ActionCode.Cancelled;
            bool first;
            using (var single = new Mutex(true, @"Global\TsLocalRepairAdmin_65D7C6B2", out first))
            {
                if (!first) return ActionCode.Busy;
                try { return Recovery.Run(new WindowsHost(delegate { return language; })); }
                finally { single.ReleaseMutex(); }
            }
        }
        internal static string RecoveryArgument(UiLanguage language)
        {
            switch (language)
            {
                case UiLanguage.Traditional: return "--service-recovery";
                case UiLanguage.Simplified: return "--service-recovery-zh-Hans";
                case UiLanguage.English: return "--service-recovery-en";
                default: throw new ArgumentOutOfRangeException("language");
            }
        }
        public ActionCode Elevate()
        {
            try
            {
                if (!Environment.UserInteractive) return ActionCode.Cancelled;
                UiLanguage language = getLanguage();
                if (IsAdmin()) return AdminRepair(language);
                var info = new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath, RecoveryArgument(language)) {
                    Verb = "runas", UseShellExecute = true, WorkingDirectory = Environment.SystemDirectory
                };
                using (var helper = Process.Start(info))
                {
                    if (helper == null) return ActionCode.Failed;
                    // Never terminate a helper in the middle of re-starting the service.
                    if (!helper.WaitForExit(120000)) return ActionCode.StillWorking;
                    return Enum.IsDefined(typeof(ActionCode), helper.ExitCode) ? (ActionCode)helper.ExitCode : ActionCode.Failed;
                }
            }
            catch (Win32Exception e) { return e.NativeErrorCode == 1223 ? ActionCode.Declined : ActionCode.Failed; }
            catch { return ActionCode.Failed; }
        }
    }
}
