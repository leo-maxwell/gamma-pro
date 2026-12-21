# Gamma Pro PRD

**Status:** draft for the revamp · **Last updated:** 2026-12-21

Open questions, when there are any, are tagged **(OD-n)** and tracked in [§13 Ongoing decisions](#13-ongoing-decisions). Deferred features are in [§14 Backlog](#14-backlog).

In this document, **must** means required and **should** means expected unless there is a good reason not to. UI text is shown in `code style` and must be used exactly as written. API, key, file and config names also appear in `code style`.

The sections build on each other: the color model (§3) and monitors (§4) come first, then how Gamma Pro controls a monitor's ramp (§5), then profiles (§6) and hotkeys (§7). §5 refers ahead to profiles and hotkeys; its Terms table (§5.1) defines what it needs from them. Localization, the config file, the user interface, and startup and pop-up rules follow in §8 to §11. Known limitations, open decisions, the backlog and the acceptance checklist close the document (§12 to §15).

---

## 1. Overview

Gamma Pro is a small, portable Windows tray utility. It adjusts the gamma, brightness and contrast of one monitor at a time, separately for the red, green and blue channels, through the Windows GDI gamma ramp. Adjustments can be saved as profiles, and each profile can be switched to with a global hotkey.

Gamma Pro is meant to be the only gamma tool on the computer. Four rules shape its behavior:

1. **While Gamma Pro controls a screen, the screen looks the way the app shows it.**
2. **What the app says about the screen is always true.** The LUT Preview always shows a monitor's actual ramp and says what it is (§5.2). If anything else changes that ramp, Gamma Pro shows the change and gives up control of that monitor. It never fights to get control back.
3. **Every change either succeeds or fails.** If Windows refuses a change the user asks for, the screen doesn't change, and the app says so. Gamma Pro never applies something other than what the user asked for.
4. **Gamma Pro cleans up only after itself.** On exit, and as far as possible on a crash, every monitor it still controls gets back the ramp it had before Gamma Pro changed it.

---

## 2. Constraints

### 2.1 Platform

- WinForms on .NET Framework 4.8.
- Must run out of the box on Windows 10 1903 and later, including Windows 11. No other runtime (.NET 8/10, Windows App SDK, …) may be required.
- The main window uses `AutoScaleMode.Dpi`, and the process is Per-Monitor V2 DPI aware. This is set without a separate `.exe.config` file (§2.4), for example through the manifest embedded in the `.exe`. The window handles DPI changes itself (§10.1).

### 2.2 Gamma backend

- Only `GetDeviceGammaRamp` and `SetDeviceGammaRamp` may change or read colors.
- Not allowed: newer color, HDR, post-processing, overlay, driver, GPU-vendor, DirectX, ICC/WCS, DDC/CI, hook, injection or game-process mechanisms.
- Display APIs that don't touch color may be used to enumerate monitors and get their handles, device paths, positions, friendly names and EDID data (§4). So may Windows notifications for display, power and session changes.

### 2.3 Global hotkeys

- Global hotkeys use only `RegisterHotKey`, `UnregisterHotKey` and `WM_HOTKEY`. Hotkeys are registered with `MOD_NOREPEAT`, so holding a hotkey applies the profile once.

### 2.4 Distribution

- One `.exe` file. No satellite assemblies, external resources or localization files; all strings are embedded.
- The only file the app uses is `Gamma Pro.json`, in the same folder as the `.exe`, plus its temporary write file and renamed backups (§9).
- The `.exe` should be as small as reasonably possible; under 1 MB is preferred.

### 2.5 Single instance

- Only one instance may run. Starting a second one shows the existing instance's main window, brings it to the front, and exits.
- The second instance must call `AllowSetForegroundWindow` for the first instance's process before signalling it; otherwise Windows often refuses to bring the first instance to the front.

### 2.6 Performance

- Gamma Pro is a small, lightweight program. Every action and hotkey must take effect as quickly as possible, and the app must stay light while idle in the tray.

---

## 3. Color model

### 3.1 Settings

A profile stores three independent sets of settings: one each for red, green and blue.

| Setting | Range (inclusive) | Step | Display format | Default |
| --- | --- | --- | --- | --- |
| Gamma | 0.20 – 4.45 | 0.01 | 2 decimal places | 1.00 |
| Brightness | −50% – +50% | 1% | integer percent | 0 |
| Contrast | 0.20 – 5.00 | 0.01 | 2 decimal places | 1.00 |

The defaults on all three channels produce the identity ramp bit for bit (§3.3).

**Valid values** (how sliders and textboxes apply is in §10.2):

- Values are shown with `.` as the decimal separator in every language. Typing accepts both `.` and `,`.
- A number outside the range is clamped to the nearest valid value, and a number between steps (such as gamma `1.234`) is rounded to the nearest step, in decimal arithmetic, halves away from zero.
- Text that isn't a number shows a pop-up error and goes back to the last valid value. An empty textbox goes back to the last valid value without a pop-up.

### 3.2 Editing channels

The Channels panel chooses which channel or channels the sliders edit:

| Choice | Sliders show and edit |
| --- | --- |
| `Linked` | All three channels together (see below). |
| `Red` / `Green` / `Blue` | That channel only. The other two are unchanged. |

- The channel choice is runtime UI state. It isn't stored in profiles and defaults to `Linked`. It is one choice for the whole app: switching monitors or profiles keeps it, and a successful Reset sets it back to `Linked` (§10.6).
- **`Linked`, same value on all three channels:** the slider and textbox show that value, and a change sets the new value on all three.
- **`Linked`, values differ between channels:** that setting works as a master control.
  - The slider starts at the zero-offset position, which isn't necessarily its center, and the textbox shows a signed offset: `+0.00` for gamma and contrast, `+0` for brightness.
  - The slider's range is just wide enough to push every channel to either end of the setting's range. A number typed into the textbox is always read as an offset, signed or not. Offsets have the setting's step and are rounded like values (§3.1); an offset outside the slider's range is clamped to that range.
  - Moving the slider, or entering an offset, shifts every channel by the same amount from the values they had when the drag, step or textbox entry started. Each channel is clamped to its own range.
  - When the change ends (the slider is released, after each keyboard or mouse-wheel step on the slider, or when the textbox is committed), the display is worked out again from the new values. If they still differ, the slider's range is recalculated, the slider returns to the new zero-offset position and the textbox shows `+0.00` (or `+0`). If the three values are now equal, the normal value display returns.
  - Example: gamma red 1.00, green 0.90, blue 0.70, offset `+0.20` → 1.20, 1.10, 0.90.

### 3.3 Ramp generation

Gamma Pro builds a 256-entry curve for each channel from that channel's settings. This one function produces every ramp Gamma Pro builds from settings and writes with `SetDeviceGammaRamp` and every settings ramp it compares against (§5.2, §5.3). The LUT Preview doesn't use it: it draws the ramp read back from Windows (§5.2).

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

The ramp passed to Windows holds the red, green and blue curves, in that order. The **identity ramp** is `ramp[i] = i * 257` on every channel. It leaves every color unchanged.

Reference values for testing (entries 0, 64, 128, 192, 255 of one channel):

| Gamma, brightness, contrast | Entries |
| --- | --- |
| 0.70, −15, 1.00 | 0, 0, 14652, 33863, 55705 |
| 0.90, −5, 1.00 | 0, 10829, 27194, 44536, 62258 |
| 2.00, 0, 1.00 | 0, 32832, 46431, 56866, 65535 |
| 1.00, 0, 1.50 | 0, 8288, 32960, 57632, 65535 |
| 1.00, +30, 1.00 | 19661, 36109, 52557, 65535, 65535 |

The last row checks rounding: entry 64 is 140.5 × 257 = 36108.5, which rounds away from zero to 36109 (round-half-to-even would give 36108).

---

## 4. Monitors

Each item in the monitor dropdown is a **monitor entry**. Displays that mirror each other (duplicate mode) share one Windows display source, and so one gamma ramp. They form one entry, and Gamma Pro treats them as one monitor. Everywhere else in this document, "monitor" means a monitor entry.

**Monitor identity:** Gamma Pro tells entries apart by the set of device paths of the displays in them (one path, or several for a mirrored entry). A device path is unique per physical display and connection. The Windows display source an entry uses is looked up each time and may change, for example when other displays are plugged in or out; that alone doesn't change the identity. When the display arrangement changes so that entries merge or split (for example switching between extend and duplicate), their sets of device paths change, and the affected entries count as disconnected (§5.4). Names are only for people to read.

### 4.1 Monitor names

The monitor dropdown shows each monitor by a readable model name, such as `32M2V` or `LG G7`. There are no display numbers, and Gamma Pro doesn't try to match Windows' numbering. Cryptic names such as `DISPLAY1`, `\\.\DISPLAY1` or a device path must never be shown.

Each display's name is the first of these that works:

1. **Built-in panel:** a display Windows reports as built in (a laptop or tablet screen, whose output technology is internal, embedded DisplayPort or embedded UDI) is called `Built-in display` (localized). Panel model names are usually codes such as `LQ156M1JW01`, so they aren't used.
2. **Model name:** the display's model name from its EDID data (the display product name descriptor only, not the alphanumeric data string, which is usually a code). If that is missing, the monitor name Windows reports through `DisplayConfigGetDeviceInfo` (the target device name). Names that are generic, such as `Generic PnP Monitor` and its translations, don't count.
3. **Maker:** the maker from the three-letter manufacturer code in the EDID data, looked up in a built-in table of common codes (for example `DEL` → Dell, `GSM` → LG, `SAM` → Samsung), shown as `Dell monitor` (localized pattern; the maker name isn't translated).
4. **Anything else:** `Monitor` (localized).

The name of the display's Windows driver is never used, because it is never a model name and is often a translated generic name.

Every name is cleaned: connector suffixes such as ` (HDMI)` or ` (DP)` are removed, and repeated spaces are collapsed.

A mirrored entry's name is the names of its displays joined by ` + `, such as `32M2V + LG G7`.

### 4.2 Identical names

If two or more entries end up with the same name, a position suffix is added to each of them, based on where they sit in Windows' display arrangement. Positions compare the centers of the entries' desktop areas:

- Two entries: `(left)` and `(right)` if their centers are further apart horizontally than vertically; otherwise `(top)` and `(bottom)`. For example, `LG G7 (left)` and `LG G7 (right)`.
- Three or more: `(1)`, `(2)`, `(3)`, … in list order (§4.3).

The suffixes are localized.

### 4.3 The list

- Entries are sorted by the centers of their desktop areas: left to right, then top to bottom for equal horizontal positions.
- At launch, the selected monitor (§5.1) is the current primary monitor.
- The list refreshes when displays are connected, disconnected or rearranged. Names and order are worked out again, and the selected monitor stays selected wherever it moves in the list. If the selected monitor disappears, the primary monitor is selected and the status area shows a warning.

---

## 5. Gamma control

### 5.1 Terms

UI elements such as the profile box, the hotkey button and the status area are described in §10.

| Term | Meaning |
| --- | --- |
| **Selected monitor** | The monitor chosen in the Monitor panel. All editing, profiles and hotkeys act on it (§5.3 lists the writes to other monitors). It is runtime state only and is never saved. |
| **Identity ramp** | `ramp[i] = i * 257` on every channel; it leaves every color unchanged (§3.3). |
| **`Normal`** | The built-in profile that always holds the default settings, and so the identity ramp (§6.3). |
| **Matches** | Two ramps match if every entry of one is within 64 of the same entry of the other (one level of a 10-bit display pipeline). This allows for drivers that round ramp values. Ramps closer than that look the same on screen. |
| **Original ramp** | A monitor's ramp, read with `GetDeviceGammaRamp`, just before Gamma Pro takes control of that monitor. |
| **Applied ramp** | What `GetDeviceGammaRamp` returns right after Gamma Pro's last successful `SetDeviceGammaRamp` on that monitor. Some drivers round values, so comparisons use this read-back, not the array that was sent. If the read-back fails, see §5.4. |
| **Controlled monitor** | A monitor whose ramp Gamma Pro has set and still controls. Gamma Pro keeps its original ramp, to restore on exit (§5.7). A monitor stops being controlled when Gamma Pro loses control of it (§5.4). |
| **Active profile** | The profile the controls show for a monitor (§5.2). Each monitor has its own during a run. |
| **Unknown ramp** | A ramp that matches no saved profile (§5.2). |
| **Unsaved edits** | Differences between the settings the controls show and the active profile's saved settings, on the selected monitor (§6.5). On `Normal` they are called **temporary adjustments**. |

### 5.2 The controls and the LUT Preview

The main window shows the selected monitor in two ways:

- **The controls** (the sliders and textboxes, the Channels panel, the profile box and the hotkey button) show the monitor's active profile, including any unsaved edits. They always show a profile, and changing their values changes the screen (§5.3).
- **The LUT Preview** shows the monitor's actual ramp. Its graph draws the ramp as read from Windows, and its caption says what that ramp is. It is the app's statement of what is on the screen, and it is always true.

The two agree whenever Gamma Pro controls the monitor and can read its ramp. Otherwise they can differ, and the caption says so.

**The active profile:**

- **On a controlled monitor,** it is the profile Gamma Pro last applied or made active there.
- **On any other monitor,** it is worked out from the actual ramp each time that ramp is read (§5.4): the saved profile, `Normal` included, whose ramp matches with the smallest maximum difference, and the first in file order on a tie. An exact identity ramp therefore gives `Normal`. If no profile matches, the ramp is an **unknown ramp**: the active profile is `Normal`, and the caption says that the screen doesn't show it. A monitor Gamma Pro doesn't control has no unsaved edits.
- When the active profile changes this way, the controls follow it, and text that hasn't been committed is discarded (§10.2).

**The caption** (localized; the profile name isn't translated):

| Screen | Caption |
| --- | --- |
| The ramp can't be read (§5.6) | `Screen: can't be read` |
| Unknown ramp | `Screen: unknown adjustment` |
| The active profile, with unsaved edits | `Screen: Night (edited)` |
| The active profile | `Screen: Night` |

The tray menu checks the profile the caption names, and no profile when the ramp is unknown or can't be read.

### 5.3 Writing ramps and taking control

- Gamma Pro changes a monitor's ramp only in these cases:
  - The user changes something on the selected monitor: a slider, textbox or channel change; choosing a profile (profile box, tray or hotkey); New on a monitor Gamma Pro doesn't control (§6.7); deleting the active profile (§6.8); or Reset (or the tray's `Restore defaults`, which does the same, §10.8).
  - Reverting unsaved edits on the monitor being left when switching monitors (§6.5).
  - Updating other controlled monitors when a profile active on them is saved or deleted (§6.9).
  - Restoring original ramps on exit, crash, sign-out or shutdown (§5.7).
- A change applies the settings the controls show after it, or the saved settings of the profile chosen. On a monitor Gamma Pro doesn't control, a change therefore starts from the profile worked out from the ramp (§5.2); on an unknown ramp it starts from `Normal` and replaces the unknown ramp.
- **Taking control:** if the monitor isn't controlled yet, Gamma Pro first reads its current ramp and keeps it as the original. The monitor becomes controlled only once the write succeeds.
- **Leftover from an earlier run:** the first time in a run that Gamma Pro takes control of a monitor, it checks the ramp it reads. If it wasn't an unknown ramp (§5.2), Gamma Pro assumes the ramp is its own, left by a run that couldn't clean up, and stores the identity ramp as the original instead. A monitor that disconnects and comes back counts as new for this rule.
- Selecting a different monitor reads its ramp at once and applies nothing to it; the controls switch to its active profile. Each monitor keeps whatever Gamma Pro applied to it (unsaved edits on the monitor being left are reverted first, §6.5).

### 5.4 Losing control

- Every 0.2 seconds, Gamma Pro must read the actual ramp of every controlled monitor and compare it with that monitor's applied ramp. It also reads the selected monitor's ramp when that monitor isn't controlled. After every read of the selected monitor, the LUT Preview is redrawn, and on a monitor Gamma Pro doesn't control the active profile is worked out again (§5.2).
- If a controlled monitor's ramp no longer matches its applied ramp, something other than Gamma Pro changed it. That includes Windows itself, for example after a display-mode change, HDR toggle, sleep or sign-in. Gamma Pro has then lost control of that monitor:
  - The monitor is no longer controlled. Gamma Pro never re-applies its ramp and will not restore it on exit.
  - Its unsaved edits are dropped, and its active profile is worked out from its ramp (§5.2).
  - If it is the selected monitor, the status area shows a warning that the display was changed outside Gamma Pro.
- A failed read is not a difference: control isn't lost, and the next successful read decides (§5.6).
- **Read-back after a write:** if `SetDeviceGammaRamp` succeeds but the read-back fails:
  - The ramp that was sent counts as the applied ramp until a read succeeds. The first successful read replaces it, without being compared.
  - The ramp doesn't count as unreadable (§5.6); the next read updates the LUT Preview.
- Control comes back only when the user changes something on that monitor again (§5.3). The ramp at that moment becomes the new original.
- **A disconnected monitor** counts as losing control: it is no longer controlled, and its active profile and unsaved edits are dropped.

### 5.5 When Windows refuses a ramp

Windows refuses ramps that are too far from the identity ramp. The limit depends on the system, the driver and the display. A refused call changes nothing on screen, and Windows doesn't report why. Gamma Pro doesn't search for something close that Windows would accept: every change either succeeds or fails.

- **A refused change changes nothing,** except for the identity ramp (below). The screen, the controls, the active profile, its unsaved edits and the channel choice all stay as they were, and the status area shows a warning that this display doesn't accept the change. No pop-up appears. This holds for every change the user makes, from a slider step to a profile chosen by hotkey.
- **Sliders:** each position a drag passes through is a separate change. If the display refuses a position, the screen and the textbox keep the last accepted one, and when the slider is released it moves back to that position. A slider dragged past what the display accepts therefore stops at the limit.
- **Writes the user didn't make directly** (the revert on the monitor being left, §6.5, and updates of other monitors, §6.9): if Windows refuses one, Gamma Pro writes the identity ramp to that monitor instead, makes `Normal` active there, and shows a warning naming the monitor.
- **The identity ramp** (any write of it, for example Reset, choosing `Normal`, Delete or the fallback above): Windows always accepts it, so a refusal means writing doesn't work on that monitor at all. Gamma Pro can't control or restore it: the monitor is no longer controlled, its active profile is worked out from its ramp (§5.2), and the status area shows an error that Gamma Pro can't change this display. A Delete still deletes the profile.
- Saving a profile never checks its values against any display.

### 5.6 Ramps that can't be read

A read can fail, for example while the display is off.

- While a monitor's ramp can't be read, Gamma Pro writes to it only for the revert on the monitor being left (§6.5), updates of other monitors (§6.9) and the restores on exit, crash, sign-out and shutdown (§5.7).
- If the selected monitor's ramp can't be read (when it is selected, during the 0.2-second check, or just before Gamma Pro takes control of it, in which case the change isn't made):
  - The LUT Preview graph is empty, its caption says the ramp can't be read (§5.2), no profile is checked in the tray, and the status area shows an error.
  - The controls keep showing the monitor's active profile (`Normal` if it has never been read).
  - While that monitor is selected, everything in the Color Adjustment, Channels and Profiles panels is disabled, and so are `Reset` and the tray `Profiles` submenu and `Restore defaults`. The monitor dropdown, `About`, the language dropdown, `Hide` and `Exit` stay enabled.
  - Hotkeys do nothing for it, apart from the same error in the status area.
  - Gamma Pro keeps trying to read the ramp. The error stays until a read succeeds; then the controls are enabled again.

### 5.7 Exit and crashes

- **Exit** (Exit button, `Ctrl+Q`, or tray `Exit`) first checks each controlled monitor once more and skips any whose ramp no longer matches its applied ramp (§5.4). A monitor whose ramp can't be read at that moment counts as matching and is restored. It restores the original ramp of every remaining monitor, then quits. This is silent, and failures are ignored.
- **Crash:** Gamma Pro must install handlers for unhandled exceptions on the UI thread and on other threads. Before the process ends, they restore the controlled monitors on a best-effort basis, with the same final check where they can, then show a short message that Gamma Pro stopped unexpectedly and the displays were restored. In debug builds the raw error can be copied.
- **Windows sign-out or shutdown:** Gamma Pro restores the controlled monitors the same way as Exit, including the final check, without a message.
- A process that is killed outright (Task Manager, power loss) can't restore anything (§12).

---

## 6. Profiles

### 6.1 Data

A profile has:

- a `name`
- red, green and blue settings (§3.1)
- an optional `hotkey`

Profiles hold no monitor information.

### 6.2 Names

- Names are trimmed before saving. They must not be empty, and must not exceed 32 bytes in UTF-8.
- Names are case-sensitive. `Night` and `night` are different names, and names must be unique.
- `Normal` is reserved in every capitalization: no other profile may be called `normal`, `NORMAL`, and so on. It is always shown as `Normal` in every language.
- **Renaming:** typing in the profile box renames the active profile. The name is committed on Enter, or when focus moves to another control in the Gamma Pro window, like a textbox value (§10.2), and is saved to `Gamma Pro.json` at once. A rename is never an unsaved edit.
  - If the name is invalid or already used by another profile, a pop-up explains why, and the box goes back to the saved name.
  - Nothing changes on screen, and the profile stays active wherever it was, under its new name.
  - Choosing a profile from the box's list, like any other change of the active profile or monitor that doesn't move focus, discards a name that hasn't been committed (§10.2).
  - While `Normal` is active, the profile box's text can't be edited; choosing a profile from its list still works.

### 6.3 The `Normal` profile

- `Normal` always exists and always holds the default settings on all channels, which is the identity ramp.
- It can't be renamed or deleted. It may have a hotkey.
- While `Normal` is active, slider and textbox changes still apply to the screen, as **temporary adjustments**. Only New can keep them (§6.6, §6.7).

### 6.4 Applying a profile

- Choosing a profile in the profile box, in the tray `Profiles` submenu, or with its hotkey all do the same thing: the profile's saved settings are applied to the selected monitor, and it becomes that monitor's active profile.
- Choosing the profile that is already active applies its saved settings again, discarding unsaved edits (§6.5).

### 6.5 Unsaved edits

- Slider and textbox changes apply to the screen immediately, but are written to `Gamma Pro.json` only by Save or New. While the settings differ from the active profile's saved settings, they are **unsaved edits**; moving a slider back to the saved value leaves none. Names and hotkeys are saved as soon as they change (§6.2, §7.3), so they are never unsaved edits.
- A change on a monitor Gamma Pro doesn't control takes control of it (§5.3), so only the selected, controlled monitor can have unsaved edits, and at most one set exists at a time.
- **What discards them, and whether a warning comes first:**
  - **Choosing another profile or another monitor, or choosing the active profile again** (profile box, tray menu or monitor dropdown), first shows a pop-up warning that the current edits will be lost, with the buttons `Continue` and `Cancel`. `Cancel` changes nothing.
  - **A hotkey** never shows this pop-up. The status area notes that unsaved edits were discarded.
  - **Reset, Restore defaults and Exit** discard them without asking.
  - **Delete** discards them after its own confirmation (§6.8).
  - **Loss of control or a disconnect** (§5.4) drops them without a pop-up. Nothing is reverted, because Gamma Pro no longer controls that screen.
- **What discarding does on screen:**
  - **A profile chosen** (another one, or the active one again): its saved settings are applied. If Windows refuses them, the edits stay, even after `Continue` (§5.5).
  - **Another monitor:** the monitor being left gets its active profile's saved settings back (the identity ramp, for temporary adjustments). If Windows refuses them there, see the fallback in §5.5.

### 6.6 Save

- Save (the `Save` button or `Ctrl+S`) writes the active profile's settings, all three channels, to `Gamma Pro.json`.
- Save is enabled only while there are unsaved edits on a profile other than `Normal`.
- Other controlled monitors where the profile is active are updated (§6.9).

### 6.7 New

- New (the `New` button or `Ctrl+N`) creates a profile from the settings the controls show, all three channels, and makes it active. The previously active profile stays as it was last saved, so unsaved edits and temporary adjustments become the new profile's saved settings.
- The new profile is named with the first free name of `New Profile`, `New Profile 2`, `New Profile 3`, … (the base name is localized, and the generated name must fit the name limit). It has no hotkey, and it is added at the end of the list. Its name is selected in the profile box, so typing renames it right away (§6.2).
- **On a monitor Gamma Pro doesn't control,** New first applies the active profile, which takes control (§5.3); on an unknown ramp, that profile is `Normal`. If Windows refuses it, nothing is created (§5.5).

### 6.8 Delete

- Delete (the `Delete` button, or the Delete key outside text fields, §7.6) asks for confirmation, with the buttons `Delete` and `Cancel`. If the user confirms:
  - The profile is removed from `Gamma Pro.json` immediately.
  - Its hotkey is unregistered.
  - `Normal` becomes active and is applied on the selected monitor, and on every other controlled monitor where the deleted profile was active (§6.9).
- `Normal` can't be deleted. The `Delete` button is disabled while `Normal` is active, but its tooltip still shows (§7.6).

### 6.9 Profiles active on several monitors

A profile can be active on more than one monitor. A controlled monitor must always show its active profile, so when Save or Delete changes a profile from the selected monitor, every other controlled monitor where it is active is updated too: Save gives them the new saved settings (§6.6), and Delete switches them to `Normal` (§6.8). If Windows refuses an update, see the fallback in §5.5. Monitors Gamma Pro doesn't control are never touched; their active profile is worked out again the next time their ramp is read (§5.2). A rename changes nothing on screen (§6.2).

---

## 7. Hotkeys

### 7.1 Global profile hotkeys

- Each profile may have one hotkey. While Gamma Pro runs, the hotkey applies that profile to the selected monitor, whether or not Gamma Pro has focus.
- Hotkeys never show pop-ups; their only feedback is the status area (§11.2).

### 7.2 What can be a hotkey

Global hotkeys take a key combination away from every other app, so Gamma Pro registers them responsibly. A hotkey must never capture normal typing and must never take a common shortcut away from other apps. The rules are deliberately conservative.

A hotkey is zero or more modifiers (`Ctrl`, `Alt`, `Shift`, `Win`) plus exactly one key that isn't a modifier. Keys are named as in §7.5. A hotkey must pass all of these rules:

1. **Function keys:** `F1`–`F24` may be used with any modifiers or none, including a single modifier such as `Shift`. The common function-key shortcuts, such as `F2`, `F5`, `Alt+F4`, `Ctrl+F5` and every combination with `F12`, are refused through the blacklist (rule 6).
2. **No modifier:** apart from function keys, allowed only for `Pause`, `LaunchApp1` and `LaunchApp2`. These three may also take any modifiers, like function keys, except that `Pause` can't be combined with `Ctrl`: Windows turns any combination of Ctrl and Pause into a different key. Every other key is refused without modifiers.
3. **Modifiers required:** every other key (not a function key, `Pause`, `LaunchApp1` or `LaunchApp2`) needs at least two modifiers. A single modifier (`Ctrl+F`, `Alt+F`, `Shift+F`, `Win+F`) is never enough. `Shift` does count toward the two.
4. **Character keys:** the character keys are letters, main-row digits, punctuation (including `IntlBackslash`), `Space`, `Numpad0`–`Numpad9` and `NumpadDecimal`. The numpad operators are not character keys.
   - **AltGr:** `Ctrl+Alt` and `Ctrl+Alt+Shift` without `Win` are always refused with a character key. On many keyboard layouts these combinations type characters.
   - **Numpad and Shift:** any combination with `Shift` and `Numpad0`–`Numpad9` or `NumpadDecimal` is refused. With NumLock on, Windows turns Shift plus these keys into navigation keys, so such a hotkey could never fire.
5. **Esc:** `Esc` can't be used, because it cancels recording.
6. **Common shortcuts:** every combination in the hotkey blacklist, [Docs/HotkeyBlacklist.md](HotkeyBlacklist.md), is refused. That file is the only place the list is kept. The build embeds the list into the `.exe`, generated from that file, and code must not repeat entries anywhere else.
7. **Gamma Pro's own shortcuts:** `Ctrl+S`, `Ctrl+N`, `Ctrl+Z`, `Ctrl+H`, `Ctrl+Q` and `Ctrl+,` are app shortcuts and are never profile hotkeys. Rule 3 already refuses them.
8. **Duplicates:** a hotkey already used by another profile is refused.
9. **Registration:** a combination that `RegisterHotKey` can't register is refused when recording. This includes combinations Windows or other apps already own. A saved hotkey that fails to register at launch is kept but inactive (§7.4).

### 7.3 Recording a hotkey

Clicking the hotkey button starts recording, and its text changes from `Unassigned` or the current combination to `Recording`. While recording:

- Gamma Pro unregisters its own global hotkeys and pauses its in-app shortcuts (§7.6), so pressing one records it instead of triggering it. Unregistering is needed because Windows never delivers a registered hotkey's key press to the window. Recorded in-app `Ctrl` shortcuts are then refused by §7.2 rule 7, and unmodified `Delete` clears the hotkey (below).
- A valid combination ends recording and becomes the active profile's hotkey. It is saved to `Gamma Pro.json` at once and registered, and the previous hotkey is unregistered. Pressing and releasing modifiers alone doesn't end recording.
- `Esc`, with or without modifiers, cancels recording and keeps the previous hotkey.
- Unmodified `Delete` or `Backspace` clears the hotkey, which is saved at once. With modifiers, such as `Ctrl+Delete`, they are recorded like any other key.
- `Win` is recorded as a modifier.
- If the hotkey button loses focus, recording is cancelled.
- A combination that breaks §7.2, or uses a key with no name in §7.5 (such as CapsLock, NumLock or the Menu key), shows a pop-up error, the previous hotkey is kept, and recording ends.
- When recording ends, all current hotkeys are registered again, including any that failed earlier. Any that fail get the §7.4 warning.
- A combination another app has registered never reaches Gamma Pro, because Windows delivers it to that app, so pressing it while recording does nothing here. This is expected. A combination that does arrive but fails to register is refused by rule 9.
- Windows still handles its own Win-key shortcuts while recording, for example `Shift+Win+S`, or Win pressed alone opening Start. If that moves focus away, recording is cancelled as above. This is expected.
- Implementation notes: Windows reports `Ctrl+Pause` as the Cancel key rather than `Pause` (Cancel has no name in §7.5, so it is refused), and often reports `PrintScreen` only when it is released, not when it is pressed. While recording, the hotkey button must receive Tab, Enter and the arrow keys as ordinary key presses (for example by overriding `IsInputKey` or `ProcessDialogKey`), and must suppress the menu activation that Alt and F10 normally trigger, so these keys are recorded or refused like any other.


### 7.4 Registration at launch

- At launch, every saved hotkey is registered.
- If a saved hotkey fails to register, it stays in the config and is inactive until a later registration succeeds (hotkeys are registered again whenever recording ends, §7.3), and the status area shows a warning.

### 7.5 Key names

`RegisterHotKey` works with Windows virtual keys, so a hotkey is stored by its virtual key, using the names below.

- Letters and digits name the virtual keys for A–Z (0x41–0x5A) and the main-row 0–9 (0x30–0x39) (on most layouts, the letters and digits printed on those keys).
- Each punctuation name stands for the virtual key that the US layout gives the key printed with that character. Virtual keys depend on the keyboard layout, so on other layouts the same virtual key may be printed differently or sit elsewhere (for example `Semicolon` is the Ü key on a German layout).
- The names are based on the W3C UI Events key-code names, shortened (for example `A` instead of `KeyA`, `Up` instead of `ArrowUp`).
- Reading accepts any letter case; writing always uses the spelling below.

| Group | Names |
| --- | --- |
| Letters | `A` … `Z` |
| Digits (main row) | `0` … `9` |
| Function | `F1` … `F24` |
| Numpad | `Numpad0` … `Numpad9`, `NumpadAdd`, `NumpadSubtract`, `NumpadMultiply`, `NumpadDivide`, `NumpadDecimal` |
| Punctuation | `Comma`, `Period`, `Slash`, `Semicolon`, `Quote`, `BracketLeft`, `BracketRight`, `Backslash`, `IntlBackslash`, `Minus`, `Equal`, `Backquote` |
| Editing and navigation | `Enter`, `Tab`, `Space`, `Backspace`, `Delete`, `Insert`, `Home`, `End`, `PageUp`, `PageDown`, `Up`, `Down`, `Left`, `Right` |
| Other | `Esc`, `Pause`, `PrintScreen`, `ScrollLock` |
| Media | `MediaPlayPause`, `MediaNext`, `MediaPrevious`, `MediaStop`, `VolumeUp`, `VolumeDown`, `VolumeMute` |
| Browser | `BrowserBack`, `BrowserForward`, `BrowserRefresh`, `BrowserStop`, `BrowserSearch`, `BrowserFavorites`, `BrowserHome` |
| Launch | `LaunchMail`, `LaunchApp1`, `LaunchApp2`, `LaunchMediaSelect` |

Virtual keys for the names that aren't obvious (the rest map directly, e.g. `A` → 0x41, `F9` → `VK_F9`, `Up` → `VK_UP`):

| Name | Virtual key |
| --- | --- |
| `Comma`, `Period`, `Minus`, `Equal` | `VK_OEM_COMMA`, `VK_OEM_PERIOD`, `VK_OEM_MINUS`, `VK_OEM_PLUS` |
| `Semicolon`, `Slash`, `Backquote` | `VK_OEM_1`, `VK_OEM_2`, `VK_OEM_3` |
| `BracketLeft`, `Backslash`, `BracketRight`, `Quote` | `VK_OEM_4`, `VK_OEM_5`, `VK_OEM_6`, `VK_OEM_7` |
| `IntlBackslash` | `VK_OEM_102` (the extra key on ISO keyboards) |
| `Numpad0`…`Numpad9`, `NumpadAdd`, `NumpadSubtract`, `NumpadMultiply`, `NumpadDivide`, `NumpadDecimal` | `VK_NUMPAD0`…`VK_NUMPAD9`, `VK_ADD`, `VK_SUBTRACT`, `VK_MULTIPLY`, `VK_DIVIDE`, `VK_DECIMAL` |
| `Enter`, `Backspace`, `Esc`, `PageUp`, `PageDown`, `PrintScreen` | `VK_RETURN`, `VK_BACK`, `VK_ESCAPE`, `VK_PRIOR`, `VK_NEXT`, `VK_SNAPSHOT` |
| `MediaPlayPause`, `MediaNext`, `MediaPrevious`, `MediaStop` | `VK_MEDIA_PLAY_PAUSE`, `VK_MEDIA_NEXT_TRACK`, `VK_MEDIA_PREV_TRACK`, `VK_MEDIA_STOP` |
| `VolumeUp`, `VolumeDown`, `VolumeMute` | `VK_VOLUME_UP`, `VK_VOLUME_DOWN`, `VK_VOLUME_MUTE` |
| `BrowserBack` … `BrowserHome` | `VK_BROWSER_BACK` … `VK_BROWSER_HOME` |
| `ScrollLock` | `VK_SCROLL` |
| `LaunchMail`, `LaunchApp1`, `LaunchApp2`, `LaunchMediaSelect` | `VK_LAUNCH_MAIL`, `VK_LAUNCH_APP1`, `VK_LAUNCH_APP2`, `VK_LAUNCH_MEDIA_SELECT` |

- Modifiers are stored in the order `Ctrl`, `Alt`, `Shift`, `Win`, without duplicates. A hotkey without modifiers is stored with `"modifiers": []`. When reading, modifiers in another order or repeated are accepted and normalized, in any letter case.
- Key names are never localized. On the hotkey button and in tooltips, a hotkey is shown exactly as stored, joined with `+`, for example `Ctrl+Alt+Shift+F9` or `Ctrl+Alt+Win+PageDown`.

### 7.6 In-app shortcuts

| Shortcut | Action | Works when |
| --- | --- | --- |
| `Ctrl+S` | Same as `Save` | The main window has focus |
| `Enter` | Commits a rename (§6.2) | The profile box has focus |
| `Ctrl+N` | Same as `New` | The main window has focus |
| `Delete` | Same as `Delete` | The main window has focus, outside text fields |
| `Ctrl+Z` | Same as `Reset` | Any Gamma Pro window has focus, outside text fields |
| `Ctrl+H` | Same as `Hide`; other Gamma Pro windows close first | Any Gamma Pro window has focus, including text fields (they would otherwise treat it as Backspace, so Gamma Pro must handle it first) |
| `Ctrl+Q` | Same as `Exit`; other Gamma Pro windows close first | Any Gamma Pro window has focus |
| `Ctrl+,` | Reserved and consumed; no action yet | The main window has focus |

- A shortcut does nothing while its button is disabled (§5.6, §6.6, §6.8), except that `Ctrl+S` and `Ctrl+N` first commit a pending textbox value (§10.2).
- In-app shortcuts are written as printed on a US keyboard (`Ctrl+,`). Profile hotkeys use the §7.5 names instead (`Comma`).
- Pop-ups don't count as Gamma Pro windows here: in-app shortcuts don't act while a pop-up is open (§11.2).
- **Text fields** are the textboxes and the profile box. Inside them, the standard text shortcuts work normally: `Ctrl+Z` undoes, `Delete` deletes characters, and `Ctrl+A`, `Ctrl+C`, `Ctrl+V` and `Ctrl+X` behave as usual.
- The buttons below show these tooltips on hover, also while the button is disabled. WinForms needs a workaround for disabled buttons, because it doesn't show tooltips on disabled controls by default.

```text
Save: Ctrl+S
New: Ctrl+N
Delete: Delete
Reset: Ctrl+Z
Hide: Ctrl+H
Exit: Ctrl+Q
```

---

## 8. Localization

- Supported languages: English (`en-US`), Simplified Chinese (`zh-CN`) and Traditional Chinese (`zh-TW`). All strings are embedded in the `.exe`.
- **Until the user picks a language** in the language dropdown, Gamma Pro follows the Windows display language at every launch (not the regional format), using this table. In this case no language is written to the config. A language name matches a table entry if it equals the entry or starts with it followed by `-` (for example `zh-Hant-TW` matches `zh-Hant`).

| System language / script | App language |
| --- | --- |
| `zh-CN`, `zh-SG`, `zh-Hans` | Simplified Chinese |
| `zh-TW`, `zh-HK`, `zh-MO`, `zh-Hant` | Traditional Chinese |
| anything else | English (US) |

- The language dropdown names each language in that language, and these names are never translated: `English`, `简体中文`, `繁體中文`.
- **Once the user picks a language,** it takes effect immediately and is written to the config at once. It is used at every launch from then on, as long as the config keeps it.
- These are never translated: the profile name `Normal`, the `%` label, monitor model and maker names, key names (§7.5), the About window text (§10.7), the debug-build button, the window title and tray tooltip `Gamma Pro` (§10.1, §10.8), and the language names (above).

---

## 9. Configuration file

### 9.1 Location and writing

- The file is `Gamma Pro.json`, next to the `.exe`. It is the single source of truth for everything that is saved.
- **Atomic writes:** Gamma Pro writes `Gamma Pro.json.tmp`, then replaces `Gamma Pro.json` with it. A leftover `.tmp` file is deleted at launch.
- **At launch:** if the folder isn't writable (checked by creating and deleting `Gamma Pro.json.tmp`), or the config can't be created or written, Gamma Pro shows a clear error saying to move it to a writable folder, then exits.
- **While running:** a failed write is retried for about one second. If it still fails:
  - A pop-up says that `Gamma Pro.json` couldn't be written, so the change (a save, new profile, rename, hotkey, deletion or language choice) couldn't be saved. The status area shows the same error in red.
  - Gamma Pro keeps running, and the existing profiles stay fully usable: choosing them, editing them on screen and their hotkeys all keep working. Each later change tries writing again.
  - The change isn't treated as saved, and nothing else changes:

| Operation | Result when the write fails |
| --- | --- |
| Save | The edits stay as unsaved edits. Other monitors aren't updated (§6.9). |
| New | No profile is created. If New took control of the monitor first (§6.7), the active profile stays applied. Otherwise any unsaved edits stay. |
| Rename | The profile box goes back to the saved name. |
| Hotkey recorded or cleared | The previous hotkey stays and is registered again. |
| Delete | The profile isn't deleted. Its hotkey stays registered, no monitor changes, and unsaved edits stay. |
| Language change | The new language stays active for this run. It is saved only if a later write succeeds. |

### 9.2 Schema (version 2)

```json
{
  "schemaVersion": 2,
  "language": "zh-CN",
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
      "hotkey": { "modifiers": ["Ctrl", "Alt", "Shift"], "key": "F9" }
    }
  ]
}
```

- `language` is present only if the user picked a language (§8).
- `hotkey` is `null` or uses the names in §7.5.
- Profiles appear in the profile box and the tray menu in file order, with `Normal` first. New profiles are added at the end. There is no reordering.

### 9.3 Loading and repair

Gamma Pro is backward compatible only: it reads files written by older versions, but makes no promise about files written by newer versions.

| Situation | Behavior | Message |
| --- | --- | --- |
| File missing | Create it containing only `Normal`. | None |
| File exists but can't be read (locked by another program, or access denied) | Show an error and exit, as for a config that can't be written (§9.1). The file is left untouched. | Error |
| File larger than 1 MiB, not JSON, not a Gamma Pro config (the top level isn't an object, or `profiles` is missing or isn't an array), or `schemaVersion` missing, not an integer, less than 1, or newer than supported | Rename it to `Gamma Pro (old).json` (or `Gamma Pro (old 2).json`, `(old 3)`, … if that name is taken), then create a new file containing only `Normal`. | Warning |
| `schemaVersion` 1 | Keep a copy, named as in the row above, convert, and save. Version 1 profiles had one set of values plus a `channel` field (`Linked`, `Red`, `Green` or `Blue`), for example `{"name": "Normal", "channel": "Linked", "gamma": 1.0, "brightness": 0, "contrast": 1.0, "hotkey": null}`, with hotkeys as `{"modifiers": ["Ctrl", "Alt"], "key": "G"}` using .NET key names. Version 1 → 2 conversion: a `Linked` profile's values go to all three channels, and so do those of a profile with a missing or unrecognized `channel` (with a warning naming the profile); a `Red`, `Green` or `Blue` profile's values go to that channel and the others get defaults; .NET key names become §7.5 names. | Warning |
| `language` missing | Follow the system language (§8). | None |
| `language` invalid | Ignore it and follow the system language. It is dropped when the repaired config is written back. | Warning |
| An entry in `profiles` that isn't an object | Skip it. | Warning |
| Profile name with spaces at either end | Trim it, then check it like any other name. | None |
| Profile name missing, not a string, empty, too long, another capitalization of `Normal` (such as `normal`), or a duplicate | Skip that profile. For duplicates, the first one wins. | Warning naming the profile |
| Channel settings missing or not numbers | Skip that profile. | Warning naming the profile |
| Setting out of range | Clamp it to the nearest valid value. | Warning naming the profile |
| Setting in range but not on its step (e.g. gamma `0.905`) | Round it to the nearest step, in decimal arithmetic, halves away from zero (`0.905` → `0.91`). | Warning naming the profile |
| `hotkey` missing | Treat it as `null`. | None |
| Hotkey that can't be read, or breaks §7.2 rules 1–8 (including a blacklist entry added since it was saved, and a duplicate of an earlier profile's) | Keep the profile and drop its hotkey. A hotkey that only fails to register (rule 9) is kept but inactive, as described in §7.4. | Warning naming the profile |
| `Normal` missing | Create it, as the first profile. | Warning |
| `Normal` not the first profile | Move it to the front. All the "first one wins" rules in this table use the original file order, before this move. | None |
| `Normal` with non-default settings | Reset its settings and keep its hotkey. | Warning |
| Unknown fields | Ignore them; they disappear on the next write. | None |

- The repaired config is written back at launch if any row applied except File missing (which creates the file anyway), `language` missing, `hotkey` missing and Unknown fields.
- Repair warnings appear only in the status area (§11.1).
- If several warnings occur at launch, the status area shows one summary.

---

## 10. User interface

### 10.1 Main window

- The window has a fixed size: the user can't resize it.
- It must always be laid out for the DPI of the monitor it is on. When it is created, it uses that monitor's DPI (for example from `GetDpiForWindow`), because Windows sends no `WM_DPICHANGED` then and the system DPI may differ. `AutoScaleMode.Dpi` has already scaled the form to the system DPI at that point, so the correction scales by monitor DPI ÷ system DPI, not ÷ 96. When it moves to a monitor with a different DPI, it handles `WM_DPICHANGED` in its window procedure, applies the suggested window rectangle and rescales its controls (§2.1).
- Native WinForms look throughout. Each panel is a titled group of widgets on one topic.
- The window title is `Gamma Pro`, never translated. The panel titles are `Color Adjustment`, `Channels`, `LUT Preview`, `Monitor` and `Profiles` (localized).
- The window's close button does the same as `Hide`.
- The window is shown at launch, centered on the primary monitor. When it is shown again after `Hide`, it appears where it was.

```text
+- Color Adjustment ----------------------+ +- LUT Preview ---------+
| Gamma       [-------|--------]  [1.00 ] | |                       |
| Brightness  [-------|--------]  [0   ]% | |                       |
| Contrast    [-------|--------]  [1.00 ] | |     square graph      |
+-----------------------------------------+ |                       |
+- Channels ------------------------------+ |                       |
| (o) Linked  ( ) Red  ( ) Green  ( ) Blue| | Screen: Normal        |
+-----------------------------------------+ +-----------------------+
+- Monitor ---------------------------------------------------------+
| Apply to                     [32M2V                         v]    |
+-------------------------------------------------------------------+
+- Profiles --------------------------------------------------------+
| Color profile                Hotkey                               |
| [Normal                v]  [Unassigned ] [Save] [New] [Delete]    |
+-------------------------------------------------------------------+
| Ready                                                    [Debug]  |  <- status area
[Reset]              [About]  [English        v]        [Hide] [Exit]
```

### 10.2 Top row

- The left column takes about 60% of the width and holds the Color Adjustment panel above the Channels panel, both the same width. The LUT Preview panel takes about 40%, on the right.
- `BASE_WIDTH` is the smallest width that comfortably fits the four channel radio buttons. The Channels panel is slightly wider than that, and the window is about `BASE_WIDTH / 0.6` wide, plus spacing and borders.
- The graph area of the LUT Preview panel must be square. With the caption line below it, it sets the height of the top row. The Channels panel is only as tall as its title, the radio-button row and native spacing need.
- **Color Adjustment panel:** three rows (`Gamma`, `Brightness`, `Contrast`), each with a label, a slider and a textbox, aligned in columns. The Brightness row has a `%` label after its textbox. Valid values are in §3.1, and the master control in §3.2.
  - Sliders apply immediately.
  - Textboxes apply on Enter or when focus moves to another control in the Gamma Pro window. Switching to another app doesn't commit the text. Clicking the profile box or monitor dropdown moves focus, so it commits the value first. A switch by hotkey or tray menu, or an active profile worked out again after an outside change (§5.2), discards text that hasn't been committed. The same rules apply to a name typed in the profile box (§6.2). `Save`, `New` and their shortcuts commit a pending textbox value first, then act if their button is enabled.
- **Channels panel:** the radio buttons `Linked`, `Red`, `Green` and `Blue`, in one row (§3.2).
- **LUT Preview panel:** shows the selected monitor's actual ramp, with the caption on one line below the graph (§5.2). The graph's X axis is input 0–255 and its Y axis is output 0–255.
  - If all three curves are the same, it draws one black line.
  - Otherwise it draws the red, green and blue curves in their colors, with the edited channel on top. In `Linked`, they are drawn red, green, blue, with blue on top.

### 10.3 Monitor panel

- Full width, with one row: the localized `Apply to` label on the left, and the monitor dropdown from about the middle to the right edge.
- Only as tall as its contents need.

### 10.4 Profiles panel

- Full width. The first row has the labels `Color profile` (above the profile box) and `Hotkey` (above the hotkey button). The second row has the widgets.
- **Profile box:** an editable combobox that takes the remaining width. Typing in it renames the active profile (§6.2).
- **Hotkey button:** a reasonable fixed width, possibly wider than the other buttons. It shows `Unassigned` or the key combination. If the combination doesn't fit, hovering shows it in full in a tooltip.
- **`Save`, `New` and `Delete`:** the native default button width, all the same.

### 10.5 Status area

- Full width, below the Profiles panel, the same height as the Monitor panel.
- It shows one short message: `Ready`, a success message, or the latest warning or error. Success messages follow choosing a profile, Reset, Save, New, a rename, a saved hotkey and Delete (such as `Applied to LG G7`, with the monitor's name from §4.1); slider, textbox and channel changes show none, but when they succeed the status area goes back to `Ready`.
- Backgrounds are soft and unsaturated: green for success, yellow for warnings, red for errors.
- If one action produces several messages, the most severe is shown; a note that unsaved edits were discarded (§6.5) is added to whichever message is shown.
- Success messages go back to `Ready` after about 5 seconds. Each action replaces the message with its own result, and warnings and errors stay until the next action or message. The one exception is an unreadable ramp (§5.6): its error stays while the condition lasts, and newer messages don't replace it.
- In debug builds only, a small button labelled `Debug` at the right end copies the latest raw error text to the clipboard. Debug builds also provide a way to throw a test exception, for checking the crash handler (§5.7).

### 10.6 Bottom row and buttons

- `Reset` on the left.
- `About` and the language dropdown grouped in the center.
- `Hide` and `Exit` on the right, with `Exit` rightmost.
- Native default button widths and spacing.

What the buttons do (`About` opens the About window, §10.7; the language dropdown is described in §8):

- **`Reset`:**
  1. Applies the identity ramp to the selected monitor.
  2. If Windows accepts it, makes `Normal` active and sets the channel choice to `Linked`. If the write fails, see the identity ramp in §5.5.
- **`Hide`:** hides the main window and closes the About window, if open. Gamma Pro keeps running in the tray.
- **`Exit`:** see §5.7.

### 10.7 About window

- A modeless window. It follows the same DPI rules as the main window (§2.1, §10.1) and opens centered on the main window. It shows:

```text
By: Leo Maxwell
Under GPL v3
Special thanks to Nyaacinth!
Source: https://github.com/leo-maxwell/gamma-pro
```

- The source link is clickable.
- Closing the About window closes only that window.

### 10.8 Tray icon

- A tray icon is shown while Gamma Pro runs. Its tooltip is `Gamma Pro`.
- Left-click shows the main window and doesn't open the menu.
- Right-click opens this menu:

```text
Settings
---
Profiles  >
Restore defaults
---
Exit
```

- `Settings` shows the main window. There is no separate settings window.
- `Profiles` is a submenu listing every profile. The profile named in the LUT Preview caption is checked (§5.2). Choosing one applies it (§6.4). If that needs a pop-up (§6.5) while the main window is hidden, the main window is shown first and the pop-up appears over it.
- `Restore defaults` does the same as `Reset`.
- `Exit` does the same as the `Exit` button.

---

## 11. Startup and messages

### 11.1 Startup

1. Enforce single instance (§2.5).
2. Load or create the config (§9). On a fatal config error, show it and exit.
3. Install the crash handlers (§5.7).
4. Select the primary monitor and show it (§5.2). Gamma Pro changes no ramp at launch.
5. Register saved hotkeys (§7.4).
6. Show the main window and the tray icon. The status area shows `Ready`, or one summary of everything that went wrong at startup: config repairs (§9.3), hotkeys that failed to register (§7.4) and a selected monitor whose ramp can't be read (§5.6). Errors come before warnings.

### 11.2 Pop-up or status area

- **Pop-ups are used only for:**
  - invalid user input (textbox, profile name, hotkey)
  - the Delete confirmation
  - the unsaved-edits warning when switching profiles or monitors, or choosing the active profile again (§6.5)
  - a config error that stops launch (§9.1, §9.3), and a failed config write while running (§9.1)
  - the crash message (§5.7)
- **Everything else goes to the status area only.** That includes refused ramps (§5.5), loss of control, a ramp that can't be read (§5.6), hotkeys that fail to register at launch or when recording ends (§7.4), and anything a global hotkey triggers.
- **While a Gamma Pro pop-up is open:**
  - Hotkeys are ignored, and the status area notes it.
  - In-app shortcuts (§7.6) don't act.
  - In the tray menu, only `Settings` and `Exit` work. `Exit` closes the pop-up and exits.
  - Other events, such as an outside change, still take effect. When the pop-up closes, its action is carried out on the profile and monitor it was about, following the usual rules on the state at that moment. If either no longer exists, the action is dropped.
- Failures while restoring ramps on exit are silent.
- Gamma Pro must never crash because a gamma ramp call fails.

---

## 12. Known limitations

- **HDR:** no special handling. Gamma Pro works on HDR displays, but the result may look washed out or different from SDR. This is accepted.
- **One monitor at a time:** only the selected monitor is edited. Profiles and hotkeys always act on it, and while the window is hidden the user can't see which monitor that is.
- **Windows' ramp limit:** the limit described in §5.5 varies by system, driver and display. Gamma Pro doesn't change system settings to raise it.
  - A registry value, `GdiIcmGammaRange` (DWORD under `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ICM`), is widely reported to lift the limit when set to `256`.
  - Microsoft doesn't document it. It needs administrator rights, affects every app, and takes effect after signing out or restarting.
  - Extreme ramps can make the screen unreadable.
  - Users who change it do so at their own risk; Gamma Pro never sets it.
- **A killed process can't clean up:** if Gamma Pro is killed (Task Manager, power loss), screens keep its adjustment until something else resets them, such as a restart.
- **Leftovers on untouched monitors:** if a killed run left an adjustment on a monitor and the user doesn't touch that monitor in the next run, Gamma Pro doesn't control it, so it stays after Exit (§5.3).
- **NumLock and numpad hotkeys:** `Numpad0`–`Numpad9` and `NumpadDecimal` send different keys when NumLock is off, so hotkeys with those keys only work while NumLock is on. The numpad operators work either way.
- **Monitors that drop out when switched off:** many monitors (often over DisplayPort) disappear from Windows' display arrangement when switched off or asleep. That counts as a disconnect (§5.4), so Gamma Pro loses control. If the monitor was selected, the selection jumps to the primary monitor. If it comes back, it counts as a new monitor (§5.3, §5.4).

---

## 13. Ongoing decisions

Open questions are tracked here and tagged **(OD-n)** in the body. IDs are never reused. There are none open: OD-1 to OD-33, OD-35, OD-36, OD-40 and OD-41 are settled, and OD-34, OD-37, OD-38 and OD-39 no longer apply after the simplification of 2026-12-21.

---

## 14. Backlog

Features agreed for later. They aren't part of the current scope.

| Feature | Notes |
| --- | --- |
| Start with Windows | An option that launches Gamma Pro when the user signs in. When launched this way, it starts hidden in the tray, without showing the main window. It needs a Windows startup entry outside `Gamma Pro.json`. |

---

## 15. Acceptance checklist

1. Builds as one `.exe` on .NET Framework 4.8 and runs on a clean Windows 10 1903+ machine. It uses only `Gamma Pro.json`, plus its `.tmp` file and `(old)` / `(old N)` backups.
2. Only `Get/SetDeviceGammaRamp` read or change colors. Only `RegisterHotKey` provides global hotkeys.
3. For any settings, the ramp passed to `SetDeviceGammaRamp` equals §3.3 bit for bit, and the LUT Preview shows the ramp read back from Windows.
4. Red, green and blue can be set independently, saved in a profile, and restored by applying that profile.
5. Moving a `Linked` slider while the channels differ shifts all three channels by the same amount.
6. Monitors are listed left to right by readable names, never `DISPLAY1` or a device path. Two identical monitors get position suffixes such as `LG G7 (left)` and `LG G7 (right)`, and a laptop screen shows as `Built-in display`.
7. A ramp left by a killed run that matches a saved profile is recognized when the user first applies something to that monitor, and Exit then restores the identity ramp.
8. Launching with a ramp that matches no profile changes nothing. The LUT Preview shows the real curve, its caption says `Screen: unknown adjustment`, and the controls show `Normal`.
9. If another tool, or Windows, changes the ramp of the selected, controlled monitor, the UI shows the new state within about 0.2 seconds, Gamma Pro doesn't re-apply, and exiting leaves that monitor alone.
10. Adjusting that monitor again with Gamma Pro makes it controlled again, with the changed ramp as its new original.
11. Dragging a slider past what the display accepts stops at the limit: the screen keeps the last accepted position, the slider returns to it when released, the status area shows the warning, and no pop-up appears.
12. Choosing a profile the display refuses, from the profile box, the tray or a hotkey, changes nothing: the screen, the controls and any unsaved edits stay as they were, the status area shows a warning, and no pop-up appears.
13. If the selected monitor's ramp can't be read, the controls listed in §5.6 are disabled, the LUT Preview is empty, its caption says `Screen: can't be read`, and an error is shown. They come back after a successful read.
14. Applying a saved non-`Normal` profile to each of two monitors and then exiting gives both of them back their original ramps.
15. A test exception thrown in a debug build while adjusted (§10.5) restores the screens and shows the crash message.
16. `Normal` can't be renamed or deleted, and Save is disabled while it is active. New keeps its temporary adjustments as a new profile.
17. Renaming a profile or recording a hotkey saves it to `Gamma Pro.json` at once, without Save.
18. Choosing another profile or monitor with unsaved edits shows the warning pop-up. Cancelling keeps the edits. Continuing with another monitor puts the saved profile back on the screen of the monitor being left; continuing with another profile applies the new profile directly, with no re-apply of the old one in between.
19. A hotkey pressed with unsaved edits discards them without a pop-up and notes it in the status area. A hotkey whose ramp Windows refuses keeps the edits.
20. With one profile active on two controlled monitors, saving new values from one updates the other, and deleting the profile switches both to `Normal`.
21. Combinations that capture typing or common shortcuts can't be recorded, such as `Shift+A`, `Ctrl+F`, `Ctrl+Alt+E`, `F5`, plain `A`, and any entry in the hotkey blacklist (e.g. `Ctrl+Shift+T`).
22. While recording a hotkey, pressing an existing profile hotkey is captured by the recorder instead of applying the profile (and refused as a duplicate if another profile owns it).
23. All three languages are fully translated except the untranslated items in §8. Without a picked language, the app follows the system language.
24. When the config can't be written while running, the result matches §9.1.
25. Each row in §9.3 behaves as described.
26. Closing or hiding the window keeps Gamma Pro in the tray, and a second launch brings back the first instance.
