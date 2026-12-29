using System;
using System.Globalization;
using System.Windows.Forms;

namespace KeySpammer
{
    internal enum KeybindTarget
    {
        None = 0,
        TapKey = 1,
        StopKey = 2
    }

    /// <summary>A keyboard key that can be stored in the tapper configuration.</summary>
    internal sealed class BindableKey
    {
        public readonly Keys KeyCode;
        public readonly ushort VirtualKey;
        public readonly string Label;

        public BindableKey(Keys keyCode, ushort virtualKey, string label)
        {
            KeyCode = keyCode;
            VirtualKey = virtualKey;
            Label = label;
        }
    }

    /// <summary>
    /// Maps captured keys to virtual-key codes and short, keycap-friendly labels.
    /// The tap key supports common typing and game keys. The stop hotkey is deliberately
    /// limited to F1-F24 so changing it cannot swallow a normal typing key system-wide.
    /// </summary>
    internal static class KeyCatalog
    {
        public static readonly BindableKey DefaultTapKey = new BindableKey(Keys.E, 0x45, "E");
        public static readonly BindableKey DefaultStopKey = new BindableKey(Keys.F8, 0x77, "F8");

        public static bool TryTapKey(Keys keyData, out BindableKey key)
        {
            key = null;
            Keys code = keyData & Keys.KeyCode;
            int value = (int)code;

            if (value >= (int)Keys.A && value <= (int)Keys.Z)
            {
                key = Make(code, (ushort)value, ((char)('A' + value - (int)Keys.A)).ToString());
                return true;
            }
            if (value >= (int)Keys.D0 && value <= (int)Keys.D9)
            {
                key = Make(code, (ushort)value, ((char)('0' + value - (int)Keys.D0)).ToString());
                return true;
            }
            if (value >= (int)Keys.F1 && value <= (int)Keys.F24)
            {
                key = MakeFunctionKey(code, value);
                return true;
            }
            if (value >= (int)Keys.NumPad0 && value <= (int)Keys.NumPad9)
            {
                key = Make(code, (ushort)value, "NUM" + (value - (int)Keys.NumPad0).ToString(CultureInfo.InvariantCulture));
                return true;
            }

            switch (code)
            {
                case Keys.Space: key = Make(code, 0x20, "SPACE"); return true;
                case Keys.Enter: key = Make(code, 0x0D, "ENTER"); return true;
                case Keys.Tab: key = Make(code, 0x09, "TAB"); return true;
                case Keys.Back: key = Make(code, 0x08, "BACK"); return true;
                case Keys.Insert: key = Make(code, 0x2D, "INS"); return true;
                case Keys.Delete: key = Make(code, 0x2E, "DEL"); return true;
                case Keys.Home: key = Make(code, 0x24, "HOME"); return true;
                case Keys.End: key = Make(code, 0x23, "END"); return true;
                case Keys.PageUp: key = Make(code, 0x21, "PGUP"); return true;
                case Keys.PageDown: key = Make(code, 0x22, "PGDN"); return true;
                case Keys.Up: key = Make(code, 0x26, "UP"); return true;
                case Keys.Down: key = Make(code, 0x28, "DOWN"); return true;
                case Keys.Left: key = Make(code, 0x25, "LEFT"); return true;
                case Keys.Right: key = Make(code, 0x27, "RIGHT"); return true;
                case Keys.Multiply: key = Make(code, 0x6A, "NUM*"); return true;
                case Keys.Add: key = Make(code, 0x6B, "NUM+"); return true;
                case Keys.Subtract: key = Make(code, 0x6D, "NUM-"); return true;
                case Keys.Decimal: key = Make(code, 0x6E, "NUM."); return true;
                case Keys.Divide: key = Make(code, 0x6F, "NUM/"); return true;
                default: return false;
            }
        }

        public static bool TryStopKey(Keys keyData, out BindableKey key)
        {
            key = null;
            Keys code = keyData & Keys.KeyCode;
            int value = (int)code;
            if (value >= (int)Keys.F1 && value <= (int)Keys.F24)
            {
                key = MakeFunctionKey(code, value);
                return true;
            }
            return false;
        }

        private static BindableKey MakeFunctionKey(Keys code, int value)
        {
            int number = value - (int)Keys.F1 + 1;
            return Make(code, (ushort)value, "F" + number.ToString(CultureInfo.InvariantCulture));
        }

        private static BindableKey Make(Keys code, ushort virtualKey, string label)
        {
            return new BindableKey(code, virtualKey, label);
        }
    }
}
