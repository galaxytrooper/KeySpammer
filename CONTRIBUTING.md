# Contributing to KeySpammer

Thanks for taking the time to improve KeySpammer.

## Development setup

- Windows 10 or 11 with .NET Framework 4.8 (the C# compiler ships with Windows).
- Optional: Python 3 with Pillow, only if you want to regenerate the icon.
- No Visual Studio, .NET SDK, or package restore is required.

## Build and test

```bat
build.cmd
test.cmd
build.cmd -Test
```

Or with PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test
```

`build.ps1` writes `KeySpammer.exe` and the zip package to `dist\`. `test.ps1` builds and runs both suites:

- Backend tests in `tests\TestRunner.cs`
- Hidden-window UI tests in `tests\UiTestRunner.cs`

Please run `build.cmd -Test` before opening a pull request and update the test counts and feature descriptions in `README.md` if coverage changes.

## Code map

| File | Responsibility |
| --- | --- |
| `src\Native.cs` | Win32 P/Invoke: cursor, scan-code `SendInput`, hotkeys, DWM, timers |
| `src\Tapper.cs` | Countdown/tapping thread, mouse-movement stop, cancellation, statistics |
| `src\KeyCatalog.cs` | Supported keys, labels, virtual-key mapping |
| `src\HotkeyService.cs` | `RegisterHotKey` seam used by the UI and tests |
| `src\Theme.cs` | Colors, fonts, drawing helpers |
| `src\Controls.cs` | Custom-drawn controls, including the keybind chips |
| `src\MainForm.cs` | Window state machine, key capture, UI wiring |
| `tests\TestRunner.cs` | Deterministic backend tests |
| `tests\UiTestRunner.cs` | Hidden real-`MainForm` integration tests |

## Test expectations

- Tests must not send real keys, move the real pointer, or claim real global hotkeys.
- Use the `Tapper` constructor that accepts cursor and key-send delegates for backend tests.
- Use `MainForm(Tapper, IHotkeyService)` in UI tests so input and hotkey registration can be simulated.
- Keep UI tests off-screen and hidden; drive controls through their real handlers/messages.
- Add checks for both the success path and failure/edge cases when changing behavior.

## Coding conventions

- The app is compiled by the .NET Framework C# 5 compiler. Avoid newer syntax such as string interpolation, null-conditional operators, pattern matching, `nameof`, or expression-bodied members.
- Use four-space indentation, Allman braces, and the existing naming style.
- Keep layout math in device-independent pixels scaled by `UiDraw.Scale(...)` / `DeviceDpi`.
- Do not add third-party runtime dependencies.
- Keep network access out of the application.

## Pull requests

- Keep each pull request focused and describe the user-visible change.
- Include the tests you ran and any manual verification.
- Update `README.md`, `README.txt`, and `CHANGELOG.md` when behavior, settings, or keybinds change.
- Screenshots are welcome for UI changes; keep the existing preview image in sync.

## Releases

The workflow in `.github/workflows/build.yml` builds and tests every push and pull request. Pushing a `v*` tag such as `v1.1.2` also publishes the executable, quick-start text, and zip package to GitHub Releases. Update `AssemblyInfo.cs`, `build.ps1`, `README.md`, `README.txt`, and `CHANGELOG.md` before tagging.
