// Global hotkeys (work even when another app has focus): F8 record, F9 play, F10 stop.
// The window receives them as WM_HOTKEY messages; see MainForm.WndProc.
using System;
using System.Runtime.InteropServices;

static class Hotkeys
{
    public const int WM_HOTKEY = 0x0312;
    public const int Rec = 1, Play = 2, Stop = 3;   // hotkey ids

    // Returns a list of keys that could NOT be registered (another program owns them), or "" if all OK.
    public static string RegisterAll(IntPtr window)
    {
        string failed = "";
        const uint NoRepeat = 0x4000;   // MOD_NOREPEAT: holding F9 must not fire again (start, then stop at once)
        if (!RegisterHotKey(window, Rec, NoRepeat, 0x77)) failed += " F8";
        if (!RegisterHotKey(window, Play, NoRepeat, 0x78)) failed += " F9";
        if (!RegisterHotKey(window, Stop, NoRepeat, 0x79)) failed += " F10";
        return failed.Trim();
    }

    public static void UnregisterAll(IntPtr window)
    {
        UnregisterHotKey(window, Rec);
        UnregisterHotKey(window, Play);
        UnregisterHotKey(window, Stop);
    }

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
