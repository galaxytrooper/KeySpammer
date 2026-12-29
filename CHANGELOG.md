# Changelog

All notable changes to KeySpammer are documented in this file.

## [1.1.2] - 2026-12-29

### Changed

- Renamed the project, application, namespace, executable, release package, workflow artifacts, issue templates, and documentation to **KeySpammer**.
- The window title, messages, tooltips, and accessibility labels now use KeySpammer.
- Refreshed the app icon and header logo with a K keycap, and regenerated the preview screenshot.
- Build outputs are now `dist\KeySpammer.exe` and `dist\KeySpammer-1.1.2.zip`.

## [1.1.1] - 2026-12-29

### Fixed

- Each synthetic tap now holds the key down for a deliberate interval instead of sending key-down and key-up in the same instant. At the default 30 taps/s the key is held for 25 ms with an 8 ms release gap; slower speeds hold up to 50 ms. This gives frame-based games and fullscreen input loops time to register the press.
- Key-down and key-up are sent separately, and a failed key-up is retried once so the key is not left held.
- The README now explains how to diagnose fullscreen games that count taps but do not react to them, including focus checks, the amber hotkey warning, synthetic-input rejection, and pointer-lock limitations.

### Added

- Two backend checks for hold-time scaling at 20 and 100 taps/s, plus hold-time propagation checks in the tap path.

## [1.1.0] - 2026-12-29

### Added

- Switchable **TAP KEY** chip. It defaults to E and accepts letters, digits, F1–F24, Space, Enter, Tab, Backspace, Insert, Delete, Home, End, Page Up, Page Down, arrow keys, and numpad keys/operators.
- Configurable **STOP KEY** hotkey chip. It defaults to F8 and accepts any single F1–F24 key, registered system-wide.
- Key-capture mode with Esc cancellation, collision checks between the tap key and stop hotkey, and clear messages when another app owns the chosen F-key.
- Multi-character key labels on the large keycap, plus dynamic status text, statistics, tooltips, and button labels.
- An injectable hotkey service for deterministic UI testing.
- MIT license, contributor guide, security policy, changelog, `.gitignore`, GitHub issue forms, pull request template, and a Windows CI workflow that builds, tests, uploads artifacts, and publishes tagged releases.
- Expanded automated coverage: 15 additional backend checks for key validation and propagation, and 36 additional hidden-window UI checks for keybind capture, hotkey conflicts, and unavailable-hotkey recovery.

### Changed

- The header now contains **TAP KEY** and **STOP KEY** chips instead of a static F8 status label.
- Status and statistics wording is key-agnostic: `TAPS`, `Tapping <key>`, and `Windows blocked the key press`.
- `SendInput` now accepts a virtual key and sets the extended-key flag for arrows, navigation keys, and numpad divide.
- The README, quick-start text, and preview image were refreshed for the new UI and GitHub layout.

### Fixed

- Pressing a registered stop hotkey during key capture is no longer lost: the hotkey is temporarily released while capturing and restored afterward.
- Switching to a hotkey owned by another app no longer leaves the old binding silently unusable; capture stays open with an explanation and keeps the previous binding available.
- When a hotkey cannot be registered, the status bar now explains that it is unavailable globally instead of claiming it still works only in-window.

## [1.0.0] - 2026-12-29

### Added

- Initial Windows release: taps E until the mouse moves, with a countdown, adjustable speed and stop distance, live statistics, a global F8 stop hotkey, and an error UI for blocked input.
- 49 backend checks and 55 hidden-window UI checks.
