// Main window: one row of big icon buttons (see doc/GUI_PLAN.md) + a status line showing the current .mak file.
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
    string message = "Ready";

    ToolStrip bar;
    ToolStripButton btnOpen, btnSave, btnRec, btnPlay, btnEdit;
    ToolStripDropDownButton btnSpeed, btnLoop, btnPrefs;
    ToolStripMenuItem miTopMost, miHide;
    Label status;
    Bitmap icoPlay, icoStop;

    public MainForm(string startFile)
    {
        Text = AppName;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        KeyPreview = true;
        settings = Settings.Load();
        speed = settings.Speed; loops = settings.Loops; loopPauseMs = settings.LoopPauseMs;
        hideWhilePlaying = settings.HideWhilePlaying; TopMost = settings.TopMost;

        int icon;
        using (Graphics g = CreateGraphics()) icon = (int)(32 * g.DpiX / 96);
        icoPlay = Icons.Make("play", icon);
        icoStop = Icons.Make("stop", icon);

        bar = new ToolStrip();
        bar.GripStyle = ToolStripGripStyle.Hidden;
        bar.ImageScalingSize = new Size(icon, icon);
        bar.CanOverflow = false;
        bar.Padding = new Padding(4);
        bar.RenderMode = ToolStripRenderMode.System;

        btnOpen = Button("open", "Open\nCtrl+O", "Open a .mak macro file", OnOpen);
        btnSave = Button("save", "Save\nCtrl+S", "Save the macro as a .mak file", () => OnSave());
        btnRec = Button("rec", "Rec\nF8", "Record mouse and keyboard (F8). Press F8 or F10 to stop.", OnRec);
        btnPlay = Button("play", "Play\nF9", "Play the macro (F9). Press F9 or F10 to stop.", OnPlay);
        btnEdit = Button("edit", "Edit\nCtrl+E", "Edit the steps in Notepad; the macro reloads when Notepad closes", OnEdit);

        btnSpeed = MenuButton("speed", "Choose the playback speed");
        foreach (double s in new double[] { 0.25, 0.5, 1, 2, 5, 10, 0 })
            AddItem(btnSpeed, SpeedText(s), s, (v) => { speed = (double)v; });

        btnLoop = MenuButton("loop", "Play once, an exact number of times, or forever");
        foreach (int n in new int[] { 1, 2, 5, 10, 0 })
            AddItem(btnLoop, n == 1 ? "Once" : n == 0 ? "Forever (until F10)" : n + " times", n, (v) => { loops = (int)v; });
        btnLoop.DropDownItems.Add(new ToolStripSeparator());
        btnLoop.DropDownItems.Add("Custom count...", null, (s, e) => AskLoops());
        btnLoop.DropDownItems.Add("Pause between loops...", null, (s, e) => AskPause());

        btnPrefs = MenuButton("prefs", "Preferences and help");
        btnPrefs.Text = "Prefs\n ";
        miTopMost = new ToolStripMenuItem("Always on top", null, (s, e) => { TopMost = !TopMost; SettingsChanged(); });
        miHide = new ToolStripMenuItem("Hide window while playing", null, (s, e) => { hideWhilePlaying = !hideWhilePlaying; SettingsChanged(); });
        btnPrefs.DropDownItems.Add(miTopMost);
        btnPrefs.DropDownItems.Add(miHide);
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
            if (Directory.Exists(settings.LastFolder)) d.InitialDirectory = settings.LastFolder;
            if (d.ShowDialog(this) == DialogResult.OK) LoadFile(d.FileName);
        }
    }

    bool OnSave()
    {
        using (SaveFileDialog d = new SaveFileDialog())
        {
            d.Filter = "Macro files (*.mak)|*.mak";
            d.FileName = filePath != null ? Path.GetFileName(filePath) : "macro.mak";
            if (filePath != null) d.InitialDirectory = Path.GetDirectoryName(filePath);
            else if (Directory.Exists(settings.LastFolder)) d.InitialDirectory = settings.LastFolder;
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

    void OnRec()
    {
        // TODO build step 4: start/stop the Recorder here.
        message = "Recording is not built yet (build step 4)";
        UpdateUi();
    }

    void OnPlay()
    {
        if (player != null) { player.Stop(); return; }   // Play turns into Stop while playing
        if (macro.Steps.Count == 0) { message = "Nothing to play: open or record a macro first"; UpdateUi(); return; }

        player = new Player();
        player.Speed = speed;
        player.Loops = loops;
        player.LoopPauseMs = loopPauseMs;
        player.OnLoop = (cur, total) => Ui(() => { currentLoop = cur; UpdateUi(); });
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

    void OnEdit()
    {
        if (filePath == null || dirty)
        {
            message = "Save the macro first; Edit opens the saved file in Notepad";
            UpdateUi();
            return;
        }
        Process np = Process.Start("notepad.exe", "\"" + filePath + "\"");
        message = "Editing in Notepad: save and close Notepad to reload";
        UpdateUi();
        string path = filePath;
        Thread t = new Thread(() => { np.WaitForExit(); Ui(() => { if (filePath == path && player == null) LoadFile(path); }); });
        t.IsBackground = true;
        t.Start();
    }

    void OnStopKey()
    {
        if (player != null) player.Stop();
        // TODO build step 4: also stop the Recorder.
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
            "Macro files (.mak) are plain text: see doc/USAGE.md.",
            AppName + ": help");
    }

    // Writes Makro.ini right away, so a crash or power loss doesn't lose the change.
    void SettingsChanged()
    {
        settings.Speed = speed; settings.Loops = loops; settings.LoopPauseMs = loopPauseMs;
        settings.TopMost = TopMost; settings.HideWhilePlaying = hideWhilePlaying;
        settings.Save();
        UpdateUi();
    }

    void RememberFolder(string file)
    {
        string dir = Path.GetDirectoryName(Path.GetFullPath(file));
        if (dir == settings.LastFolder) return;
        settings.LastFolder = dir;
        settings.Save();
    }

    static string SpeedText(double s) { return s <= 0 ? "Max" : s + "x"; }

    string FileName() { return filePath == null ? "(new macro)" : Path.GetFileName(filePath); }

    string Duration()
    {
        long ms = 0;
        foreach (Step s in macro.Steps) if (s.Kind == StepKind.Wait) ms += Player.ScaledWait(s.X, speed);
        TimeSpan t = TimeSpan.FromMilliseconds(ms);
        return ((int)t.TotalMinutes).ToString("00") + ":" + t.Seconds.ToString("00");
    }

    void UpdateUi()
    {
        bool playing = player != null;
        string loopText = loops == 0 ? "∞" : loops.ToString();
        string name = FileName() + (dirty ? " *" : "");

        Text = AppName + " – " + name + (playing ? " – Playing " + currentLoop + "/" + loopText : "");
        btnPlay.Image = playing ? icoStop : icoPlay;
        btnPlay.Text = playing ? "Stop\nF9/F10" : "Play\nF9";
        btnOpen.Enabled = btnSave.Enabled = btnRec.Enabled = btnEdit.Enabled = !playing;
        btnSpeed.Enabled = btnLoop.Enabled = btnPrefs.Enabled = !playing;
        btnSpeed.Text = "Speed\n" + SpeedText(speed);
        btnLoop.Text = "Loop\n×" + loopText;
        foreach (ToolStripItem i in btnSpeed.DropDownItems) { ToolStripMenuItem mi = i as ToolStripMenuItem; if (mi != null) mi.Checked = (double)mi.Tag == speed; }
        foreach (ToolStripItem i in btnLoop.DropDownItems) { ToolStripMenuItem mi = i as ToolStripMenuItem; if (mi != null && mi.Tag != null) mi.Checked = (int)mi.Tag == loops; }
        miTopMost.Checked = TopMost;
        miHide.Checked = hideWhilePlaying;

        string state = playing ? "▶ Playing loop " + currentLoop + "/" + loopText + ". Press F9 or F10 to stop" : message;
        status.Text = "📄 " + name + "  ·  " + macro.Steps.Count + " steps  ·  " + Duration() + "  ·  " + state;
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
            if (id == Hotkeys.Rec && player == null) OnRec();
            else if (id == Hotkeys.Play) OnPlay();
            else if (id == Hotkeys.Stop) OnStopKey();
            return;
        }
        base.WndProc(ref m);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (player == null)
        {
            if (keyData == (Keys.Control | Keys.O)) { OnOpen(); return true; }
            if (keyData == (Keys.Control | Keys.S)) { OnSave(); return true; }
            if (keyData == (Keys.Control | Keys.E)) { OnEdit(); return true; }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (player != null) player.Stop();
        if (!ConfirmDiscard()) { e.Cancel = true; return; }
        Hotkeys.UnregisterAll(Handle);
        base.OnFormClosing(e);
    }
}
