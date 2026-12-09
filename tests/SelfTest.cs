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

    static void Expect(List<Step> steps, string expected, string what)
    {
        List<string> lines = new List<string>();
        foreach (Step s in steps) lines.Add(s.ToString());
        string got = string.Join("|", lines.ToArray());
        Check(got == expected, what + "\n    got:      " + got + "\n    expected: " + expected);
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

        // 5b. Custom speed typed by the user
        string[] goodSpeeds = { "1.5", "1,5", "1.5x", " 2X ", "0.3", "0.01", "100", "max", "MAX", "0", "3" };
        double[] goodValues = { 1.5, 1.5, 1.5, 2, 0.3, 0.01, 100, 0, 0, 0, 3 };
        for (int i = 0; i < goodSpeeds.Length; i++)
        {
            double v;
            Check(Player.TryParseSpeed(goodSpeeds[i], out v) && v == goodValues[i], "speed '" + goodSpeeds[i] + "' -> " + goodValues[i] + " (got " + v + ")");
        }
        foreach (string bad in new string[] { "", "abc", "-1", "0.001", "101", "1.5.2", "x", "NaN", null })
        {
            double v;
            Check(!Player.TryParseSpeed(bad, out v), "speed '" + bad + "' must be rejected");
        }
        Check(Player.FormatSpeed(1.5) == "1.5x" && Player.FormatSpeed(0.25) == "0.25x" && Player.FormatSpeed(2) == "2x"
              && Player.FormatSpeed(0) == "Max" && Player.FormatSpeed(1.0 / 3) == "0.33x", "speed labels");
        Check(Player.ScaledWait(1000, 1.5) == 667, "1.5x wait");

        // 6. Real playback timing + loop count (wait-only macro, sends no input)
        Macro w = MakFile.Parse("wait 400");
        TimePlay(w, 1, 1, 400);
        TimePlay(w, 2, 1, 200);
        TimePlay(w, 2, 3, 600);
        TimePlay(w, 0, 5, 0);

        // 7. Every key code 1..254 gets a name that reads back to the same code (unnamed ones become "vkNNN")
        for (int vk = 1; vk < 255; vk++)
            Check(KeyNames.ToVk(KeyNames.FromVk(vk)) == vk, "key code " + vk + " -> '" + KeyNames.FromVk(vk) + "' must read back");
        Check(KeyNames.ToVk("vk7") == 7 && KeyNames.ToVk("vk0") == -1 && KeyNames.ToVk("vk300") == -1 && KeyNames.ToVk("vk07") == -1, "vkNNN names");

        // 8. RecordBuilder: input events -> steps
        RecordBuilder b = new RecordBuilder(0);
        b.MoveIntervalMs = 10;
        b.Move(0, 10, 10);            // written
        b.Move(5, 11, 11);            // too soon: kept as pending
        b.Move(8, 12, 12);            // too soon: replaces pending
        b.Move(20, 13, 13);           // written, pending dropped
        Expect(b.Finish(false), "move 10 10|wait 20|move 13 13", "moves are thinned");

        b = new RecordBuilder(0);
        b.Move(0, 1, 1);
        b.Move(3, 5, 5);              // pending
        b.Button(10, "left", true, 6, 6);
        b.Button(90, "left", false, 6, 6);
        Expect(b.Finish(false), "move 1 1|wait 3|move 5 5|wait 7|move 6 6|click left down|wait 80|click left up", "click flushes pending move, no duplicate move");

        b = new RecordBuilder(100);   // recording started at t=100
        b.Wheel(150, 0, 60, 0, 0);    // half a notch: nothing yet
        b.Wheel(160, 0, 60, 0, 0);    // now one full notch up
        b.Wheel(170, 0, -240, 0, 0);  // two notches down
        Expect(b.Finish(false), "wait 60|move 0 0|scroll 0 1|wait 10|scroll 0 -2", "wheel adds up small steps");

        b = new RecordBuilder(0);
        b.Key(0, 0xA2, true);         // left ctrl
        b.Key(40, 0x43, true);
        b.Key(60, 0x43, false);
        b.Key(70, 0xA2, false);
        Expect(b.Finish(false), "key down lctrl|wait 40|key down c|wait 20|key up c|wait 10|key up lctrl", "keys");

        b = new RecordBuilder(0);
        b.Button(0, "right", true, 50, 60);
        b.Button(30, "right", false, 50, 60);
        b.Move(100, 400, 400);        // the trip to our Stop button
        b.Move(200, 500, 500);
        Expect(b.Finish(true), "move 50 60|click right down|wait 30|click right up", "trailing moves dropped when stopped by button");

        b = new RecordBuilder(0);
        b.Move(0, 1, 1);
        b.Move(4, 2, 2);              // pending, then stopped by hotkey: kept
        Expect(b.Finish(false), "move 1 1|wait 4|move 2 2", "pending move kept when stopped by hotkey");

        // 9b. Single-line parsing used by the step editor
        Check(MakFile.ParseStep("  wait 250").ToString() == "wait 250", "ParseStep ok");
        Check(MakFile.ParseStep("type  two  spaces").ToString() == "type  two  spaces", "ParseStep keeps type text");
        foreach (string bad in new string[] { "", "   ", "# comment", "jump 1", "wait", "click left hold" })
        {
            try { MakFile.ParseStep(bad); Check(false, "ParseStep should reject '" + bad + "'"); }
            catch (FormatException) { Check(true, ""); }
        }

        // 9c. Which move gives a line its screen position (editor "Show / Go there")
        List<Step> ps = MakFile.Parse("wait 10\nmove 5 6\nclick left down\nwait 3\nclick left up\nmove 7 8\nkey press a").Steps;
        Check(StepTools.PositionIndex(ps, 0) == -1, "no move above line 1");
        Check(StepTools.PositionIndex(ps, 1) == 1, "a move is its own position");
        Check(StepTools.PositionIndex(ps, 2) == 1 && StepTools.PositionIndex(ps, 4) == 1, "click uses the move above");
        Check(StepTools.PositionIndex(ps, 6) == 5, "nearest move above wins");
        Check(StepTools.PositionIndex(ps, 99) == 5, "index past the end is clamped");

        // 9d. Debug runner (wait-only macros: no real input is sent)
        List<Step> dbg = MakFile.Parse("wait 50\nwait 50\nwait 50\nwait 50\nwait 50").Steps;
        StepRunner sr = new StepRunner();
        sr.Speed = 1;
        HashSet<Step> bp = new HashSet<Step>();
        bp.Add(dbg[3]);
        System.Diagnostics.Stopwatch dsw = System.Diagnostics.Stopwatch.StartNew();
        int stopAt = sr.RunToBreak(dbg, 0, bp, null);
        long dms = dsw.ElapsedMilliseconds;
        Check(stopAt == 3 && sr.PauseReason == "Breakpoint", "run stops before the breakpoint line (got " + stopAt + ", " + sr.PauseReason + ")");
        Check(dms >= 145 && dms < 300, "run keeps waits: 3 x 50 ms (took " + dms + ")");
        Check(sr.RunToBreak(dbg, 3, bp, null) == 5 && sr.PauseReason == null, "starting ON a breakpoint runs past it to the end");
        bp.Add(dbg[0]);
        Check(sr.RunToBreak(dbg, 0, bp, null) == 3, "breakpoint on the start line is ignored");
        List<int> seen = new List<int>();
        sr.RunToBreak(dbg, 2, new HashSet<Step>(), i => seen.Add(i));
        Check(string.Join(",", seen.ConvertAll(x => x.ToString()).ToArray()) == "3,4,5", "progress reports each next line");
        sr.SkipWaits = true;
        dsw = System.Diagnostics.Stopwatch.StartNew();
        Check(sr.StepOne(dbg[0]) && dsw.ElapsedMilliseconds < 30, "step skips waits when SkipWaits is on");
        sr.SkipWaits = false;
        dsw = System.Diagnostics.Stopwatch.StartNew();
        Check(sr.StepOne(dbg[0]) && dsw.ElapsedMilliseconds >= 45, "step keeps waits when SkipWaits is off");
        sr.Guard = s => "not allowed";
        Check(!sr.StepOne(dbg[0]) && sr.PauseReason == "not allowed", "guard refuses a step");
        Check(sr.RunToBreak(dbg, 1, new HashSet<Step>(), null) == 1 && sr.PauseReason == "not allowed", "guard pauses a run before the line");
        Check(sr.HeldText() == "", "nothing held");

        // 9. A recording saves and loads back unchanged
        Macro rec = new Macro();
        b = new RecordBuilder(0);
        b.Move(0, 3, 4); b.Key(5, 0x20, true); b.Key(9, 0x20, false); b.Key(12, 0xBC, true);
        rec.Steps = b.Finish(false);
        Check(MakFile.Write(MakFile.Parse(MakFile.Write(rec))) == MakFile.Write(rec), "recorded macro round-trips through .mak");

        Console.WriteLine("passed " + passed + ", failed " + failed);
        return failed == 0 ? 0 : 1;
    }
}
