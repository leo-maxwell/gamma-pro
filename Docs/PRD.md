# Gamma Pro PRD

## 1. Product Summary

Gamma Pro is a lightweight Windows desktop utility for adjusting display gamma through the legacy Windows GDI gamma ramp APIs. It is designed as a portable WinForms application targeting Windows 10 1903 and newer versions of Windows, including Windows 11.

The application supports gamma, brightness, and contrast adjustment for one selected monitor at a time. Each profile stores one adjustment curve and applies it either to all RGB channels together or to one selected channel: Red, Green, or Blue.

---

## 2. Technology and Distribution Requirements

### 2.1 Platform and Framework

Gamma Pro must be implemented as a WinForms application targeting .NET Framework 4.8.

The application must run out of the box on Windows 10 1903 and newer versions of Windows, including Windows 11. It must not require manually installed dependencies such as .NET 8, .NET 10, or the Windows App SDK.

The main window must use `AutoScaleMode.Dpi`.

### 2.2 Gamma Backend

The gamma backend may only use the legacy Win32 GDI gamma ramp APIs:

* `GetDeviceGammaRamp`
* `SetDeviceGammaRamp`

It is strictly forbidden to use newer color, HDR, post-processing, overlay, driver, GPU-vendor, DirectX, ICC/WCS, DDC/CI, hook, injection, or game-process interaction mechanisms.

Non-color display enumeration APIs may be used to obtain monitor handles, display numbers, device paths, and friendly monitor names.

### 2.3 Global Hotkeys

Global hotkey functionality must use the classic Win32 hotkey mechanism:

* `RegisterHotKey`
* `UnregisterHotKey`
* `WM_HOTKEY`

### 2.4 Distribution Format

Gamma Pro must be distributable as a single `.exe` file.

At runtime, the only configuration file used by the application must be named:

```text
Gamma Pro.json
```

This file must be stored in the same directory as the `.exe`.

The application must not require satellite assemblies, separate localization files, external resource files, or other runtime files.

All localization strings must be embedded into the executable.

The final `.exe` should be as lightweight as reasonably possible. A size below 1 MB is preferred but not mandatory. Aggressive size optimization is allowed as long as it does not break the specified behavior.

### 2.5 Portable Application Behavior

Gamma Pro is a portable application. The executable directory must be writable.

If the configuration file cannot be created or written, the application must show a clear error message and exit.

### 2.6 Single Instance

Only one instance of Gamma Pro may run at a time.

If the user starts a second instance, the existing instance must be brought to the foreground, and the second instance must exit.

---

## 3. Configuration File

### 3.1 Configuration File Rules

`Gamma Pro.json` is the single source of truth for persisted application state.

If the file does not exist, the application must create a new configuration file containing one valid `Normal` profile.

If the file exists but is not valid JSON, cannot be parsed as a valid Gamma Pro configuration, or is otherwise invalid as a whole, the application must rename the old file and create a new valid configuration file.

The old invalid file must be renamed as:

```text
Gamma Pro (old).json
```

If that file already exists, use the next available numbered name:

```text
Gamma Pro (old 2).json
Gamma Pro (old 3).json
...
```

Configuration writes must be atomic. The application must write to a temporary file first, then replace `Gamma Pro.json`.

The configuration file must contain a `schemaVersion` field.

### 3.2 Partial Configuration Repair

If the configuration file is readable and mostly valid, but individual profiles are invalid, the application must skip invalid profiles, keep valid profiles, and show a warning.

After loading the configuration, if no valid `Normal` profile exists, the application must create a valid `Normal` profile automatically.

After repairing the configuration in memory, the application must write the repaired configuration back to `Gamma Pro.json`.

### 3.3 Configuration Schema

The configuration file must use this structure:

```json
{
  "schemaVersion": 1,
  "language": "en-US",
  "profiles": [
    {
      "name": "Normal",
      "channel": "Linked",
      "gamma": 1.0,
      "brightness": 0,
      "contrast": 1.0,
      "hotkey": null
    }
  ]
}
```

A hotkey is represented as:

```json
{
  "modifiers": ["Ctrl", "Alt"],
  "key": "G"
}
```

Valid language values are:

```text
en-US
zh-CN
zh-TW
```

Valid channel values are:

```text
Linked
Red
Green
Blue
```

