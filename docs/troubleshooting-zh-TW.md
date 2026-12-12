# Windows 上的 Tailscale 無法連線怎麼辦？

[简中故障排查](troubleshooting-zh-CN.md)　·　[English troubleshooting guide](troubleshooting-en.md)　·　[工具首頁](../README.md)　·　[五種畫面對照](README.md)　·　[下載與核對 SHA-256](https://github.com/johnnya0926/TailscaleRepair/releases/latest)

先看你遇到的情況。如果這台電腦已經上線，只有某台 NAS 或某個共用資料夾打不開，可以直接看[遠端存取檢查](#已上線卻連不到-nas)，省去重啟服務的步驟。

| 你看到的症狀 | 先看這一節 |
| --- | --- |
| Windows 的 Tailscale 服務一直顯示「正在停止」 | [服務卡住](#服務卡在正在停止) |
| 服務顯示執行中，但 Tailscale 無回應，狀態查詢逾時 | [服務沒有回應](#服務執行中卻沒有回應) |
| [`failed to connect to local tailscaled` 和 `context deadline exceeded` 同時出現](#服務執行中卻沒有回應) | [先查本機服務狀態](#服務執行中卻沒有回應) |
| 服務已停止、已停用或啟動失敗 | [服務無法啟動](#服務已停止或無法啟動) |
| Tailscale 一直顯示 Starting | [等待啟動](#一直停在啟動中) |
| 已中斷連線、需要登入或等待裝置核准 | [連線與帳號](#中斷連線或需要登入) |
| 本機顯示已上線，卻打不開 NAS 或遠端桌面 | [遠端存取](#已上線卻連不到-nas) |

> [!WARNING]
> **若這條 Tailscale 連線是你唯一的遠端操作方式，請先選「否」。** 修復可能中斷遠端桌面、SSH 和檔案傳輸，連線未必會自行恢復。請先儲存工作、暫停傳輸，並確保能在現場操作或透過其他方式連回電腦。若正在安裝、更新或移除 Tailscale，請等作業完成。

## Windows 安全性警告

**先看訊息內容，別單憑紅色或黃色判斷。** v1.1.0 的 `TailscaleRepair.exe` 未加數位簽章。若警告已消失，不必為了截圖重跑程式。

| 提示 | 意義與下一步 |
| --- | --- |
| 未知的發行者 | Windows 無法透過受信任的簽章確認發行者。先取消並核對檔案。 |
| [SmartScreen](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation) 顯示「Windows 已保護您的電腦」或無法辨識應用程式 | 新檔案可能尚未累積足夠的信譽。先核對來源與版本，無法判斷時不要執行。 |
| [使用者帳戶控制（UAC）](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/user-account-control/how-it-works) 詢問是否允許變更裝置 | 這是要求管理員權限。若只需要檢查，請選「否」。允許後，仍須在工具的確認視窗另行同意，才會操作服務。 |
| 明確的威脅名稱、隔離通知或系統管理員封鎖 | **立即停止，勿關閉防護、加入排除清單或還原隔離檔案。** 查看 [Windows 安全性 → 保護歷程記錄](https://support.microsoft.com/zh-tw/windows/security/windows-security/protection-history-in-the-windows-security-app)，公司電腦請洽管理員。 |

### 不開啟 EXE 就能核對檔案

從本專案的 [v1.1.0 發布頁](https://github.com/johnnya0926/TailscaleRepair/releases/tag/v1.1.0)下載 `TailscaleRepair.exe`。在下載資料夾開啟一般 PowerShell，執行以下兩行，與該版的 [SHA256SUMS.txt](https://github.com/johnnya0926/TailscaleRepair/releases/download/v1.1.0/SHA256SUMS.txt) 比對。

~~~powershell
$expected = '75e845eb0091ae5e1665dd088496b304cc0942c53507ebe1979d9142768e5ad5'
(Get-FileHash -LiteralPath '.\TailscaleRepair.exe' -Algorithm SHA256 -ErrorAction Stop).Hash -eq $expected
~~~

**True** 只表示內容與公布的校驗值相符，不能驗證發行者身分或保證安全。**False 或錯誤** 時請勿執行。請確認檔名和版本，若仍不符請捨棄檔案並重新下載。其他版本請用[該版本的校驗值](https://github.com/johnnya0926/TailscaleRepair/releases)。

### 程式會做什麼

[本機檢查](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/WindowsHost.cs)讀取 Windows 服務和安裝資訊，再執行 `tailscale.exe status --json --peers=false`。逾時時會嘗試結束自己啟動的查詢。若同意[修復](https://github.com/johnnya0926/TailscaleRepair/blob/v1.1.0/Engine.cs#L86-L136)，工具可能啟動或重啟服務。若停止程序持續卡住，還可能結束已核對身分的唯一工作子程序。工具不會自行上傳診斷資料，也不會改動防火牆或登出帳號。

[完整執行範圍](../README.md#操作範圍)　·　[v1.1.0 原始碼](https://github.com/johnnya0926/TailscaleRepair/tree/0479231cf9af5d55bb9a21e27553901c2967325d)　·　[下載原始碼 ZIP](https://github.com/johnnya0926/TailscaleRepair/archive/refs/tags/v1.1.0.zip)

## 開始檢查

本教學適用於非官方工具 TailscaleRepair v1.1.0。需要 Windows x64、.NET Framework 4.8，以及安裝在標準位置的 Tailscale。只在你有權管理的電腦上操作。

1. 先[核對檔案並閱讀警告](#windows-安全性警告)。若仍有疑慮，請先取消。
2. 雙擊檔案開始檢查。第一次開啟時，工具會依 Windows 顯示語言選擇繁體中文或簡體中文，其他語言預設顯示英文。檢查中或顯示結果後，都可在主視窗右上角按 <kbd>繁中</kbd>、<kbd>简中</kbd> 或 <kbd>English</kbd>。切換語言不會重做檢查。
3. Windows 可能先要求系統管理員權限，提示語言由 Windows 決定。若此時取消，可能顯示「尚未執行修復」。
4. 從 v1.0.1 起，如果複查後仍需修復，工具會另行詢問是否繼續。選 <kbd>否</kbd>（預設）會保留服務現況。選 <kbd>是</kbd> 後，工具仍會核對狀態再決定是否操作。v1.1.0 的修復確認視窗也可以切換語言，只對該視窗有效。[查看確認與取消畫面](README.md#準備修復)。

主視窗會將手動選擇的語言存入 `%LOCALAPPDATA%\TailscaleRepair\language.txt`，檔案只記錄 `zh-Hant`、`zh-Hans` 或 `en`。若無法寫入，選擇只在本次執行時有效。

## 服務卡在「正在停止」

若第一列顯示 **服務停在「正在停止」**，先確認沒有安裝或更新作業正在進行。若同意修復，工具會等候服務停止，最多約 20 秒，再決定下一步。

- 服務正常停止後，工具會嘗試重新啟動。
- 若持續卡住，工具只會在核對服務和子程序身分後，才可能強制結束該子程序。若看到「已停止自動修復」，代表無法安全辨識。請先儲存工作，在能重新登入的情況下重新啟動 Windows。

## 服務執行中卻沒有回應

如果 `tailscale status` 的錯誤訊息同時包含 `local tailscaled` 和 `context deadline exceeded`，代表這次查詢逾時，光憑這一點還無法確定服務卡住。

按 <kbd>Win</kbd> + <kbd>R</kbd>，輸入 `services.msc` 後按 <kbd>Enter</kbd>。找到 **Tailscale**，先看「狀態」欄，不必按停止或重新啟動。若已停止或無法啟動，請看[服務啟動問題](#服務已停止或無法啟動)。**若只能透過 Tailscale 遠端操作，請先不要重啟服務。**

Windows 顯示服務正在執行，仍可能發生本機狀態查詢逾時。看到「連續兩次查詢逾時」時，工具會進入準備修復流程。單次逾時或一般查詢錯誤不會直接觸發重啟。

<img src="prepare.png" width="548" alt="模擬畫面。連續兩次查詢逾時，工具正在等待授權與服務回應">

若同意修復後同一服務仍無回應，工具會先嘗試正常重啟。若顯示「服務仍未回應」，請稍後再試，並參考 [Tailscale 官方 Windows 故障排除](https://tailscale.com/docs/reference/troubleshooting/windows)。

看到「Tailscale 已恢復連線」時，第一列橘色驚嘆號記錄的是先前的逾時。第二列說明工具做了什麼。請確認最後一列顯示「已上線」，再重試原本的工作。

<img src="restored.png" width="548" alt="模擬畫面。第一列記錄先前的逾時，第二列顯示已重新啟動服務，第三列顯示本機已上線">

## 服務已停止或無法啟動

| 畫面文字 | 下一步 |
| --- | --- |
| Windows 服務已停止 | 若要重新連上原本的網路，可在確認安全後允許啟動服務。 |
| 服務設定需要確認 | 服務可能已停用或暫停。請向管理員確認設定，工具會保留原來的啟動類型。 |
| 找不到 Tailscale | 確認已安裝 [Windows 用戶端](https://tailscale.com/docs/install/windows)，並檢查安裝位置是否為 `C:\Program Files\Tailscale`。 |
| 服務需要進一步檢查 | 查看第二列的失敗原因。若顯示「服務未能啟動」，請記下 Windows「服務」中的錯誤訊息，再查閱官方說明或聯絡管理員。 |

## 一直停在啟動中

「服務仍在切換狀態」代表 Windows 服務還在變更狀態。「Tailscale 仍在啟動」代表用戶端還沒準備好。兩種情況都請先等一會，再按 <kbd>再檢查一次</kbd>。如果一直停在同一畫面，請記下標題和三列結果，交給管理員排查。

## 中斷連線或需要登入

- **Tailscale 尚未連線**　若要上線，請從 Windows 系統匣開啟 Tailscale，選擇「連線」。
- **請重新登入 Tailscale**　請在 Tailscale 用戶端完成登入，再回到工具檢查。
- **裝置仍待核准**　請由網路管理員核准這台電腦。重啟服務無法替代核准。

## 已上線卻連不到 NAS

「Tailscale 連線正常」或「Tailscale 已恢復連線」只反映這台電腦回報的狀態。若原本的共用資料夾或遠端桌面仍然無法開啟，請依序確認以下事項。

1. 目標裝置是否已開機、上線，且你有權連到它？
2. NAS 的檔案分享或遠端電腦的遠端桌面服務是否在執行？
3. 若能連到裝置卻收到「拒絕存取」，請核對登入帳號與共用資料夾權限。

工具不會測試遠端裝置，也不會變更存取規則或防火牆。更多步驟請參考 [Tailscale 官方裝置連線指南](https://tailscale.com/docs/reference/troubleshooting/connectivity/connect-device-failure)。

---

**需要協助時**可按 <kbd>複製結果</kbd>。從 v1.0.1 起，複製文字會省略本機 Tailscale IP，實際畫面仍可能顯示 IP。公開分享前請遮蔽帳號、裝置名稱、IP 和金鑰。按 <kbd>使用須知</kbd> 可查看操作風險和英文版 MIT 授權原文。按 <kbd>完成</kbd> 關閉工具。

## 自願回報修復結果

無論問題是否解決，都可以[在 GitHub 回報結果](https://github.com/johnnya0926/TailscaleRepair/issues/new?template=feedback-zh-tw.yml)。你可以略過這一步，工具不會追蹤或自動回傳修復結果。

**送出後內容會公開。** 請勿附上日誌、截圖、帳號、裝置名稱、IP、金鑰或其他私人資料。

---

本工具由第三方獨立開發，與 Tailscale Inc. 無隸屬關係，未獲其背書。工具不保證修復成功。依法不得排除或限制的責任仍然適用。[MIT 授權](../LICENSE)　·　[授權與責任範圍](../README.md#授權與責任範圍)
