// Step editor, part 2: debug mode (doc/plan/DEBUG_PLAN.md, part A).
//   F11 step one line · F12 run to the next breakpoint · F7 breakpoint on/off · F10 pause / stop debugging.
// The next line to run is shown yellow with ➜, breakpoints with a red ●. Lines can be edited while paused.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

partial class EditorForm
{
    const int VK_F7 = 0x76, VK_F10 = 0x79, VK_F11 = 0x7A, VK_F12 = 0x7B;

    StepRunner runner;
    bool debugging, running;
    Step nextStep;                      // the line that runs next (a reference, so it survives inserts/moves)
    int lastNextIndex;                  // fallback when nextStep itself was deleted or replaced
    HashSet<Step> breakpoints = new HashSet<Step>();
    KeyWatcher keys = new KeyWatcher();
    CheckBox chkSkip;
    List<Control> editControls = new List<Control>();   // disabled while F12 is running
    double playSpeed = 1;
    int myPid = System.Diagnostics.Process.GetCurrentProcess().Id;

    void BuildDebugUi(FlowLayoutPanel side, ToolTip tip)
    {
        foreach (Control c in side.Controls) editControls.Add(c);
        editControls.Add(line);

        Label head = new Label();
        head.Text = "Debug";
        head.AutoSize = true;
        head.Font = new Font(Font, FontStyle.Bold);
        head.Margin = new Padding(3, S(12), 3, S(3));
        side.Controls.Add(head);
        Button bStep = Btn("▶ Step  (F11)", DebugStep);
        Button bRun = Btn("⏩ Run  (F12)", DebugRun);
        Button bBreak = Btn("● Breakpoint  (F7)", ToggleBreakpoint);
        Button bNext = Btn("➜ Set next line", SetNextLine);
        Button bStop = Btn("■ Stop  (F10)", DebugStopKey);
        chkSkip = new CheckBox();
        chkSkip.Text = "Skip waits when stepping";
        chkSkip.Checked = true;
        chkSkip.AutoSize = true;
        foreach (Control c in new Control[] { bStep, bRun, bBreak, bNext, bStop, chkSkip }) side.Controls.Add(c);
        editControls.Add(bBreak); editControls.Add(bNext); editControls.Add(chkSkip);

        tip.SetToolTip(bStep, "Run the ➜ line, then stop at the next one. Click into your target app first, then press F11.");
        tip.SetToolTip(bRun, "Run from the ➜ line until the next ● breakpoint or the end (waits are kept). F10 pauses.");
        tip.SetToolTip(bBreak, "Put or remove a ● breakpoint on the selected line(s).");
        tip.SetToolTip(bNext, "Make the selected line the next one to run (jump forward or back).");
        tip.SetToolTip(bStop, "While running: pause. While paused: stop debugging (held keys are released).");

        // The list draws its own lines so it can show ➜ and ●.
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = list.Font.Height + 2;
        list.DrawItem += DrawLine;

        runner = new StepRunner();
        runner.Guard = GuardStep;
        keys.Watch(VK_F11, true);
        keys.Watch(VK_F12, true);
        keys.Watch(VK_F7, true);
        keys.Watch(VK_F10, false);     // F10 also stops normal play, so let it through
        keys.Pressed = vk => { try { BeginInvoke((Action)(() => OnDebugKey(vk))); } catch (InvalidOperationException) { } };
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try { keys.Start(); }
        catch (Exception ex) { Note("Debug keys F7/F11/F12 unavailable: " + ex.Message + " Use the buttons."); }
    }

    void OnDebugKey(int vk)
    {
        if (vk == VK_F11) DebugStep();
        else if (vk == VK_F12) DebugRun();
        else if (vk == VK_F7) ToggleBreakpoint();
        else if (vk == VK_F10) DebugStopKey();
    }

    // ---------- actions ----------
    void DebugStep()
    {
        if (running || picker.Active) return;
        if (!BeginDebugIfNeeded()) return;
        int i = NextIndex();
        if (i >= Steps.Count) { ReachedEnd(); return; }
        runner.SkipWaits = chkSkip.Checked;
        runner.Speed = playSpeed;
        if (!runner.StepOne(Steps[i])) { Note("⏸ Line " + (i + 1) + " not run: " + runner.PauseReason); list.Invalidate(); return; }
        SetNext(i + 1);
        if (i + 1 >= Steps.Count) ReachedEnd(); else ShowState("Ran line " + (i + 1) + ".");
    }

    void DebugRun()
    {
        if (running || picker.Active) return;
        if (!BeginDebugIfNeeded()) return;
        int start = NextIndex();
        if (start >= Steps.Count) { ReachedEnd(); return; }
        running = true;
        SetEditing(false);
        runner.Speed = playSpeed;
        List<Step> steps = Steps;
        HashSet<Step> bps = new HashSet<Step>(breakpoints);
        Note("⏩ Running from line " + (start + 1) + "…  press F10 to pause");
        int lastDraw = Environment.TickCount;
        Thread t = new Thread(() =>
        {
            int stop = runner.RunToBreak(steps, start, bps, idx =>
            {
                if (Environment.TickCount - lastDraw < 40) return;   // don't flood the window with redraws
                lastDraw = Environment.TickCount;
                SafeInvoke(() => { SetNext(idx); });
            });
            SafeInvoke(() =>
            {
                running = false;
                SetEditing(true);
                SetNext(stop);
                if (stop >= Steps.Count) ReachedEnd();
                else ShowState("⏸ Paused before line " + (stop + 1) + ": " + runner.PauseReason + ".");
            });
        });
        t.IsBackground = true;
        t.Start();
    }

