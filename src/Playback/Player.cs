// Replays a macro with SendInput. Speed scales only the waits. Loops: exact count, or 0 = forever.
// Stops when Stop() is called OR when F10 is held (failsafe that works even without the GUI).
// Keys/buttons still held down when playback ends are released, so nothing stays "stuck".
using System;
using System.Collections.Generic;

class Player
{
    public const int Magic = InputTag.Magic;   // marks our own injected input so the Recorder can ignore it

    public double Speed = 1.0;      // 0.5 = half speed, 2 = double; 0 or less = "max" (no waits)
    public int Loops = 1;           // exact count; 0 = forever
    public int LoopPauseMs = 0;     // pause between loops (also scaled by speed)
    public Action<int, int> OnLoop; // (current loop, total loops; 0 = forever), called at the start of each loop

    volatile bool stopping;
    InputSender input = new InputSender();   // sends the steps, remembers held keys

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
    // One Player per play: 'stopping' is NOT reset here, so a Stop() that arrives before the thread starts still counts.
    public bool Play(Macro m)
    {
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

    bool StopRequested() { return stopping || InputSender.F10Down(); }

    bool Sleep(int ms) { return InputSender.SleepUnless(ms, StopRequested); }

    void Do(Step s) { input.Do(s); }

    void ReleaseHeld() { input.ReleaseHeld(); }
}
