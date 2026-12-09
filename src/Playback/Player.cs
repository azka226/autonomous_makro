// Replays a macro with SendInput. Speed scales only the waits. Loops: exact count, or 0 = forever.
// Stops when Stop() is called OR when F10 is held (failsafe that works even without the GUI).
// Keys/buttons still held down when playback ends are released, so nothing stays "stuck".
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

class Player
{
    public const int Magic = InputTag.Magic;   // marks our own injected input so the Recorder can ignore it

    public double Speed = 1.0;      // 0.5 = half speed, 2 = double; 0 or less = "max" (no waits)
    public int Loops = 1;           // exact count; 0 = forever
    public int LoopPauseMs = 0;     // pause between loops (also scaled by speed)
    public Action<int, int> OnLoop; // (current loop, total loops; 0 = forever), called at the start of each loop

    volatile bool stopping;
    List<int> heldKeys = new List<int>();
    List<string> heldButtons = new List<string>();

    public void Stop() { stopping = true; }

    public const double MinSpeed = 0.01, MaxSpeed = 100;

    // Reads a speed typed by the user: "1.5", "1,5", "1.5x", "2X"; "max" or "0" = no waits.
    // Returns false (and speed = 0) if it is not a number in MinSpeed..MaxSpeed.
    public static bool TryParseSpeed(string text, out double speed)
    {
        speed = 0;
        if (text == null) return false;
        string t = text.Trim().ToLowerInvariant();
        if (t == "max") return true;                                     // check before removing the "x" below
        if (t.EndsWith("x")) t = t.Substring(0, t.Length - 1).Trim();    // "1.5x" -> "1.5"
        if (t == "0") return true;
        t = t.Replace(',', '.');   // accept a comma as decimal separator (e.g. Indonesian keyboards)
        double v;
        if (!double.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return false;
        if (v < MinSpeed || v > MaxSpeed || double.IsNaN(v)) return false;
        speed = v;
        return true;
    }

    // "1.5x", "0.25x", "Max" (always with a dot, whatever the Windows language).
    public static string FormatSpeed(double speed)
    {
        return speed <= 0 ? "Max" : speed.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "x";
    }

    // How long a recorded wait lasts at the given speed.
    public static int ScaledWait(int ms, double speed)
    {
        if (speed <= 0) return 0;
        return (int)Math.Round(ms / speed, MidpointRounding.AwayFromZero);
    }

    // Blocks until finished or stopped. Returns true if it ran to the end.
    public bool Play(Macro m)
    {
        stopping = false;
        try
        {
            for (int loop = 1; Loops == 0 || loop <= Loops; loop++)
            {
                if (OnLoop != null) OnLoop(loop, Loops);
                if (loop > 1 && !Sleep(ScaledWait(LoopPauseMs, Speed))) return false;
                foreach (Step s in m.Steps)
                {
                    if (StopRequested()) return false;
                    if (s.Kind == StepKind.Wait) { if (!Sleep(ScaledWait(s.X, Speed))) return false; }
                    else Do(s);
                }
            }
            return true;
        }
        finally { ReleaseHeld(); }
    }

    bool StopRequested() { return stopping || (GetAsyncKeyState(0x79) & 0x8000) != 0; }   // 0x79 = F10

    // Sleeps in small slices so Stop/F10 reacts quickly. Returns false if stopped.
    bool Sleep(int ms)
    {
        Stopwatch sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms)
        {
            if (StopRequested()) return false;
            Thread.Sleep((int)Math.Min(10, ms - sw.ElapsedMilliseconds));
        }
        return !StopRequested();
    }

    void Do(Step s)
    {
        switch (s.Kind)
        {
            case StepKind.Move: SetCursorPos(s.X, s.Y); break;
            case StepKind.Click:
                if (s.Action != "up") { Mouse(ButtonFlag(s.Button, true), 0); heldButtons.Add(s.Button); }
                if (s.Action != "down") { Mouse(ButtonFlag(s.Button, false), 0); heldButtons.Remove(s.Button); }
                break;
            case StepKind.Scroll:
                if (s.Y != 0) Mouse(0x0800, s.Y * 120);   // vertical wheel
                if (s.X != 0) Mouse(0x1000, s.X * 120);   // horizontal wheel
                break;
            case StepKind.Key:
                int vk = KeyNames.ToVk(s.Name);
                if (s.Action != "up") { Key(vk, false); heldKeys.Add(vk); }
                if (s.Action != "down") { Key(vk, true); heldKeys.Remove(vk); }
                break;
            case StepKind.Type:
                foreach (char c in s.Text) { Unicode(c, false); Unicode(c, true); }
                break;
        }
    }

    void ReleaseHeld()
    {
        foreach (int vk in heldKeys) Key(vk, true);
        foreach (string b in heldButtons) Mouse(ButtonFlag(b, false), 0);
        heldKeys.Clear();
        heldButtons.Clear();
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
        i.u.mi.dwExtraInfo = (IntPtr)Magic;
        Send(i);
    }

    static void Key(int vk, bool up)
    {
        INPUT i = new INPUT();
        i.type = 1;
        i.u.ki.wVk = (ushort)vk;
        i.u.ki.dwFlags = (up ? 0x0002u : 0u) | (IsExtended(vk) ? 0x0001u : 0u);
        i.u.ki.dwExtraInfo = (IntPtr)Magic;
        Send(i);
    }

    static void Unicode(char c, bool up)
    {
        INPUT i = new INPUT();
        i.type = 1;
        i.u.ki.wScan = c;
        i.u.ki.dwFlags = 0x0004u | (up ? 0x0002u : 0u);   // KEYEVENTF_UNICODE
        i.u.ki.dwExtraInfo = (IntPtr)Magic;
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
