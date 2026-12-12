# ![Tailscale 一鍵修復工具（非官方） / Tailscale 一键修复工具（非官方） / Tailscale One-Click Repair (Unofficial)](docs/title.svg)

**[繁中故障排除](docs/troubleshooting-zh-TW.md)**　·　**[简中故障排查](docs/troubleshooting-zh-CN.md)**　·　**[English troubleshooting guide](docs/troubleshooting-en.md)**　·　[圖文教學](docs/README.md)

Windows 上的 Tailscale 無法連線？如果服務沒有回應、無法啟動，或卡在「正在停止」，這個工具會先檢查本機，再讓你決定是否嘗試修復。連線正常時會保留現有連線。

**v1.1.0 支援繁體中文、簡體中文與英文。** 在主視窗右上角按 <kbd>繁中</kbd>、<kbd>简中</kbd> 或 <kbd>English</kbd>，檢查中或看到結果後都能切換，不會重新檢查。

Windows 上的 Tailscale 服务无响应或卡在“正在停止”？双击工具即可检查本机服务，在右上角选择 <kbd>简中</kbd>。**重启服务可能会中断远程操作和文件传输。**

Is the Tailscale Windows service stuck on **Stopping** or no longer responding? This unofficial tool checks the local service and asks before attempting a repair. Select <kbd>English</kbd> at the top right to switch languages without running another check. **A restart can interrupt remote access and file transfers.**

這是獨立開發的工具，與 Tailscale Inc. 沒有隸屬關係，未獲該公司授權、贊助或背書。名稱中的 Tailscale 僅用於指明本工具適用的軟體。

> **修復前請先儲存工作，並確認有其他方式連回電腦。** 重啟服務或強制結束卡住的子程序，可能中斷遠端桌面、SSH 或檔案傳輸，連線也可能無法自行恢復。請只在你有權管理的電腦上操作。若正在安裝、更新或移除 Tailscale，請等作業完成。

