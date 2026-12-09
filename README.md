# Autonomous Makro

A tiny macro recorder for Windows, in the spirit of TinyTask: record your mouse and keyboard, then replay them.
It's one portable `.exe` (currently about 10 KB) with no install and no dependencies. It runs on any Windows 10/11.

> **Status: work in progress.** Playback works. Recording and the buttons in the window are not built yet.
> See [doc/PLAN.md](doc/PLAN.md) for the roadmap.

## Features
| Feature | Status |
|---|---|
| Play a macro, with speed (0.25x–10x or max) and looping (exact count or forever) | ✅ done (command line) |
| Hold **F10** to stop | ✅ done |
| Plain-text `.mak` macro files you can edit in Notepad | ✅ done |
| Record mouse and keyboard (F8) | ⏳ step 4 |
| Window with Record / Play / Stop / Open / Save / Speed / Loop | ⏳ step 5 |
| Step editor window | ⏳ step 6 |

## Quick start
1. Build. It uses the C# compiler that ships with Windows, so there's nothing to install:
   ```
   build.cmd
   ```
   This creates `output\Makro.exe` and `output\SelfTest.exe`.
2. Run the tests: `output\SelfTest.exe`. It prints `passed N, failed 0`.
3. Play a macro: `output\Makro.exe play tests\notepad_demo.mak`

For more, see [doc/USAGE.md](doc/USAGE.md).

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
src/      C# source (one job per file)
tests/    SelfTest.cs + sample macros
doc/      plan and user guide
build.cmd one-command build → output\
```

## License
[MIT](LICENSE)
