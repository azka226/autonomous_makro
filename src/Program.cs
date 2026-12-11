// Entry point: makes the app DPI-aware (so click positions match real pixels), then opens the main window.
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Program
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    // Normal start: Makro.exe
    // Play without window: Makro.exe play <file.mak> [speed] [loops]   (exit code 0 = finished, 1 = stopped, 2 = error)
    [STAThread]
    static int Main(string[] args)
    {
        SetProcessDPIAware();
        if (args.Length >= 2 && args[0] == "play") return PlayFromCommandLine(args);
        RunWindow(args.Length == 1 ? args[0] : null);   // Makro.exe file.mak opens that file
        return 0;
    }

    static int PlayFromCommandLine(string[] args)
    {
        try
        {
            Player p = new Player();
            if (args.Length >= 3) p.Speed = double.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture);
            if (args.Length >= 4) p.Loops = int.Parse(args[3]);
            if (p.Loops < 0) throw new ArgumentException("Loops must be 0 (forever) or more, not " + p.Loops + ".");
            return p.Play(MakFile.Load(args[1])) ? 0 : 1;
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, "Autonomous Makro");
            return 2;
        }
    }

    static void RunWindow(string startFile)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm(startFile));
    }
}
