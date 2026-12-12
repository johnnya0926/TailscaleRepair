# Tailscale 一鍵修復工具（非官方）圖文教學

[回專案首頁](../README.md)　·　[繁中故障排除](troubleshooting-zh-TW.md)　·　[简中故障排查](troubleshooting-zh-CN.md)　·　[English troubleshooting guide](troubleshooting-en.md)

還沒下載？先看[服務卡住](troubleshooting-zh-TW.md#服務卡在正在停止)、[服務沒有回應或查詢逾時](troubleshooting-zh-TW.md#服務執行中卻沒有回應)、[服務無法啟動](troubleshooting-zh-TW.md#服務已停止或無法啟動)或[已上線卻連不到 NAS](troubleshooting-zh-TW.md#已上線卻連不到-nas)。

[v1.1.0 下載頁](https://github.com/johnnya0926/TailscaleRepair/releases/tag/v1.1.0)　·　[執行內容](../README.md#操作範圍)　·　[原始碼](https://github.com/johnnya0926/TailscaleRepair/tree/0479231cf9af5d55bb9a21e27553901c2967325d)　·　[MIT 授權](../LICENSE)

## 第一次開啟時看到 Windows 警告

**先看提示文字，別只看顏色。** v1.1.0 的 `TailscaleRepair.exe` 未加數位簽章。若畫面已關閉，不必為了重現警告再次執行。

| 畫面寫什麼 | 建議怎麼做 |
| --- | --- |
| 「未知的發行者」或 SmartScreen 顯示「Windows 已保護您的電腦」 | 先取消，核對下載來源、版本與 SHA-256。這些訊息可能與簽章或信譽有關，無法單憑它們判斷檔案是否安全。 |
| 「是否允許此應用程式變更您的裝置？」 | 這是 Windows 的權限請求。若你只想檢查或不確定，請選「否」。即使授權，v1.1.0 在變更服務前仍會另行詢問。 |
| 偵測到威脅、已隔離，或受到管理員原則封鎖 | 停止操作，保留防護設定。查看 [Windows 安全性的保護歷程記錄](https://support.microsoft.com/zh-tw/windows/security/windows-security/protection-history-in-the-windows-security-app)，或向裝置管理員確認。 |

在下載資料夾用 PowerShell [核對 v1.1.0 的 SHA-256](troubleshooting-zh-TW.md#windows-安全性警告)。不相符、無法核對或仍有疑慮時，請勿執行。雜湊相符也不應忽略威脅警報。

## 如何看檢查結果

雙擊檔案會開始檢查。先看視窗最上方的結論，再從下表找到你的畫面。

**切換介面語言**　v1.1.0 第一次開啟時會依 Windows 顯示語言選擇繁體中文或簡體中文，其他語言預設顯示英文。主視窗右上角的 <kbd>繁中</kbd>、<kbd>简中</kbd>、<kbd>English</kbd> 在檢查中或顯示結果後都能使用。切換語言不會重做檢查。

工具會將主視窗的語言選擇存入 `%LOCALAPPDATA%\TailscaleRepair\language.txt`。該檔案只存 `zh-Hant`、`zh-Hans` 或 `en`。若無法寫入，選擇只在本次執行時有效。

以下五張圖使用 v1.1.0 的繁體中文介面和模擬資料。示意圖只顯示「已上線」，實際使用時，旁邊可能還會顯示這台電腦的 Tailscale IP。

| 你看到的標題 | 接下來怎麼做 |
| --- | --- |
| [Tailscale 連線正常](#連線正常) | 按「完成」，再試用原本需要的服務。 |
| [準備修復 Tailscale](#準備修復) | 先確認中斷連線是否安全。不確定就選「否」。 |
| [已保留服務現況](#已取消修復) | 工具沒有變更服務，等方便時再檢查。 |
| [Tailscale 已恢復連線](#已恢復連線) | 查看「修復動作」，重新連回 NAS 或遠端桌面。 |
| [Tailscale 尚未連線](#尚未連線) | 如果想上線，從系統匣開啟 Tailscale 選單。 |

## 連線正常

「修復動作」顯示 **無須重啟服務**，直接按 <kbd>完成</kbd> 即可。工具只檢查這台電腦。若你原本打不開 NAS，請再試著開啟共用資料夾。若仍失敗，請確認 NAS 是否上線，以及帳號是否有存取權。

<img src="online.png" width="548" alt="連線正常，三列分別顯示服務回應正常、無須重啟服務和已上線">

## 準備修復

下圖中，本機服務連續兩次沒有在時限內回應。Windows 可能先要求管理員權限，這個提示的語言由 Windows 決定。從 v1.0.1 起，如果複查後仍需操作服務，工具會另外詢問是否繼續。v1.1.0 的修復確認視窗也可切換三種語言，選擇只對該視窗有效，預設仍為「否」。

> [!WARNING]
> **若你只能靠這條 Tailscale 連線遠端操作，請選「否」。** 重啟服務或強制結束卡住的子程序可能中斷遠端桌面、SSH 和 NAS 檔案傳輸。連線未必會自動恢復。

<img src="prepare.png" width="548" alt="準備修復 Tailscale，已連續兩次查詢逾時，正在等待授權與服務回應">

- **選 <kbd>否</kbd>（預設）**　還在傳檔、正在安裝、更新或移除 Tailscale、沒有管理權限，或不確定能否重新連回時，請先取消。
- **選 <kbd>是</kbd>**　只在你有權管理這台電腦、已儲存工作並暫停傳輸，且能在現場操作或有備用連線時，才同意嘗試修復。若服務仍然卡住，工具可能會強制結束已核對身分的子程序。

## 已取消修復

在工具的確認視窗選「否」後，「修復動作」會顯示 **已取消修復**。這次沒有變更服務。按 <kbd>完成</kbd> 關閉，等準備好再開啟工具。如果是在 Windows 權限提示就取消，則可能看到「尚未執行修復」。

<img src="cancelled.png" width="548" alt="已保留服務現況，已取消修復，後續連線檢查未執行">

## 已恢復連線

先前的橘色驚嘆號記錄了**修復前**的查詢逾時。往下看，第二列的「已重新啟動服務」和第三列的「已上線」才是這次的處理結果。請重新開啟 NAS 資料夾或遠端桌面，確認能使用後再繼續傳輸。

<img src="restored.png" width="548" alt="最初查詢逾時，工具已重新啟動服務，目前本機已上線">

## 尚未連線

如果第一列顯示「服務回應正常」，最後一列顯示「目前已中斷連線」，工具會保留這個狀態。若要上線，從 Windows 右下角系統匣開啟 Tailscale，按 <kbd>連線</kbd>，再回到工具按 <kbd>再檢查一次</kbd>。

<img src="disconnected.png" width="548" alt="Windows 服務回應正常，Tailscale 目前已中斷連線，工具未重啟服務">

## 這次有解決問題嗎？

先重試原本的操作。若願意分享，可在 GitHub [回報症狀和結果](https://github.com/johnnya0926/TailscaleRepair/issues/new?template=feedback-zh-tw.yml)。只看教學也能回報。**送出後帳號和內容會公開**，請勿附上截圖、日誌或私人資料。工具不會自動回報。

## 需要請人協助時

優先按 <kbd>複製結果</kbd>，貼上前先看過內容。從 v1.0.1 起，複製結果會省略本機 Tailscale IP，截圖仍可能包含 IP。分享前請遮住帳號、IP、裝置名稱、金鑰及其他私人資訊。按 <kbd>使用須知</kbd> 可查看操作風險和 MIT 授權原文。切換語言時，授權原文仍為英文。

這是獨立開發的非官方工具，與 Tailscale Inc. 無隸屬關係，未獲其認可或贊助。工具不保證修復成功。請參閱[操作範圍](../README.md#操作範圍)與[授權及責任限制](../README.md#授權與責任範圍)。
