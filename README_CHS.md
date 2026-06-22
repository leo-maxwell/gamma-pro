# Gamma Pro

Gamma Pro 是一个轻量、便携的 Windows 桌面显示伽玛调节工具。它使用 WinForms 开发，目标框架为 .NET Framework 4.8，支持 Windows 10 1903 及更新版本，包括 Windows 11。

本程序只使用经典 Windows GDI 伽玛表 API：`GetDeviceGammaRamp` 和 `SetDeviceGammaRamp`。它不使用显卡厂商工具、叠加层、DirectX Hook、ICC/WCS 配置文件、HDR 后处理或 DDC/CI。

## 功能

- 调节一个选中显示器的伽玛、亮度和对比度。
- 可同时调节 RGB 通道，也可只调节红、绿或蓝通道。
- 提供 LUT 曲线预览。
- 保存配置方案并分配全局热键。
- 隐藏窗口后继续在系统托盘运行。
- 以便携方式把设置保存在程序同目录的 `Gamma Pro.json`。
- 退出时恢复默认颜色设置。
- 内置英文、简体中文和繁体中文界面。

## 使用

从可写入的文件夹运行 `GammaPro.exe`。Gamma Pro 会在同一目录创建或更新 `Gamma Pro.json`。

`Normal` 是默认配置。自定义调节会立即应用到选中的显示器，但只有点击保存或另存为后才会写入配置方案。`Normal` 配置不能重命名或删除。

如果显示器拒绝某组伽玛表设置，Gamma Pro 会保留上一次成功应用的设置并显示警告。

## GitHub Actions 构建

本仓库包含手动触发的编译工作流：

1. 在 GitHub 打开仓库。
2. 进入 Actions。
3. 选择 Compile。
4. 点击 Run workflow。
5. 工作流完成后下载构建产物。

工作流会构建：

- `GammaPro-win-x64`
- `GammaPro-win-arm64`

它不会自动创建 GitHub Release。Release 需要手动发布。

## 本地构建

要求：

- Windows
- Visual Studio Build Tools 或带 MSBuild 的 Visual Studio
- .NET Framework 4.8 Targeting Pack

构建 x64：

```powershell
msbuild .\GammaPro.WinForms.csproj /restore /t:Rebuild /p:Configuration=Release /p:Platform=x64
```

构建 ARM64：

```powershell
msbuild .\GammaPro.WinForms.csproj /restore /t:Rebuild /p:Configuration=Release /p:Platform=ARM64 /p:PlatformTarget=ARM64 /p:OutputPath=bin\ARM64\Release\
```

## 说明

- Gamma Pro 每次只调节一个选中的显示器。
- 某些显示器或驱动可能会拒绝过大的伽玛、亮度或对比度组合。
- 本程序是便携应用，所以程序目录必须可写。
- 同一时间只允许运行一个 Gamma Pro 实例。

## 许可证

Gamma Pro 使用 GPL v3 许可证。

作者：Leo Maxwell。

特别感谢 Nyaacinth。
