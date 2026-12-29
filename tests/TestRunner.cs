using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using KeySpammer;

namespace KeySpammer.Tests
{
    internal sealed class StopWatcher
    {
        public readonly ManualResetEventSlim Signal = new ManualResetEventSlim(false);
        public TapperStoppedEventArgs Result;
        private EventHandler<TapperStoppedEventArgs> _handler;

        public void Attach(Tapper tapper)
        {
            _handler = delegate(object sender, TapperStoppedEventArgs e)
            {
                Result = e;
                Signal.Set();
            };
            tapper.Stopped += _handler;
        }

        public void Detach(Tapper tapper)
        {
            if (_handler == null) return;
            tapper.Stopped -= _handler;
            _handler = null;
        }
    }

    internal sealed class FakeInput
    {
        private readonly object _sync = new object();
        public Native.POINT Cursor;
        public int Sends;
        public int ErrorCode;
        public bool BlockSends;
        public bool ThrowOnSend;
        public bool FailCursors;
        public Action<int> AfterSend;
        public ushort LastVirtualKey;
        public int LastHoldMs;

        public bool ReadCursor(out Native.POINT point)
        {
            lock (_sync)
            {
                if (FailCursors)
                {
                    point = new Native.POINT();
                    return false;
                }
                point = Cursor;
                return true;
            }
        }

        public bool SendTap(ushort virtualKey, int holdMs, out int errorCode)
        {
            int number;
            Action<int> callback;
            lock (_sync)
            {
                number = ++Sends;
                LastVirtualKey = virtualKey;
                LastHoldMs = holdMs;
                errorCode = ErrorCode;
                if (ThrowOnSend) throw new InvalidOperationException("simulated input failure");
                if (BlockSends) return false;
                callback = AfterSend;
            }
            if (callback != null) callback(number);
            errorCode = 0;
            return true;
        }

        public void MoveTo(int x, int y)
        {
            lock (_sync)
            {
                Cursor = new Native.POINT(x, y);
            }
        }

        public void ResetSends()
        {
            lock (_sync)
            {
                Sends = 0;
            }
        }

        public void SetAfterSend(Action<int> callback)
        {
            lock (_sync)
            {
                AfterSend = callback;
            }
        }
    }

    internal static class TestRunner
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            Console.WriteLine("KeySpammer test suite");
            Console.WriteLine("--------------------");

            Run("mouse movement stops tapping, with threshold handled correctly", MouseMovementTest);
            Run("countdown can be cancelled without tapping", CountdownCancelTest);
            Run("zero countdown starts immediately and stop is responsive", ZeroCountdownTest);
            Run("tapping cadence follows the requested speed", CadenceTest);
            Run("long tap intervals still cancel promptly", LongIntervalCancelTest);
            Run("blocked input stops with the Win32 error", BlockedInputTest);
            Run("cursor read failure ends the session safely", CursorFailureTest);
            Run("input exception ends the session safely", SenderExceptionTest);
            Run("configuration validation rejects bad values", ConfigValidationTest);
            Run("key catalog maps supported keys and rejects unsafe ones", KeyCatalogTest);
            Run("real mouse position can be read", CursorReadTest);

