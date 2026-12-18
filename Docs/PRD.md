# Gamma Pro PRD

**Status:** draft for the revamp · **Last updated:** 2026-12-19

Text tagged **(OD-n)** is the best current answer, but it hasn't been confirmed yet. It is tracked in [§13 Ongoing decisions](#13-ongoing-decisions). Everything else is settled.

In this document, **must** means required. **Should** means expected unless there is a good reason not to.

---

## 1. Overview

Gamma Pro is a small, portable Windows tray utility. It adjusts the gamma, brightness and contrast of one monitor at a time, separately for the red, green and blue channels, through the Windows GDI gamma ramp. Adjustments can be saved as profiles, and each profile can be switched to with a global hotkey.

Gamma Pro is meant to be the only gamma tool on the computer. Three rules shape its behaviour:

1. **While Gamma Pro runs, every screen looks the way the app shows it.**
2. **What the app shows is always true.** If something else changes a screen's ramp, the app updates to show the real state. It never fights back.
3. **When Gamma Pro is not running, every screen is as it was before Gamma Pro touched it.** It restores screens on exit and, as far as possible, when it crashes.

---

## 2. Constraints

### 2.1 Platform

- WinForms on .NET Framework 4.8.
- Runs out of the box on Windows 10 1903 and later, including Windows 11. No other runtime (.NET 8/10, Windows App SDK, …) may be required.
- The main window uses `AutoScaleMode.Dpi`, and the process is Per-Monitor V2 DPI aware.

### 2.2 Gamma backend

- Colour changes use only `GetDeviceGammaRamp` and `SetDeviceGammaRamp`.
- Not allowed: newer colour, HDR, post-processing, overlay, driver, GPU-vendor, DirectX, ICC/WCS, DDC/CI, hook, injection or game-process mechanisms.
- Display APIs that don't change colour may be used to enumerate monitors and get their handles, device names, display numbers and friendly names. Windows notifications (display change, power, session) may be used too.

### 2.3 Global hotkeys

- Global hotkeys use `RegisterHotKey`, `UnregisterHotKey` and `WM_HOTKEY` only.

### 2.4 Distribution

- One `.exe` file. No satellite assemblies, external resources or localization files; all strings are embedded.
- The only file the app reads or writes is `Gamma Pro.json`, in the same folder as the `.exe`. The exceptions are its temporary write file and renamed backups (§9).
- The `.exe` should stay as small as reasonably possible; under 1 MB is preferred.

### 2.5 Single instance

- Only one instance may run at a time. Starting a second one shows the existing instance's main window, brings it to the front, and exits the second one.

### 2.6 Performance

- Gamma Pro is a small, lightweight program: every action and hotkey must take effect as quickly as possible, and the app must stay light while idle in the tray.

---

## 3. Gamma control

### 3.1 Terms

| Term | Meaning |
| --- | --- |
| **Selected monitor** | The monitor chosen in the Monitor panel. All editing, profiles and hotkeys act on it. It is runtime state only and is never saved. |
| **Original ramp** | A monitor's ramp, read with `GetDeviceGammaRamp`, just before Gamma Pro first changes that monitor in the current run. |
| **Applied ramp** | What `GetDeviceGammaRamp` returns right after Gamma Pro's last successful `SetDeviceGammaRamp` on that monitor. Some drivers round values, so this read-back is the reference for comparisons, not the array that was sent. |
| **Revert list** | The monitors that Gamma Pro has changed in this run and that nothing else has changed since, each with its original ramp. |

### 3.2 Changing a monitor

- Gamma Pro changes only the selected monitor, and only when the user (or a hotkey) asks it to.
- Before Gamma Pro first changes a monitor, it records that monitor's original ramp and adds the monitor to the revert list.
- Selecting a different monitor in the Monitor panel changes no ramp. The UI switches to that monitor's current state (§3.4). Other monitors keep whatever Gamma Pro applied to them. **(OD-8)**

### 3.3 Watching for changes

Gamma Pro must check the current ramp of every monitor in the revert list, and of the selected monitor, at least once per second. It must also check right after a display-settings change, a wake from sleep or a session unlock.

