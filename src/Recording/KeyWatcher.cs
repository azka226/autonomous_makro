// Watches a few keys globally (works even when another app is active) using a low-level keyboard hook.
// Used by the step editor's debug mode: F11 step, F12 run, F7 breakpoint, F10 stop.
// A hook is needed because Windows reserves F12 for debuggers, so it can't be a normal hotkey.
// "Swallowed" keys don't reach the active app (so F11 doesn't also toggle full screen in a browser).
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

class KeyWatcher
{
    public Action<int> Pressed;           // called with the virtual-key code, on the hook thread (keep it short)

    HashSet<int> watched = new HashSet<int>();
    HashSet<int> swallowed = new HashSet<int>();
    HookProc proc;                        // kept in a field so the garbage collector can't remove it while hooked
    IntPtr hook;

    public void Watch(int vk, bool swallow)
    {
        watched.Add(vk);
        if (swallow) swallowed.Add(vk);
    }

    // Must be called on the UI thread.
    public void Start()
    {
        if (hook != IntPtr.Zero) return;
        proc = Hook;
        hook = SetWindowsHookEx(13, proc, GetModuleHandle(null), 0);   // WH_KEYBOARD_LL
        if (hook == IntPtr.Zero) throw new InvalidOperationException("Windows refused the keyboard hook (error " + Marshal.GetLastWin32Error() + ").");
    }

    public void Stop()
    {
        if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
        hook = IntPtr.Zero;
    }

    IntPtr Hook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            KBDLLHOOKSTRUCT h = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
            int vk = (int)h.vkCode;
            if (watched.Contains(vk) && h.dwExtraInfo != (IntPtr)InputTag.Magic)
            {
                int msg = wParam.ToInt32();
                bool down = msg == 0x0100 || msg == 0x0104;   // WM_KEYDOWN / WM_SYSKEYDOWN
                if (down && Pressed != null) Pressed(vk);
                if (swallowed.Contains(vk)) return (IntPtr)1;  // swallow both press and release
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)]
    struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint threadId);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
}
