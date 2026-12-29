using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace KeySpammer
{
    internal enum TapperPhase
    {
        Idle = 0,
        Countdown = 1,
        Tapping = 2
    }

    internal enum StopReason
    {
        None = 0,
        Cancelled = 1,
        MouseMoved = 2,
        InputBlocked = 3,
        Error = 4
    }

    internal sealed class TapperConfig
    {
        public readonly int IntervalMs;
        public readonly int StopDistancePx;
        public readonly int CountdownMs;
        public readonly int HoldMs;
        public readonly ushort VirtualKey;

        public TapperConfig(int tapsPerSecond, int stopDistancePx, int countdownSeconds, ushort virtualKey = 0x45)
        {
            if (tapsPerSecond < 1 || tapsPerSecond > 500)
                throw new ArgumentOutOfRangeException("tapsPerSecond");
            if (stopDistancePx < 1 || stopDistancePx > 1000)
                throw new ArgumentOutOfRangeException("stopDistancePx");
            if (countdownSeconds < 0 || countdownSeconds > 60)
                throw new ArgumentOutOfRangeException("countdownSeconds");
            if (virtualKey < 1 || virtualKey > 254)
                throw new ArgumentOutOfRangeException("virtualKey");

            IntervalMs = Math.Max(1, (int)Math.Round(1000.0 / tapsPerSecond));
            StopDistancePx = stopDistancePx;
            CountdownMs = countdownSeconds * 1000;
            // Hold the key down for most of the tap interval (leaving an 8 ms release gap,
            // capped at 50 ms). Slower speeds therefore produce longer, more game-friendly presses.
            HoldMs = Math.Min(50, Math.Max(1, IntervalMs - 8));
            VirtualKey = virtualKey;
        }
    }

    internal sealed class TapperStoppedEventArgs : EventArgs
    {
        public readonly int SessionId;
        public readonly StopReason Reason;
        public readonly int ErrorCode;
        public readonly string Detail;

        public TapperStoppedEventArgs(int sessionId, StopReason reason, int errorCode, string detail)
        {
            SessionId = sessionId;
            Reason = reason;
            ErrorCode = errorCode;
            Detail = detail ?? "";
        }
    }

    /// <summary>
    /// Owns the background countdown/tapping loop. One session runs at a time.
    /// The mouse position is sampled before every E press so no extra taps are sent after it moves.
    /// </summary>
    internal sealed class Tapper : IDisposable
    {
        private readonly Native.CursorReader _readCursor;
        private readonly Native.KeyTapSender _sendTap;
        private readonly object _gate = new object();

        private Thread _thread;
        private CancellationTokenSource _cancel;
        private int _phase;
        private int _nextSessionId;
        private int _lastErrorCode;
        private string _lastDetail;
        private long _taps;
        private long _countdownEnd;
        private long _tapStart;
        private long _tapEnd;
        private bool _disposed;

        public event EventHandler<TapperStoppedEventArgs> Stopped;

        public Tapper() : this(Native.GetCursorPos, Native.TrySendVirtualKey)
        {
        }

        internal Tapper(Native.CursorReader readCursor, Native.KeyTapSender sendTap)
        {
            if (readCursor == null) throw new ArgumentNullException("readCursor");
            if (sendTap == null) throw new ArgumentNullException("sendTap");
            _readCursor = readCursor;
            _sendTap = sendTap;
            _phase = (int)TapperPhase.Idle;
        }

        public TapperPhase Phase
        {
            get { return (TapperPhase)Thread.VolatileRead(ref _phase); }
        }

        public long Taps
        {
            get { return Interlocked.Read(ref _taps); }
        }

        public double TapsPerSecond
        {
            get
            {
                TimeSpan elapsed = Elapsed;
                if (elapsed.TotalSeconds <= 0.15) return 0.0;
                return Taps / elapsed.TotalSeconds;
            }
        }

        /// <summary>Elapsed tapping time. It freezes once a session ends.</summary>
        public TimeSpan Elapsed
        {
            get
            {
                long start = Interlocked.Read(ref _tapStart);
                long end = Interlocked.Read(ref _tapEnd);
                if (start == 0) return TimeSpan.Zero;
                long finish = end != 0 ? end : Stopwatch.GetTimestamp();
                if (finish < start) finish = start;
                return TimeSpan.FromSeconds((finish - start) / (double)Stopwatch.Frequency);
            }
        }

        public double CountdownRemainingSeconds
        {
            get
            {
                if (Phase != TapperPhase.Countdown) return 0.0;
                long end = Interlocked.Read(ref _countdownEnd);
                if (end == 0) return 0.0;
                long remaining = end - Stopwatch.GetTimestamp();
                if (remaining <= 0) return 0.0;
                return remaining / (double)Stopwatch.Frequency;
            }
        }

        /// <summary>Starts a countdown and then tapping. Returns the new session id, or 0 if one is already running.</summary>
        public int Start(TapperConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");

            lock (_gate)
            {
                if (_disposed || _thread != null) return 0;

                int sessionId = ++_nextSessionId;
                CancellationTokenSource cancel = new CancellationTokenSource();
                _cancel = cancel;
                Interlocked.Exchange(ref _taps, 0);
                Interlocked.Exchange(ref _tapStart, 0);
                Interlocked.Exchange(ref _tapEnd, 0);
                Interlocked.Exchange(ref _countdownEnd, Stopwatch.GetTimestamp() + MsToTimestamp(config.CountdownMs));
                Thread.VolatileWrite(ref _phase, (int)TapperPhase.Countdown);

                Thread thread = new Thread(delegate() { Run(sessionId, config, cancel.Token); });
                thread.IsBackground = true;
                thread.Name = "KeySpammer input thread";
                _thread = thread;

                try
                {
                    thread.Start();
                }
                catch
                {
                    _thread = null;
                    _cancel = null;
                    Interlocked.Exchange(ref _countdownEnd, 0);
                    Thread.VolatileWrite(ref _phase, (int)TapperPhase.Idle);
                    cancel.Dispose();
                    return 0;
                }

                return sessionId;
            }
        }

        /// <summary>Asks the current session to stop. It is safe to call when idle.</summary>
        public void Stop()
        {
            lock (_gate)
            {
                if (_thread == null || _cancel == null) return;
                try
                {
                    _cancel.Cancel();
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }

        private void Run(int sessionId, TapperConfig config, CancellationToken token)
        {
            StopReason reason = StopReason.None;
            int errorCode = 0;
            string detail = "";

            Native.TimeBeginPeriod(1);
            try
            {
                long countdownEnd = Interlocked.Read(ref _countdownEnd);
                while (true)
                {
                    if (token.IsCancellationRequested)
                    {
                        reason = StopReason.Cancelled;
                        return;
                    }

                    long now = Stopwatch.GetTimestamp();
                    if (now >= countdownEnd) break;

                    double remainingMs = (countdownEnd - now) * 1000.0 / Stopwatch.Frequency;
                    if (remainingMs > 3.0)
                    {
                        int sleep = (int)Math.Min(5.0, remainingMs - 2.0);
                        if (sleep > 0) Thread.Sleep(sleep);
                    }
                    else
                    {
                        Thread.SpinWait(30);
                    }
                }

                Native.POINT origin;
                if (!_readCursor(out origin))
                {
                    reason = StopReason.Error;
                    detail = "Windows did not report the mouse position.";
                    return;
                }

                Interlocked.Exchange(ref _tapStart, Stopwatch.GetTimestamp());
                Interlocked.Exchange(ref _countdownEnd, 0);

                if (token.IsCancellationRequested)
                {
                    Interlocked.Exchange(ref _tapEnd, Stopwatch.GetTimestamp());
                    reason = StopReason.Cancelled;
                    return;
                }

                Thread.VolatileWrite(ref _phase, (int)TapperPhase.Tapping);

                double intervalTicks = Math.Max(1.0, config.IntervalMs * (Stopwatch.Frequency / 1000.0));
                long thresholdSquared = (long)config.StopDistancePx * config.StopDistancePx;
                long nextTapAt = Stopwatch.GetTimestamp();

                while (true)
                {
                    if (token.IsCancellationRequested)
                    {
                        reason = StopReason.Cancelled;
                        return;
                    }

                    Native.POINT cursor;
                    if (!_readCursor(out cursor))
                    {
                        reason = StopReason.Error;
                        detail = "Windows stopped reporting the mouse position.";
                        return;
                    }

                    long dx = (long)cursor.X - origin.X;
                    long dy = (long)cursor.Y - origin.Y;
                    if (dx * dx + dy * dy > thresholdSquared)
                    {
                        reason = StopReason.MouseMoved;
                        return;
                    }

                    if (!_sendTap(config.VirtualKey, config.HoldMs, out errorCode))
                    {
                        reason = StopReason.InputBlocked;
                        return;
                    }

                    Interlocked.Increment(ref _taps);

                    nextTapAt += (long)intervalTicks;
                    long afterTap = Stopwatch.GetTimestamp();
                    if (nextTapAt < afterTap) nextTapAt = afterTap + (long)intervalTicks;

                    // Wait in short slices so cancellation and mouse movement stay responsive at any speed.
                    while (true)
                    {
                        if (token.IsCancellationRequested)
                        {
                            reason = StopReason.Cancelled;
                            return;
                        }

                        long now = Stopwatch.GetTimestamp();
                        double remainingMs = (nextTapAt - now) * 1000.0 / Stopwatch.Frequency;
                        if (remainingMs <= 0.0) break;

                        if (remainingMs > 2.5)
                        {
                            int sleep = (int)Math.Min(4.0, remainingMs - 1.0);
                            if (sleep > 0) Thread.Sleep(sleep);
                            else Thread.SpinWait(30);
                        }
                        else
                        {
                            Thread.SpinWait(40);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                reason = StopReason.Error;
                detail = "The input thread stopped unexpectedly: " + ex.Message;
            }
            finally
            {
                Native.TimeEndPeriod(1);
                Finish(sessionId, reason, errorCode, detail);
            }
        }

        private void Finish(int sessionId, StopReason reason, int errorCode, string detail)
        {
            TapperStoppedEventArgs args;
            EventHandler<TapperStoppedEventArgs> handler;

            lock (_gate)
            {
                long start = Interlocked.Read(ref _tapStart);
                long end = Interlocked.Read(ref _tapEnd);
                if (start != 0 && end == 0)
                {
                    Interlocked.Exchange(ref _tapEnd, Stopwatch.GetTimestamp());
                }
                Interlocked.Exchange(ref _countdownEnd, 0);
                _lastErrorCode = errorCode;
                _lastDetail = detail ?? "";
                _thread = null;
                if (_cancel != null)
                {
                    try { _cancel.Dispose(); } catch { }
                    _cancel = null;
                }
                Thread.VolatileWrite(ref _phase, (int)TapperPhase.Idle);

                args = new TapperStoppedEventArgs(sessionId, reason, errorCode, detail);
                handler = Stopped;
            }

            if (handler != null)
            {
                try
                {
                    handler(this, args);
                }
                catch
                {
                    // A UI callback must never take down the input thread.
                }
            }
        }

        private static long MsToTimestamp(double milliseconds)
        {
            return (long)Math.Round(milliseconds * (Stopwatch.Frequency / 1000.0));
        }

        public void Dispose()
        {
            Thread thread;
            lock (_gate)
            {
                if (_disposed) return;
                _disposed = true;
                if (_cancel != null)
                {
                    try { _cancel.Cancel(); } catch (ObjectDisposedException) { }
                }
                thread = _thread;
            }

            if (thread != null && thread != Thread.CurrentThread)
            {
                try { thread.Join(1000); } catch { }
            }
        }
    }
}
