using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KeySpammer
{
    internal static class Palette
    {
        public static readonly Color Background = Color.FromArgb(10, 15, 22);
        public static readonly Color Card = Color.FromArgb(19, 28, 40);
        public static readonly Color CardBorder = Color.FromArgb(36, 50, 68);
        public static readonly Color Divider = Color.FromArgb(35, 49, 67);
        public static readonly Color Inset = Color.FromArgb(13, 21, 31);

        public static readonly Color TextPrimary = Color.FromArgb(242, 247, 251);
        public static readonly Color TextSecondary = Color.FromArgb(159, 176, 196);
        public static readonly Color TextMuted = Color.FromArgb(106, 124, 146);
        public static readonly Color DisabledText = Color.FromArgb(86, 101, 122);

        public static readonly Color Accent = Color.FromArgb(96, 228, 187);
        public static readonly Color AccentHover = Color.FromArgb(124, 240, 204);
        public static readonly Color AccentPressed = Color.FromArgb(67, 198, 163);
        public static readonly Color AccentInk = Color.FromArgb(5, 27, 22);

        public static readonly Color Amber = Color.FromArgb(246, 196, 83);
        public static readonly Color Coral = Color.FromArgb(255, 122, 107);
        public static readonly Color CoralHover = Color.FromArgb(255, 147, 134);
        public static readonly Color CoralPressed = Color.FromArgb(228, 96, 81);
        public static readonly Color CoralInk = Color.FromArgb(40, 10, 7);

        public static readonly Color DisabledFill = Color.FromArgb(31, 43, 59);
        public static readonly Color KeyIdleInk = Color.FromArgb(19, 31, 46);
    }

    internal static class UiFonts
    {
        private const string Family = "Segoe UI";

        public static readonly Font AppTitle = Make(15.5f, FontStyle.Bold);
        public static readonly Font AppSubtitle = Make(8.5f, FontStyle.Regular);
        public static readonly Font Hotkey = Make(8.25f, FontStyle.Regular);
        public static readonly Font ChipCaption = Make(7.25f, FontStyle.Bold);
        public static readonly Font ChipValueLarge = Make(11.5f, FontStyle.Bold);
        public static readonly Font ChipValueMedium = Make(10f, FontStyle.Bold);
        public static readonly Font ChipValueSmall = Make(8.25f, FontStyle.Bold);
        public static readonly Font HeroTitle = Make(17f, FontStyle.Bold);
        public static readonly Font HeroSubtitle = Make(9f, FontStyle.Regular);
        public static readonly Font Footer = Make(8.25f, FontStyle.Regular);
        public static readonly Font Badge = Make(7.75f, FontStyle.Bold);
        public static readonly Font Button = Make(12f, FontStyle.Bold);
        public static readonly Font StatsCaption = Make(8f, FontStyle.Bold);
        public static readonly Font StatsValue = Make(15.25f, FontStyle.Bold);
        public static readonly Font StepperCaption = Make(7.5f, FontStyle.Bold);
        public static readonly Font StepperValue = Make(18f, FontStyle.Bold);
        public static readonly Font StepperUnit = Make(8.5f, FontStyle.Regular);
        public static readonly Font KeyLetter = Make(30f, FontStyle.Bold);
        public static readonly Font KeyLetter2 = Make(22f, FontStyle.Bold);
        public static readonly Font KeyLetter3 = Make(17f, FontStyle.Bold);
        public static readonly Font KeyLetter4 = Make(13f, FontStyle.Bold);
        public static readonly Font KeyLetter5 = Make(10.5f, FontStyle.Bold);
        public static readonly Font KeyLetter6 = Make(8.5f, FontStyle.Bold);
        public static readonly Font LogoLetter = Make(17f, FontStyle.Bold);
        public static readonly Font Body = Make(9f, FontStyle.Regular);
        public static readonly Font ToolTip = Make(8.5f, FontStyle.Regular);

        private static Font Make(float size, FontStyle style)
        {
            return new Font(Family, size, style, GraphicsUnit.Point);
        }
    }

    internal static class UiDraw
    {
        public static float Scale(Control control)
        {
            return control.DeviceDpi / 96f;
        }

        public static Color WithAlpha(Color color, int alpha)
        {
            if (alpha < 0) alpha = 0;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        public static GraphicsPath RoundRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = Math.Min(Math.Min(radius * 2f, rect.Width), rect.Height);
            if (diameter <= 0.01f)
            {
                path.AddRectangle(rect);
                return path;
            }

            path.AddArc(rect.X, rect.Y, diameter, diameter, 180f, 90f);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270f, 90f);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }
    }
}