When a monitor's ramp no longer matches its applied ramp:

1. **Reset by Windows.** If the change happened shortly after a display-settings change, wake or unlock, and the new ramp is the identity ramp, Windows reset it. Gamma Pro silently sets the applied ramp again. **(OD-9)**
2. **Changed by another program.** In any other case, Gamma Pro takes no action against the change:
   - The monitor is removed from the revert list and will not be restored on exit.
   - If it is the selected monitor, the UI updates to show its real state (§3.4) and the status area shows a warning that the display was changed by another program.
   - If Gamma Pro later changes that monitor again, it records the current ramp as the new original and adds the monitor back to the revert list. **(OD-9)**

### 3.4 Showing a monitor's real state

Whenever the UI has to show a monitor that Gamma Pro has not set itself (at launch, after an external change, or on first selection):

- The LUT preview draws the ramp exactly as read from Windows.
- If the ramp is the identity ramp, the active profile is `Normal` with default values.
- Otherwise the active profile is `Normal` with temporary adjustments (§6.3). For each channel, the sliders show the closest settings Gamma Pro can represent. If the match isn't exact, the status area says the sliders show the closest match. **(OD-9)**

For a monitor Gamma Pro is managing, selecting it again shows the profile, values and unsaved edits it had in this run.

### 3.5 Exit and crashes

- **Exit** (button, `Ctrl+Q` or tray menu) restores the original ramp on every monitor in the revert list, then quits. This is silent: failures are ignored.
- **Crash:** Gamma Pro must install handlers for unhandled exceptions on both the UI thread and other threads. Before the process ends, they make a best-effort attempt to restore the original ramp of every monitor in the revert list.
- **Windows sign-out or shutdown:** Gamma Pro restores the revert list the same way.
- A process that is killed outright (Task Manager, power loss) cannot restore anything. See §12.

---

## 4. Colour model

### 4.1 Settings

A profile stores three independent sets of settings: one each for red, green and blue.

| Setting | Range (inclusive) | Step | Shown as | Default |
| --- | --- | --- | --- | --- |
| Gamma | 0.20 – 4.45 | 0.01 | 2 decimals | 1.00 |
| Brightness | −50% – +50% | 1% | integer percent | 0 |
| Contrast | 0.20 – 5.00 | 0.01 | 2 decimals | 1.00 |

The defaults on all three channels produce exactly the identity ramp.

### 4.2 Editing channels

The Channels panel chooses which channel(s) the sliders edit:

| Choice | Sliders show and edit |
| --- | --- |
| Linked | All three channels together. Changing a value sets it on all three. |
| Red / Green / Blue | That channel only. The other two are unchanged. |

- The channel choice is runtime UI state. It is not stored in profiles and defaults to `Linked`.
- In `Linked`, if a setting differs between the channels, its textbox shows `Mixed` (localized) and its slider stays at the default position. Moving that slider, or entering a value, sets that setting on all three channels. **(OD-10)**

### 4.3 Ramp generation

Gamma Pro builds a 256-entry curve per channel from that channel's settings. The same function must be used for the LUT preview and for `SetDeviceGammaRamp`.

For each input `i` from 0 to 255:

```text
value = i
value = (value - 127.5) * contrast + 127.5        // contrast around the midpoint
value = clamp(value, 0, 255)
value = pow(value / 255.0, 1.0 / gamma) * 255.0   // gamma > 1 brightens mid-tones
value = value + (brightnessPercent / 100.0) * 255.0
value = clamp(value, 0, 255)
ramp[i] = round(value * 257.0)                     // WORD value, halves rounded away from zero
```

The ramp passed to Windows holds the red, green and blue curves, in that order. The identity ramp is `ramp[i] = i * 257` for every channel.

### 4.4 When Windows refuses a ramp

Windows refuses ramps that it considers too far from normal. The limit depends on the display. A refused call changes nothing on screen, and Windows doesn't report the reason. Gamma Pro treats every `SetDeviceGammaRamp` failure the same way. **(OD-4)**

