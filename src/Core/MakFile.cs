// Read and write .mak macro files (plain text, one step per line). Format: see doc/plan/PLAN.md section 3.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

class Macro
{
    public List<Step> Steps = new List<Step>();
    public int ScreenW, ScreenH;   // screen size when recorded (0 = unknown)
}

static class MakFile
{
    public static Macro Load(string path) { return Parse(File.ReadAllText(path, Encoding.UTF8)); }

    public static void Save(string path, Macro m) { File.WriteAllText(path, Write(m), new UTF8Encoding(false)); }

    public static string Write(Macro m)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# Autonomous Makro v1");
        if (m.ScreenW > 0) sb.AppendLine("# screen " + m.ScreenW + "x" + m.ScreenH);
        foreach (Step s in m.Steps) sb.AppendLine(s.ToString());
        return sb.ToString();
    }

    // Throws FormatException("Line N: ...") on the first bad line, so nothing is guessed.
    public static Macro Parse(string text)
    {
        Macro m = new Macro();
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("#")) { ReadScreen(line, m); continue; }
            try { m.Steps.Add(ParseLine(lines[i].TrimStart())); }
            catch (FormatException e) { throw new FormatException("Line " + (i + 1) + ": " + e.Message + "  -> " + line); }
        }
        return m;
    }

    static void ReadScreen(string line, Macro m)
    {
        // "# screen 1920x1080"
        string[] p = line.Substring(1).Trim().Split(' ');
        if (p.Length != 2 || p[0] != "screen") return;
        string[] wh = p[1].Split('x');
        int w, h;
        if (wh.Length == 2 && int.TryParse(wh[0], out w) && int.TryParse(wh[1], out h)) { m.ScreenW = w; m.ScreenH = h; }
    }

    // One step from one line (used by the editor). Throws FormatException with the reason.
    public static Step ParseStep(string line)
    {
        if (line == null || line.Trim().Length == 0 || line.Trim().StartsWith("#"))
            throw new FormatException("type a step, e.g. wait 500");
        return ParseLine(line.TrimStart());
    }

    static Step ParseLine(string line)
    {
        string[] p = line.Trim().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        string cmd = p[0].ToLowerInvariant();
        switch (cmd)
        {
            case "wait":
                Count(p, 2);
                int ms = Int(p[1]);
                if (ms < 0) throw new FormatException("wait must be 0 or more");
                return Step.Wait(ms);
            case "move":
                Count(p, 3);
                return Step.Move(Int(p[1]), Int(p[2]));
            case "click":
                Count(p, 3);
                return Step.Click(OneOf(p[1], "left", "right", "middle"), OneOf(p[2], "down", "up", "press"));
            case "scroll":
                Count(p, 3);
                return Step.Scroll(Int(p[1]), Int(p[2]));
            case "key":
                Count(p, 3);
                string action = OneOf(p[1], "down", "up", "press");
                string name = p[2].ToLowerInvariant();
                if (KeyNames.ToVk(name) < 0) throw new FormatException("unknown key name '" + p[2] + "'");
                return Step.Key(action, name);
            case "type":
                // everything after "type " is the text, spaces kept
                if (line.Length <= 5) throw new FormatException("type needs some text");
                return Step.Type(line.Substring(5).TrimEnd('\r'));
            default:
                throw new FormatException("unknown command '" + p[0] + "'");
        }
    }

    static void Count(string[] p, int n)
    {
        if (p.Length != n) throw new FormatException(p[0] + " needs " + (n - 1) + " value(s)");
    }

    static int Int(string s)
    {
        int v;
        if (!int.TryParse(s, out v)) throw new FormatException("'" + s + "' is not a whole number");
        return v;
    }

    static string OneOf(string s, params string[] allowed)
    {
        string low = s.ToLowerInvariant();
        foreach (string a in allowed) if (a == low) return low;
        throw new FormatException("'" + s + "' must be one of: " + string.Join(", ", allowed));
    }
}
