# Autonomous Makro

A tiny macro recorder for Windows, in the spirit of TinyTask: record your mouse and keyboard, then replay them.
It's one portable `.exe` (currently about 66 KB) with no install and no dependencies. It runs on any Windows 10/11.

*Independent open-source project. Not affiliated with or endorsed by TinyTask or its authors. All code and icons are original.*

## Download
Get **`Makro.exe`** from the [latest release](https://github.com/azka226/autonomous_makro/releases/latest). It's a single file, so just double-click it.
Windows may say "Windows protected your PC" because the file isn't code-signed. Click **More info → Run anyway**.

**Hotkeys:** F8 record · F9 play · F10 stop. Every action also has a button.

## Features
| Feature | Status |
|---|---|
| Play a macro, with speed (presets, any custom value 0.01x–100x, or max) and looping (exact count or forever) | ✅ done |
| Hold **F10** to stop | ✅ done |
| Plain-text `.mak` macro files you can edit in Notepad | ✅ done |
| Record mouse and keyboard (F8) | ✅ done |
| Window with Record / Play / Stop / Open / Save / Speed / Loop | ✅ done |
| Step editor window (change, insert, delete, reorder steps) | ✅ done |
| Position helpers (live mouse x,y · show · go there · pick) and line-by-line debugger (F11 / F12 / F7) | ✅ done |

## Build it yourself

### What you need
| Need | Details |
|---|---|
| **Windows 10 or 11** | The program uses Windows-only functions (keyboard and mouse hooks, SendInput). |
| **.NET Framework 4.x** | **Already part of Windows 10/11.** The build uses its built-in C# compiler at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. |
| Git (optional) | Only to clone the repository; downloading the ZIP from GitHub works too. |

**That's all.** No Visual Studio, no .NET SDK, no NuGet packages, no Python. The project has **no external libraries**, so there's no `requirements.txt` / `packages.config` equivalent. Everything comes from .NET Framework assemblies that ship with Windows (`System.Windows.Forms`, `System.Drawing`, `Microsoft.VisualBasic` for the input box).

### Steps
1. Get the code: `git clone https://github.com/azka226/autonomous_makro.git` (or download the ZIP).
2. Build: double-click `build.cmd`, or run it in a terminal. This creates `output\Makro.exe` and `output\SelfTest.exe`.
3. Test: run `output\SelfTest.exe`. It prints `passed N, failed 0` (exit code 0 = all good).
4. Try it: `output\Makro.exe`, or play a macro without the window: `output\Makro.exe play tests\notepad_demo.mak`

Close Makro before rebuilding; Windows can't overwrite an `.exe` that is running.

### Notes for developers
- **Language level: C# 5 only.** The built-in compiler is old: no `$"..."` strings, no `?.`, no `=>` method bodies (lambdas like `x => x + 1` are fine).
- **Any editor works.** VS Code, Notepad++ or Visual Studio are all fine; nothing in the repository depends on an IDE.
- **How the code is organised and its dependency rules:** [src/README.md](src/README.md). In short, `Core/` has no UI and no input; `Recording/` and `Playback/` use only `Core/`; `Gui/` uses everything.
- **Tests:** `tests/SelfTest.cs` is a plain console program (no test framework). Add a `Check(condition, "description")` line for each new rule. Tests never send real keyboard or mouse input.
- **Plans and design decisions:** [doc/plan/](doc/plan) (`PLAN.md`, `GUI_PLAN.md`, `DEBUG_PLAN.md`, `LINUX_PLAN.md`).
- First runs of a freshly built `.exe` can be slow, because antivirus software scans new files.

For using the program, see [doc/guide/USAGE.md](doc/guide/USAGE.md). For the editor and debugger, see [doc/guide/EDITOR_GUIDE.md](doc/guide/EDITOR_GUIDE.md).

## Macro file example (`.mak`)
```
# Autonomous Makro v1
wait 250
move 812 440
click left press
key down ctrl
key press c
key up ctrl
type Hello world
```

## Project layout
```
src/      C# source: Core/ Recording/ Playback/ Gui/ + Program.cs (one job per file)
tests/    SelfTest.cs + sample macros
doc/      plan/ (design, decisions) and guide/ (how to use)
build.cmd one-command build → output\
```

## How this project was made
This project was **built with AI**: the code, tests and documentation were written by an AI coding assistant (Claude, by Anthropic). **A human supervised the work**, choosing the features and design, deciding each step, testing the program in real use, and approving every commit and release.

## License
[MIT](LICENSE)