Valid hotkey modifiers are:

```text
Ctrl
Alt
Shift
Win
```

Hotkey key values must use Windows virtual-key names.

---

## 4. Profiles

### 4.1 Profile Data

Each profile stores one adjustment curve.

A profile must contain:

* `name`
* `channel`
* `gamma`
* `brightness`
* `contrast`
* optional `hotkey`

A profile does not contain monitor information.

Monitor selection is global runtime UI state. It defaults to the primary monitor on launch and is not stored in profiles.

### 4.2 Profile Name Rules

Profile names must be UTF-8 encoded and must not exceed 32 bytes.

Before saving, profile names must be trimmed.

Empty profile names are invalid.

Profile names must be unique case-insensitively.

`Normal` is a reserved profile name.

The `Normal` profile name is always displayed as `Normal` in all languages.

The `Normal` profile cannot be deleted or renamed.

If the active profile is `Normal`, slider, textbox, and channel changes may still apply immediately to the selected monitor as temporary adjustments.

When Save is clicked while `Normal` is active, only the `Normal` hotkey may be saved. Name edits and color adjustments must not be persisted to `Normal`.

If Save is clicked while `Normal` has an edited name or non-default color settings, the application must show a warning, revert the combobox text to `Normal`, and recommend using New to create a custom profile.

To create a profile based on temporary `Normal` adjustments, the user must use New.

### 4.3 Profile Actions

The user must be able to:

* select a profile
* delete the current profile
* save the current profile
* save a new profile based on the current UI state
* assign a hotkey to a profile

Once saved, profiles must be written to `Gamma Pro.json`.

At launch, profiles must be loaded from `Gamma Pro.json`.

### 4.4 Save Behavior

Slider and textbox changes apply to the selected monitor immediately, but they do not write to the configuration file until Save or Save As is clicked.

Switching profiles or exiting discards unsaved changes without prompting.

Save writes the current profile state to `Gamma Pro.json`, except that Save on `Normal` writes only the profile hotkey and keeps `Normal` name/color settings at default.

Save As creates a new profile using the current adjustment values, channel, and hotkey.

When Save As is used, the application must generate the first available valid profile name beginning with:

```text
New Profile
```

If `New Profile` already exists, append a number:

```text
New Profile 2
New Profile 3
...
```

The generated Save As name must fit within the 32-byte UTF-8 profile name limit.

### 4.5 Delete Behavior

The `Normal` profile cannot be deleted.

Deleting the active non-`Normal` profile switches the active profile to `Normal` and applies it immediately.

The deleted profile’s hotkey must be unregistered immediately.

---

## 5. Color Adjustment

### 5.1 Adjustment Values

Gamma, brightness, and contrast are stored per profile.

Valid ranges are:

| Setting    |                  Range | Step | Display Format   |
| ---------- | ---------------------: | ---: | ---------------- |
| Gamma      | 0.20 to 4.45 inclusive | 0.01 | 2 decimal places |
| Brightness | -50% to +50% inclusive |   1% | integer percent  |
| Contrast   | 0.20 to 5.00 inclusive | 0.01 | 2 decimal places |

### 5.2 Channel Modes

The user has four channel options:

```text
Linked
Red
Green
Blue
```

`Linked` applies the generated curve to all RGB channels.

`Red`, `Green`, and `Blue` apply the generated curve only to the selected color channel. The other two channels use identity curves.

### 5.3 Single-Monitor Application

Gamma Pro applies profiles to one selected monitor only.

The application does not support applying color adjustments to multiple monitors at once.

---

## 6. Gamma Ramp Generation

The application generates a 256-entry lookup curve for the selected profile.

The same curve generation function must be used for both:

* the LUT preview
* the actual `SetDeviceGammaRamp` call

For each input value `i` from `0` to `255`:

1. Start with:

```text
value = i
```

2. Apply contrast around midpoint `127.5`:

```text
value = (value - 127.5) * contrast + 127.5
```

3. Clamp `value` to `0..255`.

4. Apply gamma:

```text
value = pow(value / 255.0, 1.0 / gamma) * 255.0
```

5. Apply brightness:

```text
value = value + (brightnessPercent / 100.0) * 255.0
```

6. Clamp `value` to `0..255`.

7. Convert to a `WORD` ramp value:

```text
rampValue = round(value * 257.0)
```

