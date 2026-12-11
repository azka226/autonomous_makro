// Sends ONE step as real input (SendInput), and remembers which keys/buttons are still held down.
// Used by Player (normal play) and StepRunner (debug: one line at a time).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

class InputSender
{
    List<int> heldKeys = new List<int>();
    List<string> heldButtons = new List<string>();

    // Wait steps are not handled here (the caller decides how to wait).
    public void Do(Step s)
    {
        switch (s.Kind)
        {
            case StepKind.Move: SetCursorPos(s.X, s.Y); break;
            case StepKind.Click:
                // held lists keep each key/button once: a recorded auto-repeat ("key down" x30, "key up" x1) must not pile up every loop
                if (s.Action != "up") { Mouse(ButtonFlag(s.Button, true), 0); if (!heldButtons.Contains(s.Button)) heldButtons.Add(s.Button); }
                if (s.Action != "down") { Mouse(ButtonFlag(s.Button, false), 0); heldButtons.Remove(s.Button); }
                break;
            case StepKind.Scroll:
                if (s.Y != 0) Mouse(0x0800, s.Y * 120);   // vertical wheel
                if (s.X != 0) Mouse(0x1000, s.X * 120);   // horizontal wheel
                break;
            case StepKind.Key:
                int vk = KeyNames.ToVk(s.Name);
                if (s.Action != "up") { Key(vk, false); if (!heldKeys.Contains(vk)) heldKeys.Add(vk); }
                if (s.Action != "down") { Key(vk, true); heldKeys.Remove(vk); }
                break;
            case StepKind.Type:
                foreach (char c in s.Text) { Unicode(c, false); Unicode(c, true); }
                break;
        }
    }

    // Lets go of everything still held, so no key or button stays "stuck".
    public void ReleaseHeld()
    {
        foreach (int vk in heldKeys) Key(vk, true);
        foreach (string b in heldButtons) Mouse(ButtonFlag(b, false), 0);
        heldKeys.Clear();
        heldButtons.Clear();
    }

    // e.g. "ctrl, left button" or "" when nothing is held.
    public string HeldText()
    {
        List<string> names = new List<string>();
        foreach (int vk in heldKeys) if (!names.Contains(KeyNames.FromVk(vk))) names.Add(KeyNames.FromVk(vk));
        foreach (string b in heldButtons) if (!names.Contains(b + " button")) names.Add(b + " button");
        return string.Join(", ", names.ToArray());
    }

    // ---- shared timing helpers ----
    public static bool F10Down() { return (GetAsyncKeyState(0x79) & 0x8000) != 0; }

    // Sleeps in small slices so a stop reacts quickly. Returns false if stopped.
    public static bool SleepUnless(int ms, Func<bool> stopRequested)
    {
        Stopwatch sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms)
        {
            if (stopRequested()) return false;
            Thread.Sleep((int)Math.Min(10, ms - sw.ElapsedMilliseconds));
        }
        return !stopRequested();
    }

    static uint ButtonFlag(string button, bool down)
    {
        if (button == "right") return down ? 0x0008u : 0x0010u;
        if (button == "middle") return down ? 0x0020u : 0x0040u;
        return down ? 0x0002u : 0x0004u;   // left
    }

    // Keys that need the "extended" flag to be sent correctly (arrows, Ins/Del/Home/End/PgUp/PgDn, right ctrl/alt, win, ...).
    static bool IsExtended(int vk)
    {
        return (vk >= 0x21 && vk <= 0x28) || vk == 0x2D || vk == 0x2E || (vk >= 0x5B && vk <= 0x5D)
            || vk == 0xA3 || vk == 0xA5 || vk == 0x6F || vk == 0x90 || vk == 0x2C;
    }

    // ---- Windows API ----
    static void Mouse(uint flags, int data)
    {
        INPUT i = new INPUT();
        i.type = 0;
        i.u.mi.dwFlags = flags;
        i.u.mi.mouseData = data;
        i.u.mi.dwExtraInfo = (IntPtr)InputTag.Magic;
        Send(i);
    }

    static void Key(int vk, bool up)
    {
        INPUT i = new INPUT();
        i.type = 1;
        i.u.ki.wVk = (ushort)vk;
        i.u.ki.dwFlags = (up ? 0x0002u : 0u) | (IsExtended(vk) ? 0x0001u : 0u);
        i.u.ki.dwExtraInfo = (IntPtr)InputTag.Magic;
        Send(i);
    }

    static void Unicode(char c, bool up)
    {
        INPUT i = new INPUT();
        i.type = 1;
        i.u.ki.wScan = c;
        i.u.ki.dwFlags = 0x0004u | (up ? 0x0002u : 0u);   // KEYEVENTF_UNICODE
        i.u.ki.dwExtraInfo = (IntPtr)InputTag.Magic;
        Send(i);
    }

    static void Send(INPUT i) { SendInput(1, new INPUT[] { i }, Marshal.SizeOf(typeof(INPUT))); }

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public int mouseData; public uint dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public int type; public InputUnion u; }

    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
}
