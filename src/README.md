# src/: C# source, one job per folder

```
Program.cs        entry point: window mode, or "Makro.exe play <file> [speed] [loops]"
Core/             no UI, no input
  Steps.cs          step types + key names <-> key codes
  MakFile.cs        read/write .mak files (reports the line number of a bad line)
  Settings.cs       Makro.ini
Recording/
  Recorder.cs       low-level hooks -> RecordBuilder -> steps
  ClickPicker.cs    "Pick position": catch one click and swallow it
  KeyWatcher.cs     global F7/F10/F11/F12 for the debugger (keyboard hook)
Playback/
  Player.cs         replay: speed, loops, F10 stop
  InputSender.cs    sends one step with SendInput, remembers held keys
  StepRunner.cs     debugger: one line at a time, run to breakpoint
Gui/
  MainForm.cs       toolbar window (calls Recorder/Player, holds no recording/playback logic)
  EditorForm.cs     step editor + position helpers
  EditorForm.Debug.cs  debugger part of the editor (➜ line, ● breakpoints)
  Crosshair.cs      red crosshair for "Show on screen"
  Icons.cs          button icons drawn in code
  Hotkeys.cs        global F8 / F9 / F10
```

Rules: Core depends on nothing else. Recording and Playback depend only on Core. Gui depends on all of them.
Build: `build.cmd` (compiles every .cs under src\). Compiler: C# 5 only (built into Windows).
