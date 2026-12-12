using System;
using System.Collections.Generic;

namespace LocalRepair
{
    // A successful Windows service start alone does not prove that the VPN is online.
    internal enum ServiceState { Missing, Disabled, Stopped, Starting, Stopping, Running, Other }
    internal enum Link { Healthy, Warnings, Offline, Disconnected, Login, Approval, Initializing, Timeout, Failed }
    internal enum ActionCode
    {
        None = 0, Start = 1, Restart = 2, RecoveredWorker = 3, Recheck = 4,
        Declined = 10, NotAdmin = 11, Unsafe = 12, StartFailed = 13, StopFailed = 14,
        Busy = 15, Failed = 16, StillWorking = 17, Cancelled = 18
    }
    internal enum Mark { Waiting, Working, Ok, Attention, Error }

    internal sealed class Snapshot
    {
        public readonly ServiceState State;
        public readonly int Pid;
        public Snapshot(ServiceState state, int pid = 0) { State = state; Pid = pid; }
        public bool Same(Snapshot other) { return other.State == State && other.Pid == Pid; }
    }
    internal sealed class Probe
    {
        public readonly Link State;
        public readonly string Address;
        public readonly int Alerts;
        public Probe(Link state, string address = "", int alerts = 0)
        { State = state; Address = address; Alerts = alerts; }
    }
    internal sealed class Display
    {
        public string Title = "正在檢查 Tailscale";
        public string Help = "先確認服務狀態，再檢查本機能否連上 Tailscale。";
        public string[] Values = { "等待檢查", "等待檢查", "等待檢查" };
        public Mark[] Marks = { Mark.Waiting, Mark.Waiting, Mark.Waiting };
        public Mark Level = Mark.Working;
        public bool Done;
        public int ExitCode = 1;
        public Display Copy()
        {
            Display d = (Display)MemberwiseClone();
            d.Values = (string[])Values.Clone(); d.Marks = (Mark[])Marks.Clone();
            return d;
        }
    }
    internal interface IMachine
    {
        bool Installed { get; }
        Snapshot ReadService();
        Probe Check(int ms);
        bool ConfirmRepair(ServiceState state);
        void Pause(int ms);
        void Start();
        void Stop();
        bool EndVerifiedWorker(int pid);
        ActionCode Elevate();
    }

    internal static class Recovery
    {
        // Both callers inspect the live state. An elevated process accepts no paths, PIDs or commands.
        public static Snapshot Settle(IMachine m, ServiceState transient, int seconds)
        {
            Snapshot s = m.ReadService();
            for (int i = 0; i < seconds * 2 && s.State == transient; i++)
            { m.Pause(500); s = m.ReadService(); }
            return s;
        }
        private static ActionCode EnsureStarted(IMachine m, ActionCode success)
        {
            try
            {
                Snapshot s = m.ReadService();
                if (s.State == ServiceState.Stopped)
                {
                    try { m.Start(); }
                    catch { if (m.ReadService().State == ServiceState.Stopped) return ActionCode.StartFailed; }
                }
                s = Settle(m, ServiceState.Starting, 16);
                return s.State == ServiceState.Running ? success : ActionCode.StartFailed;
            }
            catch { return ActionCode.StartFailed; }
        }
        public static ActionCode Run(IMachine m)
        {
            if (!m.Installed) return ActionCode.Unsafe;
            Snapshot initial = m.ReadService();
            if (initial.State == ServiceState.Starting) return ActionCode.Recheck;
            if (initial.State != ServiceState.Running && initial.State != ServiceState.Stopping && initial.State != ServiceState.Stopped)
                return ActionCode.Unsafe;
            if (initial.State != ServiceState.Stopped && initial.Pid <= 0) return ActionCode.Unsafe;
            // Recheck after UAC and again after confirmation. A slow or replaced service
            // must not be restarted based on stale observations.
            if (initial.State == ServiceState.Running &&
                (m.Check(8000).State != Link.Timeout || !initial.Same(m.ReadService()))) return ActionCode.Recheck;
            if (!m.ConfirmRepair(initial.State)) return ActionCode.Cancelled;
            if (!m.Installed || !initial.Same(m.ReadService())) return ActionCode.Recheck;
            if (initial.State == ServiceState.Stopped) return EnsureStarted(m, ActionCode.Start);
            if (initial.State == ServiceState.Running)
            {
                if (m.Check(8000).State != Link.Timeout || !initial.Same(m.ReadService())) return ActionCode.Recheck;
                try { m.Stop(); }
                catch
                {
                    Snapshot current = m.ReadService();
                    if (current.State == ServiceState.Running) return ActionCode.StopFailed;
                }
            }
            ActionCode action = ActionCode.Restart;
            try
            {
                Snapshot after = Settle(m, ServiceState.Stopping, 20);
                if (after.State == ServiceState.Stopping)
                {
                    bool ended = after.Pid == initial.Pid && m.EndVerifiedWorker(initial.Pid);
                    if (ended) action = ActionCode.RecoveredWorker;
                    after = Settle(m, ServiceState.Stopping, ended ? 12 : 3);
                    if (after.State == ServiceState.Stopping)
                        return ended ? ActionCode.StopFailed : ActionCode.Unsafe;
                }
                if (after.State == ServiceState.Running && after.Pid == initial.Pid)
                    return ActionCode.StopFailed;
                return EnsureStarted(m, action);
            }
            catch
            {
                // Even when verification fails, do not strand a service which finished stopping.
                try
                {
                    if (m.ReadService().State == ServiceState.Stopped) return EnsureStarted(m, action);
                }
                catch { }
                return ActionCode.Failed;
            }
        }
    }