            Console.WriteLine();
            Console.WriteLine("RESULT: {0} passed, {1} failed", _passed, _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            int failuresBefore = _failed;
            try
            {
                test();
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

        private static void Check(bool condition, string label, string detail = "")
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

        private static string Number(double value, string format)
        {
            return value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string Ms(TimeSpan span)
        {
            return Number(span.TotalMilliseconds, "0.0") + " ms";
        }

        private static void MouseMovementTest()
        {
            FakeInput input = new FakeInput();
            input.Cursor = new Native.POINT(300, 300);
            long movedAt = 0;
            input.AfterSend = delegate(int number)
            {
                if (number == 4) input.MoveTo(305, 300); // exactly at the 5 px threshold: allowed
                if (number == 5)
                {
                    input.MoveTo(300, 306); // outside the threshold
                    movedAt = Stopwatch.GetTimestamp();
                }
            };

            using (Tapper tapper = new Tapper(input.ReadCursor, input.SendTap))
            {
                StopWatcher watcher = new StopWatcher();
                watcher.Attach(tapper);
                int session = tapper.Start(new TapperConfig(40, 5, 0, 0x46)); // tap F instead of the default E
                bool stopped = watcher.Signal.Wait(3000);
                long stoppedAt = Stopwatch.GetTimestamp();
                watcher.Detach(tapper);
                TapperStoppedEventArgs result = watcher.Result;

                Check(session > 0, "session starts", "session " + session);
                Check(stopped, "session stops after the pointer crosses the threshold");
                Check(result != null && result.SessionId == session, "stop event carries the session id");
                Check(result != null && result.Reason == StopReason.MouseMoved, "reason is MouseMoved", result == null ? "no result" : result.Reason.ToString());
                Check(tapper.Taps == 5, "5 px of drift is tolerated and no tap is sent after a 6 px move", "taps=" + tapper.Taps);
                Check(input.LastVirtualKey == 0x46 && input.LastHoldMs == 17, "the configured key and hold time are passed to the input sender", "vk=0x" + input.LastVirtualKey.ToString("X2") + ", hold=" + input.LastHoldMs + " ms");
                Check(input.Sends == 5, "input was sent exactly five times", "sends=" + input.Sends);
                Check(tapper.Phase == TapperPhase.Idle, "phase returns to Idle");

                double latencyMs = movedAt == 0 ? -1 : (stoppedAt - movedAt) * 1000.0 / Stopwatch.Frequency;
                Check(latencyMs >= 0 && latencyMs < 200, "auto-stop latency stays well under 200 ms", Number(latencyMs, "0.0") + " ms");
                Check(tapper.Elapsed.TotalMilliseconds > 70 && tapper.Elapsed.TotalMilliseconds < 800, "tapping time is recorded", Ms(tapper.Elapsed));

                long tapsAfterStop = tapper.Taps;
                TimeSpan elapsedAfterStop = tapper.Elapsed;
                Thread.Sleep(120);
                Check(tapper.Taps == tapsAfterStop, "tap count is frozen after stopping");
                Check(tapper.Elapsed == elapsedAfterStop, "elapsed time is frozen after stopping");

                // A second session on the same Tapper must work and carry a new id.
                input.SetAfterSend(null);
                input.MoveTo(300, 300);
                input.ResetSends();
                StopWatcher second = new StopWatcher();
                second.Attach(tapper);
                int session2 = tapper.Start(new TapperConfig(25, 5, 0));
                Thread.Sleep(160);
                tapper.Stop();
                bool stopped2 = second.Signal.Wait(2000);
                second.Detach(tapper);
                Check(session2 > session, "a new session gets a new id", session + " -> " + session2);
                Check(stopped2 && second.Result != null && second.Result.Reason == StopReason.Cancelled, "second session cancels cleanly");
                Check(tapper.Phase == TapperPhase.Idle && tapper.Taps >= 2, "second session returns to Idle with taps recorded", "taps=" + tapper.Taps);
                Check(input.LastVirtualKey == 0x45 && input.LastHoldMs == 32, "omitting the key option falls back to E and the hold scales with speed", "vk=0x" + input.LastVirtualKey.ToString("X2") + ", hold=" + input.LastHoldMs + " ms");
            }
        }

        private static void CountdownCancelTest()
        {
            FakeInput input = new FakeInput();
            input.Cursor = new Native.POINT(200, 200);
            using (Tapper tapper = new Tapper(input.ReadCursor, input.SendTap))
            {
                StopWatcher watcher = new StopWatcher();
                watcher.Attach(tapper);
                int session = tapper.Start(new TapperConfig(25, 4, 2));
                Thread.Sleep(140);
                double remaining = tapper.CountdownRemainingSeconds;
                Check(tapper.Phase == TapperPhase.Countdown, "phase is Countdown before tapping begins");
                Check(remaining > 1.5 && remaining <= 2.0, "countdown remaining time counts down", Number(remaining, "0.00") + " s");

                tapper.Stop();
                bool stopped = watcher.Signal.Wait(2000);
                watcher.Detach(tapper);
                TapperStoppedEventArgs result = watcher.Result;
                Check(stopped && result != null && result.SessionId == session, "cancel raises the stop event");
                Check(result != null && result.Reason == StopReason.Cancelled, "reason is Cancelled", result == null ? "no result" : result.Reason.ToString());
                Check(input.Sends == 0 && tapper.Taps == 0, "zero taps are sent during a cancelled countdown", "sends=" + input.Sends + " taps=" + tapper.Taps);
                Check(tapper.Elapsed == TimeSpan.Zero, "elapsed stays zero after a cancelled countdown");
                Check(tapper.Phase == TapperPhase.Idle, "phase returns to Idle");
            }
        }

        private static void ZeroCountdownTest()
        {
            FakeInput input = new FakeInput();
            input.Cursor = new Native.POINT(50, 60);
            using (Tapper tapper = new Tapper(input.ReadCursor, input.SendTap))
            {
                StopWatcher watcher = new StopWatcher();
                watcher.Attach(tapper);
                long startedAt = Stopwatch.GetTimestamp();
                tapper.Start(new TapperConfig(30, 4, 0));
                bool reachedTwoTaps = SpinWait.SpinUntil(delegate { return tapper.Taps >= 2; }, 500);
                double firstTapsMs = (Stopwatch.GetTimestamp() - startedAt) * 1000.0 / Stopwatch.Frequency;
                Check(reachedTwoTaps, "tapping starts immediately with a zero-second countdown", Number(firstTapsMs, "0.0") + " ms to 2 taps");
                Check(tapper.Phase == TapperPhase.Tapping, "phase is Tapping while running");
                Thread.Sleep(40);
                long stopRequested = Stopwatch.GetTimestamp();
                tapper.Stop();
                bool stopped = watcher.Signal.Wait(2000);
                long stoppedAt = Stopwatch.GetTimestamp();
                watcher.Detach(tapper);
                double cancelMs = (stoppedAt - stopRequested) * 1000.0 / Stopwatch.Frequency;
                Check(stopped && watcher.Result != null && watcher.Result.Reason == StopReason.Cancelled, "running session stops on request", watcher.Result == null ? "no result" : watcher.Result.Reason.ToString());
                Check(cancelMs >= 0 && cancelMs < 150, "stop request is handled quickly", Number(cancelMs, "0.0") + " ms");
                Check(tapper.Phase == TapperPhase.Idle, "phase returns to Idle");
            }
        }

        private static void CadenceTest()
        {
            FakeInput input = new FakeInput();
            input.Cursor = new Native.POINT(100, 100);
            using (Tapper tapper = new Tapper(input.ReadCursor, input.SendTap))
            {
                StopWatcher watcher = new StopWatcher();
                watcher.Attach(tapper);
                tapper.Start(new TapperConfig(40, 4, 0)); // 25 ms per tap
                Thread.Sleep(650);
                tapper.Stop();
                bool stopped = watcher.Signal.Wait(2000);
                watcher.Detach(tapper);
                long taps = tapper.Taps;
                double rate = taps / Math.Max(0.001, tapper.Elapsed.TotalSeconds);
                Check(stopped, "session stops normally");
                Check(taps >= 24 && taps <= 28, "tap count matches roughly 40 taps/s over 0.65 s", "taps=" + taps + ", elapsed=" + Ms(tapper.Elapsed));
                Check(rate > 36.0 && rate < 44.0, "measured average rate is close to 40 taps/s", Number(rate, "0.0") + " taps/s");
            }
        }

        private static void LongIntervalCancelTest()
        {
            FakeInput input = new FakeInput();
            input.Cursor = new Native.POINT(10, 10);
            using (Tapper tapper = new Tapper(input.ReadCursor, input.SendTap))
            {
                StopWatcher watcher = new StopWatcher();
                watcher.Attach(tapper);
                tapper.Start(new TapperConfig(5, 4, 0)); // one tap every 200 ms
                bool gotFirstTap = SpinWait.SpinUntil(delegate { return tapper.Taps >= 1; }, 1000);
                Thread.Sleep(35);
                long stopRequested = Stopwatch.GetTimestamp();
                tapper.Stop();
                bool stopped = watcher.Signal.Wait(2000);
                long stoppedAt = Stopwatch.GetTimestamp();
                watcher.Detach(tapper);
                double cancelMs = (stoppedAt - stopRequested) * 1000.0 / Stopwatch.Frequency;
                Check(gotFirstTap, "first tap is sent promptly at 5 taps/s");
                Check(stopped && watcher.Result != null && watcher.Result.Reason == StopReason.Cancelled, "long-interval session cancels", watcher.Result == null ? "no result" : watcher.Result.Reason.ToString());
                Check(cancelMs >= 0 && cancelMs < 150, "cancel is not delayed by the 200 ms tap interval", Number(cancelMs, "0.0") + " ms");
                Check(tapper.Taps <= 2, "no burst of extra taps after cancel", "taps=" + tapper.Taps);
            }
        }

        private static void BlockedInputTest()
        {
            FakeInput input = new FakeInput();
            input.Cursor = new Native.POINT(10, 10);
            input.BlockSends = true;
            input.ErrorCode = 5;
            using (Tapper tapper = new Tapper(input.ReadCursor, input.SendTap))
            {
                StopWatcher watcher = new StopWatcher();
                watcher.Attach(tapper);
                tapper.Start(new TapperConfig(30, 4, 0));
                bool stopped = watcher.Signal.Wait(2000);
                watcher.Detach(tapper);
                Check(stopped && watcher.Result != null, "blocked input ends the session");
                Check(watcher.Result != null && watcher.Result.Reason == StopReason.InputBlocked, "reason is InputBlocked", watcher.Result == null ? "no result" : watcher.Result.Reason.ToString());
                Check(watcher.Result != null && watcher.Result.ErrorCode == 5, "Win32 error code is preserved");
                Check(tapper.Taps == 0 && tapper.Phase == TapperPhase.Idle, "no taps are counted and phase returns to Idle");
                Check(input.Sends == 1, "blocked tap is attempted once", "sends=" + input.Sends);
            }
        }

        private static void CursorFailureTest()
        {
            FakeInput input = new FakeInput();
            input.FailCursors = true;
            using (Tapper tapper = new Tapper(input.ReadCursor, input.SendTap))
            {
                StopWatcher watcher = new StopWatcher();
                watcher.Attach(tapper);
                tapper.Start(new TapperConfig(30, 4, 0));
                bool stopped = watcher.Signal.Wait(2000);
                watcher.Detach(tapper);
                Check(stopped && watcher.Result != null && watcher.Result.Reason == StopReason.Error, "cursor failure ends in Error", watcher.Result == null ? "no result" : watcher.Result.Reason.ToString());
                Check(watcher.Result != null && watcher.Result.Detail.IndexOf("mouse", StringComparison.OrdinalIgnoreCase) >= 0, "error detail mentions the mouse");
                Check(input.Sends == 0 && tapper.Phase == TapperPhase.Idle, "no tap is sent when the cursor cannot be read");
            }
        }

        private static void SenderExceptionTest()
        {
            FakeInput input = new FakeInput();
            input.Cursor = new Native.POINT(10, 10);
            input.ThrowOnSend = true;
            using (Tapper tapper = new Tapper(input.ReadCursor, input.SendTap))
            {
                StopWatcher watcher = new StopWatcher();
                watcher.Attach(tapper);
                tapper.Start(new TapperConfig(30, 4, 0));
                bool stopped = watcher.Signal.Wait(2000);
                watcher.Detach(tapper);
                Check(stopped && watcher.Result != null && watcher.Result.Reason == StopReason.Error, "sender exception ends in Error", watcher.Result == null ? "no result" : watcher.Result.Reason.ToString());
                Check(watcher.Result != null && watcher.Result.Detail.IndexOf("simulated input failure", StringComparison.Ordinal) >= 0, "error detail includes the exception message");
                Check(tapper.Phase == TapperPhase.Idle, "phase returns to Idle after an exception");
            }
        }

        private static void ConfigValidationTest()
        {
            Check(ThrowsArgumentOutOfRange(delegate { new TapperConfig(0, 4, 3); }), "speed 0 is rejected");
            Check(ThrowsArgumentOutOfRange(delegate { new TapperConfig(30, 0, 3); }), "stop distance 0 is rejected");
            Check(ThrowsArgumentOutOfRange(delegate { new TapperConfig(30, 4, -1); }), "negative countdown is rejected");
            Check(ThrowsArgumentOutOfRange(delegate { new TapperConfig(30, 4, 3, 0); }), "virtual key 0 is rejected");

            TapperConfig config = new TapperConfig(30, 4, 3);
            Check(config.IntervalMs == 33 && config.HoldMs == 25 && config.StopDistancePx == 4 && config.CountdownMs == 3000 && config.VirtualKey == 0x45,
                "valid settings map to the expected timing, 25 ms hold and default E key",
                "interval=" + config.IntervalMs + " ms, hold=" + config.HoldMs + " ms, vk=0x" + config.VirtualKey.ToString("X2"));
            Check(new TapperConfig(20, 4, 3).HoldMs == 42, "slower tapping holds each key longer (42 ms at 20 taps/s)", "hold=" + new TapperConfig(20, 4, 3).HoldMs + " ms");
            Check(new TapperConfig(100, 4, 3).HoldMs == 2, "fast tapping keeps the hold short enough to leave a release gap", "hold=" + new TapperConfig(100, 4, 3).HoldMs + " ms");
        }

        private static bool ThrowsArgumentOutOfRange(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (ArgumentOutOfRangeException)
            {
                return true;
            }
        }

        private static void KeyCatalogTest()
        {
            BindableKey key;
            Check(KeyCatalog.TryTapKey(Keys.F, out key) && key.VirtualKey == 0x46 && key.Label == "F", "letter keys map to their virtual-key codes", key == null ? "null" : key.Label);
            Check(KeyCatalog.TryTapKey(Keys.D7, out key) && key.VirtualKey == 0x37 && key.Label == "7", "digit keys get short labels");
            Check(KeyCatalog.TryTapKey(Keys.Space, out key) && key.VirtualKey == 0x20 && key.Label == "SPACE", "Space maps to a readable label");
            Check(KeyCatalog.TryTapKey(Keys.F24, out key) && key.VirtualKey == 0x87 && key.Label == "F24", "all F1-F24 keys can be tapped");
            Check(KeyCatalog.TryTapKey(Keys.NumPad3, out key) && key.VirtualKey == 0x63 && key.Label == "NUM3", "numpad keys are supported");
            Check(KeyCatalog.TryTapKey(Keys.Left, out key) && key.VirtualKey == 0x25 && key.Label == "LEFT", "arrow keys are supported");
            Check(!KeyCatalog.TryTapKey(Keys.LShiftKey, out key), "modifier keys cannot be selected as the tap key");
            Check(!KeyCatalog.TryTapKey(Keys.Oem1, out key), "punctuation keys outside the supported set are rejected");
            Check(KeyCatalog.TryStopKey(Keys.F9, out key) && key.VirtualKey == 0x78 && key.Label == "F9", "F-key hotkeys can be selected");
            Check(!KeyCatalog.TryStopKey(Keys.F, out key), "letter keys are rejected as the global stop hotkey");
            Check(!KeyCatalog.TryStopKey(Keys.D1, out key), "non-function keys are rejected as the stop hotkey");
            Check(KeyCatalog.DefaultTapKey.Label == "E" && KeyCatalog.DefaultStopKey.Label == "F8", "defaults remain E and F8");
        }

        private static void CursorReadTest()
        {
            Native.POINT point;
            bool ok = Native.GetCursorPos(out point);
            Check(ok, "GetCursorPos succeeds", ok ? "cursor at " + point.X + "," + point.Y : "Win32 call failed");
        }
    }
}
