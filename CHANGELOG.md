# Changelog

All notable changes to E Spammer are documented in this file.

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
