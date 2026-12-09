# Plan: Debug mode (step through a macro) + position helpers

Status: **built 2026-12-10** (Part B + Part A). Keys: F11 step, F12 run, F7 breakpoint; "skip waits while stepping" on by default.

> **Windows catch about F12:** Microsoft reserves F12 for debuggers, so programs must not register it as a normal global hotkey. Makro will catch F12 with its own low-level keyboard hook instead (the same method the recorder uses). It works the same for you.

Idea: like stepping through code in Excel VBA. Run a macro **one line at a time**, see which line is next, and fix lines on the spot.

---

## Part A: Step-by-step debugging inside the editor

### Keys (global: they work even when another app is active)
| Key | Action | VBA equivalent |
|---|---|---|
| **F11** | **Step**: run the highlighted line, then move to the next line | F8 |
| **F12** | **Run**: continue until the next breakpoint (or the end) | F5 |
| **F7** | **Breakpoint** on/off for the selected line (shown as ●) | F9 |
| **F10** | **Stop** debugging (same as now) | Reset |

F8 stays as **Record** and F9 as **Play**, so nothing you already know changes.

### What you see
```
┌ Edit steps – copy_street.mak ───────────────────────────┐
│    1  wait 3000                                          │
│ ●  2  move 812 440            ← breakpoint               │
│ ➜  3  click left press        ← next line to run (yellow)│
│    4  type Hello                                         │
│ ...                                                      │
├──────────────────────────────────────────────────────────┤
│ [▶ Step F11] [⏩ Run F12] [● Break F7] [■ Stop F10]          │
│ ☑ Skip waits while stepping     Mouse: 812, 440          │
│ Debugging: line 3 of 40 · Ctrl held                     │
└──────────────────────────────────────────────────────────┘
```
- The **next line** is highlighted yellow with ➜, like VBA's yellow arrow.
- **While paused you can edit any line** (including the next one), insert or delete lines, then press F11/F12 to continue from the ➜ line.
  You can also click a line and choose **"Set next line"** to jump forward or back (like VBA's "Set Next Statement").
- **"Skip waits while stepping"** (on by default): `wait` lines are passed over instantly during F11, so you don't sit through long pauses. During F12 (Run) the waits are kept, at the chosen speed.
- The status line shows which keys or buttons are still **held down** (e.g. "Ctrl held"), because a `key down ctrl` without its `key up` yet matters.

### Two practical problems, and how they're solved
1. **Typing would go into the editor.** Steps type into whatever window is active.
   → The debug bar buttons **never take focus**, and F11/F12/F7 are global keys. You click into your target app once, then press F11 repeatedly.
2. **The editor could cover the spot a step clicks on.**
   → Before running a `move`/`click` line, the debugger checks whether the point is on top of the editor. If it is, it **pauses and tells you** ("line 3 clicks on the editor window; move the editor away, then press F11") instead of clicking the editor.

### Safety
- F10 always stops; any keys/buttons still held are released (as in normal play).
- Debug mode never starts by itself. You open **Edit**, then press **Debug** (or F11).
- Changes made while debugging are normal edits: **OK** keeps them, then **Save**.

---

## Part B: Making the numbers in `move x y` understandable

`move 812 440` means "812 pixels from the left edge, 440 from the top of the main screen". Nobody can picture that, so instead of trying and revising, the editor gets four small helpers:

| Helper | What it does | Difficulty |
|---|---|---|
| **Live mouse position** | The editor shows `Mouse: 812, 440`, updating as you move the mouse. Point at something to read its numbers. | easy |
| **Show** | Select a `move` line and click **Show**: a red crosshair flashes at that spot on screen for 2 seconds. You see exactly where it points. | easy |
| **Pick** | Select a `move` line, click **Pick**, then click anywhere on screen. That click **isn't passed on** to the app; it only fills in the new x y. | medium (reuses the recorder's hooks) |
| **Go there** | Moves the real mouse pointer to the selected line's spot (no click). | easy |

These four make "try and revise" unnecessary for positions: **Show** answers "where is this?", and **Pick** answers "make it go *here*".
(A small screenshot thumbnail next to each line would also be possible, but that's bigger work and bigger files. It's not planned for now.)

---

## Code changes (small, separated as before)
```
src/Playback/StepRunner.cs   runs one step at a time; remembers held keys; Stop releases them
src/Gui/DebugBar.cs          the button row (never takes focus)
src/Gui/Crosshair.cs         transparent click-through window for "Show"
src/Gui/EditorForm.cs        highlight ➜, breakpoints ●, Set next line, Pick/Show/Go/mouse position
src/Gui/Hotkeys.cs           + F7, F11, F12 (active only while the editor is open; F12 via the keyboard hook, see below)
src/Recording/Recorder.cs    + "pick one click" mode (capture one click and swallow it)
```
The `.mak` format doesn't change. Breakpoints are kept only while the editor is open; they're not written into the file.

## Steps (each built, tested, and shown to you before the next)
| # | What | Check |
|---|---|---|
| 1 | Part B: live mouse position + Show + Go there | crosshair appears at the right spot (screenshot) |
| 2 | Part B: Pick | pick a point; the line gets the right numbers; the click is not passed on |
| 3 | StepRunner + tests (held keys, stop releases keys, set next line) | SelfTest |
| 4 | Debug bar + F11 step + ➜ highlight | step through `notepad_demo.mak` into Notepad |
| 5 | F12 run to breakpoint, F7 breakpoints, edit while paused | same demo with a breakpoint |
| 6 | Docs (USAGE), release | |

Part B is the most useful per hour of work, so I suggest building it **first**.
Estimated size: Part B ~150 lines, Part A ~300 lines. The exe should stay under ~60 KB.