- **Slider or textbox change:** Gamma Pro searches the straight line from the last applied settings to the requested settings, in setting steps, for the furthest point Windows accepts, and applies it. The controls move to that point. The status area shows a warning that Windows limited the value on this display. No pop-up.
- **Profile, hotkey, Reset or channel change:** nothing is applied. The UI stays at the last applied state, and the status area shows a warning that this display doesn't accept the profile. No pop-up.
- Saving a profile never checks its values against any display.

---

## 5. Monitors

- The monitor list shows friendly names, matching Windows Settings as closely as possible: `Display 1: 32M2V`, `Display 2: LG G7`. Only the word `Display` is localized. Cryptic device names such as `DISPLAY1` must never be shown.
- At launch the selected monitor is the current primary monitor, whatever its display number.
- The list refreshes when displays are connected or disconnected. If the selected monitor disappears, the primary monitor is selected and the status area shows a warning. **(OD-12)**

---

## 6. Profiles

### 6.1 Data

A profile has:

- a `name`
- red, green and blue settings (§4.1)
- an optional `hotkey`

Profiles contain no monitor information.

### 6.2 Names

- Names are trimmed. They must be 1–32 characters long and unique, ignoring case. **(OD-5)**
- `Normal` is reserved (ignoring case) and is shown as `Normal` in every language.

### 6.3 The `Normal` profile

- `Normal` always exists and always holds the default values on all channels, which is the identity ramp.
- It cannot be renamed or deleted. It may have a hotkey.
- While `Normal` is active, the user may still change sliders, textboxes and channels. These changes are applied to the screen as **temporary adjustments**; only New can keep them.

### 6.4 Applying a profile

- Choosing a profile in the profile box, in the tray menu, or with its hotkey all do the same thing. The profile becomes the active one for the selected monitor, is applied immediately, and the UI and tray check mark update. **(OD-12)**
- Unsaved edits to the previously active profile are discarded without asking, and any unsaved hotkey change is rolled back to the saved hotkey.

### 6.5 Save

Save (button, `Ctrl+S`, or Enter in the profile name box) writes the active profile to `Gamma Pro.json`. It saves the name typed in the profile box, all three channels, and the hotkey. **(OD-6)**

- If the name is invalid, a pop-up explains why and nothing is saved.
- **Save on `Normal`:** only the hotkey is saved.
  - If the name box was edited, it goes back to `Normal`.
  - Temporary adjustments stay on screen.
  - The status area shows a warning suggesting New to keep them.

### 6.6 New

New (button or `Ctrl+N`) creates a profile from the current values of all three channels and makes it active. The profile that was active before stays as it was last saved. **(OD-6)**

- **Name:**
  - If the profile box holds a valid, unused name that differs from the active profile's name, that name is used.
  - Otherwise the first free name of `New Profile`, `New Profile 2`, `New Profile 3`, … is used. This base name is localized (`新配置`, `新設定檔`) and the result must fit the name limit.
- **Hotkey:** the current hotkey moves to the new profile only if it isn't saved on another profile. Otherwise the new profile has no hotkey.

### 6.7 Delete

Delete (button, or the Delete key when no text field has focus) asks for a Yes/No confirmation. **(OD-6)**

On Yes:

- The profile is removed from `Gamma Pro.json` immediately.
- Its hotkey is unregistered.
- `Normal` becomes active and is applied to the selected monitor.

The Delete button is disabled while `Normal` is active, but its tooltip still shows.

### 6.8 Unsaved changes

- Slider, textbox, channel and hotkey changes take effect immediately but are written only by Save or New.
- Switching profiles or exiting discards unsaved changes without asking.

---

## 7. Hotkeys

### 7.1 Global profile hotkeys

- Each profile may have one hotkey. While Gamma Pro runs, the hotkey applies that profile to the selected monitor, whether or not Gamma Pro has focus.
- When a hotkey is used while the window is hidden, the only feedback is the status area message.

### 7.2 What can be a hotkey

**Global hotkeys must never capture normal typing.** A hotkey is zero or more modifiers (`Ctrl`, `Alt`, `Shift`, `Win`) plus exactly one key that isn't a modifier, and it must pass these rules: **(OD-2)**