**[下載最新版 / Download for Windows x64](https://github.com/johnnya0926/TailscaleRepair/releases/latest/download/TailscaleRepair.exe)**　·　[版本紀錄及 SHA-256](https://github.com/johnnya0926/TailscaleRepair/releases)　·　[MIT 授權](LICENSE)

## 看懂檢查結果

先看最上方的結論，再看中間的「修復動作」。下圖顯示「無須重啟服務」，按 **完成** 就可以關閉。若你要連到 NAS，請再試著開啟原本的共用資料夾。

<a href="docs/README.md"><img src="docs/online.png" width="548" alt="Tailscale 連線正常，Windows 服務回應正常，無須重啟服務，本機已上線"></a>

*上圖使用模擬資料。* **[查看五種畫面與下一步](docs/README.md)**，包括該選「是」還是「否」、取消修復、恢復連線及手動連線。

## 適用情況

常見問題包括[服務卡在「正在停止」](docs/troubleshooting-zh-TW.md#服務卡在正在停止)、[服務執行中卻沒有回應](docs/troubleshooting-zh-TW.md#服務執行中卻沒有回應)和[已上線卻連不到 NAS](docs/troubleshooting-zh-TW.md#已上線卻連不到-nas)。點選症狀即可查看處理步驟。

| 看到的情況 | 工具會怎麼做 |
| --- | --- |
| Windows 的 Tailscale 服務已停止 | 詢問是否啟動服務。啟動後可能重新連上原有的 Tailscale 網路。 |
| Windows 顯示服務執行中，但本機查詢連續逾時 | 取得權限並複查。使用者確認後，若同一服務仍沒有回應，嘗試正常重啟。 |
| 服務卡在「正在停止」 | 等候約 20 秒。若仍卡住，核對服務及子程序身分後，才可能強制結束該子程序並嘗試重啟。 |
| 需要登入、等待裝置核准、使用者已中斷連線，或服務已停用 | 顯示現況，保留設定，交由使用者或管理員處理。 |
| 能上線但無法連到 NAS 或其他裝置 | 僅顯示本機狀態。工具不會測試遠端裝置、修改防火牆、變更存取規則或修復硬體。 |

## 使用方式

需要 Windows x64、.NET Framework 4.8，以及安裝在標準位置的 [Tailscale Windows 用戶端](https://tailscale.com/download/windows)。本工具不含原廠用戶端。

1. 從本專案的 GitHub Releases 下載 TailscaleRepair.exe。執行檔未加數位簽章，請先核對下載來源與該版本的 SHA-256。若不相符，請勿執行。
2. 雙擊 EXE 開始檢查。第一次開啟時，工具會依 Windows 顯示語言選擇繁體中文或簡體中文。其他語言預設顯示英文。
3. Windows 可能先要求系統管理員權限，這個提示的語言由 Windows 決定。從 **v1.0.1** 起，工具在操作服務之前會另行詢問，預設選項為「否」。在 v1.1.0，確認視窗也能切換語言，只對該視窗有效。若不確定，請選「否」。
4. 查看結果。綠色代表本機回報已上線、通道啟用、有 IP 且沒有健康提醒。需要遠端存取時，請另外確認目標裝置能否使用。按 <kbd>使用須知</kbd> 可查看操作風險及英文版 MIT 授權原文。

如需核對剛下載的檔案，可在該資料夾用 PowerShell 執行下列指令。

~~~powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\TailscaleRepair.exe
~~~

## 操作範圍

工具會在本機查詢 Tailscale 狀態及 Windows 服務資訊。強制結束子程序前會核對服務 PID、執行檔路徑、父子關係、建立時間、工作階段及啟動參數。無法確認唯一的工作程序時，不會強制結束它。

工具不會自行上傳診斷資料、建立排程、登出帳號或重設 VPN。Windows 與 Tailscale 本身的網路活動和記錄機制由各自的設定控制。

在主視窗手動切換語言後，工具會將偏好存入 `%LOCALAPPDATA%\TailscaleRepair\language.txt`。這個檔案只記錄語言代碼 `zh-Hant`、`zh-Hans` 或 `en`。若無法寫入，這次仍可切換語言，關閉工具後不會保留這次的選擇。

畫面可能顯示本機 Tailscale IP。從 v1.0.1 起，「複製結果」會省略 IP，保留檢查時間及狀態。剪貼簿歷程和同步受 Windows 設定影響。公開回報問題前，請移除截圖或日誌中的帳號、IP、裝置名稱、金鑰及其他私人資訊。

## 授權與責任範圍

本專案中作者有權授權的程式碼、圖示與文件採用 [MIT License](LICENSE)。可使用、修改、再散布及商用。散布副本或實質部分時，須保留著作權及授權聲明。此授權不涵蓋 Tailscale 的商標、原廠軟體或服務。使用原廠產品時仍須遵守適用的[服務條款](https://tailscale.com/legal/terms)。

本工具按現狀提供，不保證適用於所有環境、一定能修復問題或避免服務中斷。擔保與責任限制以 MIT 授權及適用法律為準。依法不得排除或限制的責任仍然適用。

## 編譯與驗證

在原始碼資料夾以 PowerShell 執行下列指令。建置使用 Windows 的 .NET Framework 編譯器，會把 LICENSE 嵌入 EXE。測試使用模擬狀態及靜態範例，不會重啟實際服務。

~~~powershell
.\build.ps1
.\test.ps1
~~~

若只想讀取本機狀態而不操作服務，請執行以下指令。使用下載版時，將路徑改成 EXE 所在位置。

~~~powershell
$p = Start-Process -FilePath .\bin\TailscaleRepair.exe -ArgumentList '--check-only' -Wait -PassThru
$p.ExitCode
~~~

回傳碼 0 表示本機狀態正常，2 表示需要留意或人工處理，3 表示檢查失敗。