    internal sealed class Engine
    {
        private readonly IMachine m;
        private readonly Action<Display> update;
        private readonly Display d = new Display();
        private readonly bool checkOnly;
        public Engine(IMachine host, Action<Display> render, bool readOnly)
        { m = host; update = render; checkOnly = readOnly; }
        private void Row(int i, Mark mark, string info)
        {
            d.Values[i] = info; d.Marks[i] = mark;
            if (update != null) update(d.Copy());
        }
        private Display Finish(Mark level, string title, string help)
        {
            d.Title = title; d.Help = help; d.Level = level; d.Done = true;
            d.ExitCode = level == Mark.Ok ? 0 : (level == Mark.Attention ? 2 : 3);
            for (int i = 0; i < d.Marks.Length; ++i)
                if (d.Marks[i] == Mark.Waiting) d.Values[i] = "未執行";
                else if (d.Marks[i] == Mark.Working) { d.Marks[i] = level; d.Values[i] = "尚未完成"; }
            return d.Copy();
        }
        private Display Report(Probe p, bool repaired)
        {
            string ip = String.IsNullOrEmpty(p.Address) ? "" : "   ·   " + p.Address;
            string tip = repaired ? "已恢復服務。原有的帳號與網路設定都已保留。" : "服務與連線都正常。已保留目前的連線與設定。";
            switch (p.State)
            {
                case Link.Healthy:
                    Row(2, Mark.Ok, "已上線" + ip);
                    return Finish(Mark.Ok, repaired ? "Tailscale 已恢復連線" : "Tailscale 連線正常", tip);
                case Link.Warnings:
                    Row(2, Mark.Attention, "已上線，另有 " + p.Alerts + " 項提醒");
                    return Finish(Mark.Attention, "已連線，有健康提醒", "請從系統匣開啟 Tailscale 查看提醒。工具已保留連線。");
                case Link.Login:
                    Row(2, Mark.Attention, "需要登入");
                    return Finish(Mark.Attention, "請重新登入 Tailscale", "請從右下角系統匣開啟 Tailscale，登入後再檢查一次。");
                case Link.Approval:
                    Row(2, Mark.Attention, "等待裝置核准");
                    return Finish(Mark.Attention, "裝置仍待核准", "請由網路管理員核准這台電腦，再檢查一次。");
                case Link.Disconnected:
                    Row(2, Mark.Attention, "目前已中斷連線");
                    return Finish(Mark.Attention, "Tailscale 尚未連線", "工具已保留中斷狀態。若要連線，請在系統匣的 Tailscale 選單按「連線」。");
                case Link.Offline:
                    Row(2, Mark.Attention, "尚未確認上線");
                    return Finish(Mark.Attention, "服務有回應，連線未就緒", "請確認網際網路可以使用，稍後再檢查一次。");
                case Link.Initializing:
                    Row(2, Mark.Attention, "仍在初始化");
                    return Finish(Mark.Attention, "Tailscale 仍在啟動", "請開啟 Tailscale，等待幾秒鐘後再檢查一次。");
                case Link.Timeout:
                    Row(2, Mark.Error, "狀態查詢逾時");
                    return Finish(Mark.Error, "服務仍未回應", "請稍後重試。若問題持續，請先儲存工作，再重新啟動 Windows。");
                default:
                    Row(2, Mark.Attention, "無法讀取狀態");
                    return Finish(Mark.Attention, "無法確認連線狀態", "請確認 Tailscale 能正常開啟，並使用登入 Tailscale 的 Windows 帳號執行。");
            }
        }
        private Display RepairFailed(ActionCode a)
        {
            if (a == ActionCode.Cancelled)
            {
                Row(1, Mark.Attention, "已取消修復");
                return Finish(Mark.Attention, "已保留服務現況", "工具沒有操作服務。請先儲存工作並確認有備用連線方式，再重新檢查。");
            }
            if (a == ActionCode.Declined || a == ActionCode.NotAdmin)
            {
                Row(1, Mark.Attention, "沒有管理員權限");
                return Finish(Mark.Attention, "尚未執行修復", "Windows 未授權操作服務。請先確認有權管理這台電腦，再決定是否重試。");
            }
            if (a == ActionCode.Busy || a == ActionCode.StillWorking)
            {
                Row(1, Mark.Attention, "另一個修復程序執行中");
                return Finish(Mark.Attention, "修復仍在進行", "請稍後再檢查一次，避免重複啟動服務。");
            }
            if (a == ActionCode.Unsafe)
            {
                Row(1, Mark.Attention, "無法確認服務程序");
                return Finish(Mark.Attention, "已停止自動修復", "無法安全辨識卡住的程序。請儲存工作，再重新啟動 Windows。");
            }
            Row(1, Mark.Error, a == ActionCode.StartFailed ? "服務未能啟動" :
                a == ActionCode.StopFailed ? "服務未能停止" : "未能完成修復");
            return Finish(Mark.Error, "服務需要進一步檢查", "請在 Windows「服務」中確認 Tailscale 狀態。若服務仍然卡住，請儲存工作後重新開機。");
        }
        private Probe Verify(bool afterRepair)
        {
            Probe p = null;
            for (int i = 0; i < (afterRepair ? 7 : 1); ++i)
            {
                if (i > 0) m.Pause(1750);
                p = m.Check(4500);
                if (p.State != Link.Failed && p.State != Link.Initializing && p.State != Link.Offline && p.State != Link.Timeout) break;
                if (i >= 2 && p.State == Link.Timeout) break;
            }
            return p;
        }
        public Display Run()
        {
            try
            {
                Row(0, Mark.Working, "正在檢查 Windows 服務");
                Snapshot s = m.ReadService();
                if (s.State == ServiceState.Missing || !m.Installed)
                {
                    Row(0, Mark.Error, "未找到標準安裝");
                    return Finish(Mark.Error, "找不到 Tailscale", "此工具適用於安裝在 C:\\Program Files\\Tailscale 的 Windows 版本。請先確認安裝。");
                }
                if (s.State == ServiceState.Disabled || s.State == ServiceState.Other)
                {
                    Row(0, Mark.Attention, "服務已停用或暫停");
                    return Finish(Mark.Attention, "服務設定需要確認", "工具會保留現有設定。請在 Windows「服務」中確認 Tailscale 是否應該啟用。");
                }
                if (s.State == ServiceState.Starting) s = Recovery.Settle(m, ServiceState.Starting, 10);
                if (s.State == ServiceState.Stopping) s = Recovery.Settle(m, ServiceState.Stopping, 3);
                if (s.State == ServiceState.Running)
                {
                    Row(0, Mark.Working, "正在等候本機回應");
                    Probe p = m.Check(7500);
                    if (p.State == Link.Timeout)
                    {
                        Row(0, Mark.Working, "首次逾時，正在複查");
                        m.Pause(1250); p = m.Check(8000);
                    }
                    else if (p.State == Link.Initializing || p.State == Link.Offline || p.State == Link.Failed)
                    {
                        // Never promote one ambiguous error followed by a single timeout to a restart.
                        m.Pause(1200);
                        Probe again = m.Check(6000);
                        if (again.State != Link.Timeout) p = again;
                    }
                    if (p.State != Link.Timeout)
                    {
                        Row(0, p.State == Link.Failed ? Mark.Attention : Mark.Ok, p.State == Link.Failed ? "服務執行中" : "服務回應正常");
                        Row(1, Mark.Ok, p.State == Link.Failed ? "保留目前狀態" : "無須重啟服務");
                        return Report(p, false);
                    }
                    if (!s.Same(m.ReadService()))
                    {
                        Row(0, Mark.Attention, "偵測到服務變更");
                        return Finish(Mark.Attention, "服務狀態已改變", "請等候 Tailscale 完成啟動，再檢查一次。");
                    }
                    Row(0, Mark.Attention, "連續兩次查詢逾時");
                }
                else if (s.State == ServiceState.Stopped) Row(0, Mark.Attention, "Windows 服務已停止");
                else if (s.State == ServiceState.Stopping) Row(0, Mark.Attention, "服務停在「正在停止」");
                else return Finish(Mark.Attention, "服務仍在切換狀態", "稍後再檢查一次。工具沒有更改設定。");
                if (checkOnly) return Finish(Mark.Attention, "服務需要修復", "本次只檢查狀態，未變更服務。");
                d.Title = "準備修復 Tailscale";
                d.Help = "修復可能中斷遠端操作與檔案傳輸。請先儲存工作，確認有權管理這台電腦及其他連回方式。";
                Row(1, Mark.Working, "等待授權與服務回應");
                ActionCode a = m.Elevate();
                if (a != ActionCode.Start && a != ActionCode.Restart && a != ActionCode.RecoveredWorker && a != ActionCode.Recheck)
                    return RepairFailed(a);
                Row(1, Mark.Ok, a == ActionCode.Start ? "已啟動服務" : a == ActionCode.RecoveredWorker ?
                    "已結束卡住的子程序並重啟" : a == ActionCode.Restart ? "已重新啟動服務" : "狀態有變，已略過重啟");
                d.Title = "正在確認連線"; d.Help = "正在等候 Tailscale 回報這台電腦的上線狀態。";
                Row(2, Mark.Working, "正在確認上線狀態");
                return Report(Verify(true), a != ActionCode.Recheck);
            }
            catch { return Finish(Mark.Error, "檢查未完成", "無法取得 Windows 服務狀態。請確認 Tailscale 已安裝，稍後再試。"); }
        }
    }
}