The generated ramp contains three arrays of 256 `WORD` values in Red, Green, Blue order.

Channel assignment rules:

| Profile Channel | Red Array       | Green Array     | Blue Array      |
| --------------- | --------------- | --------------- | --------------- |
| Linked          | generated curve | generated curve | generated curve |
| Red             | generated curve | identity curve  | identity curve  |
| Green           | identity curve  | generated curve | identity curve  |
| Blue            | identity curve  | identity curve  | generated curve |

Identity curve means:

```text
ramp[i] = round(i * 257.0)
```

---

## 7. LUT Preview

The LUT preview must show a 2D graph with two axes and one line.

The graph plots:

* X axis: input intensity, `0..255`
* Y axis: output intensity, `0..255`

The preview must show the curve for the currently selected channel.

In `Linked` mode, the line must be black.

In `Red`, `Green`, or `Blue` mode, the line must use the corresponding channel color.

On launch, the LUT preview must show a straight black identity line.

---

## 8. Hotkeys

### 8.1 Hotkey Assignment

Each profile may optionally have one hotkey.

Once a hotkey is set and successfully registered, the user must be able to trigger the profile by pressing that hotkey regardless of whether Gamma Pro is focused, as long as Gamma Pro is running.

### 8.2 Valid Hotkey Shape

Hotkeys must consist of:

* zero or more modifiers from `Ctrl`, `Alt`, `Shift`, and `Win`
* exactly one non-modifier key

Hotkeys with at least one modifier are allowed for any non-modifier Windows virtual key unless the combination is reserved by Gamma Pro, duplicates another profile hotkey, is a disallowed common editing shortcut, or cannot be registered by Windows.

Common editing shortcuts are disallowed only in their exact `Ctrl` form, even if `RegisterHotKey` accepts them:

```text
Ctrl+C
Ctrl+V
Ctrl+X
Ctrl+Z
Ctrl+A
Ctrl+S
```

For example, `Ctrl+Shift+C` is allowed unless `RegisterHotKey` rejects it.

Hotkeys without modifiers are allowed only for:

```text
F1 through F24
media keys
browser keys
launch keys
Pause
```

Plain letters, digits, numpad digits, punctuation keys, `Space`, `Enter`, `Tab`, navigation keys, and editing keys require at least one modifier.

`Esc` cannot be assigned as a profile hotkey because it is reserved for canceling hotkey recording.

A hotkey already assigned to another Gamma Pro profile is invalid.

Gamma Pro focused-window shortcuts cannot be assigned as profile hotkeys:

```text
Ctrl+S
Ctrl+N
Ctrl+Q
Ctrl+Z
Ctrl+H
Ctrl+,
```

System-reserved combinations and combinations that `RegisterHotKey` cannot register are invalid.

If `RegisterHotKey` fails, the application must keep the previous hotkey unchanged and show an error in a pop-up window.

### 8.3 Hotkey Recording UI

When the hotkey button is clicked, its text must change from `Unassigned` or the current key combination to:

```text
Recording
```

While recording:

* `Esc` cancels recording and keeps the previous hotkey.
* unmodified `Delete` or `Backspace` clears the profile hotkey.
* modified `Delete` or `Backspace`, such as `Ctrl+Delete` or `Shift+Backspace`, is recorded as a hotkey if valid.
* an invalid key combination shows a pop-up error.

A newly recorded or cleared hotkey must be registered or unregistered immediately for the current session.

However, the change must not be written to `Gamma Pro.json` immediately. It is persisted only when Save or Save As is clicked.

If the user switches profiles or exits before saving, the hotkey change is discarded.

### 8.4 Launch Hotkey Registration

At launch, if valid profiles are found in `Gamma Pro.json`, the application must register their hotkeys immediately.

If a saved hotkey fails to register at launch, the application must keep it in the configuration, mark it inactive for the current session, and show a warning in the status area.

---

## 9. Localization

Gamma Pro must support:

* English
* Simplified Chinese
* Traditional Chinese

If no language setting exists in `Gamma Pro.json`, the application must detect the computer language on launch and choose a language automatically.

Language selection rules:

| System Language / Script             | App Language        |
| ------------------------------------ | ------------------- |
| `zh-CN`, `zh-SG`, `zh-Hans`          | Simplified Chinese  |
| `zh-TW`, `zh-HK`, `zh-MO`, `zh-Hant` | Traditional Chinese |
| anything else                        | English (US)        |

