using System;
using System.Collections.Generic;
using System.Globalization;

namespace LocalRepair
{
    // Translate only when rendering. Keep the original state and diagnostic values intact.
    internal static class UiStrings
    {
        private const string Online = "已上線";
        private const string AddressSeparator = "   ·   ";
        private const string WarningStart = "已上線，另有 ";
        private const string WarningEnd = " 項提醒";

        private static readonly Dictionary<string, string> English =
            new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "正在檢查 Tailscale", "Checking Tailscale" },
            { "先確認服務狀態，再檢查本機能否連上 Tailscale。", "Checking the Windows service and this computer’s connection to Tailscale." },
            { "等待檢查", "Waiting" },
            { "未執行", "Skipped" },
            { "尚未完成", "Incomplete" },

            // Connection results
            { Online, "Online" },
            { "Tailscale 已恢復連線", "Connection restored" },
            { "已恢復服務。原有的帳號與網路設定都已保留。", "The service is back online. Your account and network settings are unchanged." },
            { "Tailscale 連線正常", "Tailscale is online" },
            { "服務與連線都正常。已保留目前的連線與設定。", "The service and connection are working. No settings were changed." },
            { "已連線，有健康提醒", "Online with warnings" },
            { "請從系統匣開啟 Tailscale 查看提醒。工具已保留連線。", "Your connection is still active. Open Tailscale in the system tray to review the warnings." },
            { "需要登入", "Login required" },
            { "請重新登入 Tailscale", "Log in to Tailscale" },
            { "請從右下角系統匣開啟 Tailscale，登入後再檢查一次。", "Open Tailscale in the system tray, log in, then check again." },
            { "等待裝置核准", "Waiting for device approval" },
            { "裝置仍待核准", "Device approval needed" },
            { "請由網路管理員核准這台電腦，再檢查一次。", "Ask your network administrator to approve this computer, then check again." },
            { "目前已中斷連線", "Disconnected" },
            { "Tailscale 尚未連線", "Tailscale is disconnected" },
            { "工具已保留中斷狀態。若要連線，請在系統匣的 Tailscale 選單按「連線」。", "Tailscale was left disconnected. To go online, open its system tray menu and select Connect." },
            { "尚未確認上線", "Online status unconfirmed" },
            { "服務有回應，連線未就緒", "Connection not ready" },
            { "請確認網際網路可以使用，稍後再檢查一次。", "The service is responding. Check your internet connection and try again shortly." },
            { "仍在初始化", "Still initializing" },
            { "Tailscale 仍在啟動", "Tailscale is starting" },
            { "請開啟 Tailscale，等待幾秒鐘後再檢查一次。", "Open Tailscale, wait a few seconds, then check again." },
            { "狀態查詢逾時", "Status check timed out" },
            { "服務仍未回應", "Service not responding" },
            { "請稍後重試。若問題持續，請先儲存工作，再重新啟動 Windows。", "Try again shortly. If the problem persists, save your work and restart Windows." },
            { "無法讀取狀態", "Could not read status" },
            { "無法確認連線狀態", "Connection status unknown" },
            { "請確認 Tailscale 能正常開啟，並使用登入 Tailscale 的 Windows 帳號執行。", "Make sure Tailscale opens and run this tool with the Windows account you use for Tailscale." },

            // Repair outcomes
            { "已取消修復", "Repair canceled" },
            { "已保留服務現況", "Service left unchanged" },
            { "工具沒有操作服務。請先儲存工作並確認有備用連線方式，再重新檢查。", "No changes were made. Save your work and make sure you have another way to connect before trying again." },
            { "沒有管理員權限", "Administrator access required" },
            { "尚未執行修復", "Repair did not start" },
            { "Windows 未授權操作服務。請先確認有權管理這台電腦，再決定是否重試。", "Windows did not grant access. Check that you have permission to manage this computer before trying again." },
            { "另一個修復程序執行中", "Another repair is running" },
            { "修復仍在進行", "Repair in progress" },
            { "請稍後再檢查一次，避免重複啟動服務。", "Wait for the current repair to finish before checking again." },
            { "無法確認服務程序", "Could not verify service process" },
            { "已停止自動修復", "Automatic repair stopped" },
            { "無法安全辨識卡住的程序。請儲存工作，再重新啟動 Windows。", "The tool could not safely identify the stuck process. Save your work and restart Windows." },
            { "服務未能啟動", "Service failed to start" },
            { "服務未能停止", "Service failed to stop" },
            { "未能完成修復", "Repair failed" },
            { "服務需要進一步檢查", "Check the Windows service" },
            { "請在 Windows「服務」中確認 Tailscale 狀態。若服務仍然卡住，請儲存工作後重新開機。", "Check Tailscale in Windows Services. If it is still stuck, save your work and restart Windows." },

