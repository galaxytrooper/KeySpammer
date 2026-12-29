using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using KeySpammer;

namespace KeySpammer.Tests
{
    internal sealed class UiFakeInput
    {
        private readonly object _sync = new object();
        public Native.POINT Cursor;
        public int Sends;
        public int ErrorCode;
        public bool BlockSends;
        public ushort LastVirtualKey;

        public bool ReadCursor(out Native.POINT point)
        {
            lock (_sync)
            {
                point = Cursor;
                return true;
            }
        }

        public bool SendTap(ushort virtualKey, int holdMs, out int errorCode)
        {
            lock (_sync)
            {
                Sends++;
                LastVirtualKey = virtualKey;
                if (BlockSends)
                {
                    errorCode = ErrorCode;
                    return false;
                }
                errorCode = 0;
                return true;
            }
        }

        public void SetCursor(int x, int y)
        {
            lock (_sync)
            {
                Cursor = new Native.POINT(x, y);
            }
        }

        public void SetBlocked(bool blocked, int errorCode)
        {
            lock (_sync)
            {
                BlockSends = blocked;
                ErrorCode = errorCode;
            }
        }

        public void ResetSends()
        {
            lock (_sync)
            {
                Sends = 0;
            }
        }
    }

    internal sealed class UiSnapshot
    {
        public string Title;
        public string Subtitle;
        public string Badge;
        public bool StartEnabled;
        public bool StopEnabled;
        public bool SpeedEnabled;
        public bool DistanceEnabled;
        public bool CountdownEnabled;
        public string SpeedText;
        public string DistanceText;
        public string CountdownText;
        public string StatsText;
        public long Taps;
        public string TapKeyText;
        public string StopKeyText;
        public bool TapCapturing;
        public bool StopCapturing;
        public bool TapChipEnabled;
        public bool StopChipEnabled;
        public string StartText;
        public string StopText;

        public string Describe()
        {
            return "title='" + Title + "' badge='" + Badge + "' start=" + StartEnabled + " stop=" + StopEnabled +
                   " speed=" + SpeedEnabled + "/" + SpeedText + " distance=" + DistanceEnabled + "/" + DistanceText +
                   " countdown=" + CountdownEnabled + "/" + CountdownText + " tapKey=" + TapKeyText + " stopKey=" + StopKeyText +
                   " capture=" + TapCapturing + "/" + StopCapturing + " stats='" + StatsText + "'";
        }
    }

    internal sealed class FakeHotkeyService : IHotkeyService
    {
        public int RegisterCalls;
        public int UnregisterCalls;
        public ushort LastRegisteredKey;
        public ushort RejectVirtualKey;
        public bool Registered;

        public bool Register(IntPtr windowHandle, int id, uint modifiers, uint virtualKey)
        {
            RegisterCalls++;
            LastRegisteredKey = (ushort)virtualKey;
            if ((ushort)virtualKey == RejectVirtualKey)
            {
                Registered = false;
                return false;
            }
            Registered = true;
            return true;
        }

        public void Unregister(IntPtr windowHandle, int id)
        {
            UnregisterCalls++;
            Registered = false;
        }
    }

    internal sealed class UiTestSession : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

        private const uint WM_HOTKEY = 0x0312;
        private const int HotkeyId = 0x4553;
        private const uint WM_LBUTTONDOWN = 0x0201;
        private const uint WM_LBUTTONUP = 0x0202;
        private static readonly MethodInfo OnClickMethod =
            typeof(Control).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo ProcessCmdKeyMethod =
            typeof(MainForm).GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly UiFakeInput _input;
        private readonly FakeHotkeyService _hotkeys;
        private readonly Tapper _tapper;
        private readonly MainForm _form;
        private readonly Label _titleLabel;
        private readonly Label _subtitleLabel;
        private readonly StatusBadge _badge;
        private readonly StatsView _stats;
        private readonly PillButton _startButton;
        private readonly PillButton _stopButton;
        private readonly KeybindChip _tapChip;
        private readonly KeybindChip _stopChip;
        private readonly SettingStepper _speed;
        private readonly SettingStepper _distance;
        private readonly SettingStepper _countdown;
        private int _passed;
        private int _failed;

        public int Passed
        {
            get { return _passed; }
        }

        public int Failed
        {
            get { return _failed; }
        }