    // F10 / Stop button: pause a run, or end debugging when already paused.
    void DebugStopKey()
    {
        if (running) { runner.RequestStop(); return; }
        if (!debugging) return;
        runner.Finish();
        debugging = false;
        nextStep = null;
        Note("■ Debugging stopped. Held keys were released.");
        list.Invalidate();
    }

    void ToggleBreakpoint()
    {
        if (running) return;
        List<int> idx = Selected();
        if (idx.Count == 0) { Note("Select a line, then press F7 to put a breakpoint on it."); return; }
        foreach (int i in idx)
            if (!breakpoints.Remove(Steps[i])) breakpoints.Add(Steps[i]);
        Note(breakpoints.Count + " breakpoint(s). F12 runs until the next one.");
        list.Invalidate();
    }

    void SetNextLine()
    {
        if (running) return;
        int i = list.SelectedIndex;
        if (i < 0) { Note("Select the line that should run next."); return; }
        if (!BeginDebugIfNeeded()) return;
        SetNext(i);
        ShowState("Next line set to " + (i + 1) + ".");
    }

    // ---------- helpers ----------
    bool BeginDebugIfNeeded()
    {
        if (debugging) return true;
        if (Steps.Count == 0) { Note("Nothing to debug: the macro has no steps."); return false; }
        debugging = true;
        SetNext(0);
        return true;
    }

    int NextIndex()
    {
        if (nextStep == null) return Math.Min(lastNextIndex, Steps.Count);
        int i = Steps.IndexOf(nextStep);
        if (i >= 0) return i;
        SetNext(Math.Min(lastNextIndex, Steps.Count));   // the next line was deleted or replaced: keep the same position
        return lastNextIndex;
    }

    void SetNext(int index)
    {
        lastNextIndex = index;
        nextStep = index < Steps.Count ? Steps[index] : null;
        if (index < list.Items.Count && (index < list.TopIndex || index > list.TopIndex + list.ClientSize.Height / list.ItemHeight - 2))
            list.TopIndex = Math.Max(0, index - 3);   // keep the ➜ line in view
        list.Invalidate();
    }

    void ReachedEnd()
    {
        runner.Finish();
        debugging = false;
        nextStep = null;
        Note("✔ Reached the end of the macro. Debugging finished; held keys were released.");
        list.Invalidate();
    }

    void ShowState(string what)
    {
        string held = runner.HeldText();
        Note(what + "  Next: line " + (NextIndex() + 1) + " of " + Steps.Count + (held.Length > 0 ? "  · held: " + held : ""));
    }

    void SetEditing(bool on)
    {
        foreach (Control c in editControls) c.Enabled = on;
    }

    // Called by the editor when it replaces a line object, so a breakpoint / ➜ stays on that line.
    void ReplacedStep(Step old, Step now)
    {
        if (breakpoints.Remove(old)) breakpoints.Add(now);
        if (nextStep == old) nextStep = now;
    }

    // Refuses a line that would hit Makro's own window (runs on the debug thread too: Win32 calls only).
    string GuardStep(Step s)
    {
        if ((s.Kind == StepKind.Key || s.Kind == StepKind.Type) && IsMine(GetForegroundWindow()))
            return "it types, but the editor is the active window. Click into your target app, then press F11/F12";
        if (s.Kind == StepKind.Click || s.Kind == StepKind.Scroll)
        {
            POINT p;
            GetCursorPos(out p);
            if (IsMine(WindowFromPoint(p)))
                return "it clicks at x " + p.x + ", y " + p.y + ", which is on Makro's own window. Move the window away, then press F11/F12";
        }
        return null;
    }

    bool IsMine(IntPtr window)
    {
        if (window == IntPtr.Zero) return false;
        uint pid;
        GetWindowThreadProcessId(window, out pid);
        return pid == myPid;
    }

    void SafeInvoke(Action a)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke(a); } catch (InvalidOperationException) { }
    }

    void DrawLine(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Steps.Count) return;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        bool isNext = debugging && Steps[e.Index] == nextStep;
        Color back = selected ? SystemColors.Highlight : isNext ? Color.FromArgb(255, 236, 140) : list.BackColor;
        Color fore = selected ? SystemColors.HighlightText : list.ForeColor;
        using (Brush b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
        Rectangle r = e.Bounds;
        int cw = TextRenderer.MeasureText("0", list.Font).Width;
        if (breakpoints.Contains(Steps[e.Index]))
            TextRenderer.DrawText(e.Graphics, "●", list.Font, new Point(r.X, r.Y), Color.Red);
        if (isNext)
            TextRenderer.DrawText(e.Graphics, "➜", list.Font, new Point(r.X + cw, r.Y), selected ? fore : Color.DarkOrange);
        TextRenderer.DrawText(e.Graphics, string.Format("{0,5}  {1}", e.Index + 1, Steps[e.Index]), list.Font,
            new Point(r.X + cw * 2, r.Y), fore, TextFormatFlags.NoPrefix);
    }

    // Owner-drawn lists need the width set by hand for the horizontal scrollbar.
    void UpdateExtent()
    {
        int longest = 0;
        foreach (Step s in Steps) longest = Math.Max(longest, s.ToString().Length);
        list.HorizontalExtent = (longest + 10) * TextRenderer.MeasureText("0", list.Font).Width;
    }

    void EndDebugOnClose()
    {
        keys.Stop();
        if (debugging || running) { runner.RequestStop(); runner.Finish(); }
    }

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
}
