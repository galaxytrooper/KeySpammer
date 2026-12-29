# E Spammer

**Taps a key repeatedly until the mouse moves — E by default, or any supported key you choose.**

![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-2EA44F)
![Version](https://img.shields.io/badge/version-1.1.0-5CE1BB)

<p align="center">
  <img src="assets/espammer-preview.png" width="480" alt="E Spammer window with TAP KEY and STOP KEY chips">
</p>

E Spammer is a small native Windows utility for repeating one keyboard key on a timer. It taps **E** out of the box, waits through a short countdown so you can position the pointer, then stops automatically when the mouse moves. You can switch the tapped key and the stop hotkey directly from the header.

## Features

- **Switchable tap key** — click **TAP KEY**, then press the key you want tapped (E is the default).
- **Custom stop hotkey** — click **STOP KEY** and choose any single F1–F24 key (F8 is the default).
- **Mouse-move auto-stop** — the pointer is checked before every tap and tapping stops before another key is sent once it moves too far.
- **Adjustable everything** — speed, stop distance, and countdown length.
- **Countdown** — focus the target and get the pointer into position before tapping starts.
- **Live statistics** — tap count, elapsed time, and average rate, frozen when the run ends.
- **F8 fallback** — pressing the stop hotkey (or the Stop button) cancels immediately, even without moving the pointer.
- **Portable** — one executable, no installer, no network access, no telemetry, and no administrator requirement.
- **Accessible labels** — buttons, keybind chips, settings, and statistics expose readable UI Automation names.

## Download

- Open the repository's **Releases** page for the latest `ESpammer.exe` and `ESpammer-<version>.zip`. Tagged `v*` releases are built, tested, and attached automatically by GitHub Actions.
- Or build it locally with `build.cmd` (see [Build and test](#build-and-test)).

The executable targets .NET Framework 4.8, which is included with Windows 10 and Windows 11.

## Quick start

1. Start `ESpammer.exe`.
2. Leave the defaults, or adjust the tap key, stop hotkey, speed, stop distance, and countdown.
3. Focus the window that should receive the taps and put the pointer where it can stay still.
4. Press the stop hotkey (**F8** by default) or click **Start tapping**.
5. When the countdown ends, the selected key is tapped repeatedly.
6. Stop by moving the pointer farther than the stop distance, pressing the stop hotkey, or clicking **Stop**.

### Which window receives the taps?

Keys go to whichever window has keyboard focus when tapping begins.

- **Hotkey route (recommended):** focus the target app, press F8 (or your chosen stop hotkey), and keep the pointer still through the countdown. Focus stays on the target.
- **Start button route:** clicking Start leaves focus on E Spammer. Switch to the target window during the countdown, or the taps will be sent to E Spammer itself.

The pointer's starting position is locked when the countdown ends. Moving the pointer during the countdown only changes where that lock happens.

## Keybinds

The two chips in the top-right corner control the keys. Both are editable only while a run is idle.

| Chip | Default | How to change | Accepted keys |
| --- | --- | --- | --- |
| **TAP KEY** | `E` | Click the chip, then press a key. | Letters A–Z, digits 0–9, F1–F24, Space, Enter, Tab, Backspace, Insert, Delete, Home, End, Page Up, Page Down, arrow keys, and numpad keys/operators. |
| **STOP KEY** | `F8` | Click the chip, then press an F-key. | Any single F1–F24 key. |

- Press **Esc** to cancel capture. Clicking the active chip again also cancels it, and clicking the other chip switches which binding is being captured.
- The tap key and stop hotkey cannot be the same key. If they would conflict, capture stays open and explains what to change.
- If another app already owns an F-key, that key is rejected and capture stays open so you can choose a different one.
- The stop hotkey is registered system-wide so it works while the target app has focus. During capture the registration is temporarily released so the key press reaches E Spammer, then restored or applied to the new F-key.
- If hotkey registration fails at startup (for example, another app already owns F8), the **STOP KEY** caption turns amber, the status explains that the key is unavailable globally, and mouse movement still stops tapping. Open **STOP KEY** and choose a free F-key to get a working global stop hotkey again.
- Changing a binding updates the large key display, status text, and the labels on the Start/Stop buttons.
- Keybind changes are not saved between launches.

## Settings

| Control | Range | Default | Purpose |
| --- | --- | --- | --- |
| **Speed** | 5–100 taps/s | 30 taps/s | How often the chosen key is pressed. |
| **Stop distance** | 1–50 px | 4 px | Tapping stops once the pointer is farther than this from its locked starting position. Equal distance is tolerated. |
| **Countdown** | 0–10 sec | 3 sec | Time to position the pointer and focus the target before tapping begins. |

- Use the **− / +** buttons, the mouse wheel over a setting, or the **arrow keys** after clicking it. **Home** and **End** jump to the minimum and maximum.
- Settings and keybind chips are locked while a countdown or tapping session is active.
- Settings reset to their defaults on the next launch.

## Behavior and reliability

- Before every tap, E Spammer reads the current cursor position and compares it with the locked starting position. Once the pointer is beyond the stop distance, the loop ends without sending another tap.
- Each tap is a complete key-down/key-up pair sent with `SendInput` using scan codes. Arrow, navigation, and numpad-divide keys include the extended-key flag.
- Pressing the stop hotkey or **Stop** cancels immediately, including during the wait between slow taps. The Stop button can also cancel a countdown before any key is sent.
- If Windows blocks input, tapping stops and the window explains the error. A common cause is an elevated target window: run E Spammer as administrator too, or target a non-elevated window.
- Some games and security-sensitive apps ignore simulated keyboard input or restrict automation. E Spammer does not bypass anti-cheat, UIPI, or other access controls. Use it only where automation is permitted.
- Automated checks use simulated input, cursor, and hotkey backends so the full test suite can run without moving the pointer, sending real keys, or claiming global hotkeys.

## Requirements

- Windows 10 or Windows 11
- .NET Framework 4.8 (included with Windows 10/11)
- No separate runtime, installer, or third-party library is required
- Compiled as `AnyCPU`

## Build and test

The project uses the C# compiler that ships with .NET Framework 4.8, so no SDK or IDE is needed.

```bat
build.cmd
test.cmd
```

Or call PowerShell directly:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\test.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test
```

`build.ps1` produces:

- `dist\ESpammer.exe`
- `dist\README.txt`
- `dist\ESpammer-1.1.0.zip`

`test.ps1` compiles and runs two suites:

- **64 backend checks** covering cursor thresholds, countdown and active cancellation, tap cadence, key-code propagation, blocked input, cursor errors, exceptions, key-catalog validation, and settings validation.
- **91 hidden-window UI checks** covering the real `MainForm` state machine, button and stepper behavior, keybind capture and validation, hotkey registration failures, unavailable-hotkey recovery, Esc cancellation, live statistics, mouse-move auto-stop, the hotkey stop path, error display, and recovery.

The UI tests create a real `MainForm` with simulated input and hotkey services, keep it hidden, and drive it through its controls and messages. No test sends real keystrokes or moves the real pointer.

### Continuous integration

[`.github/workflows/build.yml`](.github/workflows/build.yml) runs on pushes, pull requests, and manual dispatches:

1. Checkout on `windows-latest`
2. Run `build.ps1 -Test`
3. Upload `ESpammer.exe`, the quick-start text, and the zip as workflow artifacts
4. On `v*` tags, publish the same files as a GitHub Release

The icon can be regenerated with Python and Pillow:

```powershell
python tools\make_icon.py
```

## Project structure

| Path | Purpose |
| --- | --- |
| `src\` | C# 5 / WinForms source |
| `tests\TestRunner.cs` | Backend test suite |
| `tests\UiTestRunner.cs` | Hidden-window UI integration test suite |
| `assets\` | App icon, manifest, and UI preview |
| `tools\make_icon.py` | Icon generator (optional; Python + Pillow) |
| `build.ps1`, `build.cmd` | Build the executable and zip package |
| `test.ps1`, `test.cmd` | Compile and run both test suites |
| `.github\` | CI workflow, issue forms, and pull request template |
| `CHANGELOG.md` | Release history |
| `CONTRIBUTING.md` | Development and contribution notes |

## Contributing

Issues and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) for the local workflow, test expectations, and coding conventions.

## License

MIT — see [LICENSE](LICENSE).

## Version

1.1.0 — 2026-12-29. See [CHANGELOG.md](CHANGELOG.md).
