// Makro.ini: remembers the settings between runs. Plain "key=value" lines, editable in Notepad.
// Lives next to Makro.exe (portable). If that folder is read-only, falls back to %APPDATA%\AutonomousMakro\.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

class Settings
{
    public double Speed = 1;
    public int LoopPauseMs = 0;
    public bool TopMost = true;
    public bool HideWhilePlaying = false;
    public bool SimplifyMoves = true;
    public string LastFolder = "";

    static string PortablePath { get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "Makro.ini"); } }
    static string AppDataPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AutonomousMakro", "Makro.ini"); } }

    public static Settings Load()
    {
        Settings s = new Settings();
        string path = File.Exists(PortablePath) ? PortablePath : File.Exists(AppDataPath) ? AppDataPath : null;
        if (path == null) return s;   // first run: defaults, no file created yet
        try
        {
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim().ToLowerInvariant(), v = line.Substring(eq + 1).Trim();
                double d; int n;
                if (k == "speed" && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && d >= 0 && d <= 100) s.Speed = d;
                else if (k == "looppausems" && int.TryParse(v, out n) && n >= 0) s.LoopPauseMs = n;
                else if (k == "topmost") s.TopMost = v == "1";
                else if (k == "hidewhileplaying") s.HideWhilePlaying = v == "1";
                else if (k == "simplifymoves") s.SimplifyMoves = v == "1";
                else if (k == "lastfolder") s.LastFolder = v;
            }
        }
        catch (IOException) { }   // unreadable file: just use defaults
        return s;
    }

    public void Save()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# Autonomous Makro settings (key=value). Delete this file to reset.");
        sb.AppendLine("speed=" + Speed.ToString(CultureInfo.InvariantCulture));
        sb.AppendLine("loopPauseMs=" + LoopPauseMs);
        sb.AppendLine("topMost=" + (TopMost ? 1 : 0));
        sb.AppendLine("hideWhilePlaying=" + (HideWhilePlaying ? 1 : 0));
        sb.AppendLine("simplifyMoves=" + (SimplifyMoves ? 1 : 0));
        sb.AppendLine("lastFolder=" + LastFolder);
        string text = sb.ToString();
        try { File.WriteAllText(PortablePath, text, new UTF8Encoding(false)); }
        catch (Exception)   // e.g. C:\Program Files is read-only
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AppDataPath));
                File.WriteAllText(AppDataPath, text, new UTF8Encoding(false));
            }
            catch (Exception) { }   // settings are a convenience; never crash over them
        }
    }
}
