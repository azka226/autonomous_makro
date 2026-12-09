// Small console test, no framework. Run: output\SelfTest.exe  (exit code 0 = all passed)
using System;
using System.Collections.Generic;

static class SelfTest
{
    static int failed = 0, passed = 0;

    static void Check(bool ok, string what)
    {
        if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + what); }
    }

    static void ExpectError(string text, string mustContain)
    {
        try { MakFile.Parse(text); Check(false, "no error for: " + text); }
        catch (FormatException e) { Check(e.Message.Contains(mustContain), "error '" + e.Message + "' should contain '" + mustContain + "'"); }
    }

    static void TimePlay(Macro m, double speed, int loops, int expectMs)
    {
        Player p = new Player();
        p.Speed = speed; p.Loops = loops;
        int seen = 0;
        p.OnLoop = delegate(int cur, int total) { seen = cur; };
        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        bool done = p.Play(m);
        long ms = sw.ElapsedMilliseconds;
        Console.WriteLine("  play speed " + speed + " loops " + loops + ": " + ms + " ms (expected ~" + expectMs + ")");
        Check(done && seen == loops, "finished all " + loops + " loops (saw " + seen + ")");
        Check(ms >= expectMs - 5 && ms <= expectMs + 100, "timing speed " + speed + " loops " + loops);
    }

    static int Main()
    {
        // 1. Round-trip: write -> parse gives the same steps and screen size
        Macro m = new Macro();
        m.ScreenW = 1920; m.ScreenH = 1080;
        m.Steps.Add(Step.Wait(250));
        m.Steps.Add(Step.Move(812, 440));
        m.Steps.Add(Step.Click("left", "down"));
        m.Steps.Add(Step.Click("right", "press"));
        m.Steps.Add(Step.Scroll(0, -3));
        m.Steps.Add(Step.Key("down", "ctrl"));
        m.Steps.Add(Step.Key("press", "c"));
        m.Steps.Add(Step.Type("Hello  world  "));
        string text = MakFile.Write(m);
        Macro back = MakFile.Parse(text);
        Check(back.ScreenW == 1920 && back.ScreenH == 1080, "screen size round-trip");
        Check(back.Steps.Count == m.Steps.Count, "step count round-trip");
        for (int i = 0; i < m.Steps.Count && i < back.Steps.Count; i++)
            Check(back.Steps[i].ToString() == m.Steps[i].ToString(), "step " + i + ": " + back.Steps[i] + " vs " + m.Steps[i]);
        Check(MakFile.Write(back) == text, "write(parse(text)) == text");

        // 2. Comments, blank lines, extra spaces, upper case are accepted
        Macro c = MakFile.Parse("# comment\r\n\r\n  WAIT   10 \n\tclick LEFT up\n");
        Check(c.Steps.Count == 2 && c.Steps[0].ToString() == "wait 10" && c.Steps[1].ToString() == "click left up", "comments/blank/case");

        // 3. Bad lines give the line number
        ExpectError("wait 10\njump 1 2", "Line 2: unknown command");
        ExpectError("wait abc", "Line 1: 'abc' is not a whole number");
        ExpectError("wait -5", "wait must be 0 or more");
        ExpectError("move 10", "move needs 2 value(s)");
        ExpectError("click left hold", "must be one of: down, up, press");
        ExpectError("key press nokey", "unknown key name");
        ExpectError("key press 17", "unknown key name");
        ExpectError("type", "type needs some text");

        // 4. Key names <-> virtual-key codes
        Check(KeyNames.ToVk("ctrl") == 0x11, "ctrl");
        Check(KeyNames.ToVk("a") == 0x41, "a");
        Check(KeyNames.ToVk("1") == 0x31, "1");
        Check(KeyNames.ToVk("f5") == 0x74, "f5");
        Check(KeyNames.ToVk("enter") == 0x0D, "enter");
        Check(KeyNames.ToVk("Control") == -1, "modifier flag rejected");
        Check(KeyNames.FromVk(0x11) == "ctrl", "FromVk ctrl");
        Check(KeyNames.FromVk(0x31) == "1", "FromVk 1");
        Check(KeyNames.FromVk(0x41) == "a", "FromVk a");
        Check(KeyNames.FromVk(0x74) == "f5", "FromVk f5");
        for (int vk = 1; vk < 255; vk++)   // every name we write must read back to the same key
        {
            string n = KeyNames.FromVk(vk);
            int r = KeyNames.ToVk(n);
            if (r != -1) Check(r == vk || KeyNames.FromVk(r) == n, "vk " + vk + " -> '" + n + "' -> " + r);
        }

        // 5. Speed math: only waits are scaled
        Check(Player.ScaledWait(1000, 1) == 1000, "1x");
        Check(Player.ScaledWait(1000, 2) == 500, "2x");
        Check(Player.ScaledWait(1000, 0.5) == 2000, "0.5x");
        Check(Player.ScaledWait(1000, 0.25) == 4000, "0.25x");
        Check(Player.ScaledWait(1000, 0) == 0, "max speed = no wait");
        Check(Player.ScaledWait(5, 10) == 1, "rounding");

        // 6. Real playback timing + loop count (wait-only macro, sends no input)
        Macro w = MakFile.Parse("wait 400");
        TimePlay(w, 1, 1, 400);
        TimePlay(w, 2, 1, 200);
        TimePlay(w, 2, 3, 600);
        TimePlay(w, 0, 5, 0);

        Console.WriteLine("passed " + passed + ", failed " + failed);
        return failed == 0 ? 0 : 1;
    }
}