The configuration `language` value must be one of:

```text
en-US
zh-CN
zh-TW
```

When the user changes language from the language dropdown, the selected language must be written to `Gamma Pro.json` immediately and persist across launches.

All localization strings must be embedded in the executable.

The profile name `Normal` is always displayed as `Normal` in all languages.

---

## 10. Main Window

### 10.1 Window Rules

The main window has a fixed initial size and cannot be resized.

Closing the main window is equivalent to clicking Hide. It hides the window but does not exit the application.

The application continues running in the background after the main window is hidden.

### 10.2 Panel Style

The main window consists of panels.

Each panel groups widgets belonging to the same topic.

Panels, spacing, titles, borders, and other visual details should follow native WinForms style.

### 10.3 Top Row Layout

The top row contains:

* Color Adjustment panel
* Channels panel
* LUT Preview panel

The LUT Preview panel is on the right and takes about 40% of the horizontal space.

The Color Adjustment and Channels panels are stacked vertically on the left and together take about 60% of the horizontal space.

The Color Adjustment panel is above the Channels panel.

The Channels panel is below the Color Adjustment panel.

The left panels have the same width.

### 10.4 Channels Panel

The Channels panel contains four radio buttons in one row, in this order:

```text
Linked
Red
Green
Blue
```

The panel height should be only large enough to accommodate the panel title, the radio button row, and native spacing.

### 10.5 Color Adjustment Panel

The Color Adjustment panel contains three rows:

1. Gamma
2. Brightness
3. Contrast

Each row contains:

* label
* slider
* textbox

The Brightness row also contains a `%` label after the textbox. The `%` label does not require localization.

The rows must align their corresponding elements vertically.

Layout example:

```text
Gamma        [slider]   [text input]
Brightness   [slider]   [text input] %
Contrast     [slider]   [text input]
```

Slider changes apply immediately.

Textbox changes apply when Enter is pressed or when the textbox loses focus.

Invalid textbox input must revert to the last valid value and show a pop-up error.

### 10.6 Top Row Size Calculation

The minimum width needed to comfortably display the row of `Linked`, `Red`, `Green`, and `Blue` radio buttons is called `BASE_WIDTH`.

The Channels panel should be slightly wider than `BASE_WIDTH`.

The overall window width is calculated approximately as:

```text
BASE_WIDTH / 0.6
```

This reflects the requirement that the left panels take about 60% of the horizontal space.

These numbers are heuristics. Actual size may also account for panel spacing, panel borders, and window borders.

The height of the top row is determined by the LUT Preview panel.

The actual graph area inside the LUT Preview panel must be square. The panel itself may be rectangular because it also contains a title and spacing.

---

## 11. Monitor Panel

The second row contains one full-width Monitor panel.

The Monitor panel uses a single-row layout:

* left side: `Apply to` label, localized
* right side: monitor dropdown

The dropdown begins around the middle of the panel and extends toward the right edge, with appropriate spacing.

The monitor dropdown must show friendly display names similar to Windows Settings.

English examples:

```text
Display 1: 32M2V
Display 2: LG G7
```

Only the word `Display` is localized. Monitor model names are not localized.

The monitor name must match the friendly monitor name shown in Windows display settings as closely as possible.

The dropdown must not show cryptic names such as:

```text
DISPLAY1
```

The user must be able to identify the desired physical monitor clearly.

The Monitor panel width is the full width of the main window.

Its height should be the minimum needed to accommodate the widgets and native spacing.

On launch, the selected monitor defaults to the current primary monitor, regardless of display number.

---

## 12. Profiles Panel

### 12.1 Panel Structure

The Profiles panel appears below the Monitor panel.

The panel must have a title using native WinForms style.

The first content row contains labels for:

* Color profile
* Hotkey

The second content row contains five widgets:

1. profile combobox
2. hotkey button
3. Save button
4. Save as button
5. Delete button

The `Color profile` label aligns with the profile combobox.

The `Hotkey` label aligns with the hotkey button.

### 12.2 Profile Combobox

The profile selector is an editable combobox.

The user may type a new name to rename the active profile.

When Enter is pressed or Save is clicked, the new name is written to the configuration file if valid.

