# ![Tailscale 一鍵修復工具（非官方） / Tailscale 一键修复工具（非官方） / Tailscale One-Click Repair (Unofficial)](docs/title.svg)

**[繁中故障排除](docs/troubleshooting-zh-TW.md)**　·　**[简中故障排查](docs/troubleshooting-zh-CN.md)**　·　**[English troubleshooting guide](docs/troubleshooting-en.md)**　·　[圖文教學](docs/README.md)

**Windows 上的 Tailscale 無法連線？** 先從下表找到你看到的狀況。這個工具會先檢查本機服務，再讓你決定是否修復。如果只是某台 NAS 打不開，可以先看教學，不必下載程式。

**Tailscale 无法连接？** 先看[服务卡住](docs/troubleshooting-zh-CN.md#服务卡在正在停止)、[服务无响应或查询超时](docs/troubleshooting-zh-CN.md#服务正在运行但无响应)或[已上线却连不上 NAS](docs/troubleshooting-zh-CN.md#已上线却连不上-nas)。重启服务可能中断远程操作和文件传输。

**Tailscale won't connect on Windows?** Check [service stuck on Stopping](docs/troubleshooting-en.md#tailscale-service-stuck-on-stopping), [service not responding or timing out](docs/troubleshooting-en.md#tailscale-windows-service-not-responding) or [online but unable to reach a NAS](docs/troubleshooting-en.md#tailscale-is-connected-but-i-cannot-reach-my-nas). A restart can interrupt remote access and file transfers.

## 適用情況

| 你看到的狀況 | 建議先做什麼 |
| --- | --- |
| [服務卡住，一直顯示「正在停止」](docs/troubleshooting-zh-TW.md#服務卡在正在停止) | 先等候服務結束。若持續卡住，可用工具檢查。取得同意並核對程序後，工具才可能強制結束卡住的子程序並嘗試重啟。 |
| [服務執行中卻沒有回應](docs/troubleshooting-zh-TW.md#服務執行中卻沒有回應) | 看本機狀態查詢是否連續逾時。工具會複查同一服務，並在你同意後才嘗試重啟。 |
| [服務已停止或無法啟動](docs/troubleshooting-zh-TW.md#服務已停止或無法啟動) | 已停止時可選擇啟動服務，可能重新連上原本的網路。若服務被停用，請先向管理員確認。 |
| [一直停在啟動中（Starting）](docs/troubleshooting-zh-TW.md#一直停在啟動中) | 先等候啟動完成，再檢查一次。 |
| [已中斷連線、需要登入或等待核准](docs/troubleshooting-zh-TW.md#中斷連線或需要登入) | 請在 Tailscale 用戶端連線、登入，或請管理員核准裝置。 |
| [已上線卻連不到 NAS 或遠端桌面](docs/troubleshooting-zh-TW.md#已上線卻連不到-nas) | 先確認目標裝置、分享服務和權限。工具只檢查本機，不會測試遠端裝置、改動防火牆或修復硬體。 |

**看到錯誤訊息？** 若 `tailscale status` 同時出現 `failed to connect to local tailscaled` 和 `context deadline exceeded`，請先查本機服務狀態。單次逾時無法確定原因。

[查詢逾時怎麼辦](docs/troubleshooting-zh-TW.md#服務執行中卻沒有回應)　·　[查询超时怎么办](docs/troubleshooting-zh-CN.md#服务正在运行但无响应)　·　[Local Tailscale timeout](docs/troubleshooting-en.md#tailscale-windows-service-not-responding)

這是獨立開發的工具，與 Tailscale Inc. 沒有隸屬關係，未獲該公司授權、贊助或背書。名稱中的 Tailscale 僅用於指明本工具適用的軟體。

> **若只能透過 Tailscale 連回這台電腦，確認修復時請選「否」。** 修復前請儲存工作並確認有其他連線方式。重啟服務或強制結束卡住的子程序，可能中斷遠端桌面、SSH 或檔案傳輸，連線也可能無法自行恢復。請只在你有權管理的電腦上操作。若正在安裝、更新或移除 Tailscale，請等作業完成。

## 下載前先確認

**v1.1.0 的 TailscaleRepair.exe 未加數位簽章。** Windows 可能顯示「未知的發行者」或 SmartScreen 提醒。若看到威脅名稱、隔離通知或管理員封鎖，請停止執行並保留防護設定。請依提示文字判斷，單看顏色無法確認原因。

[Windows 安全性警告](docs/troubleshooting-zh-TW.md#windows-安全性警告)　·　[Windows 安全警告](docs/troubleshooting-zh-CN.md#windows-安全警告)　·　[Windows security warnings](docs/troubleshooting-en.md#windows-security-warnings)

**[下載 Windows x64 版 v1.1.0 / Download](https://github.com/johnnya0926/TailscaleRepair/releases/download/v1.1.0/TailscaleRepair.exe)**　·　[發布頁](https://github.com/johnnya0926/TailscaleRepair/releases/tag/v1.1.0)　·　[執行內容](#操作範圍)　·　[完整原始碼導覽](#完整原始碼)　·　[原始碼 ZIP](https://github.com/johnnya0926/TailscaleRepair/archive/refs/tags/v1.1.0.zip)　·　[MIT 授權](LICENSE)

### 核對 v1.1.0 執行檔

檔名為 `TailscaleRepair.exe`，大小為 183,808 位元組。[SHA256SUMS.txt](https://github.com/johnnya0926/TailscaleRepair/releases/download/v1.1.0/SHA256SUMS.txt) 記錄的 SHA-256 如下。

~~~text
75e845eb0091ae5e1665dd088496b304cc0942c53507ebe1979d9142768e5ad5
~~~

在下載資料夾開啟一般 PowerShell，貼上下列指令。這只會[讀取檔案並計算雜湊](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.utility/get-filehash)，不會啟動 EXE，也不需要管理員權限。

~~~powershell
$expected = '75e845eb0091ae5e1665dd088496b304cc0942c53507ebe1979d9142768e5ad5'
(Get-FileHash -LiteralPath '.\TailscaleRepair.exe' -Algorithm SHA256 -ErrorAction Stop).Hash -eq $expected
~~~

- **True** 表示檔案與這個版本的校驗值相符。它無法驗證發行者身分，也無法保證程式安全。
- **False、找不到檔案或其他錯誤** 時請勿執行。先確認資料夾、檔名和版本。若仍不符，請捨棄該檔案並從本專案對應的發布頁重新下載。

<details>
<summary>下載的是舊版？查看其他版本的原始碼與 SHA-256</summary>

下列數值只適用於各版本的 `TailscaleRepair.exe`，不適用於 ZIP 或自行編譯的檔案。若使用其他版本，請至[版本清單](https://github.com/johnnya0926/TailscaleRepair/releases)核對。

| 發布頁 | 對應原始碼 | SHA-256 |
| --- | --- | --- |
| [v1.0.1](https://github.com/johnnya0926/TailscaleRepair/releases/tag/v1.0.1) | [299188d](https://github.com/johnnya0926/TailscaleRepair/tree/299188d6961e3340ca726bc38c106c1cc92151c5) | `eceb49c962371ee681adaedcfb9a0f850ae3a8c57f799b770d231fe1be149299` |
| [v1.0.0](https://github.com/johnnya0926/TailscaleRepair/releases/tag/v1.0.0) | [4747aa7](https://github.com/johnnya0926/TailscaleRepair/tree/4747aa7515af7454bbb4fb4f4f9cdff1387d8c65) | `0f1dc8822c5274a575c2d29f8194cda03318d6eb75f0f81f24050b018ea324b8` |

v1.0.0 沒有獨立的修復確認視窗，複製的結果也可能包含 IP。建議優先使用新版。

</details>

## 看懂檢查結果

先看最上方的結論，再看中間的「修復動作」。下圖顯示「無須重啟服務」，按 **完成** 就可以關閉。若你要連到 NAS，請再試著開啟原本的共用資料夾。

<a href="docs/README.md"><img src="docs/online.png" width="548" alt="Tailscale 連線正常，Windows 服務回應正常，無須重啟服務，本機已上線"></a>

*上圖使用模擬資料。* **[查看五種畫面與下一步](docs/README.md)**，包括該選「是」還是「否」、取消修復、恢復連線及手動連線。

## 自願回報修復結果

請再試一次原本的操作，例如打開 NAS 共用資料夾。即使工具顯示「已上線」，若資料夾仍打不開，也可以回報「服務已恢復，但仍無法完成原本的工作」。只看教學就解決或沒有執行修復，也有對應選項。

**回報需要登入 GitHub，送出後帳號與內容會公開。** 只需選擇症狀和結果，版本可略過。請勿附上日誌、截圖、IP、裝置名稱或金鑰。工具不會追蹤或自動回傳結果。

[繁中回報](https://github.com/johnnya0926/TailscaleRepair/issues/new?template=feedback-zh-tw.yml)　·　[简中反馈（自愿公开）](https://github.com/johnnya0926/TailscaleRepair/issues/new?template=feedback-zh-cn.yml)　·　[Share your result (optional, public)](https://github.com/johnnya0926/TailscaleRepair/issues/new?template=feedback-en.yml)

## 使用方式

需要 Windows x64、.NET Framework 4.8，以及安裝在標準位置的 [Tailscale Windows 用戶端](https://tailscale.com/download/windows)。本工具不含原廠用戶端。

1. 請先[核對下載檔案](#下載前先確認)。若對來源或警告仍有疑慮，請先取消。
2. 雙擊 EXE 開始檢查。第一次開啟時，工具會依 Windows 顯示語言選擇繁體中文或簡體中文。其他語言預設顯示英文。
   在主視窗右上角按 <kbd>繁中</kbd>、<kbd>简中</kbd> 或 <kbd>English</kbd>，檢查中或看到結果後都能切換，不會重新檢查。
3. Windows 可能先要求系統管理員權限，這個提示的語言由 Windows 決定。從 **v1.0.1** 起，工具在操作服務之前會另行詢問，預設選項為「否」。在 v1.1.0，確認視窗也能切換語言，只對該視窗有效。若不確定，請選「否」。
4. 查看結果。綠色代表本機回報已上線、通道啟用、有 IP 且沒有健康提醒。需要遠端存取時，請另外確認目標裝置能否使用。按 <kbd>使用須知</kbd> 可查看操作風險及英文版 MIT 授權原文。

## 操作範圍

以下連結固定指向 [v1.1.0 的原始碼快照](https://github.com/johnnya0926/TailscaleRepair/tree/0479231cf9af5d55bb9a21e27553901c2967325d)，方便逐項查閱。

| 階段 | 程式實際做的事 | 查閱程式碼 |
| --- | --- | --- |
| 開啟檢查 | 以目前權限讀取 Windows 服務狀態、程序編號、啟動類型及安裝路徑，執行 `tailscale.exe status --json --peers=false`。若查詢逾時，會嘗試結束自己啟動的那次查詢。 | [服務資訊](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/WindowsHost.cs#L55-L146) · [狀態查詢](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/WindowsHost.cs#L200-L226) |
| 判斷是否需要修復 | 服務停止、卡在停止中，或同一服務連續兩次查詢逾時才會進入修復流程。需要登入或等待核准時不會自動重啟。 | [Engine.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Engine.cs#L235-L301) |
| 要求權限 | 需要時透過 Windows 要求管理員權限，使用同一個 EXE 執行修復。若複查後仍有需要，工具會另外詢問。預設為「否」，取消或關閉確認視窗均不會變更服務。 | [提權流程](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/WindowsHost.cs#L295-L342) · [確認視窗](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Confirmation.cs) |
| 同意修復後 | 再核對服務，嘗試啟動或正常重啟。若服務仍卡在停止中約 20 秒，才可能透過本機 WMI 核對程序編號、路徑、父子關係、建立時間、工作階段和啟動參數，強制結束唯一符合的 Tailscale 子程序並嘗試重新啟動。 | [修復順序](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Engine.cs#L86-L136) · [程序核對](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/WindowsHost.cs#L227-L289) |
| 只想查詢 | [使用 `--check-only`](#編譯與驗證) 只做本機檢查，以結束碼回報。不要求提權、不啟停服務，也不寫入語言偏好。 | [App.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/App.cs) |

工具不會自行上傳診斷資料、建立排程、登出帳號或重設 VPN。Windows 與 Tailscale 本身的網路活動和記錄機制由各自的設定控制。

在主視窗手動切換語言後，工具會將[語言偏好](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/UiLanguage.cs)存入 `%LOCALAPPDATA%\TailscaleRepair\language.txt`。這個檔案只記錄語言代碼 `zh-Hant`、`zh-Hans` 或 `en`。若無法寫入，這次仍可切換語言，關閉工具後不會保留這次的選擇。

畫面可能顯示本機 Tailscale IP。從 v1.0.1 起，「複製結果」會省略 IP，保留檢查時間及狀態。剪貼簿歷程和同步受 Windows 設定影響。公開回報問題前，請移除截圖或日誌中的帳號、IP、裝置名稱、金鑰及其他私人資訊。

## 完整原始碼

可以直接[瀏覽 v1.1.0 的全部檔案](https://github.com/johnnya0926/TailscaleRepair/tree/0479231cf9af5d55bb9a21e27553901c2967325d)，或[下載這一版的原始碼 ZIP](https://github.com/johnnya0926/TailscaleRepair/archive/refs/tags/v1.1.0.zip) 後[自行編譯與測試](#編譯與驗證)。建置工具所需的六個 C# 原始檔、圖示、應用程式資訊清單及授權檔均已公開。

| 想了解的內容 | v1.1.0 檔案 |
| --- | --- |
| 程式入口、主視窗與修復確認 | [App.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/App.cs) · [Confirmation.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Confirmation.cs) |
| 如何判斷故障、查詢及操作 Windows 服務 | [Engine.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Engine.cs) · [WindowsHost.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/WindowsHost.cs) |
| 語言偏好與繁中、簡中、英文介面文字 | [UiLanguage.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/UiLanguage.cs) · [UiStrings.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/UiStrings.cs) |
| 編譯指令、啟動權限與內嵌授權 | [build.ps1](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/build.ps1) · [Repair.manifest](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Repair.manifest) · [LICENSE](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/LICENSE) |
| 圖示及其產生方式 | [Repair.ico](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Repair.ico) · [MakeIcon.ps1](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/MakeIcon.ps1) |
| 測試腳本及測試案例 | [test.ps1](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/test.ps1) · [AppTests.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/AppTests.cs) · [EngineTests.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/EngineTests.cs) · [UiStringsTests.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/UiStringsTests.cs) · [WindowsTests.cs](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/WindowsTests.cs) |

## 授權與責任範圍

本專案中作者有權授權的程式碼、圖示與文件採用 [MIT License](LICENSE)。可使用、修改、再散布及商用。散布副本或實質部分時，須保留著作權及授權聲明。此授權不涵蓋 Tailscale 的商標、原廠軟體或服務。使用原廠產品時仍須遵守適用的[服務條款](https://tailscale.com/legal/terms)。

本工具按現狀提供，不保證適用於所有環境、一定能修復問題或避免服務中斷。擔保與責任限制以 MIT 授權及適用法律為準。依法不得排除或限制的責任仍然適用。

## 編譯與驗證

在原始碼資料夾以 PowerShell 執行下列指令。建置使用 Windows 的 .NET Framework 編譯器，會把 LICENSE 嵌入 EXE。測試使用模擬狀態及靜態範例，不會重啟實際服務。

~~~powershell
.\build.ps1
.\test.ps1
~~~

**自行編譯時，SHA-256 可能不同。** 本次從公開的 v1.1.0 ZIP 重新編譯並逐位元組比對，差異只出現在編譯時間戳記與模組識別碼（MVID，含其文字表示）。上方列出的校驗值只適用於從對應發布頁下載的 EXE。

若只想讀取本機狀態而不操作服務，請執行以下指令。使用下載版時，將路徑改成 EXE 所在位置。

~~~powershell
$p = Start-Process -FilePath .\bin\TailscaleRepair.exe -ArgumentList '--check-only' -Wait -PassThru
$p.ExitCode
~~~

回傳碼 0 表示本機狀態正常，2 表示需要留意或人工處理，3 表示檢查失敗。
