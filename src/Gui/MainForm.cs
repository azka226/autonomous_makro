// Main window: one row of big icon buttons (see doc/plan/GUI_PLAN.md) + a status line showing the current .mak file.
// No recording/playback logic here: it only calls Player (and Recorder, step 4).
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

class MainForm : Form
{
    const string AppName = "Autonomous Makro";

    // current macro
    Macro macro = new Macro();
    string filePath;          // null = never saved
    bool dirty;               // unsaved changes

    // play settings
    double speed = 1;
    int loops = 1;            // 0 = forever
    int loopPauseMs = 0;
    bool hideWhilePlaying;
    Settings settings;        // Makro.ini

    // running state
    Player player;            // not null while playing
    int currentLoop;
    volatile int latestLoop;  // set by the player thread
    int loopUiPending;        // 1 = a loop refresh is already posted to the UI thread
    string message = "Ready";

    ToolStrip bar;
    ToolStripButton btnOpen, btnSave, btnRec, btnPlay, btnEdit;
    ToolStripDropDownButton btnSpeed, btnLoop, btnPrefs;
    ToolStripMenuItem miTopMost, miHide, miSimplify, miCustomSpeed, miCustomLoops;
    Label status;
    Bitmap icoPlay, icoStop, icoRec;

    Recorder recorder = new Recorder();
    bool editorOpen;
    bool simplifyMoves = true;
    System.Windows.Forms.Timer recTimer;   // refreshes the live step count while recording

    public MainForm(string startFile)
    {
        Text = AppName;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        KeyPreview = true;
        settings = Settings.Load();
        speed = settings.Speed; loopPauseMs = settings.LoopPauseMs;
        loops = 1;   // safety: always start at "Once", never loaded from Makro.ini (user decision 2026-12-10)
        hideWhilePlaying = settings.HideWhilePlaying; TopMost = settings.TopMost;

        int icon;
        using (Graphics g = CreateGraphics()) icon = (int)(32 * g.DpiX / 96);
        icoPlay = Icons.Make("play", icon);
        icoStop = Icons.Make("stop", icon);
        icoRec = Icons.Make("rec", icon);
        simplifyMoves = settings.SimplifyMoves;
        recTimer = new System.Windows.Forms.Timer();
        recTimer.Interval = 250;
        recTimer.Tick += (s, e) => UpdateUi();

        bar = new ToolStrip();
        bar.GripStyle = ToolStripGripStyle.Hidden;
        bar.ImageScalingSize = new Size(icon, icon);
        bar.CanOverflow = false;
        bar.Padding = new Padding(4);
        bar.RenderMode = ToolStripRenderMode.System;

        btnOpen = Button("open", "Open\nCtrl+O", "Open a .mak macro file", OnOpen);
        btnSave = Button("save", "Save\nCtrl+S", "Save the macro as a .mak file", () => OnSave());
        btnRec = Button("rec", "Rec\nF8", "Record mouse and keyboard (F8). Press F8 or F10 to stop.", () => OnRec(true));
        btnPlay = Button("play", "Play\nF9", "Play the macro (F9). Press F9 or F10 to stop.", () => { if (!FromPlayback()) OnPlay(); });
        btnEdit = Button("edit", "Edit\nCtrl+E", "Edit the steps: change, insert, delete or reorder them", OnEdit);

        btnSpeed = MenuButton("speed", "Choose the playback speed");
        foreach (double s in new double[] { 0.25, 0.5, 1, 2, 5, 10, 0 })
            AddItem(btnSpeed, SpeedText(s), s, (v) => { speed = (double)v; });
        btnSpeed.DropDownItems.Add(new ToolStripSeparator());
        miCustomSpeed = new ToolStripMenuItem("Custom speed...", null, (s, e) => AskSpeed());
        btnSpeed.DropDownItems.Add(miCustomSpeed);

        btnLoop = MenuButton("loop", "Play once, an exact number of times, or forever");
        foreach (int n in new int[] { 1, 2, 5, 10, 0 })
            AddItem(btnLoop, n == 1 ? "Once" : n == 0 ? "Forever (until F10)" : n + " times", n, (v) => { loops = (int)v; });
        btnLoop.DropDownItems.Add(new ToolStripSeparator());
        miCustomLoops = new ToolStripMenuItem("Custom count...", null, (s, e) => AskLoops());
        btnLoop.DropDownItems.Add(miCustomLoops);
        btnLoop.DropDownItems.Add("Pause between loops...", null, (s, e) => AskPause());

        btnPrefs = MenuButton("prefs", "Preferences and help");
        btnPrefs.Text = "Prefs\n ";
        miTopMost = new ToolStripMenuItem("Always on top", null, (s, e) => { TopMost = !TopMost; SettingsChanged(); });
        miHide = new ToolStripMenuItem("Hide window while playing", null, (s, e) => { hideWhilePlaying = !hideWhilePlaying; SettingsChanged(); });
        btnPrefs.DropDownItems.Add(miTopMost);
        btnPrefs.DropDownItems.Add(miHide);
        miSimplify = new ToolStripMenuItem("Simplify mouse moves (smaller files)", null, (s, e) => { simplifyMoves = !simplifyMoves; SettingsChanged(); });
        btnPrefs.DropDownItems.Add(miSimplify);
        btnPrefs.DropDownItems.Add(new ToolStripSeparator());
        btnPrefs.DropDownItems.Add("Save settings as default", null, (s, e) => SaveSettingsAsDefault());
        btnPrefs.DropDownItems.Add(new ToolStripSeparator());
        btnPrefs.DropDownItems.Add("Help (hotkeys)...", null, (s, e) => ShowHelp());

        bar.Items.AddRange(new ToolStripItem[] { btnOpen, btnSave, btnRec, btnPlay, btnEdit, btnSpeed, btnLoop, btnPrefs });

        status = new Label();
        status.Dock = DockStyle.Bottom;
        status.AutoEllipsis = true;
        status.Height = Font.Height + 10;
        status.Padding = new Padding(6, 0, 6, 0);
        status.TextAlign = ContentAlignment.MiddleLeft;
        status.BorderStyle = BorderStyle.Fixed3D;

        Controls.Add(bar);
        Controls.Add(status);
        UpdateUi();
        ClientSize = new Size(bar.PreferredSize.Width, bar.PreferredSize.Height + status.Height);

        if (startFile != null) LoadFile(startFile);
    }