1. **Modifier needed:** it must include `Ctrl`, `Alt` or `Win`. `Shift` alone is never enough, because Shift+key types.
2. **No modifier:** allowed only for `F13`–`F24` and `Pause`.
3. **AltGr keys:** `Ctrl+Alt` and `Ctrl+Alt+Shift` (without `Win`) are not allowed with a character key: letters, digits, punctuation, `Space` or numpad digits. Windows treats AltGr as Ctrl+Alt, so these combinations type characters on many keyboard layouts.
4. **Esc:** `Esc` can't be used, because it cancels recording.
5. **Common shortcuts:** these are refused: `Ctrl+C`, `Ctrl+V`, `Ctrl+X`, `Ctrl+Z`, `Ctrl+Y`, `Ctrl+A`, `Ctrl+S`, `Alt+F4`, `Alt+Tab`.
6. **Gamma Pro's own shortcuts:** these are refused: `Ctrl+S`, `Ctrl+N`, `Ctrl+Z`, `Ctrl+H`, `Ctrl+Q`.
7. **Duplicates:** a hotkey already used by another profile is refused.
8. **Registration:** a combination that `RegisterHotKey` can't register is refused. This includes combinations Windows or other apps already own.

### 7.3 Recording a hotkey

Clicking the hotkey button starts recording, and the button text changes to `Recording`. While recording:

- Gamma Pro's own global hotkeys are paused, so pressing one records it instead of firing it. **(OD-2)**
- `Esc` cancels recording and keeps the previous hotkey.
- `Delete` or `Backspace` with no modifier clears the hotkey. With modifiers (e.g. `Ctrl+Delete`), they are recorded like any other key.
- `Win` is recorded as a modifier.
- If the combination breaks a rule in §7.2, a pop-up explains why and the previous hotkey stays.

A recorded or cleared hotkey is registered or unregistered for this session immediately, but is written to the config only by Save or New (§6.8).

### 7.4 Registration at launch and when discarding

- At launch, every saved hotkey is registered.
- A saved hotkey that fails to register stays in the config and is inactive for this session, and the status area shows a warning. The same applies when an unsaved hotkey change is rolled back and the saved hotkey can't be registered again.

### 7.5 Key names **(OD-3)**

Hotkeys are stored and compared using these names. They don't depend on the keyboard layout and are based on the W3C UI Events `code` names. Reading accepts any letter case; writing always uses the spelling below.

| Group | Names |
| --- | --- |
| Letters | `A` … `Z` |
| Digits (main row) | `0` … `9` |
| Function | `F1` … `F24` |
| Numpad | `Numpad0` … `Numpad9`, `NumpadAdd`, `NumpadSubtract`, `NumpadMultiply`, `NumpadDivide`, `NumpadDecimal` |
| Punctuation | `Comma`, `Period`, `Slash`, `Semicolon`, `Quote`, `BracketLeft`, `BracketRight`, `Backslash`, `Minus`, `Equal`, `Backquote` |
| Editing and navigation | `Enter`, `Tab`, `Space`, `Backspace`, `Delete`, `Insert`, `Home`, `End`, `PageUp`, `PageDown`, `Up`, `Down`, `Left`, `Right` |
| Other | `Pause`, `PrintScreen`, `ScrollLock` |
| Media | `MediaPlayPause`, `MediaNext`, `MediaPrevious`, `MediaStop`, `VolumeUp`, `VolumeDown`, `VolumeMute` |
| Browser | `BrowserBack`, `BrowserForward`, `BrowserRefresh`, `BrowserStop`, `BrowserSearch`, `BrowserFavorites`, `BrowserHome` |
| Launch | `LaunchMail`, `LaunchApp1`, `LaunchApp2`, `LaunchMediaSelect` |

- Modifiers are stored in the order `Ctrl`, `Alt`, `Shift`, `Win`, without duplicates.
- On the hotkey button and in tooltips, keys are shown with the name Windows gives them on the current keyboard layout (e.g. `,` for `Comma`). Modifiers are joined with `+`.

### 7.6 In-app shortcuts

