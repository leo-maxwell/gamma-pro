# Gamma Pro

Gamma Pro is a lightweight, portable Windows desktop utility for adjusting display gamma. It is a WinForms app built for .NET Framework 4.8 and Windows 10 1903 or newer, including Windows 11.

The app uses the classic Windows GDI gamma ramp APIs, `GetDeviceGammaRamp` and `SetDeviceGammaRamp`, and does not use GPU vendor tools, overlays, DirectX hooks, ICC/WCS profiles, HDR processing, or DDC/CI.

## Features

- Adjust gamma, brightness, and contrast for one selected monitor.
- Apply settings to linked RGB channels, or only Red, Green, or Blue.
- Preview the lookup curve before or while adjusting.
- Save profiles and assign global hotkeys.
- Keep running from the system tray when hidden.
- Store settings portably beside the executable in `Gamma Pro.json`.
- Restore default color settings when exiting.
- Built-in English, Simplified Chinese, and Traditional Chinese UI.

## Usage

Run `GammaPro.exe` from a writable folder. Gamma Pro creates or updates `Gamma Pro.json` in the same folder.

Use `Normal` for default settings. Custom changes apply immediately to the selected monitor, but profile changes are saved only when you click Save or Save as. The `Normal` profile cannot be renamed or deleted.

If a display rejects a gamma ramp, Gamma Pro keeps the last successfully applied settings and shows a warning.

## GitHub Actions Build

This repository includes a manual compile workflow:

1. Open the repository on GitHub.
2. Go to Actions.
3. Select Compile.
4. Click Run workflow.
5. Download the build artifacts after the run completes.

The workflow builds:

- `GammaPro-win-x64`
- `GammaPro-win-arm64`

It does not create a GitHub release. Releases are intended to be made manually.

## Local Build

Requirements:

- Windows
- Visual Studio Build Tools or Visual Studio with MSBuild
- .NET Framework 4.8 targeting pack

Build x64:

```powershell
msbuild .\GammaPro.WinForms.csproj /restore /t:Rebuild /p:Configuration=Release /p:Platform=x64
```

Build ARM64:

```powershell
msbuild .\GammaPro.WinForms.csproj /restore /t:Rebuild /p:Configuration=Release /p:Platform=ARM64 /p:PlatformTarget=ARM64 /p:OutputPath=bin\ARM64\Release\
```

## Notes

- Gamma Pro applies adjustments to one selected monitor at a time.
- Some displays or drivers may reject extreme gamma, brightness, or contrast combinations.
- The app is portable, so the executable directory must be writable.
- Only one instance of Gamma Pro runs at a time.

## License

Gamma Pro is licensed under GPL v3.

By Leo Maxwell.

Special thanks to Nyaacinth.