If the name is invalid, the application must show a pop-up error, similar to invalid color value input.

### 12.3 Hotkey Button

The hotkey button displays either:

```text
Unassigned
```

or the assigned key combination.

The hotkey button should have a reasonable fixed width.

If the key combination is too long to fit, hovering over the button must show a tooltip containing the full key combination.

### 12.4 Profile Buttons

The Save, Save as, and Delete buttons use the default native WinForms button width.

These three buttons must have the same width.

The hotkey button may be wider than these buttons.

The buttons perform the functions described by their names.

### 12.5 Panel Size

The Profiles panel uses the full window width.

Its height should be the minimum needed to contain its widgets and native spacing.

The right-side buttons have fixed widths.

The remaining horizontal space is used by the profile combobox.

---

## 13. Status Area

Below the Profiles panel, the main window contains a horizontal status area.

The status area spans the width of the main window.

Its height matches the Monitor panel height.

For normal successful operations, the status area background is gentle green.

For errors, the status area background is gentle red.

The colors must not be overly saturated or visually aggressive.

The status area shows concise messages, such as:

```text
Ready
Applied to Display 1
```

or the latest concise error message.

In debug builds only, a small debug button appears at the rightmost end of the status area.

The debug button copies the latest raw error message to the clipboard.

The debug button must not appear in release builds.

---

## 14. Bottom Button Row

The bottom row contains:

* Reset button
* About button
* language dropdown
* Hide button
* Exit button

Buttons use native WinForms default button widths unless otherwise specified.

The Reset button is aligned to the left.

The Exit button is aligned to the right.

The Hide button is placed to the left of the Exit button with default spacing.

The About button and language dropdown are grouped in the center with default spacing between them.

Hovering over the Save, New, Delete, Reset, Hide, and Exit buttons shows shortcut tooltips:

```text
Save: Ctrl+S
New: Ctrl+N
Delete: Delete
Reset: Ctrl+Z
Hide: Ctrl+H
Exit: Ctrl+Q
```

The Delete tooltip must still be visible when the Delete button is disabled for the `Normal` profile.

The Reset, Hide, and Exit shortcuts must work when any Gamma Pro window has focus, including the About window.

The Save, New, and Delete shortcuts only need to work while the main window or one of its child controls has focus.

---

## 15. About Window

Clicking the About button opens a new About window.

The About window shows:

```text
By: Leo Maxwell
Under GPL v3
Special thanks to Nyaacinth!
Source: https://github.com/leo-maxwell/gamma-pro
```

The source link must be clickable.

Closing the About window closes only the About window. It must not hide or exit the main application.

---

## 16. Default Launch Behavior

On every launch, the application starts with the following UI state:

| Area           | Default State                        |
| -------------- | ------------------------------------ |
| Gamma          | `1.00`                               |
| Brightness     | `0%`                                 |
| Contrast       | `1.00`                               |
| Channel        | `Linked`                             |
| LUT Preview    | straight black identity line         |
| Monitor        | current primary monitor              |
| Active Profile | `Normal`                             |
| Status Area    | `Ready`, or an error if one occurred |

At launch, valid profile hotkeys from `Gamma Pro.json` must be registered.

If any saved hotkey fails to register, the hotkey remains in the configuration, is marked inactive for the current session, and produces a warning in the status area.

---

## 17. Instant Apply Behavior

When the user switches profiles, the selected profile must apply immediately to the selected monitor, and the UI must update to reflect the profile.

When the user changes a slider, the change must apply immediately.

When the user enters a valid textbox value and commits it by pressing Enter or moving focus away, the change must apply immediately.

When a successfully registered hotkey is triggered, the corresponding profile must apply immediately to the selected monitor.

If an immediate apply attempt is rejected by `SetDeviceGammaRamp` because the selected display does not support that gamma, brightness, and contrast combination, the application must keep the last successfully applied settings and return the UI controls and LUT preview to that state.

---

## 18. Error Handling

If `GetDeviceGammaRamp` or `SetDeviceGammaRamp` fails for the selected monitor, the application must not crash.

It must show a concise error in the status area and leave the UI values unchanged.

If a user-driven slider, textbox, channel, or profile apply attempt is rejected specifically by `SetDeviceGammaRamp`, the application must show a localized warning that the range is not supported by the selected display, restore the last successfully applied settings in the UI, and show the same localized warning in the status area.