| Shortcut | Action | Works when |
| --- | --- | --- |
| `Ctrl+S` | Save | Main window has focus |
| `Ctrl+N` | New | Main window has focus |
| `Delete` | Delete (only if enabled) | Main window has focus and no text field has focus **(OD-7)** |
| `Ctrl+Z` | Reset | Any Gamma Pro window has focus and no text field has focus. Text fields keep their own undo. **(OD-7)** |
| `Ctrl+H` | Hide. Other Gamma Pro windows close first. | Any Gamma Pro window has focus |
| `Ctrl+Q` | Exit. Other Gamma Pro windows close first. | Any Gamma Pro window has focus |

Hovering over Save, New, Delete, Reset, Hide and Exit shows their shortcut in a tooltip.

---

## 8. Localization

- Supported languages: English (`en-US`), Simplified Chinese (`zh-CN`) and Traditional Chinese (`zh-TW`). All strings are embedded.
- If the config has no valid language, Gamma Pro detects one:

| System language / script | App language |
| --- | --- |
| `zh-CN`, `zh-SG`, `zh-Hans` | Simplified Chinese |
| `zh-TW`, `zh-HK`, `zh-MO`, `zh-Hant` | Traditional Chinese |
| anything else | English |

- Changing the language in the dropdown takes effect at once and is written to the config immediately.
- These are never translated: `Normal`, the `%` sign, and monitor model names.

---

## 9. Configuration file

### 9.1 Location and writing

- The file is `Gamma Pro.json`, next to the `.exe`. It is the single source of truth for everything saved.
- **Writes are atomic:** Gamma Pro writes `Gamma Pro.json.tmp`, then replaces `Gamma Pro.json` with it. A leftover `.tmp` file is deleted at launch. **(OD-5)**
- **At launch,** if the folder isn't writable or the config can't be created or written, Gamma Pro shows a clear error saying to move it to a writable folder, then exits. This happens before any ramp is touched.
- **While running,** a failed write is retried for about one second. **(OD-5)** If it still fails:
  - A pop-up and a red status message explain the problem.
  - Gamma Pro keeps running with its current state in memory.
  - The change isn't treated as saved.

### 9.2 Schema (version 2) **(OD-3)**

```json
{
  "schemaVersion": 2,
  "language": "en-US",
  "profiles": [
    {
      "name": "Normal",
      "red":   { "gamma": 1.0, "brightness": 0, "contrast": 1.0 },
      "green": { "gamma": 1.0, "brightness": 0, "contrast": 1.0 },
      "blue":  { "gamma": 1.0, "brightness": 0, "contrast": 1.0 },
      "hotkey": null
    },
    {
      "name": "Night",
      "red":   { "gamma": 1.0, "brightness": 0, "contrast": 1.0 },
      "green": { "gamma": 0.9, "brightness": -5, "contrast": 1.0 },
      "blue":  { "gamma": 0.7, "brightness": -15, "contrast": 1.0 },
      "hotkey": { "modifiers": ["Ctrl", "Alt"], "key": "F9" }
    }
  ]
}
```

- `language` must be one of the codes in §8.
- `hotkey` is `null` or uses the names in §7.5.
- Profiles are listed (in the profile box and the tray) in file order. `Normal` comes first, and new profiles are added at the end.

### 9.3 Loading and repair **(OD-5)**

| Situation | Behaviour |
| --- | --- |
| File missing | Create it with only the `Normal` profile. |
| Not JSON, not a Gamma Pro config, or no `schemaVersion` | Rename it to `Gamma Pro (old).json` (or `Gamma Pro (old 2).json`, `(old 3)`, … if taken), create a new file, and show a warning. |
| `schemaVersion` newer than supported | Show an error saying the file was made by a newer Gamma Pro, and exit. The file is left untouched. |
| `schemaVersion` older than current | Keep a copy under the `(old N)` naming above, convert the file in memory, and save it. Version 1 → 2: a `Linked` profile's values go to all three channels; a `Red`/`Green`/`Blue` profile's values go to that channel and the others get defaults; .NET key names are converted to §7.5 names. |
| `language` missing or invalid | Detect it (§8). |
| Profile name missing, invalid or a duplicate (ignoring case) | Skip that profile. For duplicates, the first one wins. |
| Channel settings missing or not numbers | Skip that profile. |
| Setting out of range | Clamp it into range. |
| Hotkey invalid, or same as an earlier profile's | Keep the profile and drop the hotkey. |
| `Normal` missing | Create it. |
| `Normal` with non-default values | Reset the values and keep its hotkey. |
| Second `Normal` | Skip it. |
| Unknown fields | Ignore them. They disappear on the next write. |