            // Local service checks
            { "正在檢查 Windows 服務", "Checking the Windows service" },
            { "未找到標準安裝", "Standard installation not found" },
            { "找不到 Tailscale", "Tailscale not found" },
            { @"此工具適用於安裝在 C:\Program Files\Tailscale 的 Windows 版本。請先確認安裝。", @"Check that Tailscale for Windows is installed in C:\Program Files\Tailscale." },
            { "服務已停用或暫停", "Service disabled or paused" },
            { "服務設定需要確認", "Check service settings" },
            { "工具會保留現有設定。請在 Windows「服務」中確認 Tailscale 是否應該啟用。", "No settings were changed. Open Windows Services to check whether Tailscale should be enabled." },
            { "正在等候本機回應", "Waiting for the local service" },
            { "首次逾時，正在複查", "First check timed out. Retrying…" },
            { "服務執行中", "Service running" },
            { "服務回應正常", "Service responding" },
            { "保留目前狀態", "No changes made" },
            { "無須重啟服務", "No restart needed" },
            { "偵測到服務變更", "Service change detected" },
            { "服務狀態已改變", "Service status changed" },
            { "請等候 Tailscale 完成啟動，再檢查一次。", "Wait for Tailscale to finish starting, then check again." },
            { "連續兩次查詢逾時", "Two consecutive timeouts" },
            { "Windows 服務已停止", "Windows service stopped" },
            { "服務停在「正在停止」", "Service stuck on “Stopping”" },
            { "服務仍在切換狀態", "Service changing state" },
            { "稍後再檢查一次。工具沒有更改設定。", "Check again in a moment. No settings were changed." },
            { "服務需要修復", "Service needs repair" },
            { "本次只檢查狀態，未變更服務。", "This was a read-only check. The service was left unchanged." },