Background global profile hotkey applies must not show this pop-up; they may report the localized warning in the status area only.

Default color restore during exit must remain silent.

Invalid user input must show a pop-up error and revert to the last valid value.

---

## 19. Buttons and Window Behavior

### 19.1 Reset

Clicking Reset must:

1. switch the active profile to `Normal`
2. set channel to `Linked`
3. set gamma to `1.00`
4. set brightness to `0`
5. set contrast to `1.00`
6. apply the default color settings to the selected monitor
7. update the UI

The Gamma Pro window shortcut `Ctrl+Z` behaves the same as clicking Reset when any Gamma Pro window has focus.

The focused-window shortcut `Ctrl+S` behaves the same as clicking Save.

The focused-window shortcut `Ctrl+N` behaves the same as clicking New.

The focused-window shortcut `Delete` behaves the same as clicking Delete when Delete is enabled, and does nothing when Delete is disabled.

### 19.2 Hide

Clicking Hide hides the main window and keeps Gamma Pro running in the background.

The Gamma Pro window shortcut `Ctrl+H` behaves the same as clicking Hide when any Gamma Pro window has focus.

If `Ctrl+H` is pressed while a Gamma Pro window other than the main window has focus, all non-main Gamma Pro windows must close before the main window is hidden.

### 19.3 Exit

Clicking Exit must:

1. apply default color settings to the currently selected monitor
2. exit the application immediately

The Gamma Pro window shortcut `Ctrl+Q` behaves the same as clicking Exit when any Gamma Pro window has focus.

If `Ctrl+Q` is pressed while a Gamma Pro window other than the main window has focus, all non-main Gamma Pro windows must close before Gamma Pro exits.

The focused-window shortcut `Ctrl+,` is reserved and consumed but has no behavior yet.

Default color settings are:

```text
gamma = 1.0
brightness = 0
contrast = 1.0
channel = Linked
```

The application must not ask the user whether to save unsaved changes.

### 19.4 Main Window Close Button

Clicking the main window close button behaves the same as Hide.

It hides the main window but does not exit the application.

---

## 20. System Tray

### 20.1 Tray Icon

Gamma Pro must show a system tray icon while running.

Left-clicking the tray icon must bring up the main window.

Left-clicking must not open the context menu.

### 20.2 Tray Context Menu

Right-clicking the tray icon opens a context menu with this order:

```text
Settings
---
Profiles
Restore defaults
---
Exit
```

`Profiles` is a submenu that appears on hover and lists all valid profiles.

The active profile must be checked in the submenu.

Clicking a profile in the submenu applies that profile to the currently selected monitor.

### 20.3 Tray Menu Items

Clicking Settings brings up the main window.

There is no separate settings window. All settings widgets are in the main window.

Clicking Restore defaults must behave the same as Reset:

1. switch to the `Normal` profile
2. set channel to `Linked`
3. set gamma to `1.00`
4. set brightness to `0`
5. set contrast to `1.00`
6. apply the default color settings to the selected monitor
7. update the main UI state

Clicking Exit must restore default color settings to the selected monitor and exit the application.

---

## 21. Implementation Acceptance Summary

An implementation is acceptable only if it satisfies all of the following:

1. Uses WinForms and .NET Framework 4.8 only.
2. Uses `GetDeviceGammaRamp` and `SetDeviceGammaRamp` as the only gamma/color adjustment backend.
3. Uses classic Win32 global hotkeys.
4. Ships as a single `.exe` and uses only `Gamma Pro.json` as its configuration file.
5. Stores configuration in the same directory as the `.exe`.
6. Exits clearly if the configuration file cannot be created or written.
7. Supports English, Simplified Chinese, and Traditional Chinese using embedded strings.
8. Supports only one selected monitor at a time.
9. Stores each profile as one curve targeting `Linked`, `Red`, `Green`, or `Blue`.
10. Implements the exact gamma ramp generation formula specified in this PRD.
11. Provides profile save, Save As, delete, rename, and hotkey assignment behavior as specified.
12. Protects the `Normal` profile from deletion and renaming.
13. Applies slider, textbox, profile, and hotkey changes immediately to the selected monitor.
14. Restores default color settings to the selected monitor on Exit.
15. Keeps running in the tray when hidden or when the main window close button is clicked.