- After any repair, the repaired config is written back.
- Every case above except "file missing" shows a warning in the status area. If there are several, Gamma Pro shows one summary.

---

## 10. User interface

### 10.1 Main window

- Fixed size; it can't be resized.
- Native WinForms look throughout. Panels are titled group boxes that each hold widgets on one topic.
- The close button means Hide: the app keeps running in the tray.
- The window is shown at launch. **(OD-1)**

```text
+- Color adjustment ----------------------+ +- LUT preview ---------+
| Gamma       [-------|--------]  [1.00 ] | |                       |
| Brightness  [-------|--------]  [0    ]%| |                       |
| Contrast    [-------|--------]  [1.00 ] | |     square graph      |
+-----------------------------------------+ |                       |
+- Channels ------------------------------+ |                       |
| (o) Linked  ( ) Red  ( ) Green  ( ) Blue| |                       |
+-----------------------------------------+ +-----------------------+
+- Monitor ------------------------------------------------------------+
| Apply to                          [Display 1: 32M2V              v]  |
+----------------------------------------------------------------------+
+- Profiles -----------------------------------------------------------+
| Color profile                     Hotkey                             |
| [Normal                       v]  [Unassigned ] [Save] [New] [Delete]|
+----------------------------------------------------------------------+
| Ready                                                       [debug]  |  <- status area
[Reset]              [About]  [English        v]        [Hide] [Exit]
```

### 10.2 Top row

- The left column takes about 60% of the width and holds Color adjustment above Channels, both the same width. LUT preview takes about 40% on the right.
- **Sizing:** `BASE_WIDTH` is the smallest width that comfortably fits the four channel radio buttons. The Channels panel is slightly wider than that, and the window is about `BASE_WIDTH / 0.6` wide, plus borders and spacing.
- The LUT preview's graph area must be square, and it sets the height of the top row. The Channels panel is just tall enough for its title, the radio row and native spacing.
- **Color adjustment panel:** three rows (Gamma, Brightness, Contrast), each with a label, a slider and a textbox, lined up in columns. Brightness has an extra `%` after its textbox.
  - Sliders apply while they move.
  - Textboxes apply on Enter or when they lose focus. Input that isn't a valid number in range shows a pop-up and reverts to the last valid value.
- **Channels panel:** `Linked`, `Red`, `Green`, `Blue` radio buttons in one row (§4.2).
- **LUT preview:** X axis is input 0–255, Y axis is output 0–255. It shows the selected monitor's ramp as it actually is.
  - If all three curves are identical, it draws one black line.
  - Otherwise it draws the red, green and blue curves in their colours, with the channel being edited drawn on top.
  - The identity ramp is a straight black diagonal.

### 10.3 Monitor panel

- Full width, one row: the localized `Apply to` label on the left, and the monitor dropdown from about the middle to the right edge.
- Just tall enough for its contents.

### 10.4 Profiles panel

- Full width, with a label row (`Color profile` above the profile box, `Hotkey` above the hotkey button) and a widget row.
- **Widget row:**
  - The editable profile box fills the remaining width.
  - The hotkey button has a fixed width and may be wider than the other buttons. It shows `Unassigned` or the key combination, with the full combination in a tooltip if it doesn't fit.
  - Save, New and Delete are native default width, all the same.
- Typing in the profile box edits the active profile's name (§6.5).

### 10.5 Status area

- Full width, below the Profiles panel, the same height as the Monitor panel.
- It shows one short message: `Ready`, `Applied to Display 1`, or the latest warning or error.
- **Soft, unsaturated backgrounds:** green for success, yellow for warnings, red for errors. **(OD-12)**
- Debug builds only: a small button at the right end copies the latest raw error text to the clipboard.

