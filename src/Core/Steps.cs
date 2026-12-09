// The step types of a macro, and how each one looks as a line in a .mak file.
// One small class for all kinds keeps the code short; which fields are used depends on Kind.
using System;
using System.Collections.Generic;
using System.Windows.Forms;

enum StepKind { Wait, Move, Click, Scroll, Key, Type }

class Step
{
    public StepKind Kind;
    public int X, Y;        // Wait: X = milliseconds. Move: position. Scroll: X = dx, Y = dy (wheel notches).
    public string Button;   // Click: left / right / middle
    public string Action;   // Click and Key: down / up / press
    public string Name;     // Key: key name, e.g. "ctrl", "a", "f5"
    public string Text;     // Type: text to type

    public static Step Wait(int ms) { Step s = new Step(); s.Kind = StepKind.Wait; s.X = ms; return s; }
    public static Step Move(int x, int y) { Step s = new Step(); s.Kind = StepKind.Move; s.X = x; s.Y = y; return s; }
    public static Step Click(string button, string action) { Step s = new Step(); s.Kind = StepKind.Click; s.Button = button; s.Action = action; return s; }
    public static Step Scroll(int dx, int dy) { Step s = new Step(); s.Kind = StepKind.Scroll; s.X = dx; s.Y = dy; return s; }
    public static Step Key(string action, string name) { Step s = new Step(); s.Kind = StepKind.Key; s.Action = action; s.Name = name; return s; }
    public static Step Type(string text) { Step s = new Step(); s.Kind = StepKind.Type; s.Text = text; return s; }

    // The .mak line for this step.
    public override string ToString()
    {
        switch (Kind)
        {
            case StepKind.Wait: return "wait " + X;
            case StepKind.Move: return "move " + X + " " + Y;
            case StepKind.Click: return "click " + Button + " " + Action;
            case StepKind.Scroll: return "scroll " + X + " " + Y;
            case StepKind.Key: return "key " + Action + " " + Name;
            default: return "type " + Text;
        }
    }
}

// Key names used in .mak files <-> Windows virtual-key codes.
static class KeyNames
{
    // Friendly names. Anything else uses the System.Windows.Forms.Keys name, e.g. "a", "f5", "tab", "home".
    static readonly Dictionary<string, int> Aliases = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        { "ctrl", 0x11 }, { "lctrl", 0xA2 }, { "rctrl", 0xA3 },
        { "shift", 0x10 }, { "lshift", 0xA0 }, { "rshift", 0xA1 },
        { "alt", 0x12 }, { "lalt", 0xA4 }, { "ralt", 0xA5 },
        { "win", 0x5B }, { "rwin", 0x5C },
        { "enter", 0x0D }, { "esc", 0x1B }, { "backspace", 0x08 }, { "del", 0x2E },
    };

    // Returns the virtual-key code, or -1 if the name is unknown.
    public static int ToVk(string name)
    {
        if (string.IsNullOrEmpty(name)) return -1;
        int vk;
        if (Aliases.TryGetValue(name, out vk)) return vk;
        if (name.Length == 1 && char.IsDigit(name[0])) return name[0];   // "1" -> VK '1'
        if (char.IsDigit(name[0])) return -1;                            // block numeric strings like "17"
        int code;                                                        // "vk123": a key without a name
        if (name.Length > 2 && name.StartsWith("vk", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(name.Substring(2), out code) && name.Substring(2) == code.ToString())
            return (code > 0 && code < 255) ? code : -1;
        Keys k;
        if (!Enum.TryParse(name, true, out k)) return -1;
        int v = (int)k;
        return (v > 0 && v < 255) ? v : -1;                              // reject modifier flags like "Control"
    }

    // The name to write in a .mak file for a virtual-key code.
    public static string FromVk(int vk)
    {
        foreach (KeyValuePair<string, int> a in Aliases)
            if (a.Value == vk) return a.Key;
        if (vk >= '0' && vk <= '9') return ((char)vk).ToString();
        string name = ((Keys)vk).ToString().ToLowerInvariant();
        if (ToVk(name) != vk) name = "vk" + vk;   // no usable name: write the code itself
        return name;
    }
}

// Marks input sent by our Player, so the Recorder can tell it apart from the user's real input.
static class InputTag
{
    public const int Magic = 0x4D414B52;   // "MAKR"
}

static class StepTools
{
    // Where on screen does line 'index' act? Returns the index of the move step that sets the mouse position
    // for that line: the line itself if it is a move, else the nearest move above it. -1 if there is none.
    public static int PositionIndex(List<Step> steps, int index)
    {
        if (index >= steps.Count) index = steps.Count - 1;
        for (int i = index; i >= 0; i--)
            if (steps[i].Kind == StepKind.Move) return i;
        return -1;
    }
}