            // Repair, verification and unexpected errors
            { "準備修復 Tailscale", "Ready to repair Tailscale" },
            { "修復可能中斷遠端操作與檔案傳輸。請先儲存工作，確認有權管理這台電腦及其他連回方式。", "Remote sessions and transfers may stop. Save your work, check your permissions and have another way to connect." },
            { "等待授權與服務回應", "Awaiting approval and response" },
            { "已啟動服務", "Service started" },
            { "已結束卡住的子程序並重啟", "Ended stuck worker and restarted" },
            { "已重新啟動服務", "Service restarted" },
            { "狀態有變，已略過重啟", "Status changed, restart skipped" },
            { "正在確認連線", "Checking connection" },
            { "正在等候 Tailscale 回報這台電腦的上線狀態。", "Waiting for Tailscale to confirm that this computer is online." },
            { "正在確認上線狀態", "Checking online status" },
            { "檢查未完成", "Check incomplete" },
            { "無法取得 Windows 服務狀態。請確認 Tailscale 已安裝，稍後再試。", "Could not check the Windows service. Make sure Tailscale is installed and try again later." },
            { "無法完成檢查", "Could not finish the check" },
            { "請關閉本工具，稍後重新開啟。", "Close this tool and open it again later." }
        };

        private static readonly Dictionary<string, string> Simplified =
            new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "正在檢查 Tailscale", "正在检查 Tailscale" },
            { "先確認服務狀態，再檢查本機能否連上 Tailscale。", "先确认服务状态，再检查本机能否连接到 Tailscale。" },
            { "等待檢查", "等待检查" },
            { "未執行", "未执行" },
            { "尚未完成", "未完成" },

            // Connection results
            { Online, "已上线" },
            { "Tailscale 已恢復連線", "Tailscale 已恢复连接" },
            { "已恢復服務。原有的帳號與網路設定都已保留。", "服务已恢复。原有的账号和网络设置均已保留。" },
            { "Tailscale 連線正常", "Tailscale 连接正常" },
            { "服務與連線都正常。已保留目前的連線與設定。", "服务和连接均正常。已保留当前连接和设置。" },
            { "已連線，有健康提醒", "已连接，有健康提醒" },
            { "請從系統匣開啟 Tailscale 查看提醒。工具已保留連線。", "请从系统托盘打开 Tailscale 查看提醒。工具已保留当前连接。" },
            { "需要登入", "需要登录" },
            { "請重新登入 Tailscale", "请重新登录 Tailscale" },
            { "請從右下角系統匣開啟 Tailscale，登入後再檢查一次。", "请从右下角的系统托盘打开 Tailscale，登录后再检查一次。" },
            { "等待裝置核准", "等待设备审批" },
            { "裝置仍待核准", "设备尚未获批" },
            { "請由網路管理員核准這台電腦，再檢查一次。", "请联系网络管理员批准这台电脑接入网络，然后再检查一次。" },
            { "目前已中斷連線", "当前已断开连接" },
            { "Tailscale 尚未連線", "Tailscale 尚未连接" },
            { "工具已保留中斷狀態。若要連線，請在系統匣的 Tailscale 選單按「連線」。", "工具已保留断开状态。如需连接，请在系统托盘的 Tailscale 菜单中选择“连接”。" },
            { "尚未確認上線", "尚未确认上线" },
            { "服務有回應，連線未就緒", "服务有响应，连接尚未就绪" },
            { "請確認網際網路可以使用，稍後再檢查一次。", "请确认能访问互联网，稍后再检查一次。" },
            { "仍在初始化", "仍在初始化中" },
            { "Tailscale 仍在啟動", "Tailscale 仍在启动" },
            { "請開啟 Tailscale，等待幾秒鐘後再檢查一次。", "请打开 Tailscale，等待几秒钟后再检查一次。" },
            { "狀態查詢逾時", "状态查询超时" },
            { "服務仍未回應", "服务仍无响应" },
            { "請稍後重試。若問題持續，請先儲存工作，再重新啟動 Windows。", "请稍后重试。如果问题仍然存在，请先保存工作，再重启 Windows。" },
            { "無法讀取狀態", "无法读取状态" },
            { "無法確認連線狀態", "无法确认连接状态" },
            { "請確認 Tailscale 能正常開啟，並使用登入 Tailscale 的 Windows 帳號執行。", "请确认 Tailscale 能正常打开，并使用登录 Tailscale 的 Windows 账号运行本工具。" },

            // Repair outcomes
            { "已取消修復", "已取消修复" },
            { "已保留服務現況", "已保留当前服务状态" },
            { "工具沒有操作服務。請先儲存工作並確認有備用連線方式，再重新檢查。", "工具未对服务执行任何操作。请先保存工作并确认有备用连接方式，再重新检查。" },
            { "沒有管理員權限", "没有管理员权限" },
            { "尚未執行修復", "尚未执行修复" },
            { "Windows 未授權操作服務。請先確認有權管理這台電腦，再決定是否重試。", "Windows 未授予操作服务的权限。请先确认有权管理这台电脑，再决定是否重试。" },
            { "另一個修復程序執行中", "另一个修复进程正在运行" },
            { "修復仍在進行", "修复仍在进行" },
            { "請稍後再檢查一次，避免重複啟動服務。", "请稍后再检查一次，避免重复启动服务。" },
            { "無法確認服務程序", "无法确认服务进程" },
            { "已停止自動修復", "已停止自动修复" },
            { "無法安全辨識卡住的程序。請儲存工作，再重新啟動 Windows。", "无法安全识别卡住的进程。请先保存工作，再重启 Windows。" },
            { "服務未能啟動", "服务启动失败" },
            { "服務未能停止", "服务停止失败" },
            { "未能完成修復", "修复失败" },
            { "服務需要進一步檢查", "服务需要进一步检查" },
            { "請在 Windows「服務」中確認 Tailscale 狀態。若服務仍然卡住，請儲存工作後重新開機。", "请在 Windows“服务”中检查 Tailscale 的状态。如果服务仍然卡住，请保存工作后重启电脑。" },

            // Local service checks
            { "正在檢查 Windows 服務", "正在检查 Windows 服务" },
            { "未找到標準安裝", "未找到标准安装" },
            { "找不到 Tailscale", "未找到 Tailscale" },
            { @"此工具適用於安裝在 C:\Program Files\Tailscale 的 Windows 版本。請先確認安裝。", @"请确认已将 Windows 版 Tailscale 安装在 C:\Program Files\Tailscale。" },
            { "服務已停用或暫停", "服务已禁用或暂停" },
            { "服務設定需要確認", "需要确认服务设置" },
            { "工具會保留現有設定。請在 Windows「服務」中確認 Tailscale 是否應該啟用。", "工具已保留现有设置。请在 Windows“服务”中确认是否应启用 Tailscale。" },
            { "正在等候本機回應", "正在等待本机响应" },
            { "首次逾時，正在複查", "首次超时，正在重新检查" },
            { "服務執行中", "服务正在运行" },
            { "服務回應正常", "服务响应正常" },
            { "保留目前狀態", "保留当前状态" },
            { "無須重啟服務", "无需重启服务" },
            { "偵測到服務變更", "检测到服务状态变化" },
            { "服務狀態已改變", "服务状态已更改" },
            { "請等候 Tailscale 完成啟動，再檢查一次。", "请等待 Tailscale 启动完成，再检查一次。" },
            { "連續兩次查詢逾時", "连续两次查询超时" },
            { "Windows 服務已停止", "Windows 服务已停止" },
            { "服務停在「正在停止」", "服务卡在“正在停止”" },
            { "服務仍在切換狀態", "服务仍在切换状态" },
            { "稍後再檢查一次。工具沒有更改設定。", "请稍后再检查一次。工具未更改设置。" },
            { "服務需要修復", "服务需要修复" },
            { "本次只檢查狀態，未變更服務。", "本次仅检查状态，未更改服务。" },

            // Repair, verification and unexpected errors
            { "準備修復 Tailscale", "准备修复 Tailscale" },
            { "修復可能中斷遠端操作與檔案傳輸。請先儲存工作，確認有權管理這台電腦及其他連回方式。", "修复可能中断远程操作和文件传输。请先保存工作，确认有权管理这台电脑，并确保可以通过其他方式重新连接。" },
            { "等待授權與服務回應", "等待授权和服务响应" },
            { "已啟動服務", "已启动服务" },
            { "已結束卡住的子程序並重啟", "已结束卡住的子进程并重启服务" },
            { "已重新啟動服務", "已重启服务" },
            { "狀態有變，已略過重啟", "状态已变，已跳过重启" },
            { "正在確認連線", "正在确认连接" },
            { "正在等候 Tailscale 回報這台電腦的上線狀態。", "正在等待 Tailscale 确认这台电脑是否已上线。" },
            { "正在確認上線狀態", "正在确认在线状态" },
            { "檢查未完成", "检查未完成" },
            { "無法取得 Windows 服務狀態。請確認 Tailscale 已安裝，稍後再試。", "无法获取 Windows 服务状态。请确认已安装 Tailscale，稍后再试。" },
            { "無法完成檢查", "无法完成检查" },
            { "請關閉本工具，稍後重新開啟。", "请关闭本工具，稍后重新打开。" }
        };

        internal static string Translate(string text, UiLanguage language)
        {
            if (language == UiLanguage.Traditional || String.IsNullOrEmpty(text)) return text;
            var translations = language == UiLanguage.English ? English : Simplified;
            string value;
            if (translations.TryGetValue(text, out value)) return value;

            if (text.StartsWith(Online + AddressSeparator, StringComparison.Ordinal))
            {
                string ip = text.Substring(Online.Length + AddressSeparator.Length);
                return String.IsNullOrWhiteSpace(ip) ? translations[Online] : translations[Online] + AddressSeparator + ip;
            }
            if (text.StartsWith(WarningStart, StringComparison.Ordinal) && text.EndsWith(WarningEnd, StringComparison.Ordinal))
            {
                int length = text.Length - WarningStart.Length - WarningEnd.Length;
                int count;
                if (length > 0 && Int32.TryParse(text.Substring(WarningStart.Length, length), NumberStyles.None,
                    CultureInfo.InvariantCulture, out count))
                {
                    string number = count.ToString(CultureInfo.InvariantCulture);
                    return language == UiLanguage.English
                        ? "Online with " + number + (count == 1 ? " warning" : " warnings")
                        : "已上线，另有 " + number + " 项提醒";
                }
            }
            return text;
        }
    }
}