### 10.6 Bottom row

- Reset on the left.
- About and the language dropdown grouped in the centre.
- Hide and Exit on the right, with Exit rightmost.
- Native default button widths and spacing.

### 10.7 About window

- Shows:

  ```text
  By: Leo Maxwell
  Under GPL v3
  Special thanks to Nyaacinth!
  Source: https://github.com/leo-maxwell/gamma-pro
  ```

- The source link is clickable.
- Closing it closes only the About window.

### 10.8 Tray icon

- The tray icon is shown while Gamma Pro runs.
- Left-click shows the main window and does not open the menu.
- Right-click opens:

```text
Settings
---
Profiles  >   (every profile; the selected monitor's active profile is checked)
Reset
---
Exit
```

- `Settings` shows the main window. There is no separate settings window.
- Choosing a profile applies it (§6.4).
- `Reset` and `Exit` do the same as the buttons.

### 10.9 Buttons

- **Reset:** makes `Normal` active, sets the channel choice to `Linked` and all values to their defaults, then applies the identity ramp to the selected monitor. **(OD-11)**
- **Hide:** hides the main window; Gamma Pro keeps running in the tray.
- **Exit:** see §3.5. It never asks about unsaved changes.

---

## 11. Startup and messages

### 11.1 Startup

1. Enforce single instance (§2.5).
2. Load or create the config (§9). Exit on fatal config errors.
3. Install the crash handlers (§3.5).
4. Select the primary monitor and show its real state (§3.4). Gamma Pro changes no ramp at launch. **(OD-1)**
5. Register saved hotkeys (§7.4).
6. Show the main window and the tray icon. The status area shows `Ready`, or the most important warning from startup.

### 11.2 Pop-up or status area

- **Pop-ups are only for:**
  - user input that is invalid (textbox, profile name, hotkey)
  - the Delete confirmation
  - config errors (§9.1)
- **Everything else goes to the status area only.** That includes `SetDeviceGammaRamp` refusals, external changes, hotkey registration failures, and anything triggered by a global hotkey.
- Failures to restore ramps on exit or on a crash are silent.
- Gamma Pro must never crash because a gamma ramp call fails.

---

## 12. Known limitations

- **HDR:** no special handling. Gamma Pro works on HDR displays, but the result may look washed out or different from SDR. This is accepted.
- **One monitor at a time:** only the selected monitor is edited. Profiles and hotkeys always act on it, and you can't see which monitor that is while the window is hidden.
- **Windows' ramp limit:** Windows refuses ramps too far from normal, and the limit varies by display (§4.4). Gamma Pro doesn't change system settings to raise it. A commonly reported registry value, `GdiIcmGammaRange`, may lift the limit; users can set it at their own risk.
- **One gamma tool:** Gamma Pro assumes it is the only gamma tool. When another program changes a monitor's ramp, Gamma Pro shows the change and stops managing that monitor (§3.3).
- **Killed process:** if Gamma Pro is killed (Task Manager, power loss), screens keep its adjustments until something else resets them, such as a restart.
- **Reserved combinations:** Win+key combinations that Windows reserves can't be used as hotkeys.

---

## 13. Ongoing decisions

Each item below is reflected in the body as the best current text.

