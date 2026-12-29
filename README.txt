KEYSPAMMER 1.1.2
===============
Taps a key repeatedly until the mouse moves. E is the default; switch keys in the header.

QUICK START
-----------
1. Double-click KeySpammer.exe.
2. Leave the defaults or adjust TAP KEY, STOP KEY, SPEED, STOP DISTANCE and COUNTDOWN.
3. Focus the app that should receive the taps, put the pointer where it can stay still,
   and press the stop hotkey (F8 by default). Or click Start tapping and switch to the
   target window during the countdown. Taps go to whichever window has focus when
   tapping begins.
4. Tapping begins when the countdown ends.
5. Stop by moving the pointer farther than the stop distance, pressing the stop hotkey,
   or clicking Stop.

KEYBINDS
--------
The top-right chips control both keys. Click a chip, press a key, or press Esc to cancel.

TAP KEY (default E):
  Letters A-Z, digits 0-9, F1-F24, Space, Enter, Tab, Backspace, Insert, Delete, Home,
  End, Page Up, Page Down, arrow keys, and numpad keys/operators.

STOP KEY (default F8):
  Any single F1-F24 key. It is registered system-wide so it works from the target app.

- The tap key and stop hotkey cannot be the same key.
- If another app already owns an F-key, capture stays open and tells you to pick another.
- If the STOP KEY caption turns amber, the chosen hotkey is unavailable globally, usually
  because another app already owns it. Mouse movement still stops tapping; click STOP KEY
  to choose a free F-key.
- Changing a binding updates the keycap, status text, and Start/Stop button labels.
- Keybind changes are not saved between launches.

SETTINGS
--------
Speed:         30 taps per second (range 5-100)
Stop distance: 4 pixels (range 1-50)
Countdown:     3 seconds (range 0-10)

- Change a value with the - / + buttons, the mouse wheel over it, or the arrow keys
  after clicking it. Home and End jump to the minimum and maximum.
- Each tap holds the key down for the tap interval minus 8 ms, up to 50 ms. At the default
  30 taps/s that is 25 ms; lowering the speed makes each press longer (42 ms at 20 taps/s,
  50 ms at 10 taps/s). This gives games time to register the press.
- Settings and keybinds are locked while tapping and reset on the next launch.

IF A KEY IS NOT SENT
--------------------
- Close older KeySpammer windows before starting this version. They can keep the F8
  hotkey registered and stop the new window from using it.
- Taps go to the focused window, not necessarily the window under the pointer. Focus
  your target before starting, or switch to it during the countdown. If KeySpammer itself
  still has focus, the counters rise but the game receives nothing.
- A quick test in Roblox: open the in-game chat or another text field, let KeySpammer run
  for a moment, and see whether e characters appear. If they do not, Roblox is rejecting
  synthetic keyboard input rather than missing fast taps. Try a lower speed for a longer
  hold, and try borderless windowed mode instead of exclusive fullscreen.
- Roblox experiences and anti-cheat systems may ignore simulated input entirely. KeySpammer
  does not bypass anti-cheat, UIPI, or other access controls.
- Some fullscreen games lock the Windows cursor in place while reading the physical mouse.
  If moving the mouse does not stop a run, press the stop hotkey or click Stop instead.
- If the target is running as administrator, run KeySpammer as administrator too.

REQUIREMENTS
------------
Windows 10 or Windows 11 with .NET Framework 4.8 (included with Windows).
No installer, network access, telemetry, or third-party runtime. Single executable.

SOURCE AND TESTS
----------------
The project folder includes C# source, build scripts, automated tests, and GitHub Actions
metadata. Run build.cmd to rebuild KeySpammer.exe, or test.cmd to run all checks.
