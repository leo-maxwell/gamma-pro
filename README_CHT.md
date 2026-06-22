# Gamma Pro

Gamma Pro 是一個輕量、可攜的 Windows 桌面顯示伽瑪調整工具。它使用 WinForms 開發，目標框架為 .NET Framework 4.8，支援 Windows 10 1903 及更新版本，包括 Windows 11。

本程式只使用傳統 Windows GDI 伽瑪表 API：`GetDeviceGammaRamp` 和 `SetDeviceGammaRamp`。它不使用顯示卡廠商工具、覆蓋層、DirectX Hook、ICC/WCS 設定檔、HDR 後處理或 DDC/CI。

## 功能

- 調整一個選定顯示器的伽瑪、亮度和對比度。
- 可同時調整 RGB 通道，也可只調整紅、綠或藍通道。
- 提供 LUT 曲線預覽。
- 儲存設定檔並指派全域快捷鍵。
- 隱藏視窗後繼續在系統匣執行。
- 以可攜方式把設定儲存在程式同目錄的 `Gamma Pro.json`。
- 結束時還原預設色彩設定。
- 內建英文、簡體中文和繁體中文介面。

## 使用

從可寫入的資料夾執行 `GammaPro.exe`。Gamma Pro 會在同一目錄建立或更新 `Gamma Pro.json`。

`Normal` 是預設設定檔。自訂調整會立即套用到選定的顯示器，但只有按下儲存或另存新檔後才會寫入設定檔。`Normal` 設定檔不能重新命名或刪除。

如果顯示器拒絕某組伽瑪表設定，Gamma Pro 會保留上一次成功套用的設定並顯示警告。

## GitHub Actions 建置

本倉庫包含手動觸發的編譯工作流程：

1. 在 GitHub 開啟倉庫。
2. 進入 Actions。
3. 選擇 Compile。
4. 點擊 Run workflow。
5. 工作流程完成後下載建置產物。

工作流程會建置：

- `GammaPro-win-x64`
- `GammaPro-win-arm64`

它不會自動建立 GitHub Release。Release 預期由維護者手動發布。

## 本機建置

需求：

- Windows
- Visual Studio Build Tools 或含 MSBuild 的 Visual Studio
- .NET Framework 4.8 Targeting Pack

建置 x64：

```powershell
msbuild .\GammaPro.WinForms.csproj /restore /t:Rebuild /p:Configuration=Release /p:Platform=x64
```

建置 ARM64：

```powershell
msbuild .\GammaPro.WinForms.csproj /restore /t:Rebuild /p:Configuration=Release /p:Platform=ARM64 /p:PlatformTarget=ARM64 /p:OutputPath=bin\ARM64\Release\
```

## 說明

- Gamma Pro 每次只調整一個選定的顯示器。
- 某些顯示器或驅動程式可能會拒絕過大的伽瑪、亮度或對比度組合。
- 本程式是可攜應用程式，所以程式目錄必須可寫。
- 同一時間只允許執行一個 Gamma Pro 實例。

## 授權

Gamma Pro 採用 GPL v3 授權。

作者：Leo Maxwell。

特別感謝 Nyaacinth。
