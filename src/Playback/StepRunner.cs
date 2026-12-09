// Debug mode: run a macro one line at a time (Step) or until a breakpoint (Run), like stepping through VBA.
// Keeps held keys between lines (e.g. "key down ctrl" on line 5, "key up ctrl" on line 8); Finish() releases them.
// Breakpoints are Step objects (not line numbers), so they stay on the right line when lines are inserted or moved.
using System;
using System.Collections.Generic;

class StepRunner
{
    public bool SkipWaits = true;        // Step skips "wait" lines (Run always keeps them, at Speed)
    public double Speed = 1;
    public Func<Step, string> Guard;     // returns a reason to pause BEFORE a line (e.g. "would type into the editor"), or null
    public string PauseReason;           // why the last Step/Run stopped early (null = normal)

    InputSender input = new InputSender();
    volatile bool stopping;

    public void RequestStop() { stopping = true; }
    public string HeldText() { return input.HeldText(); }

    // Ends debugging: lets go of held keys/buttons.
    public void Finish() { input.ReleaseHeld(); }

    // Runs ONE line. Returns false (and sets PauseReason) if the Guard refused it.
    public bool StepOne(Step s)
    {
        PauseReason = Check(s);
        if (PauseReason != null) return false;
        if (s.Kind == StepKind.Wait)
        {
            if (!SkipWaits) InputSender.SleepUnless(Player.ScaledWait(s.X, Speed), () => false);
        }
        else input.Do(s);
        return true;
    }

    // Runs from line 'start' onwards. Stops BEFORE a line that has a breakpoint (the start line itself doesn't count),
    // at the end, when the Guard refuses a line, or on stop / F10. Returns the index of the next line to run
    // (steps.Count = reached the end). 'progress' is told each new next-line index (may be null).
    public int RunToBreak(List<Step> steps, int start, HashSet<Step> breakpoints, Action<int> progress)
    {
        stopping = false;
        PauseReason = null;
        int i = start;
        while (i < steps.Count)
        {
            if (i != start && breakpoints.Contains(steps[i])) { PauseReason = "Breakpoint"; return i; }
            if (StopRequested()) { PauseReason = "Stopped"; return i; }
            Step s = steps[i];
            string why = Check(s);
            if (why != null) { PauseReason = why; return i; }
            if (s.Kind == StepKind.Wait)
            {
                if (!InputSender.SleepUnless(Player.ScaledWait(s.X, Speed), StopRequested)) { PauseReason = "Stopped"; return i; }
            }
            else input.Do(s);
            i++;
            if (progress != null) progress(i);
        }
        return i;
    }

    bool StopRequested() { return stopping || InputSender.F10Down(); }

    string Check(Step s) { return Guard == null ? null : Guard(s); }
}
