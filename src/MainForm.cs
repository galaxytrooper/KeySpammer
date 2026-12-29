using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace KeySpammer
{
    internal sealed class MainForm : Form
    {
        private const int HotkeyId = 0x4553;

        private readonly Tapper _tapper;
        private readonly IHotkeyService _hotkeys;
        private readonly Timer _uiTimer = new Timer();
        private readonly ToolTip _toolTip = new ToolTip();

        private LogoView _logo;
        private KeybindChip _tapChip;
        private KeybindChip _stopChip;
        private StatusBadge _badge;
        private KeyDisplay _keyDisplay;
        private Label _titleLabel;
        private Label _subtitleLabel;
        private StatsView _statsView;
        private SettingStepper _speed;
        private SettingStepper _distance;
        private SettingStepper _countdown;
        private PillButton _startButton;
        private PillButton _stopButton;

        private BindableKey _tapKey = KeyCatalog.DefaultTapKey;
        private BindableKey _stopKey = KeyCatalog.DefaultStopKey;
        private KeybindTarget _captureMode = KeybindTarget.None;
        private string _captureMessage = "";
        private bool _globalHotkey;
        private bool _stopPending;
        private bool _closing;
        private int _sessionId;
        private StopReason _lastReason = StopReason.None;
        private int _lastErrorCode;
        private string _lastDetail = "";

        public MainForm() : this(new Tapper())
        {
        }

        internal MainForm(Tapper tapper)
            : this(tapper, new NativeHotkeyService())
        {
        }

        internal MainForm(Tapper tapper, IHotkeyService hotkeys)
        {
            if (tapper == null) throw new ArgumentNullException("tapper");
            if (hotkeys == null) throw new ArgumentNullException("hotkeys");
            _tapper = tapper;
            _hotkeys = hotkeys;
            BuildUi();

            _startButton.Click += delegate { StartRequest(); };
            _stopButton.Click += delegate { StopRequest(); };
            _tapChip.Click += delegate { BeginCapture(KeybindTarget.TapKey); };
            _stopChip.Click += delegate { BeginCapture(KeybindTarget.StopKey); };

            _uiTimer.Interval = 33;
            _uiTimer.Tick += delegate { RefreshUi(); };
            _tapper.Stopped += OnTapperStopped;

            _toolTip.InitialDelay = 350;
            _toolTip.ReshowDelay = 100;
            _toolTip.AutoPopDelay = 8000;
            _toolTip.ShowAlways = true;
            _toolTip.SetToolTip(_startButton, "Start the countdown, then tap the chosen key.");
            _toolTip.SetToolTip(_stopButton, "Stop tapping immediately.");
            _toolTip.SetToolTip(_speed, "Tapping speed. Use the -/+ buttons or the arrow keys.");
            _toolTip.SetToolTip(_distance, "How far the pointer may drift before tapping stops. Use the -/+ buttons or the arrow keys.");
            _toolTip.SetToolTip(_countdown, "Seconds to get the pointer into place before tapping starts. Use the -/+ buttons or the arrow keys.");
            UpdateHotkeyTooltip();

            _uiTimer.Start();
            RefreshUi();
        }

        private void BuildUi()
        {
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Palette.Background;
            ForeColor = Palette.TextPrimary;
            Font = UiFonts.Body;
            ClientSize = new Size(512, 652);
            Text = "KeySpammer";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            KeyPreview = true;

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            _logo = new LogoView();
            _logo.Location = new Point(24, 19);
            _logo.Size = new Size(40, 40);

            Label appTitle = new Label();
            appTitle.Text = "KeySpammer";
            appTitle.AutoSize = false;
            appTitle.Location = new Point(72, 17);
            appTitle.Size = new Size(196, 27);
            appTitle.Font = UiFonts.AppTitle;
            appTitle.ForeColor = Palette.TextPrimary;
            appTitle.BackColor = Palette.Background;
            appTitle.UseMnemonic = false;
            appTitle.TextAlign = ContentAlignment.MiddleLeft;

            Label appSubtitle = new Label();
            appSubtitle.Text = "Hands-free auto key tapper";
            appSubtitle.AutoSize = false;
            appSubtitle.Location = new Point(72, 43);
            appSubtitle.Size = new Size(196, 18);
            appSubtitle.Font = UiFonts.AppSubtitle;
            appSubtitle.ForeColor = Palette.TextSecondary;
            appSubtitle.BackColor = Palette.Background;
            appSubtitle.UseMnemonic = false;
            appSubtitle.TextAlign = ContentAlignment.MiddleLeft;

            _tapChip = new KeybindChip(KeybindTarget.TapKey, "TAP KEY");
            _tapChip.Location = new Point(280, 15);
            _tapChip.Size = new Size(101, 40);
            _tapChip.TabIndex = 0;

            _stopChip = new KeybindChip(KeybindTarget.StopKey, "STOP KEY");
            _stopChip.Location = new Point(387, 15);
            _stopChip.Size = new Size(101, 40);
            _stopChip.TabIndex = 1;

            Controls.Add(_logo);
            Controls.Add(appTitle);
            Controls.Add(appSubtitle);
            Controls.Add(_tapChip);
            Controls.Add(_stopChip);

            // Hero status card.
            CardPanel hero = new CardPanel();
            hero.Location = new Point(24, 76);
            hero.Size = new Size(464, 292);
            hero.CornerRadius = 16;

            _badge = new StatusBadge();
            _badge.Location = new Point(18, 16);

            _keyDisplay = new KeyDisplay();
            _keyDisplay.Location = new Point(122, 4);
            _keyDisplay.Size = new Size(220, 126);

            _titleLabel = new Label();
            _titleLabel.Text = "Ready when you are";
            _titleLabel.AutoSize = false;
            _titleLabel.Location = new Point(18, 134);
            _titleLabel.Size = new Size(428, 34);
            _titleLabel.Font = UiFonts.HeroTitle;
            _titleLabel.ForeColor = Palette.TextPrimary;
            _titleLabel.BackColor = Palette.Card;
            _titleLabel.UseMnemonic = false;
            _titleLabel.TextAlign = ContentAlignment.MiddleCenter;

            _subtitleLabel = new Label();
            _subtitleLabel.Text = "";
            _subtitleLabel.AutoSize = false;
            _subtitleLabel.Location = new Point(22, 169);
            _subtitleLabel.Size = new Size(420, 36);
            _subtitleLabel.Font = UiFonts.HeroSubtitle;
            _subtitleLabel.ForeColor = Palette.TextSecondary;
            _subtitleLabel.BackColor = Palette.Card;
            _subtitleLabel.UseMnemonic = false;
            _subtitleLabel.TextAlign = ContentAlignment.MiddleCenter;

            Panel divider = new Panel();
            divider.Location = new Point(22, 209);
            divider.Size = new Size(420, 1);
            divider.BackColor = Palette.Divider;
            divider.TabStop = false;

            _statsView = new StatsView();
            _statsView.Location = new Point(10, 217);
            _statsView.Size = new Size(444, 64);
            _statsView.BackColor = Palette.Card;

            hero.Controls.Add(_badge);
            hero.Controls.Add(_keyDisplay);
            hero.Controls.Add(_titleLabel);
            hero.Controls.Add(_subtitleLabel);
            hero.Controls.Add(divider);
            hero.Controls.Add(_statsView);
            Controls.Add(hero);

            // Settings card.
            SettingsCard settings = new SettingsCard();
            settings.Location = new Point(24, 382);
            settings.Size = new Size(464, 130);
            settings.CornerRadius = 16;

            _speed = new SettingStepper("SPEED", "taps/s", 5, 100, 5, 30);
            _speed.Location = new Point(16, 12);
            _speed.Size = new Size(139, 106);
            _speed.TabIndex = 2;

            _distance = new SettingStepper("STOP DISTANCE", "px", 1, 50, 1, 4);
            _distance.Location = new Point(163, 12);
            _distance.Size = new Size(139, 106);
            _distance.TabIndex = 3;

            _countdown = new SettingStepper("COUNTDOWN", "sec", 0, 10, 1, 3);
            _countdown.Location = new Point(309, 12);
            _countdown.Size = new Size(139, 106);
            _countdown.TabIndex = 4;

            settings.Controls.Add(_speed);
            settings.Controls.Add(_distance);
            settings.Controls.Add(_countdown);
            Controls.Add(settings);

            _startButton = new PillButton();
            _startButton.Text = "Start tapping  \u00B7  F8";
            _startButton.Location = new Point(24, 526);
            _startButton.Size = new Size(318, 56);
            _startButton.Tone = ButtonTone.Accent;
            _startButton.TabIndex = 5;

            _stopButton = new PillButton();
            _stopButton.Text = "Stop  \u00B7  F8";
            _stopButton.Location = new Point(350, 526);
            _stopButton.Size = new Size(138, 56);
            _stopButton.Tone = ButtonTone.Danger;
            _stopButton.Enabled = false;
            _stopButton.TabIndex = 6;

            Controls.Add(_startButton);
            Controls.Add(_stopButton);

            Label footer = new Label();
            footer.Text = "Click the top-right chips to change the tapped key or stop hotkey.\nTapping stops when the pointer moves; the stop hotkey or Stop button ends it too.";
            footer.AutoSize = false;
            footer.Location = new Point(24, 592);
            footer.Size = new Size(464, 46);
            footer.Font = UiFonts.Footer;
            footer.ForeColor = Palette.TextMuted;
            footer.BackColor = Palette.Background;
            footer.UseMnemonic = false;
            footer.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(footer);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDarkTitleBar();
            _globalHotkey = false;
            if (_captureMode == KeybindTarget.None && IsHandleCreated)
            {
                _globalHotkey = _hotkeys.Register(Handle, HotkeyId, Native.MOD_NOREPEAT, _stopKey.VirtualKey);
            }
            UpdateHotkeyTooltip();
            RefreshUi();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            ReleaseHotkey();
            base.OnHandleDestroyed(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _startButton.Focus();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (_captureMode != KeybindTarget.None)
            {
                CancelCapture();
            }
        }

        private void ApplyDarkTitleBar()
        {
            try
            {
                int enabled = 1;
                int result = Native.DwmSetWindowAttribute(Handle, 20, ref enabled, sizeof(int));
                if (result != 0)
                {
                    Native.DwmSetWindowAttribute(Handle, 19, ref enabled, sizeof(int));
                }
            }
            catch
            {
            }
        }

        private void ReleaseHotkey()
        {
            if (!_globalHotkey) return;
            _globalHotkey = false;
            if (IsHandleCreated)
            {
                _hotkeys.Unregister(Handle, HotkeyId);
            }
        }

        private void RestoreHotkeyAfterCapture()
        {
            ReleaseHotkey();
            _globalHotkey = false;
            if (IsHandleCreated)
            {
                _globalHotkey = _hotkeys.Register(Handle, HotkeyId, Native.MOD_NOREPEAT, _stopKey.VirtualKey);
            }
            UpdateHotkeyTooltip();
        }

        private void UpdateHotkeyTooltip()
        {
            if (_tapChip == null || _stopChip == null) return;
            _toolTip.SetToolTip(_tapChip, "Key to tap: " + _tapKey.Label + ". Click to choose another key.");
            string scope = _globalHotkey
                ? "registered globally"
                : "unavailable - another app may already own it";
            _toolTip.SetToolTip(_stopChip, "Stop hotkey: " + _stopKey.Label + " (" + scope + "). Click to choose another F-key.");
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                ToggleByHotkey();
                return;
            }
            base.WndProc(ref m);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_captureMode != KeybindTarget.None)
            {
                return HandleCapturedKey(keyData);
            }
            if (!_globalHotkey && keyData == (Keys)_stopKey.VirtualKey)
            {
                ToggleByHotkey();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void BeginCapture(KeybindTarget target)
        {
            if (_closing || _stopPending || _tapper.Phase != TapperPhase.Idle) return;
            if (_captureMode == target)
            {
                CancelCapture();
                return;
            }
            if (_captureMode == KeybindTarget.None)
            {
                // Temporarily release F8 (or the chosen stop key) so every key press reaches
                // the capture handler instead of being consumed as a global hotkey.
                ReleaseHotkey();
            }
            _captureMode = target;
            _captureMessage = target == KeybindTarget.TapKey
                ? "Press a letter, number, F-key, arrow, numpad, or navigation key. Esc cancels."
                : "Press a single F1-F24 key. Esc cancels.";
            RefreshUi();
        }

        private void CancelCapture()
        {
            if (_captureMode == KeybindTarget.None) return;
            _captureMode = KeybindTarget.None;
            _captureMessage = "";
            RestoreHotkeyAfterCapture();
            RefreshUi();
        }

        private bool HandleCapturedKey(Keys keyData)
        {
            Keys code = keyData & Keys.KeyCode;
            if (code == Keys.Escape)
            {
                CancelCapture();
                return true;
            }

            if (_captureMode == KeybindTarget.TapKey)
            {
                BindableKey candidate;
                if (!KeyCatalog.TryTapKey(code, out candidate))
                {
                    _captureMessage = "Unsupported key. Use a letter, number, F-key, arrow, numpad, or navigation key.";
                    RefreshUi();
                    return true;
                }
                if (candidate.VirtualKey == _stopKey.VirtualKey)
                {
                    _captureMessage = candidate.Label + " is your stop hotkey. Choose another key, or change the stop hotkey first.";
                    RefreshUi();
                    return true;
                }

                _tapKey = candidate;
                _captureMode = KeybindTarget.None;
                _captureMessage = "";
                _lastReason = StopReason.None;
                _lastErrorCode = 0;
                _lastDetail = "";
                RestoreHotkeyAfterCapture();
                RefreshUi();
                return true;
            }

            if (_captureMode == KeybindTarget.StopKey)
            {
                BindableKey candidate;
                if (!KeyCatalog.TryStopKey(code, out candidate))
                {
                    _captureMessage = "The stop hotkey must be a single F1-F24 key. Esc cancels.";
                    RefreshUi();
                    return true;
                }
                if (candidate.VirtualKey == _tapKey.VirtualKey)
                {
                    _captureMessage = candidate.Label + " is your tapped key. Choose another F-key, or change the tapped key first.";
                    RefreshUi();
                    return true;
                }

                ReleaseHotkey();
                bool registered = IsHandleCreated && _hotkeys.Register(Handle, HotkeyId, Native.MOD_NOREPEAT, candidate.VirtualKey);
                if (!registered)
                {
                    _globalHotkey = false;
                    _captureMessage = candidate.Label + " is already taken by another app. Try another F-key, or press Esc.";
                    UpdateHotkeyTooltip();
                    RefreshUi();
                    return true;
                }

                _globalHotkey = true;
                _stopKey = candidate;
                _captureMode = KeybindTarget.None;
                _captureMessage = "";
                _lastReason = StopReason.None;
                _lastErrorCode = 0;
                _lastDetail = "";
                UpdateHotkeyTooltip();
                RefreshUi();
                return true;
            }

            return true;
        }

        private void ToggleByHotkey()
        {
            if (_closing || _captureMode != KeybindTarget.None) return;
            if (_tapper.Phase == TapperPhase.Idle) StartRequest();
            else StopRequest();
        }

        private void StartRequest()
        {
            if (_closing || _stopPending || _captureMode != KeybindTarget.None || _tapper.Phase != TapperPhase.Idle) return;

            try
            {
                TapperConfig config = new TapperConfig(_speed.Value, _distance.Value, _countdown.Value, _tapKey.VirtualKey);
                int session = _tapper.Start(config);
                if (session == 0)
                {
                    _lastReason = StopReason.Error;
                    _lastErrorCode = 0;
                    _lastDetail = "The tapping thread could not be started. Press Start to try again.";
                    RefreshUi();
                    return;
                }
                _sessionId = session;
                _lastReason = StopReason.None;
                _lastErrorCode = 0;
                _lastDetail = "";
            }
            catch (Exception ex)
            {
                _lastReason = StopReason.Error;
                _lastErrorCode = 0;
                _lastDetail = ex.Message;
            }

            RefreshUi();
        }

        private void StopRequest()
        {
            if (_closing || _stopPending || _captureMode != KeybindTarget.None) return;
            if (_tapper.Phase == TapperPhase.Idle) return;
            _stopPending = true;
            _tapper.Stop();
            RefreshUi();
        }

        private void OnTapperStopped(object sender, TapperStoppedEventArgs e)
        {
            if (_closing || IsDisposed) return;
            try
            {
                if (!IsHandleCreated) return;
                BeginInvoke((Action)delegate { CompleteSession(e); });
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void CompleteSession(TapperStoppedEventArgs e)
        {
            if (_closing || IsDisposed) return;
            if (e.SessionId != _sessionId) return;
            _stopPending = false;
            _lastReason = e.Reason;
            _lastErrorCode = e.ErrorCode;
            _lastDetail = e.Detail ?? "";
            RefreshUi();
        }

        private void RefreshUi()
        {
            if (_closing || IsDisposed) return;

            TapperPhase phase = _tapper.Phase;
            bool running = phase != TapperPhase.Idle;
            bool capturing = _captureMode != KeybindTarget.None;
            bool canStart = !running && !_stopPending && !capturing;
            bool canStop = running && !_stopPending && !capturing;
            bool canEditKeys = !running && !_stopPending;

            if (_startButton.Enabled != canStart) _startButton.Enabled = canStart;
            if (_stopButton.Enabled != canStop) _stopButton.Enabled = canStop;
            if (_tapChip.Enabled != canEditKeys)
            {
                _tapChip.Enabled = canEditKeys;
                _stopChip.Enabled = canEditKeys;
            }
            if (_speed.Enabled != canStart)
            {
                _speed.Enabled = canStart;
                _distance.Enabled = canStart;
                _countdown.Enabled = canStart;
            }

            long taps = _tapper.Taps;
            TimeSpan elapsed = _tapper.Elapsed;
            _statsView.SetStats(
                taps.ToString("N0", CultureInfo.InvariantCulture),
                FormatElapsed(elapsed),
                FormatRate(_tapper.TapsPerSecond));
            UpdateKeybindPresentation();

            if (_stopPending)
            {
                SetStatusText(TapperPhase.Idle, "STOPPING", Palette.Amber, "Stopping...", "Releasing the key.", 0f);
            }
            else if (capturing)
            {
                string title = _captureMode == KeybindTarget.TapKey ? "Press the key to tap" : "Press the stop hotkey";
                string subtitle = !string.IsNullOrEmpty(_captureMessage)
                    ? _captureMessage
                    : "Esc cancels.";
                SetStatusText(TapperPhase.Idle, "KEYBIND", Palette.Amber, title, subtitle, 0f);
            }
            else if (phase == TapperPhase.Countdown)
            {
                double remaining = Math.Max(0.0, _tapper.CountdownRemainingSeconds);
                string title = string.Format(CultureInfo.InvariantCulture, "Starting in {0:0.0}s", remaining);
                SetStatusText(
                    phase,
                    "COUNTDOWN",
                    Palette.Amber,
                    title,
                    "Place the pointer, then hold it still. Its position locks when the countdown ends.",
                    0f);
            }
            else if (phase == TapperPhase.Tapping)
            {
                float pulse = (float)((elapsed.TotalSeconds % 0.85) / 0.85);
                SetStatusText(
                    phase,
                    "TAPPING",
                    Palette.Accent,
                    "Tapping " + _tapKey.Label,
                    _globalHotkey
                        ? "Move the mouse to stop. " + _stopKey.Label + " works too."
                        : "Move the mouse to stop. Afterward, pick a free stop hotkey.",
                    pulse);
            }
            else
            {
                string badge = "READY";
                Color tone = Palette.Accent;
                string title = "Ready when you are";
                string subtitle = _globalHotkey
                    ? "Press Start or " + _stopKey.Label + ", then let the countdown finish."
                    : _stopKey.Label + " isn't available globally. Click STOP KEY to choose a free F-key, or use Start and stop by moving the mouse.";

                switch (_lastReason)
                {
                    case StopReason.MouseMoved:
                        badge = "STOPPED";
                        tone = Palette.Accent;
                        title = "Stopped: mouse moved";
                        subtitle = _globalHotkey
                            ? "Tapping ended automatically. Press Start or " + _stopKey.Label + " for another run."
                            : "Tapping ended automatically. Press Start for another run.";
                        break;
                    case StopReason.Cancelled:
                        badge = "READY";
                        tone = Palette.TextSecondary;
                        title = "Stopped";
                        subtitle = _globalHotkey
                            ? "No more taps are being sent. Press Start or " + _stopKey.Label + " for another run."
                            : "No more taps are being sent. Press Start for another run.";
                        break;
                    case StopReason.InputBlocked:
                        badge = "BLOCKED";
                        tone = Palette.Coral;
                        title = "Windows blocked the key press";
                        subtitle = DescribeBlocked(_lastErrorCode);
                        break;
                    case StopReason.Error:
                        badge = "ERROR";
                        tone = Palette.Coral;
                        title = "Could not tap the key";
                        subtitle = DescribeError();
                        break;
                }

                SetStatusText(TapperPhase.Idle, badge, tone, title, subtitle, 0f);
            }
        }

        private void UpdateKeybindPresentation()
        {
            string startText = "Start tapping  \u00B7  " + _stopKey.Label;
            if (_startButton.Text != startText) _startButton.Text = startText;
            string stopText = "Stop  \u00B7  " + _stopKey.Label;
            if (_stopButton.Text != stopText) _stopButton.Text = stopText;

            bool tapCapturing = _captureMode == KeybindTarget.TapKey;
            bool stopCapturing = _captureMode == KeybindTarget.StopKey;
            string tapAccessible = tapCapturing
                ? "Tap key: waiting for a key press. Press Escape to cancel."
                : "Tap key: " + _tapKey.Label + ". Click to change.";
            string stopAccessible = stopCapturing
                ? "Stop hotkey: waiting for an F-key press. Press Escape to cancel."
                : "Stop hotkey: " + _stopKey.Label + ". Click to change.";

            _tapChip.SetState(_tapKey.Label, tapCapturing, Palette.TextMuted, tapAccessible);
            _stopChip.SetState(_stopKey.Label, stopCapturing, _globalHotkey ? Palette.TextMuted : Palette.Amber, stopAccessible);
            _keyDisplay.SetKey(_tapKey.Label);
        }

        private void SetStatusText(TapperPhase keyPhase, string badge, Color tone, string title, string subtitle, float pulse)
        {
            _badge.SetStatus(badge, tone);
            if (_titleLabel.Text != title) _titleLabel.Text = title;
            if (_subtitleLabel.Text != subtitle) _subtitleLabel.Text = subtitle;
            _keyDisplay.SetState(keyPhase, pulse);
        }

        private string DescribeBlocked(int code)
        {
            if (code == 5)
            {
                return "The target is probably running as administrator. Run KeySpammer as administrator too, or target a non-elevated window.";
            }
            if (code <= 0)
            {
                return "Windows refused the simulated key press. Try again, or run KeySpammer as administrator.";
            }
            return "Windows refused the key press (error " + code.ToString(CultureInfo.InvariantCulture) + "). Try again or run KeySpammer as administrator.";
        }

        private string DescribeError()
        {
            string detail = (_lastDetail ?? "").Trim();
            if (detail.Length == 0)
            {
                return "The input thread could not be started. Press Start to try again.";
            }
            if (detail.Length > 125)
            {
                detail = detail.Substring(0, 122) + "...";
            }
            return detail;
        }

        private static string FormatElapsed(TimeSpan elapsed)
        {
            double seconds = Math.Max(0.0, elapsed.TotalSeconds);
            if (seconds < 60.0)
            {
                return seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s";
            }
            int minutes = (int)(seconds / 60.0);
            double remainder = seconds - minutes * 60.0;
            return minutes.ToString(CultureInfo.InvariantCulture) + ":" + remainder.ToString("00.0", CultureInfo.InvariantCulture);
        }

        private static string FormatRate(double rate)
        {
            if (rate <= 0.0) return "0.0 /s";
            return rate.ToString("0.0", CultureInfo.InvariantCulture) + " /s";
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _closing = true;
            _captureMode = KeybindTarget.None;
            _uiTimer.Stop();
            _tapper.Stop();
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            ReleaseHotkey();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _closing = true;
                _uiTimer.Stop();
                _tapper.Stop();
                _tapper.Dispose();
                _uiTimer.Dispose();
                _toolTip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
