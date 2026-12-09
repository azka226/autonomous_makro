// Records mouse and keyboard with low-level Windows hooks (they see input for every app).
//   RecordBuilder: turns timed input events into .mak steps (pure logic, tested in SelfTest).
//   Recorder:      installs/removes the hooks and feeds the builder.
// Ignored on purpose: our own playback (InputTag.Magic), the hotkeys F8/F9/F10,
// and clicks/keys aimed at Makro's own window (e.g. clicking the Stop button).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

class RecordBuilder
{
    public int MoveIntervalMs = 10;   // at most one move step per this many ms (bigger = smaller file)

    List<Step> steps = new List<Step>();
    long lastEmit;                     // time of the last step written
    long lastMoveT = long.MinValue / 2;
    int lastX = int.MinValue, lastY = int.MinValue;   // cursor position as the macro knows it
    bool pending; int pX, pY; long pT;               // newest move not written yet
    int accX, accY;                                  // wheel remainder (touchpads send small steps)

    public RecordBuilder(long startTime) { lastEmit = startTime; }

    public int Count { get { return steps.Count; } }

    public void Move(long t, int x, int y)
    {
        if (t - lastMoveT >= MoveIntervalMs) { pending = false; EmitMove(t, x, y); }
        else { pending = true; pX = x; pY = y; pT = t; }
    }

    public void Button(long t, string button, bool down, int x, int y)
    {
        At(t, x, y);
        Emit(t, Step.Click(button, down ? "down" : "up"));
    }

    // dx/dy in wheel units (120 = one notch). Positive dy = up, positive dx = right.
    public void Wheel(long t, int dx, int dy, int x, int y)
    {
        accX += dx; accY += dy;
        int nx = accX / 120, ny = accY / 120;
        if (nx == 0 && ny == 0) return;
        accX -= nx * 120; accY -= ny * 120;
        At(t, x, y);
        Emit(t, Step.Scroll(nx, ny));
    }

    public void Key(long t, int vk, bool down)
    {
        FlushPending();
        Emit(t, Step.Key(down ? "down" : "up", KeyNames.FromVk(vk)));
    }

    // dropTrailingMoves: remove moves/waits after the last real action (the trip to our Stop button).
    public List<Step> Finish(bool dropTrailingMoves)
    {
        if (dropTrailingMoves)
        {
            while (steps.Count > 0 && (steps[steps.Count - 1].Kind == StepKind.Move || steps[steps.Count - 1].Kind == StepKind.Wait))
                steps.RemoveAt(steps.Count - 1);
        }
        else FlushPending();
        return steps;
    }

    void At(long t, int x, int y) { FlushPending(); EmitMove(t, x, y); }   // cursor exactly here before acting

    void FlushPending()
    {
        if (pending) { pending = false; EmitMove(pT, pX, pY); }
    }

    void EmitMove(long t, int x, int y)
    {
        lastMoveT = t;
        if (x == lastX && y == lastY) return;
        Emit(t, Step.Move(x, y));
        lastX = x; lastY = y;
    }

    void Emit(long t, Step s)
    {
        long wait = t - lastEmit;
        if (wait > 0) { steps.Add(Step.Wait((int)Math.Min(wait, int.MaxValue))); lastEmit = t; }
        steps.Add(s);
    }
}

class Recorder
{
    public bool Simplify = true;      // fewer mouse-move steps
    public bool IsRecording { get { return mouseHook != IntPtr.Zero; } }
    public int Count { get { return builder == null ? 0 : builder.Count; } }

    RecordBuilder builder;
    Stopwatch clock;
    HookProc mouseProc, keyProc;      // kept in fields so the garbage collector can't remove them while hooked
    IntPtr mouseHook, keyHook;
    List<string> ignoredButtons = new List<string>();
    int myPid = Process.GetCurrentProcess().Id;

    // Must be called on the UI thread (the hooks run on the thread that installs them, via its message loop).
    public void Start()
    {
        if (IsRecording) return;
        clock = Stopwatch.StartNew();
        builder = new RecordBuilder(0);
        builder.MoveIntervalMs = Simplify ? 50 : 10;
        ignoredButtons.Clear();
        mouseProc = MouseHook;
        keyProc = KeyHook;
        IntPtr module = GetModuleHandle(null);
        mouseHook = SetWindowsHookEx(14, mouseProc, module, 0);   // WH_MOUSE_LL
        keyHook = SetWindowsHookEx(13, keyProc, module, 0);       // WH_KEYBOARD_LL
        if (mouseHook == IntPtr.Zero || keyHook == IntPtr.Zero)
        {
            int err = Marshal.GetLastWin32Error();
            Unhook();
            throw new InvalidOperationException("Windows refused the input hooks (error " + err + ").");
        }
    }

