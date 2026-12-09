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
