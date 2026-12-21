# Gamma Pro hotkey blacklist

**Status:** v3.2, accepted by the owner (v3.1: technical cleanup; v3.2: added `Win+Pause` and `Win+F1`, which the rules allow) · **Last updated:** 2026-12-19

This file is the only list of key combinations that Gamma Pro refuses as profile hotkeys because other apps or Windows commonly use them (PRD §7.2 rule 6). The build embeds the list into the `.exe`, generated from this file, and code must not repeat entries anywhere else.

## Rules for this file

- **Spelling:** key names follow PRD §7.5. Modifiers are written in the order `Ctrl`, `Alt`, `Shift`, `Win`.
- **Matching:** an entry matches when the modifier set is exactly the same and the key is the same. `Ctrl+Shift+T` matches only `Ctrl+Shift+T`, not `Ctrl+Alt+Shift+T`.
- **Ranges:** `0…9` stands for one entry per key.
- **Any modifiers:** `(any)+F12` stands for the key with every possible set of modifiers, including none.
- **Not listed:** combinations that §7.2 already refuses, so the list stays short. That includes:
  - single keys other than function keys, `Pause`, `LaunchApp1` and `LaunchApp2`, and other keys with a single modifier, such as `A` or `Ctrl+F` (rules 2–3);
  - `Ctrl+Alt` or `Ctrl+Alt+Shift` with a character key (rule 4);
  - anything with `Esc` (rule 5), such as `Ctrl+Shift+Esc`;
  - `Pause` with `Ctrl` (rule 2), such as Remote Desktop's `Ctrl+Alt+Pause`;
  - `Shift` with `Numpad0`–`Numpad9` or `NumpadDecimal` (rule 4).
- **Function keys are allowed with any modifiers** (rule 1), so the common function-key combinations are listed here: mostly in section 7, plus Windows-specific ones such as `Ctrl+Win+F4` in section 1.
- **Win combinations:** many are owned by Windows, so registering them fails anyway. They are listed so that the refusal is clear and doesn't depend on whether registration happens to fail.
- **Accuracy:** the "Used by" column was written from general knowledge. It has not yet been checked against each app's documentation.

## 1. Windows

| Combination | Used by |
| --- | --- |
| `Ctrl+Alt+Delete` | Windows security screen |
| `Ctrl+Alt+Tab` | Task switcher that stays open |
| `Alt+Shift+Tab` | Task switcher, backwards |
| `Alt+Shift+PrintScreen` | Turn high contrast on or off |
| `Ctrl+Shift+Win+B` | Restart the graphics driver |
| `Ctrl+Win+C` | Turn color filters on or off |
| `Ctrl+Win+Enter` | Narrator |
| `Ctrl+Win+N` | Narrator settings |
| `Ctrl+Win+O` | On-screen keyboard |
| `Ctrl+Win+Q` | Quick Assist |
| `Ctrl+Win+V` | Sound output picker (Windows 11) |
| `Ctrl+Win+D` | New virtual desktop |
| `Ctrl+Win+F4` | Close virtual desktop |
| `Ctrl+Win+Left` | Previous virtual desktop |
| `Ctrl+Win+Right` | Next virtual desktop |
| `Ctrl+Win+0…9` | Taskbar: switch to the app's last active window |
| `Shift+Win+0…9` | Taskbar: open a new window of the app |
| `Alt+Win+0…9` | Taskbar: open the app's jump list |
| `Ctrl+Shift+Win+0…9` | Taskbar: open the app as administrator |
| `Win+Pause` | System About page |
| `Win+F1` | Windows Help |
| `Shift+Win+S` | Snipping Tool screenshot |
| `Shift+Win+Left` | Move window to the left monitor |
| `Shift+Win+Right` | Move window to the right monitor |
| `Shift+Win+Up` | Stretch window to full height |
| `Shift+Win+M` | Restore minimized windows |
| `Alt+Win+B` | Turn HDR on or off (Game Bar) |
| `Alt+Win+G` | Record the last 30 seconds (Game Bar) |
| `Alt+Win+R` | Start or stop recording (Game Bar) |
| `Alt+Win+T` | Show or hide recording timer (Game Bar) |
| `Alt+Win+K` | Microphone on or off (Game Bar) |
| `Alt+Win+PrintScreen` | Game screenshot (Game Bar) |
| `Alt+Win+D` | Show date and time (Windows 11) |
| `Alt+Win+Up` | Snap window to the top half |
| `Alt+Win+Down` | Snap window to the bottom half |
| `Ctrl+Alt+Shift+Win+W` | Office key: Word |
| `Ctrl+Alt+Shift+Win+X` | Office key: Excel |
| `Ctrl+Alt+Shift+Win+P` | Office key: PowerPoint |
| `Ctrl+Alt+Shift+Win+O` | Office key: Outlook |
| `Ctrl+Alt+Shift+Win+T` | Office key: Teams |
| `Ctrl+Alt+Shift+Win+N` | Office key: OneNote |
| `Ctrl+Alt+Shift+Win+D` | Office key: OneDrive |
| `Ctrl+Alt+Shift+Win+Y` | Office key: Yammer / Viva Engage |
| `Ctrl+Alt+Shift+Win+L` | Office key: LinkedIn |

