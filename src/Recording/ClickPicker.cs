// "Pick" in the step editor: waits for ONE mouse click anywhere on screen and reports where it was.
// That click is swallowed (the app under the mouse never sees it). Right-click cancels.
using System;
using System.Runtime.InteropServices;

class ClickPicker
{
    public Action<int, int> Picked;   // called with the screen position of the left click
    public Action Cancelled;          // called on right click

    HookProc proc;                    // kept in a field so the garbage collector can't remove it while hooked
    IntPtr hook;
    bool swallowUp;                   // a press was swallowed; waiting for its release
    int upMsg, px, py;
    bool pickedLeft;

    public bool Active { get { return hook != IntPtr.Zero; } }

    // Must be called on the UI thread.
    public void Start()
    {
        if (Active) return;
        swallowUp = false;
        proc = Hook;
        hook = SetWindowsHookEx(14, proc, GetModuleHandle(null), 0);   // WH_MOUSE_LL
        if (hook == IntPtr.Zero) throw new InvalidOperationException("Windows refused the mouse hook (error " + Marshal.GetLastWin32Error() + ").");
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
            int msg = wParam.ToInt32();
            MSLLHOOKSTRUCT h = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
            if (!swallowUp && (msg == 0x0201 || msg == 0x0204))   // first left or right press
            {
                swallowUp = true;
                upMsg = msg + 1;                                  // 0x0202 / 0x0205 = the matching release
                pickedLeft = msg == 0x0201;
                px = h.x; py = h.y;
                return (IntPtr)1;                                 // swallow the press
            }
            if (swallowUp && msg == upMsg)
            {
                // Swallow the release too (a lone right-button release would open context menus), then finish.
                Stop();
                swallowUp = false;
                if (pickedLeft) { if (Picked != null) Picked(px, py); }
                else if (Cancelled != null) Cancelled();
                return (IntPtr)1;
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)]
    struct MSLLHOOKSTRUCT { public int x, y; public uint mouseData, flags, time; public IntPtr dwExtraInfo; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint threadId);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
}
