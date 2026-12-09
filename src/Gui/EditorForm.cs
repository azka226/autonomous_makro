// Step editor: a numbered list of steps. Select a step, change its text below, and press Enter (Update).
// Insert / Delete / Move up / Move down. OK keeps the changes, Cancel throws them away.
// Works on its own copy of the steps; MainForm only takes the result when OK is pressed.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

partial class EditorForm : Form   // debug mode lives in EditorForm.Debug.cs
{
    public List<Step> Steps;         // the edited steps (read after OK)
    public bool Changed;
    public bool WantsNotepad;        // user clicked "Open in Notepad" instead

    ListBox list;
    TextBox line;
    Label info, mouseLbl;
    Timer mouseTimer;
    ClickPicker picker = new ClickPicker();
    const string Hint = "Step text, e.g.  wait 500 · move 800 400 · click left press · type Hello";

    public EditorForm(List<Step> steps, string fileName, bool canUseNotepad, double speed)
    {
        Steps = new List<Step>(steps);
        playSpeed = speed;
        Text = "Edit steps – " + fileName;
        StartPosition = FormStartPosition.Manual;   // placed in OnLoad so it always fits on the screen
        float dpi;   // scale fixed sizes to the screen (125%, 150% ...)
        using (Graphics g = CreateGraphics()) dpi = g.DpiX / 96f;
        scale = dpi;
        ClientSize = new Size(S(700), S(580));
        MinimumSize = new Size(S(480), S(360));
        ShowInTaskbar = false;
        KeyPreview = true;

        list = new ListBox();
        list.Dock = DockStyle.Fill;
        list.Font = new Font(FontFamily.GenericMonospace, 10);
        list.SelectionMode = SelectionMode.MultiExtended;
        list.IntegralHeight = false;
        list.HorizontalScrollbar = true;
        list.SelectedIndexChanged += (s, e) => ShowSelected();
        list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete && !running) { DeleteSelected(); e.Handled = true; } };

        FlowLayoutPanel side = new FlowLayoutPanel();
        side.Dock = DockStyle.Right;
        side.FlowDirection = FlowDirection.TopDown;
        side.AutoSize = true;
        side.Padding = new Padding(6);
        side.Controls.Add(Btn("Update  (Enter)", UpdateSelected));
        side.Controls.Add(Btn("Insert after", InsertAfter));
        side.Controls.Add(Btn("Delete  (Del)", DeleteSelected));
        side.Controls.Add(Btn("Move up", () => MoveSteps(-1)));
        side.Controls.Add(Btn("Move down", () => MoveSteps(+1)));

        // Position helpers: make "move x y" numbers understandable (doc/plan/DEBUG_PLAN.md, part B)
        mouseLbl = new Label();
        mouseLbl.AutoSize = true;
        mouseLbl.Margin = new Padding(3, S(12), 3, S(3));
        mouseLbl.Font = new Font(Font, FontStyle.Bold);
        side.Controls.Add(mouseLbl);
        Button bShow = Btn("Show on screen", ShowPosition);
        Button bGo = Btn("Go there", GoThere);
        Button bPick = Btn("Pick position", Pick);
        side.Controls.Add(bShow);
        side.Controls.Add(bGo);
        side.Controls.Add(bPick);
        mouseTimer = new Timer();
        mouseTimer.Interval = 100;
        mouseTimer.Tick += (s, e) => { Point p = Cursor.Position; mouseLbl.Text = "Mouse: " + p.X + ", " + p.Y; };
        mouseTimer.Start();
        Button np = Btn("Open in Notepad", () =>
        {
            if (Changed && MessageBox.Show(this, "Discard the changes made here and open the saved file in Notepad?", Text, MessageBoxButtons.YesNo) == DialogResult.No) return;
            WantsNotepad = true;
            DialogResult = DialogResult.Retry;
        });
        np.Enabled = canUseNotepad;
        side.Controls.Add(np);
        ToolTip tip = new ToolTip();
        tip.SetToolTip(np, canUseNotepad ? "Edit the saved file as text; it reloads when Notepad closes"
                                         : "Save the macro first to edit it in Notepad");
        tip.SetToolTip(mouseLbl, "Where the mouse pointer is right now (the numbers used in 'move x y')");
        tip.SetToolTip(bShow, "Flash a red crosshair where the selected line acts (a click uses the 'move' above it)");
        tip.SetToolTip(bGo, "Move the mouse pointer to where the selected line acts (no click)");
        tip.SetToolTip(bPick, "Click anywhere on screen to set the position: updates a selected 'move' line, " +
                              "or adds a 'move' before a selected click. The click is not passed on. Right-click cancels.");

        Panel bottom = new Panel();
        bottom.Dock = DockStyle.Bottom;
        bottom.Height = S(100);
        bottom.Padding = new Padding(6);

        info = new Label();
        info.Dock = DockStyle.Top;
        info.Height = S(22);
        info.AutoEllipsis = true;
        info.Text = Hint;

        line = new TextBox();
        line.Dock = DockStyle.Top;
        line.Font = list.Font;
        line.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { UpdateSelected(); e.Handled = e.SuppressKeyPress = true; }
        };

        FlowLayoutPanel okCancel = new FlowLayoutPanel();
        okCancel.Dock = DockStyle.Bottom;
        okCancel.FlowDirection = FlowDirection.RightToLeft;
        okCancel.Height = S(38);
        Button cancel = Btn("Cancel", () => { DialogResult = DialogResult.Cancel; });
        Button ok = Btn("OK", () => { DialogResult = DialogResult.OK; });
        okCancel.Controls.Add(cancel);
        okCancel.Controls.Add(ok);
        CancelButton = cancel;

        bottom.Controls.Add(okCancel);
        bottom.Controls.Add(line);
        bottom.Controls.Add(info);

        BuildDebugUi(side, tip);

        Controls.Add(list);
        Controls.Add(side);
        Controls.Add(bottom);
        list.BringToFront();   // the list fills whatever space is left

        Refill(0);
    }

    float scale = 1;
    int S(int px) { return (int)(px * scale); }

    // ---------- position helpers ----------
    void Note(string text) { info.Text = text; }

    // The screen point where the selected line acts; false (with a message) if there is none.
    bool SelectedPoint(out int x, out int y, out int moveLine)
    {
        x = y = 0; moveLine = -1;
        int i = list.SelectedIndex;
        if (i < 0) { Note("Select a line first."); return false; }
        int m = StepTools.PositionIndex(Steps, i);
        if (m < 0) { Note("Line " + (i + 1) + " has no 'move' at or above it, so it has no screen position."); return false; }
        x = Steps[m].X; y = Steps[m].Y; moveLine = m;
        return true;
    }

    void ShowPosition()
    {
        int x, y, m;
        if (!SelectedPoint(out x, out y, out m)) return;
        Crosshair.Flash(x, y, 2000);
        Note("Line " + (m + 1) + " points at x " + x + ", y " + y + " (red crosshair).");
    }

    void GoThere()
    {
        int x, y, m;
        if (!SelectedPoint(out x, out y, out m)) return;
        Cursor.Position = new Point(x, y);
        Note("Mouse moved to x " + x + ", y " + y + " (line " + (m + 1) + ").");
    }

    void Pick()
    {
        if (picker.Active) return;
        picker.Picked = (x, y) => BeginInvoke((Action)(() => PickedAt(x, y)));   // finish outside the hook
        picker.Cancelled = () => BeginInvoke((Action)(() => { Opacity = 1; Note("Pick cancelled."); }));
        try { picker.Start(); }
        catch (Exception e) { MessageBox.Show(this, e.Message, "Pick"); return; }
        Opacity = 0.35;   // see what is underneath; the pick click never reaches any window
        Note("PICK: click the spot on screen (right-click to cancel).");
    }

    void PickedAt(int x, int y)
    {
        Opacity = 1;
        Step mv = Step.Move(x, y);
        int i = list.SelectedIndex, sel;
        if (i >= 0 && Steps[i].Kind == StepKind.Move) { ReplacedStep(Steps[i], mv); Steps[i] = mv; sel = i; }                  // update this move
        else if (i >= 0 && (Steps[i].Kind == StepKind.Click || Steps[i].Kind == StepKind.Scroll))
        { Steps.Insert(i, mv); sel = i; }                                                           // move there first, then click
        else { sel = i < 0 ? Steps.Count : i + 1; Steps.Insert(sel, mv); }                          // add after
        Changed = true;
        Refill(sel);
        Crosshair.Flash(x, y, 1500);
        Note("Picked x " + x + ", y " + y + " → line " + (sel + 1) + ".");
    }

    Button Btn(string text, Action click)
    {
        Button b = new Button();
        b.Text = text;
        b.AutoSize = true;
        b.MinimumSize = new Size(S(120), S(28));

        b.Click += (s, e) => click();
        return b;
    }

    // Redraws the list; keeps the scroll position and selects 'select' (if valid).
    void Refill(int select)
    {
        int top = list.TopIndex;
        list.BeginUpdate();
        list.Items.Clear();
        for (int i = 0; i < Steps.Count; i++) list.Items.Add(string.Format("{0,5}  {1}", i + 1, Steps[i]));
        list.EndUpdate();
        UpdateExtent();
        if (top < list.Items.Count) list.TopIndex = top;
        if (select >= 0 && select < list.Items.Count) list.SelectedIndex = select;
        else ShowSelected();
        TitleCount();
    }

    void TitleCount()
    {
        string t = Text;
        int cut = t.IndexOf("  (");
        if (cut >= 0) t = t.Substring(0, cut);
        Text = t + "  (" + Steps.Count + " steps" + (Changed ? ", changed" : "") + ")";
    }

    void ShowSelected()
    {
        int i = list.SelectedIndex;
        line.Text = i >= 0 && i < Steps.Count ? Steps[i].ToString() : "";
    }

    // Parses the text box; shows the reason and returns null if the text is not a valid step.
    Step ReadLine()
    {
        try { return MakFile.ParseStep(line.Text); }
        catch (FormatException e)
        {
            MessageBox.Show(this, e.Message, "Not a valid step");
            line.Focus();
            return null;
        }
    }

    void UpdateSelected()
    {
        int i = list.SelectedIndex;
        if (i < 0) { InsertAfter(); return; }   // nothing selected: add it instead
        Step s = ReadLine();
        if (s == null) return;
        ReplacedStep(Steps[i], s);
        Steps[i] = s;
        Changed = true;
        Refill(i);
    }

    void InsertAfter()
    {
        Step s = ReadLine();
        if (s == null) return;
        int at = list.SelectedIndices.Count > 0 ? list.SelectedIndices[list.SelectedIndices.Count - 1] + 1 : Steps.Count;
        Steps.Insert(at, s);
        Changed = true;
        Refill(at);
    }

    void DeleteSelected()
    {
        if (list.SelectedIndices.Count == 0) return;
        List<int> idx = Selected();
        for (int k = idx.Count - 1; k >= 0; k--) Steps.RemoveAt(idx[k]);
        Changed = true;
        Refill(Math.Min(idx[0], Steps.Count - 1));
    }

    // Moves the selected steps one place up (-1) or down (+1); works for several selected steps.
    void MoveSteps(int dir)
    {
        List<int> idx = Selected();
        if (idx.Count == 0) return;
        if (dir < 0 ? idx[0] == 0 : idx[idx.Count - 1] == Steps.Count - 1) return;   // already at the edge
        if (dir > 0) idx.Reverse();
        foreach (int i in idx)
        {
            Step tmp = Steps[i + dir];
            Steps[i + dir] = Steps[i];
            Steps[i] = tmp;
        }
        Changed = true;
        Refill(-1);
        list.ClearSelected();
        foreach (int i in idx) list.SetSelected(i + dir, true);
    }

    List<int> Selected()
    {
        List<int> idx = new List<int>();
        foreach (int i in list.SelectedIndices) idx.Add(i);
        idx.Sort();
        return idx;
    }

    // Fit the window on the screen of the main window: shrink it to the free area (taskbar excluded),
    // centre it on the main window, then push it inside so the title bar (X, minimise) is always visible.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Rectangle owner = Owner != null ? Owner.Bounds : Bounds;
        Rectangle work = Screen.FromRectangle(owner).WorkingArea;
        int w = Math.Min(Width, work.Width), h = Math.Min(Height, work.Height);
        int x = owner.Left + (owner.Width - w) / 2, y = owner.Top + (owner.Height - h) / 2;
        x = Math.Max(work.Left, Math.Min(x, work.Right - w));
        y = Math.Max(work.Top, Math.Min(y, work.Bottom - h));
        Bounds = new Rectangle(x, y, w, h);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (running)   // a debug run is sending input: pause it first instead of closing under it
        {
            runner.RequestStop();
            e.Cancel = true;
            Note("Pausing the debug run… close again when it has paused.");
            return;
        }
        // Closing with the X button while there are changes: ask, so edits are not lost by accident.
        if (DialogResult == DialogResult.Cancel && Changed && e.CloseReason == CloseReason.UserClosing && !cancelConfirmed)
        {
            if (MessageBox.Show(this, "Discard your changes?", Text, MessageBoxButtons.YesNo) == DialogResult.No) e.Cancel = true;
            else cancelConfirmed = true;
        }
        if (!e.Cancel)
        {
            picker.Stop();
            EndDebugOnClose();
            mouseTimer.Stop();
            mouseTimer.Dispose();
        }
        base.OnFormClosing(e);
    }
    bool cancelConfirmed;
}