## 2. Remote desktop and virtual machines

| Combination | Used by |
| --- | --- |
| `Ctrl+Alt+End` | Remote Desktop: security screen in the remote session |
| `Ctrl+Alt+Home` | Remote Desktop: connection bar |
| `Ctrl+Alt+NumpadAdd` | Remote Desktop: copy the remote screen |
| `Ctrl+Alt+NumpadSubtract` | Remote Desktop: copy the active remote window |
| `Ctrl+Alt+Insert` | VMware: security screen in the guest |
| `Ctrl+Alt+Enter` | VMware: full screen |

## 3. Ctrl+Shift + letter

Browsers, Office, editors and chat apps use almost every letter.

| Combination | Used by |
| --- | --- |
| `Ctrl+Shift+A` | Chrome/Edge tab search; Word all caps; Teams accept audio call; Slack all unreads |
| `Ctrl+Shift+B` | Chrome/Edge bookmarks bar; Visual Studio / VS Code build |
| `Ctrl+Shift+C` | Chrome/Edge/Firefox inspect element; Word copy formatting |
| `Ctrl+Shift+D` | Browsers bookmark all tabs; VS Code Run and Debug view; Word double underline; Discord deafen; Teams decline call |
| `Ctrl+Shift+E` | VS Code Explorer; Firefox network monitor; Teams share screen; AMD Software record |
| `Ctrl+Shift+F` | VS Code / Visual Studio find in files; Word font dialog |
| `Ctrl+Shift+G` | VS Code source control; Firefox find previous |
| `Ctrl+Shift+H` | Firefox history sidebar; Teams hang up; Word hidden text |
| `Ctrl+Shift+I` | Chrome/Edge/Firefox developer tools |
| `Ctrl+Shift+J` | Chrome/Edge console; Firefox browser console |
| `Ctrl+Shift+K` | VS Code delete line; Firefox web console; Teams raise hand; Slack direct messages |
| `Ctrl+Shift+L` | VS Code select all occurrences; Word bulleted list |
| `Ctrl+Shift+M` | Chrome profile menu; VS Code Problems panel; Firefox responsive design; Teams mute; Discord mute |
| `Ctrl+Shift+N` | Chrome incognito / Edge InPrivate window; File Explorer new folder |
| `Ctrl+Shift+O` | Chrome/Edge bookmark manager; Teams camera on or off; AMD performance overlay |
| `Ctrl+Shift+P` | Firefox private window; VS Code command palette |
| `Ctrl+Shift+Q` | Firefox quit |
| `Ctrl+Shift+R` | Browsers hard reload |
| `Ctrl+Shift+S` | Save As in many editors; Firefox screenshot; AMD Software screenshot; Teams accept video call |
| `Ctrl+Shift+T` | Browsers reopen closed tab |
| `Ctrl+Shift+U` | VS Code Output panel |
| `Ctrl+Shift+V` | Paste as plain text (browsers, Office, chat apps) |
| `Ctrl+Shift+W` | Browsers close window |
| `Ctrl+Shift+X` | VS Code Extensions view |
| `Ctrl+Shift+Y` | Firefox downloads |
| `Ctrl+Shift+Z` | Redo in many apps |

## 4. Ctrl+Shift + other keys