        public UiTestSession()
        {
            _input = new UiFakeInput();
            _input.SetCursor(500, 500);
            _hotkeys = new FakeHotkeyService();
            _tapper = new Tapper(_input.ReadCursor, _input.SendTap);
            _form = new MainForm(_tapper, _hotkeys);

            // Keep the complete UI and message handling alive without putting anything on screen.
            _form.ShowInTaskbar = false;
            _form.StartPosition = FormStartPosition.Manual;
            _form.Location = new Point(-32000, -32000);
            ForceHandles(_form);
            Application.DoEvents();

            List<Control> all = Descendants(_form).ToList();
            _titleLabel = all.OfType<Label>().First(delegate(Label label)
            {
                return label.BackColor == Palette.Card && label.Font.SizeInPoints > 12f;
            });
            _subtitleLabel = all.OfType<Label>().First(delegate(Label label)
            {
                return label != _titleLabel && label.BackColor == Palette.Card;
            });
            _badge = all.OfType<StatusBadge>().First();
            _stats = all.OfType<StatsView>().First();
            _startButton = all.OfType<PillButton>().First(delegate(PillButton button)
            {
                return button.Text.StartsWith("Start tapping", StringComparison.Ordinal);
            });
            _stopButton = all.OfType<PillButton>().First(delegate(PillButton button)
            {
                return button.Text.StartsWith("Stop", StringComparison.Ordinal);
            });
            _tapChip = all.OfType<KeybindChip>().First(delegate(KeybindChip chip)
            {
                return chip.Target == KeybindTarget.TapKey;
            });
            _stopChip = all.OfType<KeybindChip>().First(delegate(KeybindChip chip)
            {
                return chip.Target == KeybindTarget.StopKey;
            });
            _speed = FindStepper(all, "SPEED");
            _distance = FindStepper(all, "STOP DISTANCE");
            _countdown = FindStepper(all, "COUNTDOWN");
        }

        private static void ForceHandles(Control control)
        {
            IntPtr unused = control.Handle;
            foreach (Control child in control.Controls)
            {
                ForceHandles(child);
            }
        }

        private static IEnumerable<Control> Descendants(Control root)
        {
            foreach (Control child in root.Controls)
            {
                yield return child;
                foreach (Control nested in Descendants(child))
                {
                    yield return nested;
                }
            }
        }

        private static SettingStepper FindStepper(List<Control> all, string caption)
        {
            return all.OfType<SettingStepper>().First(delegate(SettingStepper stepper)
            {
                return stepper.Caption == caption;
            });
        }