| ID | Topic | Current text in the PRD | Status |
| --- | --- | --- | --- |
| OD-1 | Persistence across launches | Every launch starts fresh: primary monitor, real state shown, window visible. Nothing about the last session is restored, and there is no start-with-Windows option. | **Open.** Options: remember the last profile (per monitor?) and re-apply it at launch; optional autostart; start hidden in the tray. |
| OD-2 | Global hotkey policy | §7.2 rules 1–3 and 5, and pausing hotkeys while recording (§7.3). | **Open (to be solved later).** The goal "never capture normal typing" is settled. Rules 1–3 and the additions to rule 5 (`Ctrl+Y`, `Alt+F4`, `Alt+Tab`) were proposed by Claude. The old PRD also allowed unmodified F1–F12, media, browser and launch keys. |
| OD-3 | Key names and schema v2 | Layout-independent key names (§7.5), names Windows gives for display, schema v2 with three channels (§9.2). | Proposed. The current code stores .NET `Keys` enum names, which have aliases (`Next`/`PageDown`) and unclear display names (`Oemcomma`). |
| OD-4 | Windows ramp limit | Search for the furthest accepted value for sliders and textboxes; status-only warnings; profiles aren't partly applied (§4.4). | Proposed. |
| OD-5 | Config file details | Repair table (§9.3), especially: newer files left untouched; out-of-range values clamped; a bad hotkey drops only the hotkey; write retries while running; fixed `.tmp` name. Names limited to 32 characters instead of 32 UTF-8 bytes. | Proposed. The current code skips whole profiles for bad hotkeys or values and exits on any write failure. |
| OD-6 | Save / New / Delete | Enter in the name box = Save; Save on `Normal` saves only the hotkey; New uses a typed name and moves the hotkey only if it's free; Delete needs confirmation and saves immediately (§6.5–6.7). | Proposed. These resolve contradictions in the old PRD. |
| OD-7 | In-app shortcut scope | `Delete` and `Ctrl+Z` don't act while a text field has focus; `Ctrl+,` is no longer reserved (§7.6). | Proposed. |
| OD-8 | Switching monitors | Selecting a monitor only changes which monitor the UI shows and edits. Other monitors keep their adjustments until exit (§3.2). | Proposed. The old PRD applied the current settings to the newly selected monitor, which would leave the previous monitor in a state the UI no longer shows. |
| OD-9 | External changes in detail | Windows resets are recognised (identity ramp shortly after a display change, wake or unlock) and re-applied; an externally changed monitor rejoins the revert list, with a new original, when Gamma Pro changes it again; the UI shows the closest slider match (§3.3–3.4). | Proposed. The basic rule (show the truth, don't fight, drop from the revert list) is settled. |
| OD-10 | `Linked` with differing channels | Textboxes show `Mixed`; moving the slider sets all three channels (§4.2). | Proposed. |
| OD-11 | Meaning of Reset / `Normal` | `Normal` and Reset apply the identity ramp. The original ramp is used only when reverting (exit, crash). This keeps the sliders truthful, since `Normal` always shows 1.00 / 0 / 1.00. | Proposed. |
| OD-12 | Smaller UI details | Button named **New** (it was also called "Save as"); tray item named **Reset** (it was "Restore defaults"); a yellow status colour for warnings; a hotkey behaves exactly like choosing the profile; the selected monitor falls back to the primary one when disconnected. | Proposed. |

---

## 14. Acceptance checklist

1. Builds as one `.exe` on .NET Framework 4.8 and runs on a clean Windows 10 1903+ machine. It reads and writes only `Gamma Pro.json` (plus its `.tmp` and `(old N)` backups).
2. Only `Get/SetDeviceGammaRamp` change colours; only `RegisterHotKey` provides global hotkeys.
3. For any settings, the curve matches §4.3 exactly, and the preview and the applied ramp come from the same function.
4. Red, green and blue can be set independently, saved in a profile, and restored by applying that profile.
5. Adjust two monitors, then Exit: both get their original ramps back.
6. Adjust a monitor, then have another tool change its ramp: within about one second the UI shows the new state, and Exit doesn't restore that monitor.
7. Change resolution or wake from sleep while adjusted: the adjustment comes back without user action.
8. Force an unhandled exception while adjusted: the screens get their original ramps back.
9. Dragging a slider past what the display accepts stops at the limit, with no pop-up.
10. Launching with a non-identity ramp changes nothing and shows the real curve.
11. No hotkey that captures typing can be recorded (e.g. `Shift+A`, `Ctrl+Alt+E`, plain `A`).
12. Each repair case in §9.3 behaves as described, and a file with a newer `schemaVersion` is left untouched.
13. `Normal` can't be renamed or deleted, and Save on `Normal` keeps only its hotkey.
14. Closing or hiding the window keeps Gamma Pro in the tray, and a second launch brings back the first instance.
15. All three languages show fully translated UI text, and `Normal` reads `Normal` in each.
