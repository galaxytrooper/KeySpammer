using System;
using System.Runtime.InteropServices;

namespace ESpammer
{
    /// <summary>Thin wrappers around the Win32 calls used by the tapper and the window.</summary>
    internal static class Native
    {
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_NOREPEAT = 0x4000;
        public const uint VK_F8 = 0x77;

        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_SCANCODE = 0x0008;
        private const uint MAPVK_VK_TO_VSC = 0;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;

            public POINT(int x, int y)
            {
                X = x;
                Y = y;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct INPUTUNION
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;

            [FieldOffset(0)]
            public KEYBDINPUT ki;

            [FieldOffset(0)]
            public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public INPUTUNION u;
        }

        public delegate bool CursorReader(out POINT point);
        public delegate bool KeyTapSender(ushort virtualKey, out int errorCode);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
        public static extern uint TimeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
        public static extern uint TimeEndPeriod(uint uPeriod);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);

        public static bool SetCursorPosition(int x, int y)
        {
            return SetCursorPosNative(x, y);
        }

        [DllImport("user32.dll", EntryPoint = "SetCursorPos", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetCursorPosNative(int x, int y);

        /// <summary>
        /// Sends one complete key tap (down, then up) using scan-code input so it works in most apps and games.
        /// Returns false and the Win32 error when Windows refuses the input.
        /// </summary>
        public static bool TrySendVirtualKey(ushort virtualKey, out int errorCode)
        {
            errorCode = 0;

            if (virtualKey == 0)
            {
                errorCode = 87; // ERROR_INVALID_PARAMETER
                return false;
            }

            uint scan = MapVirtualKey(virtualKey, MAPVK_VK_TO_VSC);
            if (scan == 0)
            {
                errorCode = 87;
                return false;
            }

            bool extended = IsExtendedKey(virtualKey);
            INPUT down = CreateKeyInput((ushort)scan, extended, false);
            INPUT up = CreateKeyInput((ushort)scan, extended, true);
            INPUT[] inputs = new INPUT[] { down, up };

            uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
            if (sent == inputs.Length)
            {
                return true;
            }

            errorCode = Marshal.GetLastWin32Error();
            if (sent == 1)
            {
                // Never leave the key held down if only the key-down half made it through.
                INPUT[] release = new INPUT[] { up };
                SendInput(1, release, Marshal.SizeOf(typeof(INPUT)));
            }

            if (errorCode == 0)
            {
                errorCode = -1;
            }
            return false;
        }

        private static bool IsExtendedKey(ushort virtualKey)
        {
            switch (virtualKey)
            {
                case 0x21: // Page Up
                case 0x22: // Page Down
                case 0x23: // End
                case 0x24: // Home
                case 0x25: // Left
                case 0x26: // Up
                case 0x27: // Right
                case 0x28: // Down
                case 0x2D: // Insert
                case 0x2E: // Delete
                case 0x6F: // Numpad Divide
                    return true;
                default:
                    return false;
            }
        }

        private static INPUT CreateKeyInput(ushort scan, bool extended, bool keyUp)
        {
            INPUT input = new INPUT();
            input.type = INPUT_KEYBOARD;
            input.u.ki.wVk = 0;
            input.u.ki.wScan = scan;
            input.u.ki.dwFlags = KEYEVENTF_SCANCODE |
                                 (extended ? KEYEVENTF_EXTENDEDKEY : 0) |
                                 (keyUp ? KEYEVENTF_KEYUP : 0);
            input.u.ki.time = 0;
            input.u.ki.dwExtraInfo = IntPtr.Zero;
            return input;
        }
    }
}