        private UiSnapshot Snapshot()
        {
            UiSnapshot snapshot = new UiSnapshot();
            snapshot.Title = _titleLabel.Text;
            snapshot.Subtitle = _subtitleLabel.Text;
            snapshot.Badge = _badge.Text;
            snapshot.StartEnabled = _startButton.Enabled;
            snapshot.StopEnabled = _stopButton.Enabled;
            snapshot.SpeedEnabled = _speed.Enabled;
            snapshot.DistanceEnabled = _distance.Enabled;
            snapshot.CountdownEnabled = _countdown.Enabled;
            snapshot.SpeedText = _speed.Text;
            snapshot.DistanceText = _distance.Text;
            snapshot.CountdownText = _countdown.Text;
            snapshot.StatsText = _stats.Text;
            snapshot.TapKeyText = _tapChip.ValueText;
            snapshot.StopKeyText = _stopChip.ValueText;
            snapshot.TapCapturing = _tapChip.Capturing;
            snapshot.StopCapturing = _stopChip.Capturing;
            snapshot.TapChipEnabled = _tapChip.Enabled;
            snapshot.StopChipEnabled = _stopChip.Enabled;
            snapshot.StartText = _startButton.Text;
            snapshot.StopText = _stopButton.Text;
            long taps = 0;
            Match match = Regex.Match(snapshot.StatsText ?? "", "^([0-9,]+) taps,");
            if (match.Success)
            {
                string digits = match.Groups[1].Value.Replace(",", "");
                long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out taps);
            }
            snapshot.Taps = taps;
            return snapshot;
        }

        private static void Pump(int milliseconds)
        {
            Stopwatch clock = Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < milliseconds)
            {
                Application.DoEvents();
                Thread.Sleep(4);
            }
            Application.DoEvents();
        }

        private UiSnapshot WaitFor(Func<UiSnapshot, bool> condition, int timeoutMs, string description)
        {
            Stopwatch clock = Stopwatch.StartNew();
            UiSnapshot last = Snapshot();
            while (clock.ElapsedMilliseconds < timeoutMs)
            {
                Application.DoEvents();
                last = Snapshot();
                if (condition(last)) return last;
                Thread.Sleep(5);
            }
            throw new Exception("Timed out waiting for " + description + ". Last state: " + last.Describe());
        }

        private void Check(bool condition, string label, string detail = "")
        {
            if (condition)
            {
                _passed++;
                Console.WriteLine("      ok  " + label + (detail.Length > 0 ? "  [" + detail + "]" : ""));
            }
            else
            {
                _failed++;
                Console.WriteLine("      FAIL " + label + (detail.Length > 0 ? "  [" + detail + "]" : ""));
            }
        }

        private void RunTest(string name, Action body)
        {
            int failuresBefore = _failed;
            UiSnapshot before = Snapshot();
            if (before.TapCapturing || before.StopCapturing)
            {
                SendCapturedKey(Keys.Escape);
                Pump(60);
                before = Snapshot();
            }
            if (before.Title.StartsWith("Starting in", StringComparison.Ordinal) || before.Title.StartsWith("Tapping ", StringComparison.Ordinal))
            {
                SendMessage(_form.Handle, WM_HOTKEY, new IntPtr(HotkeyId), IntPtr.Zero);
                Pump(80);
            }
            try
            {
                body();
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("FAIL  {0}: unhandled {1}: {2}", name, ex.GetType().Name, ex.Message);
            }
            if (_failed == failuresBefore)
            {
                Console.WriteLine("PASS  {0}", name);
            }
        }

        private void ClickButton(Button button)
        {
            // Raise the Click event exactly as a completed button press would, without requiring
            // the hidden window to be active or a real mouse.
            OnClickMethod.Invoke(button, new object[] { EventArgs.Empty });
            Application.DoEvents();
        }

        private void SendCapturedKey(Keys keyData)
        {
            Message message = Message.Create(_form.Handle, 0x0100, new IntPtr((int)keyData), IntPtr.Zero);
            object[] arguments = new object[] { message, keyData };
            ProcessCmdKeyMethod.Invoke(_form, arguments);
            Application.DoEvents();
        }

        private void ClickStepper(SettingStepper stepper, bool plus)
        {
            // Button centers are computed by SettingStepper: minus at (98,31), plus at (126,31) at 96 DPI.
            int x = plus ? 126 : 98;
            int y = 31;
            IntPtr lParam = new IntPtr((y << 16) | (x & 0xFFFF));
            SendMessage(stepper.Handle, WM_LBUTTONDOWN, new IntPtr(1), lParam);
            SendMessage(stepper.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam);
            Application.DoEvents();
        }

        private void StartAndWaitForTapping()
        {
            _input.SetBlocked(false, 0);
            _input.SetCursor(500, 500);
            ClickButton(_startButton);
            UiSnapshot countdown = WaitFor(delegate(UiSnapshot s) { return s.Title.StartsWith("Starting in", StringComparison.Ordinal); }, 900, "countdown to start");
            Check(countdown.Badge == "COUNTDOWN" && !countdown.StartEnabled && countdown.StopEnabled && !countdown.SpeedEnabled && !countdown.DistanceEnabled && !countdown.CountdownEnabled,
                "countdown locks settings and enables Stop",
                countdown.Describe());
            UiSnapshot tapping = WaitFor(delegate(UiSnapshot s) { return s.Title.StartsWith("Tapping ", StringComparison.Ordinal); }, 3000, "tapping to begin");
            Check(tapping.Badge == "TAPPING" && !tapping.StartEnabled && tapping.StopEnabled && !tapping.SpeedEnabled,
                "tapping state enables Stop and locks settings",
                tapping.Describe());
        }

        public void Run()
        {
            Console.WriteLine("KeySpammer UI integration tests (hidden window, simulated input)");
            Console.WriteLine("--------------------------------------------------------------");

            RunTest("initial layout values and button states", InitialStateTest);
            RunTest("stepper +/- clicks update and clamp their values", StepperClickTest);
            RunTest("keybind chips switch the tap key and stop hotkey", KeybindSwitchTest);
            RunTest("Start -> countdown -> tapping -> mouse-move stop", MouseStopFlowTest);
            RunTest("tapping speed and stats update while active", StatsFlowTest);
            RunTest("Stop button cancels a countdown without tapping", StopButtonCancelTest);
            RunTest("WM_HOTKEY stops active tapping and freezes stats", HotkeyStopFlowTest);
            RunTest("blocked input is reported and the UI recovers", BlockedInputFlowTest);
        }

        private void InitialStateTest()
        {
            UiSnapshot s = Snapshot();
            Check(s.Title == "Ready when you are", "title is ready", s.Title);
            Check(s.Badge == "READY", "badge is READY", s.Badge);
            Check(s.StartEnabled && !s.StopEnabled, "Start is enabled and Stop is disabled");
            Check(s.SpeedEnabled && s.DistanceEnabled && s.CountdownEnabled, "all settings are enabled while idle");
            Check(s.SpeedText == "SPEED: 30 taps/s" && s.DistanceText == "STOP DISTANCE: 4 px" && s.CountdownText == "COUNTDOWN: 3 sec",
                "defaults are 30 taps/s, 4 px and 3 sec",
                s.SpeedText + "; " + s.DistanceText + "; " + s.CountdownText);
            Check(s.StatsText == "0 taps, 0.0 s elapsed, 0.0 /s" && s.Taps == 0, "stats start at zero", s.StatsText);
            Check(s.Subtitle == "Press Start or F8, then let the countdown finish.", "ready hint is shown", s.Subtitle);
            Check(s.TapKeyText == "E" && s.StopKeyText == "F8", "keybind chips show E and F8", s.TapKeyText + " / " + s.StopKeyText);
            Check(s.TapChipEnabled && s.StopChipEnabled, "keybind chips are editable while idle");
            Check(s.StartText.EndsWith("F8", StringComparison.Ordinal) && s.StopText.EndsWith("F8", StringComparison.Ordinal), "action buttons show the F8 hotkey", s.StartText);
        }

        private void StepperClickTest()
        {
            ClickStepper(_speed, true);
            Check(Snapshot().SpeedText == "SPEED: 35 taps/s", "speed + goes 30 -> 35", Snapshot().SpeedText);
            ClickStepper(_speed, false);
            Check(Snapshot().SpeedText == "SPEED: 30 taps/s", "speed - goes 35 -> 30", Snapshot().SpeedText);
            ClickStepper(_distance, false);
            Check(Snapshot().DistanceText == "STOP DISTANCE: 3 px", "distance - goes 4 -> 3", Snapshot().DistanceText);
            ClickStepper(_distance, true);
            Check(Snapshot().DistanceText == "STOP DISTANCE: 4 px", "distance + goes 3 -> 4", Snapshot().DistanceText);
            ClickStepper(_countdown, true);
            Check(Snapshot().CountdownText == "COUNTDOWN: 4 sec", "countdown + goes 3 -> 4", Snapshot().CountdownText);
            ClickStepper(_countdown, false);
            Check(Snapshot().CountdownText == "COUNTDOWN: 3 sec", "countdown - goes 4 -> 3", Snapshot().CountdownText);
            ClickStepper(_countdown, false);
            ClickStepper(_countdown, false);
            Check(Snapshot().CountdownText == "COUNTDOWN: 1 sec", "countdown - twice goes 3 -> 1", Snapshot().CountdownText);
            ClickStepper(_countdown, false);
            Check(Snapshot().CountdownText == "COUNTDOWN: 0 sec", "countdown clamps at 0", Snapshot().CountdownText);
            ClickStepper(_countdown, true);
            Check(Snapshot().CountdownText == "COUNTDOWN: 1 sec", "countdown returns to 1 sec for the flow tests", Snapshot().CountdownText);

            for (int i = 0; i < 30; i++) ClickStepper(_speed, true);
            Check(Snapshot().SpeedText == "SPEED: 100 taps/s", "speed clamps at 100 taps/s", Snapshot().SpeedText);
            for (int i = 0; i < 30; i++) ClickStepper(_speed, false);
            Check(Snapshot().SpeedText == "SPEED: 5 taps/s", "speed clamps at 5 taps/s", Snapshot().SpeedText);
            for (int i = 0; i < 5; i++) ClickStepper(_speed, true);
            Check(Snapshot().SpeedText == "SPEED: 30 taps/s", "speed restored to 30 taps/s", Snapshot().SpeedText);
            Check(_speed.Value == 30 && _distance.Value == 4 && _countdown.Value == 1, "stepper values are 30 / 4 / 1", _speed.Value + " / " + _distance.Value + " / " + _countdown.Value);
        }

        private void KeybindSwitchTest()
        {
            ClickButton(_tapChip);
            UiSnapshot tapCapture = Snapshot();
            Check(tapCapture.TapCapturing && tapCapture.Title == "Press the key to tap" && tapCapture.Badge == "KEYBIND", "clicking the TAP KEY chip starts key capture", tapCapture.Describe());
            Check(!tapCapture.StartEnabled && !tapCapture.StopEnabled && !tapCapture.SpeedEnabled && !tapCapture.DistanceEnabled && !tapCapture.CountdownEnabled && tapCapture.TapChipEnabled && tapCapture.StopChipEnabled,
                "key capture disables Start and settings but keeps both key chips usable");
            Check(tapCapture.Subtitle.IndexOf("Esc cancels", StringComparison.OrdinalIgnoreCase) >= 0, "capture prompt explains how to cancel", tapCapture.Subtitle);

            SendCapturedKey(Keys.F8);
            UiSnapshot conflict = Snapshot();
            Check(conflict.TapCapturing && conflict.Subtitle.IndexOf("stop hotkey", StringComparison.OrdinalIgnoreCase) >= 0, "the current stop hotkey is rejected as a tap key", conflict.Subtitle);
            SendCapturedKey(Keys.Oem1);
            UiSnapshot unsupported = Snapshot();
            Check(unsupported.TapCapturing && unsupported.Subtitle.IndexOf("Unsupported", StringComparison.OrdinalIgnoreCase) >= 0, "unsupported keys are rejected while capture stays active", unsupported.Subtitle);
            SendCapturedKey(Keys.F);
            UiSnapshot switched = Snapshot();
            Check(!switched.TapCapturing && switched.TapKeyText == "F" && switched.Title == "Ready when you are", "capturing F switches the tap key to F", switched.Describe());
            Check(switched.StartEnabled && !switched.StopEnabled && switched.SpeedEnabled && switched.TapChipEnabled && switched.StopChipEnabled, "UI returns to idle after choosing a tap key");
            Check(switched.StopKeyText == "F8" && switched.StartText.EndsWith("F8", StringComparison.Ordinal) && switched.StopText.EndsWith("F8", StringComparison.Ordinal), "stop hotkey and buttons stay F8");

            StartAndWaitForTapping();
            Pump(220);
            UiSnapshot tappingF = Snapshot();
            Check(tappingF.Title == "Tapping F" && tappingF.Subtitle.IndexOf("F8", StringComparison.Ordinal) >= 0, "tapping UI shows F and keeps the F8 stop hint", tappingF.Title + " | " + tappingF.Subtitle);
            Check(_input.LastVirtualKey == 0x46, "the fake input backend receives F while tapping", "vk=0x" + _input.LastVirtualKey.ToString("X2"));
            Check(tappingF.Taps > 0 && !tappingF.TapChipEnabled && !tappingF.StopChipEnabled, "key chips are locked during tapping", "taps=" + tappingF.Taps);
            SendMessage(_form.Handle, WM_HOTKEY, new IntPtr(HotkeyId), IntPtr.Zero);
            WaitFor(delegate(UiSnapshot s) { return s.Title == "Stopped"; }, 1200, "stop after the F-key run");

            ClickButton(_tapChip);
            SendCapturedKey(Keys.E);
            Check(Snapshot().TapKeyText == "E", "tap key can be switched back to E", Snapshot().TapKeyText);

            ClickButton(_stopChip);
            UiSnapshot stopCapture = Snapshot();
            Check(stopCapture.StopCapturing && stopCapture.Title == "Press the stop hotkey" && stopCapture.Badge == "KEYBIND", "clicking the STOP KEY chip starts hotkey capture", stopCapture.Describe());
            SendCapturedKey(Keys.F);
            UiSnapshot badHotkey = Snapshot();
            Check(badHotkey.StopCapturing && badHotkey.Subtitle.IndexOf("F1-F24", StringComparison.OrdinalIgnoreCase) >= 0, "a letter key is rejected as the stop hotkey", badHotkey.Subtitle);
            _hotkeys.RejectVirtualKey = 0x78; // simulate F9 already owned by another app
            SendCapturedKey(Keys.F9);
            UiSnapshot rejectedHotkey = Snapshot();
            Check(rejectedHotkey.StopCapturing && rejectedHotkey.Subtitle.IndexOf("already taken", StringComparison.OrdinalIgnoreCase) >= 0, "a hotkey owned by another app is rejected", rejectedHotkey.Subtitle);
            _hotkeys.RejectVirtualKey = 0;
            SendCapturedKey(Keys.F9);
            UiSnapshot hotkeyF9 = Snapshot();
            Check(!hotkeyF9.StopCapturing && hotkeyF9.StopKeyText == "F9" && hotkeyF9.Title == "Ready when you are", "capturing F9 switches the stop hotkey", hotkeyF9.Describe());
            Check(hotkeyF9.StartText.EndsWith("F9", StringComparison.Ordinal) && hotkeyF9.StopText.EndsWith("F9", StringComparison.Ordinal), "both action buttons show the new hotkey", hotkeyF9.StartText);
            Check(hotkeyF9.StartEnabled && !hotkeyF9.StopEnabled && hotkeyF9.SpeedEnabled, "UI returns to idle after choosing F9");

            StartAndWaitForTapping();
            Pump(120);
            UiSnapshot tappingHotkey = Snapshot();
            Check(tappingHotkey.Title == "Tapping E" && tappingHotkey.Subtitle.IndexOf("F9", StringComparison.Ordinal) >= 0, "tapping hint mentions the F9 stop key", tappingHotkey.Subtitle);
            SendMessage(_form.Handle, WM_HOTKEY, new IntPtr(HotkeyId), IntPtr.Zero);
            WaitFor(delegate(UiSnapshot s) { return s.Title == "Stopped"; }, 1200, "stop after the F9-hotkey run");

            ClickButton(_stopChip);
            SendCapturedKey(Keys.F8);
            UiSnapshot backToF8 = Snapshot();
            Check(backToF8.StopKeyText == "F8" && backToF8.StartText.EndsWith("F8", StringComparison.Ordinal) && backToF8.StopText.EndsWith("F8", StringComparison.Ordinal), "stop hotkey can be switched back to F8", backToF8.StopKeyText);
            Check(_hotkeys.Registered && _hotkeys.LastRegisteredKey == 0x77, "F8 is registered again after switching back", "last registered=0x" + _hotkeys.LastRegisteredKey.ToString("X2"));

            // The stop hotkey must not collide with the tapped key in the opposite direction either.
            ClickButton(_tapChip);
            SendCapturedKey(Keys.F9);
            Check(Snapshot().TapKeyText == "F9", "tap key can be set to F9 while the stop hotkey is F8", Snapshot().TapKeyText);
            ClickButton(_stopChip);
            SendCapturedKey(Keys.F9);
            UiSnapshot tapHotkeyConflict = Snapshot();
            Check(tapHotkeyConflict.StopCapturing && tapHotkeyConflict.Subtitle.IndexOf("tapped key", StringComparison.OrdinalIgnoreCase) >= 0, "the tapped key is rejected as the stop hotkey", tapHotkeyConflict.Subtitle);
            SendCapturedKey(Keys.Escape);
            Check(Snapshot().Title == "Ready when you are" && Snapshot().StartEnabled, "Esc cancels hotkey capture and restores the UI");
            ClickButton(_tapChip);
            SendCapturedKey(Keys.E);
            Check(Snapshot().TapKeyText == "E" && Snapshot().StopKeyText == "F8", "keybind test finishes with E and F8", Snapshot().TapKeyText + " / " + Snapshot().StopKeyText);

            ClickButton(_tapChip);
            SendCapturedKey(Keys.Escape);
            UiSnapshot cancelled = Snapshot();
            Check(!cancelled.TapCapturing && cancelled.Title == "Ready when you are" && cancelled.StartEnabled && !cancelled.StopEnabled && cancelled.TapKeyText == "E", "Esc cancels tap-key capture", cancelled.Describe());

            // Simulate the global hotkey becoming unavailable during capture, then recover.
            ClickButton(_stopChip);
            _hotkeys.RejectVirtualKey = 0x77; // F8 cannot be registered
            SendCapturedKey(Keys.Escape);
            UiSnapshot unavailable = Snapshot();
            Check(!unavailable.StopCapturing && unavailable.Title == "Ready when you are" && unavailable.Subtitle.IndexOf("isn't available", StringComparison.OrdinalIgnoreCase) >= 0,
                "failed re-registration explains that the stop hotkey is unavailable globally", unavailable.Subtitle);
            Check(unavailable.StartEnabled && unavailable.TapKeyText == "E" && unavailable.StopKeyText == "F8", "app stays usable when the hotkey is unavailable", unavailable.Describe());
            _hotkeys.RejectVirtualKey = 0;
            ClickButton(_stopChip);
            SendCapturedKey(Keys.F8);
            UiSnapshot recovered = Snapshot();
            Check(!recovered.StopCapturing && _hotkeys.Registered && recovered.Subtitle == "Press Start or F8, then let the countdown finish.",
                "choosing a free F-key restores the global hotkey and ready hint", recovered.Subtitle);
        }

        private void MouseStopFlowTest()
        {
            StartAndWaitForTapping();
            Pump(380);
            UiSnapshot tapping = Snapshot();
            Check(tapping.Title == "Tapping E" && tapping.Badge == "TAPPING", "still tapping after several taps", tapping.Describe());
            Check(tapping.Taps >= 5, "simulated taps are counted", "taps=" + tapping.Taps);
            Check(tapping.SpeedEnabled == false && tapping.DistanceEnabled == false && tapping.CountdownEnabled == false, "settings stay disabled during tapping");

            Stopwatch latency = Stopwatch.StartNew();
            _input.SetCursor(540, 500);
            UiSnapshot stopped = WaitFor(delegate(UiSnapshot s) { return s.Title == "Stopped: mouse moved"; }, 1200, "mouse-move stop");
            latency.Stop();
            long frozenTaps = stopped.Taps;
            Check(stopped.Badge == "STOPPED" && stopped.StartEnabled && !stopped.StopEnabled, "mouse stop returns buttons to idle", stopped.Describe());
            Check(stopped.SpeedEnabled && stopped.DistanceEnabled && stopped.CountdownEnabled, "settings unlock after mouse stop");
            Check(frozenTaps > 0, "tap count is retained after stopping", "taps=" + frozenTaps);
            Check(latency.ElapsedMilliseconds < 300, "UI reflects auto-stop quickly", latency.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");

            Pump(260);
            UiSnapshot after = Snapshot();
            Check(after.Taps == frozenTaps && after.Title == "Stopped: mouse moved", "tap count stays frozen after auto-stop", "taps=" + after.Taps);
            Check(after.StatsText.StartsWith(frozenTaps.ToString("N0", CultureInfo.InvariantCulture) + " taps,", StringComparison.Ordinal), "stats text matches retained tap count", after.StatsText);
            Check(after.Subtitle.IndexOf("automatically", StringComparison.OrdinalIgnoreCase) >= 0, "auto-stop explanation is shown", after.Subtitle);
        }

        private void StatsFlowTest()
        {
            StartAndWaitForTapping();
            UiSnapshot early = Snapshot();
            Pump(520);
            UiSnapshot later = Snapshot();
            Check(later.Taps > early.Taps, "tap count increases while active", "early=" + early.Taps + " later=" + later.Taps);
            Check(later.Title == "Tapping E" && later.Taps >= 10, "roughly 30 taps/s accumulate over half a second", "taps=" + later.Taps);
            Match match = Regex.Match(later.StatsText, "^([0-9,]+) taps, ([0-9.]+) s elapsed, ([0-9.]+) /s$");
            Check(match.Success, "stats text has tap, elapsed and rate fields", later.StatsText);
            if (match.Success)
            {
                double elapsed = double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                double rate = double.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
                Check(elapsed > 0.3 && elapsed < 3.0, "elapsed time is advancing", match.Groups[2].Value + " s");
                Check(rate > 20 && rate < 40, "average rate is near 30 taps/s", match.Groups[3].Value + " /s");
            }

            // Finish this run by moving the simulated pointer just outside the 4 px threshold.
            _input.SetCursor(515, 500);
            UiSnapshot stopped = WaitFor(delegate(UiSnapshot s) { return s.Title == "Stopped: mouse moved"; }, 1200, "movement stop after stats");
            Check(stopped.Taps >= later.Taps, "tap count persisted through the overflow", "taps=" + stopped.Taps);
        }

        private void StopButtonCancelTest()
        {
            _input.SetBlocked(false, 0);
            _input.SetCursor(500, 500);
            ClickButton(_startButton);
            WaitFor(delegate(UiSnapshot s) { return s.Title.StartsWith("Starting in", StringComparison.Ordinal); }, 900, "countdown to begin");
            ClickButton(_stopButton);
            UiSnapshot cancelled = WaitFor(delegate(UiSnapshot s) { return s.Title == "Stopped"; }, 1200, "Stop button cancel");
            Check(cancelled.Badge == "READY" && cancelled.StartEnabled && !cancelled.StopEnabled, "cancelled countdown returns to idle", cancelled.Describe());
            Check(cancelled.Taps == 0, "cancelling during countdown sends no taps", "taps=" + cancelled.Taps);
            Check(cancelled.SpeedEnabled && cancelled.DistanceEnabled && cancelled.CountdownEnabled, "settings unlock after cancelling countdown");
        }

        private void HotkeyStopFlowTest()
        {
            StartAndWaitForTapping();
            Pump(240);
            UiSnapshot before = Snapshot();
            Stopwatch latency = Stopwatch.StartNew();
            SendMessage(_form.Handle, WM_HOTKEY, new IntPtr(HotkeyId), IntPtr.Zero);
            UiSnapshot stopped = WaitFor(delegate(UiSnapshot s) { return s.Title == "Stopped"; }, 1200, "hotkey stop");
            latency.Stop();
            Check(stopped.Badge == "READY" && stopped.StartEnabled && !stopped.StopEnabled, "hotkey stop returns to idle", stopped.Describe());
            Check(stopped.Taps >= before.Taps && stopped.Taps > 0, "hotkey stop retains tap count", "before=" + before.Taps + " after=" + stopped.Taps);
            Check(latency.ElapsedMilliseconds < 300, "hotkey stop reaches the UI quickly", latency.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");
            Pump(250);
            UiSnapshot after = Snapshot();
            Check(after.Taps == stopped.Taps && after.Title == "Stopped", "tap count stays frozen after hotkey stop", "taps=" + after.Taps);
        }

        private void BlockedInputFlowTest()
        {
            _input.ResetSends();
            _input.SetCursor(500, 500);
            _input.SetBlocked(true, 5);
            ClickButton(_startButton);
            UiSnapshot blocked = WaitFor(delegate(UiSnapshot s) { return s.Title == "Windows blocked the key press"; }, 3000, "blocked-input message");
            Check(blocked.Badge == "BLOCKED" && blocked.StartEnabled && !blocked.StopEnabled, "blocked input shows an error and returns to idle", blocked.Describe());
            Check(blocked.Taps == 0, "blocked input does not count taps", "taps=" + blocked.Taps);
            Check(blocked.Subtitle.IndexOf("administrator", StringComparison.OrdinalIgnoreCase) >= 0, "blocked message suggests running as administrator", blocked.Subtitle);
            Check(blocked.SpeedEnabled && blocked.DistanceEnabled && blocked.CountdownEnabled, "settings unlock after a blocked-input error");

            _input.SetBlocked(false, 0);
            ClickButton(_startButton);
            UiSnapshot recovering = WaitFor(delegate(UiSnapshot s) { return s.Title.StartsWith("Starting in", StringComparison.Ordinal); }, 900, "recovery countdown");
            Check(recovering.Badge == "COUNTDOWN", "Start works again after fixing blocked input", recovering.Describe());
            ClickButton(_stopButton);
            UiSnapshot cancelled = WaitFor(delegate(UiSnapshot s) { return s.Title == "Stopped"; }, 1200, "recovery cancel");
            Check(cancelled.StartEnabled && !cancelled.StopEnabled, "UI returns to idle after recovery", cancelled.Describe());
        }

        public void Dispose()
        {
            try
            {
                _form.Close();
                _form.Dispose();
            }
            catch
            {
            }
            try { _tapper.Dispose(); } catch { }
        }
    }

    internal static class UiTestRunner
    {
        [STAThread]
        private static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            int passed;
            int failed;
            using (UiTestSession session = new UiTestSession())
            {
                session.Run();
                passed = session.Passed;
                failed = session.Failed;
            }
            Console.WriteLine();
            Console.WriteLine("RESULT: {0} passed, {1} failed", passed, failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
