# Tailscale 一鍵修復工具

一鍵檢查 Windows 上的 Tailscale 連線。服務卡住時會嘗試恢復連線，服務正常時會保留現有連線。

**[下載 TailscaleRepair.exe](https://github.com/johnnya0926/TailscaleRepair/releases/latest/download/TailscaleRepair.exe)**　·　[版本紀錄](https://github.com/johnnya0926/TailscaleRepair/releases)

適用於 Windows x64、.NET Framework 4.8 和安裝在標準位置的 Tailscale。下載後雙擊 EXE 即可執行，免安裝。這是非官方工具。

## 使用方式

1. 在需要修復的電腦上開啟工具。修復如果重啟服務，透過 Tailscale 進行的遠端操作會短暫中斷。
2. 若顯示 Windows 使用者帳戶控制，請確認是自己剛啟動的 TailscaleRepair.exe。此工具沒有程式碼簽章。授權後會重新檢查服務，取消則不執行修復。
3. 查看結果。綠色代表本機 Tailscale 回報已上線、通道已啟用、有 IP 且沒有健康提醒。工具不會對 NAS 或其他裝置發起測試，也無法保證每一台遠端裝置都可用。

可用「複製結果」取得摘要，內容可能包含本機 Tailscale IP。工具不會自行上傳紀錄、建立排程或常駐背景。

## 操作範圍

- 使用標準安裝位置下的 tailscale.exe 查詢本機狀態。系統服務若已停止，會嘗試啟動。已停用的服務會保留原狀。
- 服務仍在執行時，先做兩次有時間限制的查詢。若連續逾時，管理員程序會複查。若仍然沒有回應，才向 Windows 要求正常停止服務。
- 服務持續卡在停止中約 20 秒後，檢查目前的服務 PID、程序路徑、父子關係、建立時間、工作階段與子程序參數。只允許結束可確認的單一 tailscaled.exe /subproc 工作程序。若辨識失敗，會停止強制處理。
- 重啟後會以原使用者身分重新確認 Tailscale 的狀態。登入、裝置核准及手動中斷連線由使用者處理。工具沒有重設 VPN、變更防火牆、操作磁碟修復或重新啟動電腦的功能。

## 編譯與驗證

在解壓縮後的資料夾開啟 PowerShell，執行下列指令即可用本機 .NET Framework 編譯器產生單獨執行檔。編譯不需要下載套件。

~~~powershell
.\build.ps1
.\test.ps1
~~~

輸出在 bin 資料夾。測試僅使用模擬狀態和靜態範例。另可選擇執行下列指令，在本機執行唯讀檢查，無圖形介面。

~~~powershell
$p = Start-Process -FilePath .\bin\TailscaleRepair.exe -ArgumentList '--check-only' -Wait -PassThru
$p.ExitCode
~~~

回傳 0 表示本機狀態正常，2 表示需留意或人工處理，3 表示檢查失敗。請以一般雙擊方式使用自動修復功能。
