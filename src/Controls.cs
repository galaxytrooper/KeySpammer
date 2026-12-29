using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace KeySpammer
{
    internal enum ButtonTone
    {
        Accent,
        Danger
    }

    internal sealed class LogoView : Control
    {
        public LogoView()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Palette.Background;
            TabStop = false;
            Size = new Size(40, 40);
            AccessibleName = "KeySpammer logo";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = UiDraw.Scale(this);

            RectangleF shadow = new RectangleF(3f * s, 5f * s, 33f * s, 33f * s);
            using (GraphicsPath path = UiDraw.RoundRect(shadow, 10f * s))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
            {
                g.FillPath(brush, path);
            }

            RectangleF key = new RectangleF(2f * s, 2f * s, 33f * s, 33f * s);
            using (GraphicsPath path = UiDraw.RoundRect(key, 10f * s))
            using (LinearGradientBrush brush = new LinearGradientBrush(key, Palette.AccentHover, Palette.AccentPressed, LinearGradientMode.Vertical))
            {
                g.FillPath(brush, path);
            }
            using (GraphicsPath path = UiDraw.RoundRect(key, 10f * s))
            using (Pen pen = new Pen(UiDraw.WithAlpha(Color.White, 105), s))
            {
                g.DrawPath(pen, path);
            }

            Rectangle letterRect = new Rectangle(0, (int)Math.Round(1f * s), Width, Height);
            TextRenderer.DrawText(
                g,
                "K",
                UiFonts.LogoLetter,
                letterRect,
                Palette.AccentInk,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding);
        }
    }

    internal class CardPanel : Panel
    {
        public int CornerRadius { get; set; }

        public CardPanel()
        {
            CornerRadius = 16;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Palette.Background;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = UiDraw.Scale(this);

            RectangleF rect = new RectangleF(0.5f * s, 0.5f * s, Width - 1f * s, Height - 1f * s);
            using (GraphicsPath path = UiDraw.RoundRect(rect, CornerRadius * s))
            using (SolidBrush fill = new SolidBrush(Palette.Card))
            using (Pen border = new Pen(Palette.CardBorder, s))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }
        }
    }

    internal sealed class SettingsCard : CardPanel
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = UiDraw.Scale(this);
            float padding = 12f * s;
            float inner = Width - padding * 2f;

            using (Pen pen = new Pen(Palette.Divider, s))
            {
                g.DrawLine(pen, padding + inner / 3f, 22f * s, padding + inner / 3f, Height - 22f * s);
                g.DrawLine(pen, padding + inner * 2f / 3f, 22f * s, padding + inner * 2f / 3f, Height - 22f * s);
            }
        }
    }

    internal sealed class StatusBadge : Control
    {
        private Color _tone;

        public StatusBadge()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Palette.Card;
            Font = UiFonts.Badge;
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
            SetStatus("READY", Palette.Accent);
        }

        public void SetStatus(string text, Color tone)
        {
            if (text == null) text = "";
            float s = UiDraw.Scale(this);
            Size measured = TextRenderer.MeasureText(
                text,
                Font,
                new Size(1000, 100),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int desiredWidth = (int)Math.Round(32f * s) + measured.Width;
            int desiredHeight = (int)Math.Round(25f * s);
            bool changed = !string.Equals(Text, text, StringComparison.Ordinal) ||
                           Width != desiredWidth ||
                           Height != desiredHeight ||
                           _tone.ToArgb() != tone.ToArgb();

            Text = text;
            _tone = tone;
            AccessibleName = text;
            Size = new Size(desiredWidth, desiredHeight);
            if (changed) Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = UiDraw.Scale(this);

            RectangleF pill = new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s);
            using (GraphicsPath path = UiDraw.RoundRect(pill, pill.Height / 2f))
            using (SolidBrush fill = new SolidBrush(UiDraw.WithAlpha(_tone, 28)))
            using (Pen border = new Pen(UiDraw.WithAlpha(_tone, 88), s))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            float dotSize = 6f * s;
            float dotX = 10f * s;
            float dotY = (Height - dotSize) / 2f;
            using (SolidBrush dot = new SolidBrush(_tone))
            {
                g.FillEllipse(dot, dotX, dotY, dotSize, dotSize);
            }

            Rectangle textRect = new Rectangle(
                (int)Math.Round(22f * s),
                0,
                Math.Max(1, Width - (int)Math.Round(30f * s)),
                Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                _tone,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding);
        }
    }

    internal sealed class KeyDisplay : Control
    {
        private TapperPhase _phase;
        private float _pulse;
        private string _keyLabel;

        public KeyDisplay()
        {
            _phase = TapperPhase.Idle;
            _keyLabel = "E";
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Palette.Card;
            TabStop = false;
            AccessibleRole = AccessibleRole.Graphic;
            Text = "Key to tap: E";
            AccessibleName = "Key to tap: E";
        }

        public string KeyLabel
        {
            get { return _keyLabel; }
        }

        public void SetKey(string label)
        {
            if (string.IsNullOrEmpty(label)) label = "?";
            if (_keyLabel == label) return;
            _keyLabel = label;
            Text = "Key to tap: " + label;
            AccessibleName = Text;
            Invalidate();
        }

        public void SetState(TapperPhase phase, float pulse)
        {
            if (pulse < 0f) pulse = 0f;
            if (pulse > 1f) pulse = 1f;
            if (_phase == phase && Math.Abs(_pulse - pulse) < 0.001f) return;
            _phase = phase;
            _pulse = pulse;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float s = UiDraw.Scale(this);

            float centerX = Width / 2f;
            float centerY = Height / 2f;
            float keySize = 78f * s;
            RectangleF keyRect = new RectangleF(
                centerX - keySize / 2f,
                centerY - keySize / 2f - 2f * s,
                keySize,
                keySize);

            Color ringColor;
            if (_phase == TapperPhase.Tapping) ringColor = Palette.Accent;
            else if (_phase == TapperPhase.Countdown) ringColor = Palette.Amber;
            else ringColor = Palette.CardBorder;

            DrawRing(g, centerX, centerY, 100f * s, 1.2f * s, UiDraw.WithAlpha(ringColor, _phase == TapperPhase.Idle ? 210 : 95));
            DrawRing(g, centerX, centerY, 114f * s, 1.0f * s, UiDraw.WithAlpha(ringColor, _phase == TapperPhase.Idle ? 130 : 38));

            if (_phase == TapperPhase.Tapping)
            {
                float rippleDiameter = (100f + 24f * _pulse) * s;
                DrawRing(
                    g,
                    centerX,
                    centerY,
                    rippleDiameter,
                    2f * s,
                    UiDraw.WithAlpha(Palette.Accent, (int)(130f * (1f - _pulse))));
            }
            else if (_phase == TapperPhase.Countdown)
            {
                DrawRing(g, centerX, centerY, 108f * s, 2f * s, UiDraw.WithAlpha(Palette.Amber, 65));
            }

            // Keycap shadow and lower lip.
            RectangleF shadowRect = new RectangleF(keyRect.X, keyRect.Y + 6f * s, keyRect.Width, keyRect.Height);
            using (GraphicsPath path = UiDraw.RoundRect(shadowRect, 21f * s))
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(105, 0, 0, 0)))
            {
                g.FillPath(shadow, path);
            }

            Color top;
            Color bottom;
            Color ink;
            if (_phase == TapperPhase.Tapping)
            {
                top = Palette.AccentHover;
                bottom = Palette.AccentPressed;
                ink = Palette.AccentInk;
            }
            else if (_phase == TapperPhase.Countdown)
            {
                top = Color.FromArgb(255, 216, 126);
                bottom = Color.FromArgb(225, 163, 38);
                ink = Color.FromArgb(46, 29, 0);
            }
            else
            {
                top = Color.FromArgb(240, 245, 251);
                bottom = Color.FromArgb(197, 211, 225);
                ink = Palette.KeyIdleInk;
            }

            using (GraphicsPath path = UiDraw.RoundRect(keyRect, 21f * s))
            using (LinearGradientBrush fill = new LinearGradientBrush(keyRect, top, bottom, LinearGradientMode.Vertical))
            {
                g.FillPath(fill, path);
            }

            RectangleF shineRect = new RectangleF(
                keyRect.X + 4f * s,
                keyRect.Y + 4f * s,
                keyRect.Width - 8f * s,
                25f * s);
            using (GraphicsPath path = UiDraw.RoundRect(shineRect, 16f * s))
            using (SolidBrush shine = new SolidBrush(Color.FromArgb(_phase == TapperPhase.Idle ? 120 : 55, 255, 255, 255)))
            {
                g.FillPath(shine, path);
            }

            using (GraphicsPath path = UiDraw.RoundRect(keyRect, 21f * s))
            using (Pen border = new Pen(UiDraw.WithAlpha(Color.White, 110), 1.2f * s))
            {
                g.DrawPath(border, path);
            }

            Rectangle letterRect = new Rectangle(
                (int)Math.Round(keyRect.X),
                (int)Math.Round(keyRect.Y - 1f * s),
                (int)Math.Round(keyRect.Width),
                (int)Math.Round(keyRect.Height));
            Font letterFont = UiFonts.KeyLetter;
            int length = _keyLabel.Length;
            if (length == 2) letterFont = UiFonts.KeyLetter2;
            else if (length == 3) letterFont = UiFonts.KeyLetter3;
            else if (length == 4) letterFont = UiFonts.KeyLetter4;
            else if (length == 5) letterFont = UiFonts.KeyLetter5;
            else if (length >= 6) letterFont = UiFonts.KeyLetter6;

            TextRenderer.DrawText(
                g,
                _keyLabel,
                letterFont,
                letterRect,
                ink,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding);
        }

        private static void DrawRing(Graphics g, float centerX, float centerY, float diameter, float thickness, Color color)
        {
            using (Pen pen = new Pen(color, thickness))
            {
                g.DrawEllipse(pen, centerX - diameter / 2f, centerY - diameter / 2f, diameter, diameter);
            }
        }
    }

    internal sealed class StatsView : Control
    {
        private string _taps;
        private string _elapsed;
        private string _rate;

        public StatsView()
        {
            _taps = "0";
            _elapsed = "0.0 s";
            _rate = "0.0 /s";
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Palette.Card;
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
            Text = "0 taps, 0.0 s elapsed, 0.0 /s";
            AccessibleName = "Statistics: 0 taps, 0.0 s elapsed, 0.0 /s";
        }

        public void SetStats(string taps, string elapsed, string rate)
        {
            if (_taps == taps && _elapsed == elapsed && _rate == rate) return;
            _taps = taps;
            _elapsed = elapsed;
            _rate = rate;
            Text = taps + " taps, " + elapsed + " elapsed, " + rate;
            AccessibleName = "Statistics: " + taps + " taps, " + elapsed + " elapsed, " + rate;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = UiDraw.Scale(this);

            using (Pen pen = new Pen(Palette.Divider, s))
            {
                g.DrawLine(pen, Width / 3f, 5f * s, Width / 3f, Height - 6f * s);
                g.DrawLine(pen, Width * 2f / 3f, 5f * s, Width * 2f / 3f, Height - 6f * s);
            }

            string[] captions = new string[] { "TAPS", "ELAPSED", "AVG RATE" };
            string[] values = new string[] { _taps, _elapsed, _rate };
            float columnWidth = Width / 3f;

            for (int i = 0; i < 3; i++)
            {
                Rectangle captionRect = new Rectangle(
                    (int)Math.Round(i * columnWidth),
                    (int)Math.Round(1f * s),
                    (int)Math.Round(columnWidth),
                    (int)Math.Round(18f * s));
                Rectangle valueRect = new Rectangle(
                    (int)Math.Round(i * columnWidth),
                    (int)Math.Round(20f * s),
                    (int)Math.Round(columnWidth),
                    (int)Math.Round(32f * s));

                TextRenderer.DrawText(
                    g,
                    captions[i],
                    UiFonts.StatsCaption,
                    captionRect,
                    Palette.TextMuted,
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPadding);
                TextRenderer.DrawText(
                    g,
                    values[i],
                    UiFonts.StatsValue,
                    valueRect,
                    Palette.TextPrimary,
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPadding);
            }
        }
    }

    internal sealed class SettingStepper : Control
    {
        private readonly string _caption;
        private readonly string _unit;
        private readonly int _minimum;
        private readonly int _maximum;
        private readonly int _step;
        private int _value;
        private int _hoverButton;
        private int _pressedButton;

        public event EventHandler ValueChanged;

        public SettingStepper(string caption, string unit, int minimum, int maximum, int step, int initialValue)
        {
            if (maximum < minimum) throw new ArgumentException("maximum must be at least minimum");

            _caption = caption;
            _unit = unit ?? "";
            _minimum = minimum;
            _maximum = maximum;
            _step = Math.Max(1, step);
            _value = Clamp(initialValue);
            _hoverButton = -1;
            _pressedButton = -1;

            SetStyle(
                ControlStyles.Selectable |
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Palette.Card;
            ForeColor = Palette.TextPrimary;
            TabStop = true;
            Size = new Size(140, 100);
            AccessibleRole = AccessibleRole.Slider;
            AccessibleDescription = "Use the minus and plus buttons, or the left and right arrow keys, to change this value.";
            UpdateAccessibleText();
        }

        public string Caption
        {
            get { return _caption; }
        }

        public string Unit
        {
            get { return _unit; }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int next = Clamp(value);
                if (next == _value) return;
                _value = next;
                UpdateAccessibleText();
                Invalidate();
                EventHandler handler = ValueChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        private int Clamp(int value)
        {
            if (value < _minimum) return _minimum;
            if (value > _maximum) return _maximum;
            return value;
        }

        private void UpdateAccessibleText()
        {
            string summary = _caption + ": " + _value.ToString(CultureInfo.InvariantCulture) + (_unit.Length > 0 ? " " + _unit : "");
            Text = summary;
            AccessibleName = summary;
        }

        private float S(float value)
        {
            return value * UiDraw.Scale(this);
        }

        private float ContentTop()
        {
            return Math.Max(S(3f), (Height - S(64f)) / 2f);
        }

        private RectangleF ButtonRect(int index)
        {
            float diameter = S(22f);
            float gap = S(6f);
            float top = ContentTop() - S(1f);
            float plusX = Width - S(2f) - diameter;
            float minusX = plusX - gap - diameter;
            return new RectangleF(index == 0 ? minusX : plusX, top, diameter, diameter);
        }

        private int HitButton(Point point)
        {
            for (int i = 0; i < 2; i++)
            {
                RectangleF rect = ButtonRect(i);
                rect.Inflate(S(3f), S(3f));
                if (rect.Contains(point.X, point.Y)) return i;
            }
            return -1;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down)
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled)
            {
                if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down)
                {
                    Value = _value - _step;
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up)
                {
                    Value = _value + _step;
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Home)
                {
                    Value = _minimum;
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.End)
                {
                    Value = _maximum;
                    e.Handled = true;
                }
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (Enabled && e.Button == MouseButtons.Left)
            {
                Focus();
                int hit = HitButton(e.Location);
                if (hit >= 0)
                {
                    _pressedButton = hit;
                    _hoverButton = hit;
                    Capture = true;
                    Invalidate();
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (Enabled)
            {
                int hit = HitButton(e.Location);
                if (hit != _hoverButton)
                {
                    _hoverButton = hit;
                    Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverButton != -1)
            {
                _hoverButton = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_pressedButton >= 0 && e.Button == MouseButtons.Left)
            {
                int pressed = _pressedButton;
                _pressedButton = -1;
                if (Capture) Capture = false;
                if (Enabled && HitButton(e.Location) == pressed)
                {
                    Value = _value + (pressed == 0 ? -_step : _step);
                }
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture && _pressedButton >= 0)
            {
                _pressedButton = -1;
                Invalidate();
            }
            base.OnMouseCaptureChanged(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (Enabled)
            {
                Value = _value + (e.Delta > 0 ? _step : -_step);
            }
            base.OnMouseWheel(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            _hoverButton = -1;
            _pressedButton = -1;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _hoverButton = -1;
            _pressedButton = -1;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = UiDraw.Scale(this);
            float top = ContentTop();

            Rectangle captionRect = new Rectangle(
                (int)Math.Round(S(3f)),
                (int)Math.Round(top),
                Math.Max(1, Width - (int)Math.Round(S(62f))),
                (int)Math.Round(S(18f)));
            TextRenderer.DrawText(
                g,
                _caption,
                UiFonts.StepperCaption,
                captionRect,
                Enabled ? Palette.TextMuted : Palette.DisabledText,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding);

            DrawStepButton(g, 0, s);
            DrawStepButton(g, 1, s);

            string valueText = _value.ToString(CultureInfo.InvariantCulture);
            Rectangle valueRect = new Rectangle(
                (int)Math.Round(S(2f)),
                (int)Math.Round(top + S(29f)),
                Math.Max(1, Width - (int)Math.Round(S(4f))),
                (int)Math.Round(S(38f)));
            Color valueColor = Enabled ? Palette.TextPrimary : Palette.DisabledText;
            TextRenderer.DrawText(
                g,
                valueText,
                UiFonts.StepperValue,
                valueRect,
                valueColor,
                TextFormatFlags.Left |
                TextFormatFlags.Top |
                TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding);

            if (_unit.Length > 0)
            {
                Size valueSize = TextRenderer.MeasureText(
                    g,
                    valueText,
                    UiFonts.StepperValue,
                    new Size(1000, 200),
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                Rectangle unitRect = new Rectangle(
                    (int)Math.Round(S(2f) + valueSize.Width + S(6f)),
                    (int)Math.Round(top + S(43f)),
                    Math.Max(1, Width - (int)Math.Round(S(2f) + valueSize.Width + S(6f))),
                    (int)Math.Round(S(18f)));
                TextRenderer.DrawText(
                    g,
                    _unit,
                    UiFonts.StepperUnit,
                    unitRect,
                    Enabled ? Palette.TextMuted : Palette.DisabledText,
                    TextFormatFlags.Left |
                    TextFormatFlags.Top |
                    TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPadding);
            }

            if (Focused && Enabled)
            {
                RectangleF focusRect = new RectangleF(0.5f * s, 0.5f * s, Width - s, Height - s);
                using (GraphicsPath path = UiDraw.RoundRect(focusRect, 11f * s))
                using (Pen pen = new Pen(UiDraw.WithAlpha(Palette.Accent, 120), 1.25f * s))
                {
                    g.DrawPath(pen, path);
                }
            }
        }

        private void DrawStepButton(Graphics g, int index, float s)
        {
            RectangleF rect = ButtonRect(index);
            bool enabled = Enabled;
            bool hover = enabled && _hoverButton == index;
            bool pressed = enabled && _pressedButton == index;

            Color fill;
            Color border;
            Color glyph;
            if (!enabled)
            {
                fill = UiDraw.WithAlpha(Palette.CardBorder, 75);
                border = UiDraw.WithAlpha(Palette.CardBorder, 100);
                glyph = Palette.DisabledText;
            }
            else if (pressed)
            {
                fill = Palette.Accent;
                border = Palette.Accent;
                glyph = Palette.AccentInk;
            }
            else if (hover)
            {
                fill = Color.FromArgb(31, 46, 65);
                border = Color.FromArgb(66, 93, 121);
                glyph = Palette.TextPrimary;
            }
            else
            {
                fill = Palette.Inset;
                border = Palette.Divider;
                glyph = Palette.TextSecondary;
            }

            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillEllipse(brush, rect);
            }
            RectangleF borderRect = RectangleF.Inflate(rect, -0.5f * s, -0.5f * s);
            using (Pen pen = new Pen(border, s))
            {
                g.DrawEllipse(pen, borderRect);
            }

            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f;
            float half = 4.5f * s;
            using (Pen pen = new Pen(glyph, 1.7f * s))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, cx - half, cy, cx + half, cy);
                if (index == 1)
                {
                    g.DrawLine(pen, cx, cy - half, cx, cy + half);
                }
            }
        }
    }

    internal sealed class KeybindChip : Button
    {
        private readonly KeybindTarget _target;
        private readonly string _caption;
        private string _valueText;
        private bool _capturing;
        private Color _captionColor;
        private bool _hover;
        private bool _pressed;

        public KeybindChip(KeybindTarget target, string caption)
        {
            _target = target;
            _caption = caption;
            _valueText = "";
            _captionColor = Palette.TextMuted;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Palette.Background;
        }

        public KeybindTarget Target
        {
            get { return _target; }
        }

        public string Caption
        {
            get { return _caption; }
        }

        public string ValueText
        {
            get { return _valueText; }
        }

        public bool Capturing
        {
            get { return _capturing; }
        }

        public void SetState(string valueText, bool capturing, Color captionColor, string accessibleText)
        {
            valueText = valueText ?? "";
            accessibleText = accessibleText ?? "";
            bool changed = _valueText != valueText ||
                           _capturing != capturing ||
                           _captionColor.ToArgb() != captionColor.ToArgb() ||
                           Text != accessibleText;
            _valueText = valueText;
            _capturing = capturing;
            _captionColor = captionColor;
            if (Text != accessibleText)
            {
                Text = accessibleText;
                AccessibleName = accessibleText;
            }
            if (changed) Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Palette.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = UiDraw.Scale(this);

            RectangleF rect = new RectangleF(s, s, Width - 2f * s, Height - 2f * s);
            Color fill;
            Color border;
            float borderWidth;
            if (!Enabled)
            {
                fill = Palette.DisabledFill;
                border = Palette.CardBorder;
                borderWidth = s;
            }
            else if (_capturing)
            {
                fill = UiDraw.WithAlpha(Palette.Amber, 24);
                border = Palette.Amber;
                borderWidth = 1.5f * s;
            }
            else if (_pressed)
            {
                fill = Color.FromArgb(25, 43, 57);
                border = Palette.Accent;
                borderWidth = s;
            }
            else if (_hover)
            {
                fill = Color.FromArgb(26, 39, 55);
                border = Color.FromArgb(66, 95, 122);
                borderWidth = s;
            }
            else
            {
                fill = Palette.Inset;
                border = Palette.CardBorder;
                borderWidth = s;
            }

            using (GraphicsPath path = UiDraw.RoundRect(rect, 11f * s))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, borderWidth))
            {
                g.FillPath(fillBrush, path);
                g.DrawPath(borderPen, path);
            }

            Color captionInk = !Enabled ? Palette.DisabledText : (_capturing ? Palette.Amber : _captionColor);
            Rectangle captionRect = new Rectangle(
                0,
                (int)Math.Round(3.5f * s),
                Width,
                (int)Math.Round(13f * s));
            TextRenderer.DrawText(
                g,
                _caption,
                UiFonts.ChipCaption,
                captionRect,
                captionInk,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding);

            string value = _capturing
                ? (_target == KeybindTarget.TapKey ? "PRESS A KEY" : "PRESS HOTKEY")
                : _valueText;
            Font valueFont = UiFonts.ChipValueSmall;
            if (!_capturing)
            {
                if (value.Length <= 2) valueFont = UiFonts.ChipValueLarge;
                else if (value.Length <= 5) valueFont = UiFonts.ChipValueMedium;
            }
            Color valueInk = !Enabled ? Palette.TextMuted : (_capturing ? Palette.Amber : Palette.TextPrimary);
            Rectangle valueRect = new Rectangle(
                (int)Math.Round(3f * s),
                (int)Math.Round(16.5f * s),
                Width - (int)Math.Round(6f * s),
                (int)Math.Round(20f * s));
            TextRenderer.DrawText(
                g,
                value,
                valueFont,
                valueRect,
                valueInk,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPadding);

            if (Focused && Enabled)
            {
                RectangleF focusRect = RectangleF.Inflate(rect, -3.5f * s, -3.5f * s);
                using (GraphicsPath path = UiDraw.RoundRect(focusRect, 8f * s))
                using (Pen focusPen = new Pen(UiDraw.WithAlpha(Palette.Accent, 135), 1.25f * s))
                {
                    g.DrawPath(focusPen, path);
                }
            }
        }
    }

    internal sealed class PillButton : Button
    {
        private bool _hover;
        private bool _pressed;
        private ButtonTone _tone;

        public PillButton()
        {
            _tone = ButtonTone.Accent;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Palette.Accent;
            ForeColor = Palette.AccentInk;
            Font = UiFonts.Button;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        public ButtonTone Tone
        {
            get { return _tone; }
            set
            {
                if (_tone == value) return;
                _tone = value;
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Palette.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = UiDraw.Scale(this);

            Color fill;
            Color ink;
            if (!Enabled)
            {
                fill = Palette.DisabledFill;
                ink = Palette.TextMuted;
            }
            else if (_tone == ButtonTone.Danger)
            {
                fill = _pressed ? Palette.CoralPressed : (_hover ? Palette.CoralHover : Palette.Coral);
                ink = Palette.CoralInk;
            }
            else
            {
                fill = _pressed ? Palette.AccentPressed : (_hover ? Palette.AccentHover : Palette.Accent);
                ink = Palette.AccentInk;
            }

            RectangleF rect = new RectangleF(s, s, Width - 2f * s, Height - 2f * s);
            using (GraphicsPath path = UiDraw.RoundRect(rect, 13f * s))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            {
                g.FillPath(fillBrush, path);
            }

            if (Focused && Enabled)
            {
                RectangleF focusRect = RectangleF.Inflate(rect, -4f * s, -4f * s);
                using (GraphicsPath path = UiDraw.RoundRect(focusRect, 9f * s))
                using (Pen focusPen = new Pen(UiDraw.WithAlpha(ink, 135), 1.5f * s))
                {
                    g.DrawPath(focusPen, path);
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                Rectangle.Round(rect),
                ink,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPadding);
        }
    }
}
