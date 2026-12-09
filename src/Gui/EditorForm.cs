// Step editor: a numbered list of steps. Select a step, change its text below, and press Enter (Update).
// Insert / Delete / Move up / Move down. OK keeps the changes, Cancel throws them away.
// Works on its own copy of the steps; MainForm only takes the result when OK is pressed.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

class EditorForm : Form
{
    public List<Step> Steps;         // the edited steps (read after OK)
    public bool Changed;
    public bool WantsNotepad;        // user clicked "Open in Notepad" instead

    ListBox list;
    TextBox line;
    Label info;

    public EditorForm(List<Step> steps, string fileName, bool canUseNotepad)
    {
        Steps = new List<Step>(steps);
        Text = "Edit steps – " + fileName;
        StartPosition = FormStartPosition.CenterParent;
        float dpi;   // scale fixed sizes to the screen (125%, 150% ...)
        using (Graphics g = CreateGraphics()) dpi = g.DpiX / 96f;
        scale = dpi;
        ClientSize = new Size(S(720), S(520));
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
        list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) { DeleteSelected(); e.Handled = true; } };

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

        Panel bottom = new Panel();
        bottom.Dock = DockStyle.Bottom;
        bottom.Height = S(100);
        bottom.Padding = new Padding(6);

        info = new Label();
        info.Dock = DockStyle.Top;
        info.Height = S(22);
        info.AutoEllipsis = true;
        info.Text = "Step text, e.g.  wait 500 · move 800 400 · click left press · type Hello";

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

        Controls.Add(list);
        Controls.Add(side);
        Controls.Add(bottom);
        list.BringToFront();   // the list fills whatever space is left

        Refill(0);
    }

    float scale = 1;
    int S(int px) { return (int)(px * scale); }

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

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Closing with the X button while there are changes: ask, so edits are not lost by accident.
        if (DialogResult == DialogResult.Cancel && Changed && e.CloseReason == CloseReason.UserClosing && !cancelConfirmed)
        {
            if (MessageBox.Show(this, "Discard your changes?", Text, MessageBoxButtons.YesNo) == DialogResult.No) e.Cancel = true;
            else cancelConfirmed = true;
        }
        base.OnFormClosing(e);
    }
    bool cancelConfirmed;
}
