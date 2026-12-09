# Plan — Autonomous Makro (a TinyTask-like macro recorder)

Status: **approved decisions (2026-12-09)**: C# WinForms, hotkeys F8/F9/F10, plain-text `.mak`, main screen only.
No code yet; folders prepared. **Sections 5–6 below replace the Python parts of section 2.**

## 1. Goal

A small Windows program with a simple window that can:

| # | Feature | What it means |
|---|---|---|
| 1 | **Record** | Capture what you do with the mouse and keyboard (moves, clicks, scrolls, key presses) and the time between them. |
| 2 | **Play** | Repeat the recording exactly, at the same screen positions. |
| 3 | **Save** | Write the recording to a file. |
| 4 | **Load** | Open a saved file again. |
| 5 | **Edit** | Change the steps later: fix a wait time, a click position, delete or add a step. |
| 6 | **Speed** | Play slower or faster (e.g. 0.5x, 1x, 2x, 10x), plus a repeat count / loop. |

Out of scope (keep it simple): image recognition, "if this then that" logic, scheduling, multiple monitors with different scaling.

## 2. Language choice (pros / cons)

| | **Python + tkinter** (recommended) | C# WinForms (.NET Framework 4.8) | AutoHotkey |
|---|---|---|---|
| Already on this PC | Yes, Python 3.14 | Yes, .NET 4.x is built into Windows 10 | No |
| Easy for a human to read/maintain | **Very easy** | Easy | Medium (own syntax) |
| Extra libraries | 1 (`pynput` for mouse/keyboard hooks); GUI is built into Python | None | None |
| Final program size | ~10–15 MB `.exe` (PyInstaller) or a tiny script if Python is installed | **~50–100 KB `.exe`** | ~1 MB `.exe` |
| RAM while running | ~25–40 MB | ~15–25 MB | ~5 MB |
| Automated tests | Easy (`pytest`, already in this project's setup) | Possible, more setup | Hard |
| Fits this project's template (venv, pytest) | **Yes** | No | No |

**Recommendation: Python + tkinter + pynput.**
It's the easiest to read and change later, it fits the template this project already uses, and the code can be tested.
Its only weak point is the size of the `.exe`. If **the smallest possible size** matters most to you, choose **C# WinForms**: it uses the same design (sections 3–6), only in a different language.

## 3. Macro file format (human-editable)

One plain-text file per macro, extension `.mak`. Each line is one step, so you can edit it in Notepad or inside the app.

```
# Autonomous Makro v1
# screen 1920x1080
wait 250
move 812 440
click left down
wait 80
click left up
scroll 0 -3
key down ctrl
key press c
key up ctrl
type Hello world
```

- `wait <ms>`: pause, in milliseconds. Speed is applied to these waits only.
- `move x y`: move the mouse to that position (pixels).
- `click <left|right|middle> <down|up|press>`: mouse button.
- `scroll dx dy`: mouse wheel.
- `key <down|up|press> <name>`: keyboard (`ctrl`, `enter`, `a`, `f5`, …).
- `type <text>`: type a whole text (handy when editing by hand).
- Lines that start with `#` are comments. Blank lines are ignored.
- If a line is wrong, loading stops and tells you the **line number** and why, instead of guessing.

Why plain text rather than JSON or binary: anyone can read and fix it without tools, and it's easy to compare two versions.

## 4. The window (simple GUI)

```
┌─ Autonomous Makro ─────────────────────────────┐
│ [● Rec F8] [▶ Play F9] [■ Stop F10]            │
│ [Open] [Save] [Edit]   Speed [1x ▼] Repeat [1] │
│ Status: Ready — 132 steps, 00:14 long          │
└────────────────────────────────────────────────┘
```

- **Global hotkeys** (they work even when another app has focus): F8 record, F9 play, F10 stop.
  You can always stop a runaway macro.
- **Edit** opens a second window with the step list. You can edit, delete, insert, or move a step up or down, then save.
  There is also an "Open in Notepad" button.
- Speed choices: 0.25x, 0.5x, 1x, 2x, 5x, 10x, and "max" (no waits).
- **Looping**, two modes:
  - **Exact count**: play N times (e.g. 5), then stop by itself.
  - **Continuous**: tick "Loop forever", which keeps playing until F10.
  - Optional "pause between loops" (ms). The status bar shows "Loop 3 / 5" or "Loop 12 / ∞".
- Option **"Simplify mouse moves"** (on by default): records fewer move steps, keeping only the points that matter. Files stay small and easy to edit.

## 5. Code structure (C#, small files, one job each)

The compiler is already on this PC (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`, checked 2026-12-09), so there's nothing to install.
That compiler only supports C# 5 syntax, which is plain and readable.
Target: one `.exe` **under 100 KB** that runs on any Windows 10/11 without installing anything.

```
src/
  Steps.cs       the step types (Wait, Move, Click, Scroll, Key, Type)
  MakFile.cs     read/write the .mak text file, report the line number of a bad line
  Recorder.cs    low-level Windows hooks (SetWindowsHookEx) → list of steps
  Player.cs      replay with SendInput; speed, exact-count or forever loop; stoppable
  Hotkeys.cs     global F8/F9/F10 (RegisterHotKey)
  MainForm.cs    main window
  EditorForm.cs  step list editor
  Program.cs     entry point, DPI-aware
tests/
  SelfTest.cs    small console test: .mak round-trip, bad lines, speed math (no test framework → stays light)
build.cmd        one command: compiles src\ → output\Makro.exe, and tests\ → output\SelfTest.exe
doc/plan/PLAN.md this file
```

Rule: the forms contain no recording or playback logic, and Recorder/Player contain no UI code.

## 6. Build steps (small, verified one by one)

1. **Setup**: `build.cmd` + an empty window that compiles. Fill in `CLAUDE.md`. Optionally `git init` (only if you ask).
2. **Steps + MakFile**: save → load round-trip; bad lines give clear errors. Run `SelfTest.exe`.
3. **Player**: replay a hand-written `.mak` (open Notepad, type text) at 1x and 2x, with an exact count and with forever + F10 stop.
4. **Recorder**: record a short real session → save → play back → check by eye.
5. **Main window**: buttons, hotkeys, speed, loop mode.
6. **Editor window**: edit, insert, delete, and move steps up or down, plus "Open in Notepad".
7. **Final build + release** (done 2026-12-10, v1.0.0): measure the `.exe` size and RAM use and report them. Publish `Makro.exe` as a GitHub Release (one file to download, like TinyTask), but only when asked.
8. **Short user guide** in `doc/guide/USAGE.md`.
9. **Modular clean-up (after everything works)**: split `src/` into folders by job, with no behaviour change, then re-run all tests:
   `src/Core/` (Steps, MakFile, Settings), `src/Recording/` (Recorder), `src/Playback/` (Player),
   `src/Gui/` (MainForm, EditorForm, Icons, Hotkeys), `src/Program.cs` (entry point). Also update `build.cmd`, this plan and `CLAUDE.md`.

After each step, run the build + SelfTest + a real sample run before moving on.

### Work-session plan (low usage budget)
Do one build step per session. Steps 2–4 are each about 1 file of 100–200 lines.
No sub-agents are needed: the project is small, and a single session is cheaper.

## 7. Known risks / limits (said up front)

- **Screen scaling (DPI)**: Windows scaling of 125% or 150% can shift click positions. The app will declare itself "DPI aware" so positions stay correct. Replay works best at the same resolution and scaling as the recording (the file header stores the screen size, and the app warns if it differs).
- **Admin windows**: a normal program can't click into apps that run as Administrator, unless the macro tool also runs as Administrator. This is a Windows rule.
- **Timing-sensitive apps**: replaying at a high speed can go faster than the target app can react. Use 1x or add `wait` steps in the editor.
- **Antivirus**: tools that hook the keyboard and mouse are sometimes flagged. A small, plain `.exe` is flagged less often.
- **Passwords**: the recorder saves every key you press, including passwords, in plain text. Don't type secrets while recording.

## 8. Decisions (answered 2026-12-09)

1. Language: **C#** (WinForms, .NET Framework 4.8), lightest possible.
2. Hotkeys: F8 record, F9 play, F10 stop.
3. Format: plain-text `.mak`, one step per line (easier for a person to read than JSON).
4. Screens: main screen only, for now.
