# Tailscale on Windows won't connect

[繁體中文](troubleshooting-zh-TW.md) · [Project home](../README.md) · [Screenshots](README.md) · [Downloads and SHA-256](https://github.com/johnnya0926/TailscaleRepair/releases/latest)

If the Tailscale Windows service is not responding or is stuck on **Stopping**, this guide explains when a local restart may help. If your PC is already online and only one shared folder fails, go straight to [NAS and Remote Desktop checks](#tailscale-is-connected-but-i-cannot-reach-my-nas).

TailscaleRepair is an unofficial Windows utility. **The app is in Traditional Chinese.** Match the text on your screen with the labels below.

| What you see | Where to start |
| --- | --- |
| Service stuck on **Stopping** in Windows Services | [Wait for the service to stop](#tailscale-service-stuck-on-stopping) |
| Service shows **Running** but local status checks time out | [Check for repeated timeouts](#tailscale-windows-service-not-responding) |
| Service is stopped, disabled, or fails to start | [Distinguish a stopped service from a disabled one](#tailscale-service-stopped-or-fails-to-start) |
| Tailscale is stuck on **Starting** | [Check what is still starting](#tailscale-stuck-on-starting) |
| Disconnected, signed out, or awaiting approval | [Reconnect or sign in](#disconnected-or-waiting-for-approval) |
| Tailscale is connected but the NAS or remote desktop is unreachable | [Check the other device](#tailscale-is-connected-but-i-cannot-reach-my-nas) |

> [!WARNING]
> **Choose 否 (No) if Tailscale is your only way back into this PC.** A restart can interrupt Remote Desktop, SSH, and file transfers. Connections may stay down. Save your work, pause transfers, and arrange local access or a backup connection. Wait for any Tailscale installation, update, or removal to finish.

## Run a check

This guide covers v1.0.1 on Windows x64 with .NET Framework 4.8 and Tailscale installed in its default folder. Only run the tool on a PC you own or have permission to manage.

1. Get **TailscaleRepair.exe** from [GitHub Releases](https://github.com/johnnya0926/TailscaleRepair/releases/latest). The executable is unsigned. In PowerShell, run the following command from your download folder and compare the result with the SHA-256 for that release. Stop if the values differ.

   ~~~powershell
   Get-FileHash -Algorithm SHA256 -LiteralPath .\TailscaleRepair.exe
   ~~~

2. Double-click the file to check the local service. If Windows asks for administrator privileges and you decline, **尚未執行修復** means the repair did not run.
3. If the service still needs attention, the tool asks **你有權管理這台電腦，並要繼續修復嗎？** This asks whether you have permission to manage the PC and want to proceed. Choose <kbd>否</kbd> (No, the default) to leave the service alone, or <kbd>是</kbd> (Yes) to allow a repair attempt. The tool checks the service again before acting.

## Tailscale service stuck on Stopping

The first row reads **服務停在「正在停止」**. Once you approve the repair, the tool waits up to about 20 seconds for the service to stop. If it stops, the tool tries to start it again.

If it stays stuck, the tool may forcibly end a child process after verifying its identity. **已停止自動修復** means it could not safely identify the process and stopped the repair. Save your work and restart Windows only when you have a way back into the PC.

## Tailscale Windows service not responding

Windows can report **Running** while local status checks time out. **連續兩次查詢逾時** means two consecutive checks timed out. The tool asks for permission and checks again. A single timeout or a general query error does not trigger a restart on its own.

If you already ran `tailscale status` and the error mentions both `local tailscaled` and `context deadline exceeded`, start with this check.

<img src="prepare.png" width="548" alt="Simulated check showing two timeouts and a pending request for permission to repair">

If the same service still times out after confirmation, the tool tries a normal restart first. **服務仍未回應** means the service still did not respond. Wait and check again, then consult the [official Windows troubleshooting guide](https://tailscale.com/docs/reference/troubleshooting/windows) if the problem persists.

If you see **Tailscale 已恢復連線**, the orange first row records the earlier timeout. The second row shows what the tool did. The last row, **已上線**, means the local client reports that it is online. Retry the original task.

<img src="restored.png" width="548" alt="Simulated recovery showing an earlier timeout, a successful service restart and an online local client">

## Tailscale service stopped or fails to start

| App message | What it means and what to do |
| --- | --- |
| Windows 服務已停止 | The service is stopped. Approving a start may reconnect this PC to its previous Tailscale network. |
| 服務設定需要確認 | The service may be disabled or paused. Check with the administrator. The tool leaves the startup type unchanged. |
| 找不到 Tailscale | Check that the [Windows client](https://tailscale.com/docs/install/windows) is installed in `C:\Program Files\Tailscale`. |
| 服務需要進一步檢查 | Read the second row. If it says **服務未能啟動**, the start attempt failed. Record any error shown in Windows Services for your administrator. |

## Tailscale stuck on Starting

**服務仍在切換狀態** means the Windows service is still changing state. **Tailscale 仍在啟動** means the client is initializing. In either case, wait a little, then select <kbd>再檢查一次</kbd> (Check again). If the message persists, keep a copy of the result for troubleshooting.

## Disconnected or waiting for approval

- **Tailscale 尚未連線** means disconnected. To go online, open Tailscale from the Windows system tray and select **Connect**.
- **請重新登入 Tailscale** means you need to sign in through the Tailscale client. Once signed in, check again.
- **裝置仍待核准** means the device needs approval from your network administrator. Restarting the service cannot grant approval.

## Tailscale is connected but I cannot reach my NAS

**Tailscale 連線正常** and **Tailscale 已恢復連線** describe the local PC. The tool does not test your NAS or change firewall or access rules.

1. Check whether the remote device is online and your account is allowed to reach it.
2. Check whether file sharing on the NAS or Remote Desktop on the other PC is running.
3. If you can reach the device but see **Access denied**, check the sign-in account and permissions on the shared folder.

See [Tailscale's device connectivity guide](https://tailscale.com/docs/reference/troubleshooting/connectivity/connect-device-failure) for further checks.

---

**Sharing results.** Select <kbd>複製結果</kbd> (Copy results). Version 1.0.1 omits the local Tailscale IP from copied text. Screenshots may still show it. Review what you share and remove addresses, account details, device names, and keys.

This independent tool is not affiliated with or endorsed by Tailscale Inc. It cannot guarantee recovery. The [MIT license](../LICENSE) applies to this project. Any liability that cannot be excluded by law remains in effect.