    // Returns the recorded macro. dropTrailingMoves: true when stopped by clicking our own Stop button.
    public Macro Stop(bool dropTrailingMoves)
    {
        Unhook();
        Macro m = new Macro();
        if (builder != null) m.Steps = builder.Finish(dropTrailingMoves);
        builder = null;
        m.ScreenW = GetSystemMetrics(0);   // primary screen, physical pixels (app is DPI-aware)
        m.ScreenH = GetSystemMetrics(1);
        return m;
    }

    void Unhook()
    {
        if (mouseHook != IntPtr.Zero) UnhookWindowsHookEx(mouseHook);
        if (keyHook != IntPtr.Zero) UnhookWindowsHookEx(keyHook);
        mouseHook = keyHook = IntPtr.Zero;
    }

    IntPtr MouseHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && builder != null)
        {
            MSLLHOOKSTRUCT h = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
            if (h.dwExtraInfo != (IntPtr)InputTag.Magic)
            {
                long t = clock.ElapsedMilliseconds;
                int msg = wParam.ToInt32();
                switch (msg)
                {
                    case 0x0200: builder.Move(t, h.x, h.y); break;                     // WM_MOUSEMOVE
                    case 0x0201: Down(t, "left", h); break;
                    case 0x0202: Up(t, "left", h); break;
                    case 0x0204: Down(t, "right", h); break;
                    case 0x0205: Up(t, "right", h); break;
                    case 0x0207: Down(t, "middle", h); break;
                    case 0x0208: Up(t, "middle", h); break;
                    case 0x020A:                                                       // WM_MOUSEWHEEL
                    case 0x020E:                                                       // WM_MOUSEHWHEEL
                        if (!OwnWindowAt(h.x, h.y))
                        {
                            int delta = (short)(h.mouseData >> 16);
                            if (msg == 0x020A) builder.Wheel(t, 0, delta, h.x, h.y);
                            else builder.Wheel(t, delta, 0, h.x, h.y);
                        }
                        break;
                }
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    void Down(long t, string button, MSLLHOOKSTRUCT h)
    {
        if (OwnWindowAt(h.x, h.y)) { ignoredButtons.Add(button); return; }   // e.g. clicking our Stop button
        builder.Button(t, button, true, h.x, h.y);
    }

    void Up(long t, string button, MSLLHOOKSTRUCT h)
    {
        if (ignoredButtons.Remove(button)) return;                         // the matching release of an ignored press
        builder.Button(t, button, false, h.x, h.y);
    }

    IntPtr KeyHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && builder != null)
        {
            KBDLLHOOKSTRUCT h = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
            int msg = wParam.ToInt32();
            bool down = msg == 0x0100 || msg == 0x0104;   // WM_KEYDOWN / WM_SYSKEYDOWN
            bool up = msg == 0x0101 || msg == 0x0105;     // WM_KEYUP / WM_SYSKEYUP
            bool hotkey = h.vkCode >= 0x77 && h.vkCode <= 0x79;   // F8, F9, F10
            if ((down || up) && !hotkey && h.dwExtraInfo != (IntPtr)InputTag.Magic && !OwnWindowFocused() && h.vkCode > 0 && h.vkCode < 255)
                builder.Key(clock.ElapsedMilliseconds, (int)h.vkCode, down);
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    bool OwnWindowAt(int x, int y)
    {
        POINT p; p.x = x; p.y = y;
        return IsMine(WindowFromPoint(p));
    }

    bool OwnWindowFocused() { return IsMine(GetForegroundWindow()); }

    bool IsMine(IntPtr window)
    {
        if (window == IntPtr.Zero) return false;
        uint pid;
        GetWindowThreadProcessId(window, out pid);
        return pid == myPid;
    }

    // ---- Windows API ----
    delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)]
    struct MSLLHOOKSTRUCT { public int x, y; public uint mouseData, flags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }

    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint threadId);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
}