| Combination | Used by |
| --- | --- |
| `Ctrl+Shift+0…9` | Excel number formats; Windows input-language hotkeys |
| `Ctrl+Shift+Comma` | Word smaller font |
| `Ctrl+Shift+Period` | Word larger font |
| `Ctrl+Shift+Equal` | Word superscript; zoom in in some apps |
| `Ctrl+Shift+Minus` | Word non-breaking hyphen; zoom out in some apps |
| `Ctrl+Shift+Semicolon` | Excel insert current time |
| `Ctrl+Shift+Quote` | Excel copy value from the cell above |
| `Ctrl+Shift+Backquote` | VS Code new terminal; Excel general number format |
| `Ctrl+Shift+BracketLeft` | VS Code fold |
| `Ctrl+Shift+BracketRight` | VS Code unfold |
| `Ctrl+Shift+Backslash` | VS Code go to matching bracket |
| `Ctrl+Shift+Slash` | Toggle block comment in many editors |
| `Ctrl+Shift+Space` | Word non-breaking space; VS Code parameter hints |
| `Ctrl+Shift+Enter` | Start menu run as administrator; Word column break; VS Code insert line above |
| `Ctrl+Shift+Tab` | Previous tab (browsers, editors) |
| `Ctrl+Shift+Delete` | Browsers clear browsing data |
| `Ctrl+Shift+Left` | Select previous word |
| `Ctrl+Shift+Right` | Select next word |
| `Ctrl+Shift+Up` | Select to start of paragraph; move line up in some editors |
| `Ctrl+Shift+Down` | Select to end of paragraph; move line down in some editors |
| `Ctrl+Shift+Home` | Select to start of document |
| `Ctrl+Shift+End` | Select to end of document |
| `Ctrl+Shift+PageUp` | Move tab left (browsers, editors) |
| `Ctrl+Shift+PageDown` | Move tab right (browsers, editors) |

## 5. Alt+Shift

| Combination | Used by |
| --- | --- |
| `Alt+Shift+Left` | Word promote heading; VS Code shrink selection |
| `Alt+Shift+Right` | Word demote heading; VS Code expand selection |
| `Alt+Shift+Up` | Word move paragraph up; VS Code copy line up |
| `Alt+Shift+Down` | Word move paragraph down; VS Code copy line down |
| `Alt+Shift+A` | VS Code block comment |
| `Alt+Shift+D` | Word insert date |
| `Alt+Shift+F` | VS Code format document |
| `Alt+Shift+T` | Word insert time |
| `Alt+Shift+0…9` | Word outline heading levels |

## 6. Ctrl+Alt + non-character keys

| Combination | Used by |
| --- | --- |
| `Ctrl+Alt+Up` | Graphics drivers rotate screen; VS Code add cursor above |
| `Ctrl+Alt+Down` | Graphics drivers rotate screen; VS Code add cursor below |
| `Ctrl+Alt+Left` | Graphics drivers rotate screen |
| `Ctrl+Alt+Right` | Graphics drivers rotate screen |

## 7. Function keys

Any other function-key combination is allowed, for example `F7`, `F9`, `Ctrl+F7`, `Shift+F9` or `Ctrl+Alt+F1`.

| Combination | Used by |
| --- | --- |
| `F1` | Help in almost every app |
| `F2` | Rename (File Explorer, desktop, many apps) |
| `F3` | Search / find next |
| `F5` | Refresh / reload; start debugging in IDEs |
| `F10` | Activate the menu bar |
| `F11` | Full screen (browsers, File Explorer) |
| `(any)+F12` | Windows reserves `F12` for debuggers (`RegisterHotKey` documentation); also browser developer tools and Office Save As |
| `Alt+F4` | Close window; shut-down dialog on the desktop |
| `Ctrl+F4` | Close tab or document |
| `Ctrl+F5` | Hard reload in browsers; run without debugging in Visual Studio |
| `Shift+F10` | Context menu |
| `Ctrl+F1` | Office: show or hide the ribbon |
| `Ctrl+F2` | Office: print preview |
| `Shift+F3` | Find previous; Word change case |
| `Shift+F5` | Visual Studio stop debugging; PowerPoint present from current slide |
| `Ctrl+F6` | Switch to the next window within an app |
| `Alt+F1` | NVIDIA overlay: screenshot |
| `Alt+F9` | NVIDIA overlay: start or stop recording |
| `Alt+F10` | NVIDIA overlay: save instant replay |
| `Alt+F11` | Office: macro (VBA) editor |
| `Ctrl+Shift+F5` | Visual Studio restart debugging |
| `Alt+Shift+F10` | Office / Visual Studio quick actions menu |
