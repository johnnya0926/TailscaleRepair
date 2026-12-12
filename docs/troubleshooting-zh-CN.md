# Windows 上的 Tailscale 无法连接怎么办？

[繁中故障排除](troubleshooting-zh-TW.md)　·　[English troubleshooting guide](troubleshooting-en.md)　·　[项目首页](../README.md)　·　[繁体中文图文教程](README.md)　·　[下载与核对 SHA-256](https://github.com/johnnya0926/TailscaleRepair/releases/latest)

如果本机已经上线，只有某台 NAS 或某个共享文件夹打不开，请直接查看[远程访问检查](#已上线却连不上-nas)。如果是 Windows 服务无响应，请先看下表。

| 你看到的情况 | 先看这一节 |
| --- | --- |
| Windows 中的 Tailscale 服务一直显示“正在停止” | [服务卡住](#服务卡在正在停止) |
| 服务显示正在运行，但查询状态时超时 | [服务无响应](#服务正在运行但无响应) |
| [同时出现 `failed to connect to local tailscaled` 和 `context deadline exceeded`](#服务正在运行但无响应) | [先查本机服务状态](#服务正在运行但无响应) |
| 服务已停止、已禁用或启动失败 | [服务无法启动](#服务已停止或无法启动) |
| Tailscale 一直显示 Starting | [等待启动](#一直停在启动中) |
| 已断开连接、需要登录或等待设备审批 | [连接和账号](#断开连接或需要登录) |
| 本机显示已上线，却打不开 NAS 或远程桌面 | [远程访问](#已上线却连不上-nas) |

> [!WARNING]
> **如果只能通过这条 Tailscale 连接远程操作电脑，请选“否”。** 重启服务或强制结束卡住的子进程可能中断远程桌面、SSH 和文件传输，连接未必会自动恢复。请先保存工作、暂停传输，确保能在现场操作或通过其他方式重新连接。如果正在安装、更新或卸载 Tailscale，请等操作完成。

## Windows 安全警告

**请看提示文字，不要只凭颜色判断。** v1.1.0 的 `TailscaleRepair.exe` 没有数字签名。警告已经消失时，无需为了截图重新运行程序。

| 看到的提示 | 如何处理 |
| --- | --- |
| 未知发布者 | Windows 无法通过受信任的签名验证发布者身份。请先取消并核对文件。 |
| [SmartScreen](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation) 提示“Windows 已保护你的电脑”或无法识别应用 | 新文件可能尚未积累足够的信誉。请核对来源和版本。仍有疑问时不要运行。 |
| [用户帐户控制（UAC）](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/user-account-control/how-it-works) 询问是否允许更改设备 | 工具正在请求管理员权限。如果只想检查，请选“否”。即使授权，工具在操作服务之前仍会单独询问。 |
| 检测到具体威胁、文件已隔离或管理员阻止运行 | **立即停止。请勿关闭防护、添加排除项或还原隔离文件。** 查看 [Windows 安全中心的保护历史记录](https://support.microsoft.com/zh-cn/windows/security/windows-security/protection-history-in-the-windows-security-app)。单位设备请联系管理员。 |

### 不运行 EXE 也能核对文件

从本项目的 [v1.1.0 发布页](https://github.com/johnnya0926/TailscaleRepair/releases/tag/v1.1.0)下载 `TailscaleRepair.exe`。在下载目录打开普通 PowerShell，运行下面两行命令，与该版本的 [SHA256SUMS.txt](https://github.com/johnnya0926/TailscaleRepair/releases/download/v1.1.0/SHA256SUMS.txt) 核对。

~~~powershell
$expected = '75e845eb0091ae5e1665dd088496b304cc0942c53507ebe1979d9142768e5ad5'
(Get-FileHash -LiteralPath '.\TailscaleRepair.exe' -Algorithm SHA256 -ErrorAction Stop).Hash -eq $expected
~~~

**True** 只表示文件内容与公布的校验值相符，无法验证发布者身份或保证安全。**False 或报错** 时请勿运行。请核对文件名和版本。若仍不符，请丢弃文件并重新下载。其他版本请查看[对应发布页](https://github.com/johnnya0926/TailscaleRepair/releases)。

### 程序会执行哪些操作

[检查时](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/WindowsHost.cs)，工具读取 Windows 服务和安装信息，运行 `tailscale.exe status --json --peers=false`。查询超时后，它会尝试结束自己启动的这次查询。[同意修复后](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Engine.cs#L86-L136)，工具可启动或重启服务。如果服务在停止过程中持续卡住，工具可能会强制结束经核实的唯一工作子进程。工具不会自行上传诊断数据、修改防火墙或退出账号。用 `--check-only` 运行时不会请求管理员权限，也不会启动或停止服务。

[v1.1.0 完整源代码](https://github.com/johnnya0926/TailscaleRepair/tree/0479231cf9af5d55bb9a21e27553901c2967325d)　·　[下载源代码 ZIP](https://github.com/johnnya0926/TailscaleRepair/archive/refs/tags/v1.1.0.zip)　·　[界面和剪贴板操作](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/App.cs)

## 开始检查

本教程适用于非官方工具 TailscaleRepair v1.1.0。需要 Windows x64、.NET Framework 4.8，以及安装在默认位置的 Tailscale。请只在你有权管理的电脑上使用。

1. 请先[核对文件并阅读安全警告](#windows-安全警告)。若仍有疑问，请取消操作。
2. 双击文件开始检查。首次启动时，工具会根据 Windows 显示语言选择简体中文或繁体中文，其他语言默认显示英文。检查过程中或查看结果时，可以在主窗口右上角选择 <kbd>简中</kbd>、<kbd>繁中</kbd> 或 <kbd>English</kbd>，切换语言不会重新检查。
3. Windows 可能先请求管理员权限，提示语言由 Windows 决定。如果此时取消，可能会看到“尚未执行修复”。
4. 从 v1.0.1 起，如果复查后仍需修复，工具会单独询问是否继续。选择 <kbd>否</kbd>（默认）会保留服务现状。选择 <kbd>是</kbd> 后，工具会再次核对服务状态。v1.1.0 的修复确认窗口也能切换语言，仅对该窗口有效。

在主窗口手动选择语言后，工具会将偏好保存在 `%LOCALAPPDATA%\TailscaleRepair\language.txt`。文件只记录语言代码 `zh-Hans`、`zh-Hant` 或 `en`。如果无法写入，选择仅在本次运行时有效。

## 服务卡在“正在停止”

第一行显示 **服务卡在“正在停止”** 时，请确认没有安装、更新或卸载任务。允许修复后，工具会等待约 20 秒。服务正常停止后，工具会尝试将它重新启动。

如果服务仍然卡住，工具只有在核实服务和子进程身份后，才可能强制结束该子进程。看到“已停止自动修复”表示无法安全识别进程。请先保存工作，确认能重新登录后再重启 Windows。

## 服务正在运行但无响应

如果 `tailscale status` 的错误信息中同时包含 `local tailscaled` 和 `context deadline exceeded`，说明这次查询超时，仅凭这一点还无法确定服务卡住了。

按 <kbd>Win</kbd> + <kbd>R</kbd>，输入 `services.msc` 后按 <kbd>Enter</kbd>。找到 **Tailscale**，先看“状态”栏，无需点击停止或重新启动。如果服务已停止或无法启动，请看[服务启动问题](#服务已停止或无法启动)。**如果只能通过 Tailscale 远程操作，请先不要重启服务。**

Windows 显示服务正在运行，本机状态查询仍可能超时。看到“连续两次查询超时”时，工具会准备修复。单次超时或普通查询错误不会直接触发重启。

<img src="prepare-zh-CN.png" width="548" alt="模拟画面。连续两次查询超时，工具正在等待授权和服务响应">

同意修复后，如果同一服务仍然无响应，工具会先尝试正常重启。如果看到“服务仍无响应”，请稍后重试，并参考 [Tailscale 官方 Windows 故障排查指南](https://tailscale.com/docs/reference/troubleshooting/windows)。

如果看到“Tailscale 已恢复连接”，第一行的橙色感叹号记录的是修复前的超时。第二行说明工具做了什么。确认最后一行显示“已上线”后，再重试原来的操作。

<img src="restored-zh-CN.png" width="548" alt="模拟画面。第一行记录之前的超时，第二行显示已重启服务，第三行显示本机已上线">

## 服务已停止或无法启动

| 界面提示 | 下一步 |
| --- | --- |
| Windows 服务已停止 | 允许启动服务后，电脑可能会重新连接到原来的 Tailscale 网络。 |
| 需要确认服务设置 | 服务可能已禁用或暂停。请联系管理员确认，工具会保留原来的启动类型。 |
| 未找到 Tailscale | 确认已安装 [Windows 客户端](https://tailscale.com/docs/install/windows)，并检查安装目录是否为 `C:\Program Files\Tailscale`。 |
| 服务需要进一步检查 | 查看第二行。如果显示“服务启动失败”，请记下 Windows“服务”中的错误信息，交给管理员排查。 |

## 一直停在启动中

“服务仍在切换状态”表示 Windows 服务正在改变状态。“Tailscale 仍在启动”表示客户端还在初始化。请稍等片刻，再点 <kbd>重新检查</kbd>。如果提示一直不变，请记录标题和三行结果，交给管理员排查。

## 断开连接或需要登录

- **Tailscale 尚未连接**　如需上线，请从 Windows 系统托盘打开 Tailscale，选择“连接”。
- **请重新登录 Tailscale**　在 Tailscale 客户端中完成登录，再回到工具检查。
- **设备尚未获批**　请联系网络管理员批准这台电脑接入网络。重启服务无法代替审批。

## 已上线却连不上 NAS

“Tailscale 连接正常”或“Tailscale 已恢复连接”只表示本机报告已上线。如果仍然无法访问共享文件夹或远程桌面，请依次检查以下几项。

1. 目标设备是否已开机、上线，且你有权连接它？
2. NAS 的文件共享服务或远程电脑的远程桌面服务是否正在运行？
3. 如果能连接设备却收到“拒绝访问”，请核对登录账号和共享文件夹权限。

本工具不会测试远程设备，也不会更改防火墙或访问规则。更多步骤请参考 [Tailscale 官方设备连接指南](https://tailscale.com/docs/reference/troubleshooting/connectivity/connect-device-failure)。

---

需要帮助时，可点 <kbd>复制结果</kbd>。从 v1.0.1 起，复制的文字会省略本机 Tailscale IP，截图中仍可能包含 IP。分享前请遮挡账号、设备名称、IP 和密钥。点 <kbd>使用须知</kbd> 可查看操作风险和英文版 MIT 许可证原文。点 <kbd>完成</kbd> 关闭工具。

## 自愿反馈修复结果

无论问题是否解决，都可以[在 GitHub 反馈结果](https://github.com/johnnya0926/TailscaleRepair/issues/new?template=feedback-zh-cn.yml)。你可以跳过这一步，工具不会跟踪或自动上传修复结果。

**提交后内容会公开。** 请勿附上日志、截图、账号、设备名称、IP、密钥或其他私人信息。

---

本工具由第三方独立开发，与 Tailscale Inc. 无隶属关系，未获其认可或赞助。工具不保证修复成功。依法不得排除或限制的责任仍然适用。[MIT 许可证](../LICENSE)　·　[许可及责任范围](../README.md#授權與責任範圍)
