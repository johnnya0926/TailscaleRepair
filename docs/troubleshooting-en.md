# Tailscale on Windows won't connect

[繁中故障排除](troubleshooting-zh-TW.md) · [简中故障排查](troubleshooting-zh-CN.md) · [Project home](../README.md) · [Screenshots in Traditional Chinese](README.md) · [Downloads and SHA-256](https://github.com/johnnya0926/TailscaleRepair/releases/latest)

If the Tailscale Windows service is not responding or is stuck on **Stopping**, this guide explains when a local restart may help. If your PC is already online and only one shared folder fails, go straight to [NAS and Remote Desktop checks](#tailscale-is-connected-but-i-cannot-reach-my-nas).

To follow this guide in TailscaleRepair v1.1.0, select <kbd>English</kbd> at the top right. You can switch during a check or while reading the results without running the check again.

| What you see | Where to start |
| --- | --- |
| Service stuck on **Stopping** in Windows Services | [Wait for the service to stop](#tailscale-service-stuck-on-stopping) |
| Service shows **Running** but local status checks time out | [Check for repeated timeouts](#tailscale-windows-service-not-responding) |
| [Both `failed to connect to local tailscaled` and `context deadline exceeded` appear](#tailscale-windows-service-not-responding) | [Check the local service first](#tailscale-windows-service-not-responding) |
| Service is stopped, disabled, or fails to start | [Distinguish a stopped service from a disabled one](#tailscale-service-stopped-or-fails-to-start) |
| Tailscale is stuck on **Starting** | [Check what is still starting](#tailscale-stuck-on-starting) |
| Disconnected, signed out, or awaiting approval | [Reconnect or sign in](#disconnected-or-waiting-for-approval) |
| Tailscale is connected but the NAS or remote desktop is unreachable | [Check the other device](#tailscale-is-connected-but-i-cannot-reach-my-nas) |

> [!WARNING]
> **Choose No if Tailscale is your only way back into this PC.** Restarting the service or forcibly ending a stuck worker can interrupt Remote Desktop, SSH, and file transfers. Connections may stay down. Save your work, pause transfers, and arrange local access or a backup connection. Wait for any Tailscale installation, update, or removal to finish.

## Windows security warnings

**Use the wording of the warning to decide what to do.** The v1.1.0 release of `TailscaleRepair.exe` is unsigned. The color alone cannot identify the cause. If you dismissed the prompt, you do not need to rerun the app to capture it.

| Message | What to do |
| --- | --- |
| Unknown publisher | Windows cannot verify the publisher through a trusted signature. Cancel and check the source and file first. |
| [SmartScreen](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation) says “Windows protected your PC” or reports an unrecognized app | A new file may have limited reputation. Check its origin and version. If in doubt, leave it closed. |
| [User Account Control (UAC)](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/user-account-control/how-it-works) asks to make changes to your device | This is a request for administrator access. Choose **No** if you only want a check. Even if you grant access, v1.1.0 asks separately before changing the service. |
| A named threat, quarantine notice or administrator block | **Stop. Keep protection enabled.** Do not add an exclusion or restore a quarantined file. Check [Protection History in Windows Security](https://support.microsoft.com/en-us/windows/security/windows-security/protection-history-in-the-windows-security-app) or contact your administrator. |

### Verify the download without running the EXE

Download `TailscaleRepair.exe` from the [v1.1.0 release](https://github.com/johnnya0926/TailscaleRepair/releases/tag/v1.1.0). Open a normal PowerShell window in the download folder. These two lines compare the file with the SHA-256 published in [SHA256SUMS.txt](https://github.com/johnnya0926/TailscaleRepair/releases/download/v1.1.0/SHA256SUMS.txt).

~~~powershell
$expected = '75e845eb0091ae5e1665dd088496b304cc0942c53507ebe1979d9142768e5ad5'
(Get-FileHash -LiteralPath '.\TailscaleRepair.exe' -Algorithm SHA256 -ErrorAction Stop).Hash -eq $expected
~~~

**True** means the file matches the published checksum. It cannot prove publisher identity or guarantee safety. **False or an error** means you should stop. Check the filename and version. If the mismatch persists, discard the file and download it again from the project. For another version, use its [own release page](https://github.com/johnnya0926/TailscaleRepair/releases).

### What the app runs

[During a check](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/WindowsHost.cs), the app reads Windows service and installation details and runs `tailscale.exe status --json --peers=false`. On timeout, it may end the status query it launched. With `--check-only`, it never requests elevation or starts or stops the service.

[After you confirm a repair](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Engine.cs#L86-L136), it may start or restart the service. If the service stays stuck while stopping, it may terminate a single verified worker process. Remote access may drop. The tool does not upload diagnostics, sign you out or change firewall rules.

[Full v1.1.0 source](https://github.com/johnnya0926/TailscaleRepair/tree/0479231cf9af5d55bb9a21e27553901c2967325d) · [Download source ZIP](https://github.com/johnnya0926/TailscaleRepair/archive/refs/tags/v1.1.0.zip) · [UI and clipboard code](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/App.cs)

## Run a check

This unofficial tool requires Windows x64, .NET Framework 4.8, and Tailscale installed in its default folder. Only run the tool on a PC you own or have permission to manage.

1. [Check the file and review the warning](#windows-security-warnings) first. If you still have doubts, cancel.
2. Double-click the file to check the local service. On first launch, the app follows the Windows display language for Traditional and Simplified Chinese. It defaults to English for all other languages.
3. Windows may ask for administrator access in its own display language. If you decline, the tool may show **Repair did not start**.
4. Since v1.0.1, the tool asks for separate confirmation if the service still needs attention. Choose <kbd>No</kbd> (the default) to leave the service alone, or <kbd>Yes</kbd> to allow a repair attempt. The tool checks the service again before acting. In v1.1.0, you can change the language of the confirmation dialog without affecting the main window or the default choice.

The main window offers <kbd>繁中</kbd> (Traditional Chinese), <kbd>简中</kbd> (Simplified Chinese), and <kbd>English</kbd>. It saves only the selected language code (`zh-Hant`, `zh-Hans`, or `en`) in `%LOCALAPPDATA%\TailscaleRepair\language.txt`. If the app cannot write the file, your choice lasts for this session.

## Tailscale service stuck on Stopping

The first row reads **Service stuck on “Stopping”**. Once you approve the repair, the tool waits up to about 20 seconds for the service to stop. If it stops, the tool tries to start it again.

If it stays stuck, the tool may forcibly end a child process after verifying its identity. **Automatic repair stopped** means it could not safely identify the process and stopped the repair. Save your work and restart Windows only when you have a way back into the PC.

## Tailscale Windows service not responding

If `tailscale status` reports both `local tailscaled` and `context deadline exceeded`, the query timed out. That alone doesn't tell you whether the service is stuck.

Press <kbd>Win</kbd> + <kbd>R</kbd>, type `services.msc` and press <kbd>Enter</kbd>. Find **Tailscale** and read the **Status** column without stopping or restarting anything. If it's stopped or won't start, see [service startup problems](#tailscale-service-stopped-or-fails-to-start). **Do not restart the service if Tailscale is your only way back into this PC.**

Windows can report **Running** while local status checks time out. If you see **Two consecutive timeouts**, the tool asks for permission and checks again. A single timeout or a general query error does not trigger a restart on its own.

<img src="prepare-en.png" width="548" alt="Simulated check showing two timeouts and a pending request for permission to repair">

If the same service still times out after confirmation, the tool tries a normal restart first. If you see **Service not responding**, wait and check again, then consult the [official Windows troubleshooting guide](https://tailscale.com/docs/reference/troubleshooting/windows) if the problem persists.

If you see **Connection restored**, the orange first row records the earlier timeout. The second row shows what the tool did. When the last row reads **Online**, retry your original task.

<img src="restored-en.png" width="548" alt="Simulated recovery showing an earlier timeout, a successful service restart and an online local client">

## Tailscale service stopped or fails to start

| App message | What it means and what to do |
| --- | --- |
| Windows service stopped | Approving a start may reconnect this PC to its previous Tailscale network. |
| Check service settings | The service may be disabled or paused. Check with the administrator. The tool leaves the startup type unchanged. |
| Tailscale not found | Check that the [Windows client](https://tailscale.com/docs/install/windows) is installed in `C:\Program Files\Tailscale`. |
| Check the Windows service | Read the second row. If it says **Service failed to start**, record any error shown in Windows Services for your administrator. |

## Tailscale stuck on Starting

**Service changing state** refers to the Windows service. **Tailscale is starting** means the client is initializing. In either case, wait a little, then select <kbd>Check again</kbd>. If the message persists, keep a copy of the result for troubleshooting.

## Disconnected or waiting for approval

- **Tailscale is disconnected**. To go online, open Tailscale from the Windows system tray and select **Connect**.
- **Log in to Tailscale**. Sign in through the Tailscale client, then check again.
- **Device approval needed**. Ask your network administrator to approve the PC. Restarting the service cannot grant approval.

## Tailscale is connected but I cannot reach my NAS

**Tailscale is online** and **Connection restored** describe the local PC. The tool does not test your NAS or change firewall or access rules.

1. Check whether the remote device is online and your account is allowed to reach it.
2. Check whether file sharing on the NAS or Remote Desktop on the other PC is running.
3. If you can reach the device but see **Access denied**, check the sign-in account and permissions on the shared folder.

See [Tailscale's device connectivity guide](https://tailscale.com/docs/reference/troubleshooting/connectivity/connect-device-failure) for further checks.

---

Select <kbd>Copy results</kbd> to share a summary. Since v1.0.1, the copied text omits the local Tailscale IP. Screenshots may still show it. Review what you share and remove addresses, account details, device names, and keys. Select <kbd>Usage notes</kbd> for the risks and the original MIT license, which stays in English. Select <kbd>Done</kbd> to close the tool.

## Share your result (optional)

Whether or not the repair worked, you can [share your result on GitHub](https://github.com/johnnya0926/TailscaleRepair/issues/new?template=feedback-en.yml). You can skip this step. The tool does not track or automatically send repair results.

**Your submission will be public.** Leave out logs, screenshots, account details, device names, IP addresses, keys, and other private information.

---

This independent tool is not affiliated with or endorsed by Tailscale Inc. It cannot guarantee recovery. The [MIT license](../LICENSE) applies to this project. Any liability that cannot be excluded by law remains in effect.