    // ---------- building the toolbar ----------
    ToolStripButton Button(string icon, string text, string tip, Action onClick)
    {
        ToolStripButton b = new ToolStripButton(text, Icons.Make(icon, bar.ImageScalingSize.Width), (s, e) => onClick());
        Style(b, tip);
        return b;
    }

    ToolStripDropDownButton MenuButton(string icon, string tip)
    {
        ToolStripDropDownButton b = new ToolStripDropDownButton();
        b.Image = Icons.Make(icon, bar.ImageScalingSize.Width);
        b.ShowDropDownArrow = false;
        Style(b, tip);
        return b;
    }

    static void Style(ToolStripItem b, string tip)
    {
        b.TextImageRelation = TextImageRelation.ImageAboveText;
        b.ImageScaling = ToolStripItemImageScaling.None;
        b.AutoToolTip = false;
        b.ToolTipText = tip;
        b.Padding = new Padding(4, 2, 4, 2);
    }

    void AddItem(ToolStripDropDownButton menu, string text, object value, Action<object> set)
    {
        ToolStripMenuItem mi = new ToolStripMenuItem(text);
        mi.Tag = value;
        mi.Click += (s, e) => { set(value); SettingsChanged(); };
        menu.DropDownItems.Add(mi);
    }

    // ---------- button actions ----------
    void OnOpen()
    {
        if (!ConfirmDiscard()) return;
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Filter = "Macro files (*.mak)|*.mak|All files (*.*)|*.*";
            d.InitialDirectory = StartFolder();
            if (d.ShowDialog(this) == DialogResult.OK) LoadFile(d.FileName);
        }
    }

    bool OnSave()
    {
        using (SaveFileDialog d = new SaveFileDialog())
        {
            d.Filter = "Macro files (*.mak)|*.mak";
            d.FileName = filePath != null ? Path.GetFileName(filePath) : "macro.mak";
            d.InitialDirectory = StartFolder();
            if (d.ShowDialog(this) != DialogResult.OK) return false;
            try
            {
                MakFile.Save(d.FileName, macro);
                filePath = d.FileName;
                dirty = false;
                message = "Saved";
                RememberFolder(filePath);
            }
            catch (Exception e) { MessageBox.Show(this, e.Message, "Could not save"); return false; }
        }
        UpdateUi();
        return true;
    }

    void OnPlay()
    {
        if (player != null) { player.Stop(); return; }   // Play turns into Stop while playing
        if (macro.Steps.Count == 0) { message = "Nothing to play: open or record a macro first"; UpdateUi(); return; }

        player = new Player();
        player.Speed = speed;
        player.Loops = loops;
        player.LoopPauseMs = loopPauseMs;
        // At Max speed a short macro loops thousands of times a second: post at most one refresh at a time.
        player.OnLoop = (cur, total) => { latestLoop = cur; if (Interlocked.Exchange(ref loopUiPending, 1) == 0) Ui(() => { loopUiPending = 0; currentLoop = latestLoop; UpdateUi(); }); };
        Player p = player;
        Macro m = macro;
        message = "";
        UpdateUi();
        if (hideWhilePlaying) Hide();

        Thread t = new Thread(() =>
        {
            string result;
            try { result = p.Play(m) ? "Finished" : "Stopped"; }
            catch (Exception e) { result = "Error: " + e.Message; }
            Ui(() => { player = null; message = result; if (hideWhilePlaying) Show(); UpdateUi(); });
        });
        t.IsBackground = true;
        t.Start();
    }

    // Opens the step editor. Its "Open in Notepad" button switches to editing the saved file as text.
    void OnEdit()
    {
        bool canUseNotepad = filePath != null && !dirty;
        using (EditorForm ed = new EditorForm(macro.Steps, FileName(), canUseNotepad, speed))
        {
            editorOpen = true;   // F8/F9 must not record or play while the editor (and its debugger) is open
            DialogResult r;
            try { r = ed.ShowDialog(this); } finally { editorOpen = false; }
            if (r == DialogResult.OK && ed.Changed)
            {
                macro.Steps = ed.Steps;
                dirty = true;
                message = "Edited: click Save to keep it";
                UpdateUi();
            }
            else if (r == DialogResult.Retry && ed.WantsNotepad) EditInNotepad();
        }
    }

    void EditInNotepad()
    {
        Process np = Process.Start("notepad.exe", "\"" + filePath + "\"");
        message = "Editing in Notepad: save and close Notepad to reload";
        UpdateUi();
        string path = filePath;
        Thread t = new Thread(() => { np.WaitForExit(); Ui(() => { if (filePath == path && !dirty && player == null && !recorder.IsRecording) LoadFile(path); }); });
        t.IsBackground = true;
        t.Start();
    }

    void OnStopKey()
    {
        if (player != null) player.Stop();
        StopRecording(false);
    }

    // ---------- helpers ----------
    void LoadFile(string path)
    {
        try
        {
            macro = MakFile.Load(path);
            filePath = path;
            RememberFolder(path);
            dirty = false;
            message = "Loaded";
            Rectangle scr = Screen.PrimaryScreen.Bounds;
            if (macro.ScreenW > 0 && (macro.ScreenW != scr.Width || macro.ScreenH != scr.Height))
                message = "Warning: recorded on " + macro.ScreenW + "x" + macro.ScreenH + ", this screen is " + scr.Width + "x" + scr.Height;
        }
        catch (Exception e) { MessageBox.Show(this, e.Message, "Could not open " + Path.GetFileName(path)); }
        UpdateUi();
    }

    // Returns false if the user cancels.
    bool ConfirmDiscard()
    {
        if (!dirty) return true;
        DialogResult r = MessageBox.Show(this, "Save changes to " + FileName() + "?", AppName, MessageBoxButtons.YesNoCancel);
        if (r == DialogResult.Cancel) return false;
        if (r == DialogResult.Yes) return OnSave();
        return true;
    }

    void AskLoops()
    {
        int n = AskNumber("How many times to play? (0 = forever)", loops);
        if (n >= 0) { loops = n; SettingsChanged(); }
    }

    void AskPause()
    {
        int n = AskNumber("Pause between loops, in milliseconds (1000 = 1 second):", loopPauseMs);
        if (n >= 0) { loopPauseMs = n; SettingsChanged(); }
    }

    // Returns -1 if cancelled or not a valid number.
    int AskNumber(string question, int current)
    {
        string s = Microsoft.VisualBasic.Interaction.InputBox(question, AppName, current.ToString());
        int n;
        if (s.Length == 0) return -1;
        if (!int.TryParse(s.Trim(), out n) || n < 0) { MessageBox.Show(this, "Please type a whole number, 0 or more.", AppName); return -1; }
        return n;
    }

    void ShowHelp()
    {
        MessageBox.Show(this,
            "F8   Record / stop recording\n" +
            "F9   Play / stop playing\n" +
            "F10  Stop anything (hold it if the window is hidden)\n\n" +
            "Ctrl+O  Open     Ctrl+S  Save     Ctrl+E  Edit\n\n" +
            "Macro files (.mak) are plain text: see doc/guide/USAGE.md and doc/guide/EDITOR_GUIDE.md.",
            AppName + ": help");
    }

    // A changed setting applies to this session only. It becomes the default for next time
    // only when the user picks Prefs > "Save settings as default" (user decision, 2026-12-10).
    void SettingsChanged() { UpdateUi(); }

    void SaveSettingsAsDefault()
    {
        settings.Speed = speed; settings.LoopPauseMs = loopPauseMs;   // loop count is never saved (safety)
        settings.TopMost = TopMost; settings.HideWhilePlaying = hideWhilePlaying; settings.SimplifyMoves = simplifyMoves;
        settings.Save();
        message = "Settings saved as default";
        UpdateUi();
    }

    // Where the Open/Save dialogs start: the last folder you opened or saved in (kept in Makro.ini),
    // or the Desktop the first time / when that folder no longer exists (user decision, 2026-12-10).
    string StartFolder()
    {
        if (!string.IsNullOrEmpty(settings.LastFolder) && Directory.Exists(settings.LastFolder)) return settings.LastFolder;
        return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    }

    void RememberFolder(string file)
    {
        string dir = Path.GetDirectoryName(Path.GetFullPath(file));
        if (dir == settings.LastFolder) return;
        settings.LastFolder = dir;
        settings.Save();
    }

    static string SpeedText(double s) { return Player.FormatSpeed(s); }

    void AskSpeed()
    {
        string s = Microsoft.VisualBasic.Interaction.InputBox(
            "Playback speed (e.g. 1.5 = one and a half times faster, 0.3 = slower, max = no waits).\n" +
            "Allowed: " + Player.MinSpeed + " to " + Player.MaxSpeed + ".", AppName, SpeedText(speed));
        if (s.Length == 0) return;   // cancelled
        double v;
        if (!Player.TryParseSpeed(s, out v))
        {
            MessageBox.Show(this, "'" + s + "' is not a valid speed. Type a number from 0.01 to 100, e.g. 1.5, or max.", AppName);
            return;
        }
        speed = v;
        SettingsChanged();
    }

    string FileName() { return filePath == null ? "(new macro)" : Path.GetFileName(filePath); }

    string Duration()
    {
        long ms = 0;
        foreach (Step s in macro.Steps) if (s.Kind == StepKind.Wait) ms += Player.ScaledWait(s.X, speed);
        TimeSpan t = TimeSpan.FromMilliseconds(ms);
        return ((int)t.TotalMinutes).ToString("00") + ":" + t.Seconds.ToString("00");
    }

    // Menu ticks: Windows draws the check mark tiny at high DPI (125%, 150%), so an active item also
    // gets a normal-size "✔" after its text (user feedback: "show that I use those settings").
    const string OnMark = "   ✔";
    static void SetOn(ToolStripMenuItem mi, bool on)
    {
        mi.Checked = on;
        string t = mi.Text.EndsWith(OnMark, StringComparison.Ordinal) ? mi.Text.Substring(0, mi.Text.Length - OnMark.Length) : mi.Text;
        mi.Text = on ? t + OnMark : t;
    }

    void UpdateUi()
    {
        bool playing = player != null;
        bool recording = recorder.IsRecording;
        bool busy = playing || recording;
        string loopText = loops == 0 ? "∞" : loops.ToString();
        string name = FileName() + (dirty ? " *" : "");

        Text = AppName + " – " + name + (playing ? " – Playing " + currentLoop + "/" + loopText : recording ? " – Recording" : "");
        // The active button turns into a Stop button; everything else is greyed out.
        btnPlay.Image = playing ? icoStop : icoPlay;
        btnPlay.Text = playing ? "Stop\nF9/F10" : "Play\nF9";
        btnRec.Image = recording ? icoStop : icoRec;
        btnRec.Text = recording ? "Stop\nF8/F10" : "Rec\nF8";
        btnPlay.Enabled = !recording;
        btnRec.Enabled = !playing;
        btnOpen.Enabled = btnSave.Enabled = btnEdit.Enabled = !busy;
        btnSpeed.Enabled = btnLoop.Enabled = btnPrefs.Enabled = !busy;
        btnSpeed.Text = "Speed\n" + SpeedText(speed);
        btnLoop.Text = "Loop\n×" + loopText;
        bool preset = false;
        foreach (ToolStripItem i in btnSpeed.DropDownItems)
        {
            ToolStripMenuItem mi = i as ToolStripMenuItem;
            if (mi == null || mi.Tag == null) continue;   // the "Custom speed..." item has no preset value
            SetOn(mi, (double)mi.Tag == speed);
            if (mi.Checked) preset = true;
        }
        miCustomSpeed.Text = preset ? "Custom speed..." : "Custom speed... (" + SpeedText(speed) + ")";
        SetOn(miCustomSpeed, !preset);
        bool presetLoops = false;
        foreach (ToolStripItem i in btnLoop.DropDownItems) { ToolStripMenuItem mi = i as ToolStripMenuItem; if (mi != null && mi.Tag != null) { SetOn(mi, (int)mi.Tag == loops); if (mi.Checked) presetLoops = true; } }
        miCustomLoops.Text = presetLoops ? "Custom count..." : "Custom count... (" + loops + ")";
        SetOn(miCustomLoops, !presetLoops);
        SetOn(miTopMost, TopMost);
        SetOn(miHide, hideWhilePlaying);
        SetOn(miSimplify, simplifyMoves);

        if (recording)
        {
            status.BackColor = Color.FromArgb(255, 205, 205);   // red = recording
            status.Text = "● Recording…  " + recorder.Count + " steps  ·  press F8 / F10 or click Stop to end";
        }
        else if (playing)
        {
            status.BackColor = Color.FromArgb(200, 240, 200);   // green = playing
            status.Text = "▶ Playing " + name + "  ·  loop " + currentLoop + "/" + loopText + "  ·  press F9 / F10 to stop";
        }
        else
        {
            status.BackColor = SystemColors.Control;
            status.Text = "📄 " + name + "  ·  " + macro.Steps.Count + " steps  ·  " + Duration() + "  ·  " + message;
        }
    }

    // ---------- recording ----------
    void OnRec(bool byButton)
    {
        if (player != null) return;
        if (recorder.IsRecording) { StopRecording(byButton); return; }
        if (!ConfirmDiscard()) return;
        recorder.Simplify = simplifyMoves;
        try { recorder.Start(); }
        catch (Exception e) { MessageBox.Show(this, e.Message, "Could not start recording"); return; }
        recTimer.Start();
        UpdateUi();
    }

    // byButton: stopped by clicking our Stop button, so the mouse trip to it is not kept.
    void StopRecording(bool byButton)
    {
        if (!recorder.IsRecording) return;
        recTimer.Stop();
        macro = recorder.Stop(byButton);
        filePath = null;
        dirty = macro.Steps.Count > 0;
        message = macro.Steps.Count > 0 ? "Recorded: click Save to keep it" : "Nothing was recorded";
        UpdateUi();
    }

    // Run on the UI thread (safe to call from the player thread).
    void Ui(Action a)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke(a); } catch (InvalidOperationException) { }
    }

    // ---------- Windows plumbing ----------
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        string failed = Hotkeys.RegisterAll(Handle);
        if (failed.Length > 0) message = "Hotkey(s) " + failed + " are used by another program; use the buttons";
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Hotkeys.WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (editorOpen && id != Hotkeys.Stop) return;
            if (id == Hotkeys.Rec) OnRec(false);
            else if (id == Hotkeys.Play && !recorder.IsRecording) OnPlay();
            else if (id == Hotkeys.Stop) OnStopKey();
            return;
        }
        base.WndProc(ref m);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (player == null && !recorder.IsRecording)
        {
            if (keyData == (Keys.Control | Keys.O)) { OnOpen(); return true; }
            if (keyData == (Keys.Control | Keys.S)) { OnSave(); return true; }
            if (keyData == (Keys.Control | Keys.E)) { OnEdit(); return true; }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // True while handling input that our own Player sent (a macro click on the Stop button or the X, or its Alt+F4):
    // that must not stop or close anything, only the user's real input may.
    static bool FromPlayback() { return GetMessageExtraInfo() == (IntPtr)InputTag.Magic; }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetMessageExtraInfo();

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (player != null && e.CloseReason == CloseReason.UserClosing && FromPlayback()) { e.Cancel = true; return; }
        if (player != null) player.Stop();
        StopRecording(true);          // keep what was recorded so far; ConfirmDiscard offers to save it
        if (!ConfirmDiscard()) { e.Cancel = true; return; }
        Hotkeys.UnregisterAll(Handle);
        base.OnFormClosing(e);
    }
}
