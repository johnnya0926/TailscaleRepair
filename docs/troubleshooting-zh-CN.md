# Windows 上的 Tailscale 无法连接怎么办？

[繁中故障排除](troubleshooting-zh-TW.md)　·　[English troubleshooting guide](troubleshooting-en.md)　·　[项目首页](../README.md)　·　[繁体中文图文教程](README.md)　·　[下载与核对 SHA-256](https://github.com/johnnya0926/TailscaleRepair/releases/latest)

如果本机已经上线，只有某台 NAS 或某个共享文件夹打不开，请直接查看[远程访问检查](#已上线却连不上-nas)。如果是 Windows 服务无响应，请先看下表。

| 你看到的情况 | 先看这一节 |
| --- | --- |
| Windows 中的 Tailscale 服务一直显示“正在停止” | [服务卡住](#服务卡在正在停止) |
| 服务显示正在运行，但查询状态时超时 | [服务无响应](#服务正在运行但无响应) |
| 服务已停止、已禁用或启动失败 | [服务无法启动](#服务已停止或无法启动) |
| Tailscale 一直显示 Starting | [等待启动](#一直停在启动中) |
| 已断开连接、需要登录或等待设备审批 | [连接和账号](#断开连接或需要登录) |
| 本机显示已上线，却打不开 NAS 或远程桌面 | [远程访问](#已上线却连不上-nas) |

> [!WARNING]
> **如果只能通过这条 Tailscale 连接远程操作电脑，请选“否”。** 重启服务或强制结束卡住的子进程可能中断远程桌面、SSH 和文件传输，连接未必会自动恢复。请先保存工作、暂停传输，确保能在现场操作或通过其他方式重新连接。如果正在安装、更新或卸载 Tailscale，请等操作完成。

## 开始检查

本教程适用于非官方工具 TailscaleRepair v1.1.0。需要 Windows x64、.NET Framework 4.8，以及安装在默认位置的 Tailscale。请只在你有权管理的电脑上使用。

1. 从[版本下载页](https://github.com/johnnya0926/TailscaleRepair/releases/latest)下载 **TailscaleRepair.exe**。文件没有数字签名，请在下载目录中用 PowerShell 运行以下命令，核对结果和下载页列出的 SHA-256。如果不一致，请勿运行该文件。

   ~~~powershell
   Get-FileHash -Algorithm SHA256 -LiteralPath .\TailscaleRepair.exe
   ~~~

2. 双击文件开始检查。首次启动时，工具会根据 Windows 显示语言选择简体中文或繁体中文，其他语言默认显示英文。检查过程中或查看结果时，可以在主窗口右上角选择 <kbd>简中</kbd>、<kbd>繁中</kbd> 或 <kbd>English</kbd>，切换语言不会重新检查。
3. Windows 可能先请求管理员权限，提示语言由 Windows 决定。如果此时取消，可能会看到“尚未执行修复”。
4. 从 v1.0.1 起，如果复查后仍需修复，工具会单独询问是否继续。选择 <kbd>否</kbd>（默认）会保留服务现状。选择 <kbd>是</kbd> 后，工具会再次核对服务状态。v1.1.0 的修复确认窗口也能切换语言，仅对该窗口有效。

在主窗口手动选择语言后，工具会将偏好保存在 `%LOCALAPPDATA%\TailscaleRepair\language.txt`。文件只记录语言代码 `zh-Hans`、`zh-Hant` 或 `en`。如果无法写入，选择仅在本次运行时有效。

## 服务卡在“正在停止”

第一行显示 **服务卡在“正在停止”** 时，请确认没有安装、更新或卸载任务。允许修复后，工具会等待约 20 秒。服务正常停止后，工具会尝试将它重新启动。

如果服务仍然卡住，工具只有在核实服务和子进程身份后，才可能强制结束该子进程。看到“已停止自动修复”表示无法安全识别进程。请先保存工作，确认能重新登录后再重启 Windows。

## 服务正在运行但无响应

Windows 显示服务正在运行，本机状态查询仍可能超时。看到“连续两次查询超时”时，工具会准备修复。单次超时或普通查询错误不会直接触发重启。

如果你运行过 `tailscale status`，错误信息中同时包含 `local tailscaled` 和 `context deadline exceeded`，也可以从这里开始检查。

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

本工具由第三方独立开发，与 Tailscale Inc. 无隶属关系，未获其认可或赞助。工具不保证修复成功。依法不得排除或限制的责任仍然适用。[MIT 许可证](../LICENSE)　·　[许可及责任范围](../README.md#授權與責任範圍)
