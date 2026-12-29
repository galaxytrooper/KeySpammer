using System;

namespace KeySpammer
{
    /// <summary>Small seam around RegisterHotKey so the UI can be exercised without claiming real global keys.</summary>
    internal interface IHotkeyService
    {
        bool Register(IntPtr windowHandle, int id, uint modifiers, uint virtualKey);
        void Unregister(IntPtr windowHandle, int id);
    }

    internal sealed class NativeHotkeyService : IHotkeyService
    {
        public bool Register(IntPtr windowHandle, int id, uint modifiers, uint virtualKey)
        {
            return Native.RegisterHotKey(windowHandle, id, modifiers, virtualKey);
        }

        public void Unregister(IntPtr windowHandle, int id)
        {
            Native.UnregisterHotKey(windowHandle, id);
        }
    }
}
