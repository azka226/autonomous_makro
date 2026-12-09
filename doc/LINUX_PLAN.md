# Plan: native Linux version (target: CachyOS)

Status: **draft for your review** (2026-12-10). No code yet.
Goal: a real Linux program, not the Windows exe under Wine. Same features, same `.mak` files, same look (toolbar, Rec/Play turn into Stop, red/green status line).

## 1. The big difference: Wayland

CachyOS uses **KDE Plasma on Wayland** by default. Wayland deliberately blocks normal programs from:
- seeing keyboard and mouse input that goes to other apps (so the Windows-style "hook" doesn't exist), and
- sending fake input to other apps, and
- reading or setting the global mouse position.

So the Windows approach can't be copied. These are the ways around it:

| Method | Record | Play | Works on | Cost |
|---|---|---|---|---|
| **A. Kernel input devices** (`/dev/input/event*` to read, `/dev/uinput` to send) | ✅ all keys and buttons | ✅ | **X11 and Wayland, any desktop** | You must be in the `input` group plus a small udev rule (one-time setup, needs sudo). |
| B. X11 only (XRecord + XTest) | ✅ | ✅ | only an X11 session | Simple, but not the CachyOS default. |
| C. Desktop "portals" (RemoteDesktop / InputCapture) | ⚠️ limited | ✅ | Wayland, depends on the desktop version | Shows a permission prompt every session; the support differs per desktop. |

**Recommendation: A (kernel devices) as the main method.** It's the one method that works everywhere, and it's what tools like `ydotool` and `input-remapper` use.

**The hard part: absolute mouse positions.** A physical mouse only reports movements ("+5 right"), not "x=800, y=400", and Wayland won't tell other apps where the cursor is. The plan:
- **Playing:** create a virtual *absolute* pointer (like a drawing tablet) with uinput, so `move 800 400` lands exactly on 800,400. This works on KWin and X11. **It needs a quick test on your PC first (phase 0).**
- **Recording:** find the cursor position at each click. Options, to try in phase 0, in this order:
  1. the KDE/KWin scripting interface (KWin knows the cursor position),
  2. tracking movement from a known start point (move the cursor to a corner when recording starts),
  3. an X11 session as a fallback.

I won't guess which one works. Phase 0 tests them on your machine and picks the one that does.

## 2. Language and GUI (pros / cons)

| | **C++ + Qt 6** (recommended) | Rust + GTK/egui | Python + PySide6/Tk |
|---|---|---|---|
| Already on CachyOS KDE | **Qt 6 is preinstalled** (KDE is built on it) | needs the GTK runtime, or a bundled egui | Python yes; PySide6 is about 100 MB extra |
| Program size | **~150–300 KB** (uses the system Qt) | ~3–8 MB | small script + large dependencies |
| Looks native on KDE | **yes** | GTK looks slightly foreign on KDE | Tk looks dated |
| Easy for a person to read | good (close in structure to the C# version) | medium (Rust is strict) | very easy |
| Talking to /dev/input and uinput | direct (C system calls) | good crates | python-evdev |

**Recommendation: C++17 + Qt 6 Widgets, built with CMake.** It gives the smallest program, matches KDE, and can copy the Windows version's structure file by file.
If easy reading matters more than size, Python + python-evdev + PySide6 is the simplest alternative.

## 3. What stays the same

- The **`.mak` format** is unchanged, so a macro recorded on Windows plays on Linux and the other way round (same screen size needed).
  The key names are already human names (`ctrl`, `a`, `f5`, `enter`); a table maps them to Linux key codes.
  Windows-only `vkNNN` names will show a clear "unknown key on Linux" error, with the line number.
- The **features**: record, play, speed, loop (always starts at "Once"), step editor, Open in text editor, `Makro.ini`, hotkeys F8/F9/F10.
- The **tests**: the same sample `.mak` files are used to check that both versions read and write them identically.

## 4. Structure (same split as Windows)

```
linux/
  CMakeLists.txt
  src/core/        Steps, MakFile, Settings          (pure C++, no Qt GUI: unit-testable)
  src/recording/   EvdevRecorder + RecordBuilder     (reads /dev/input)
  src/playback/    UinputPlayer                      (writes /dev/uinput)
  src/gui/         MainWindow, EditorDialog, Icons   (Qt Widgets; icons drawn with QPainter)
  src/main.cpp     window mode, or "makro play <file> [speed] [loops]"
  tests/           SelfTest (same cases as the Windows SelfTest)
  packaging/       PKGBUILD (Arch/CachyOS package), 60-makro-uinput.rules (udev), makro.desktop
```

The Windows code stays where it is, untouched.

## 5. Hotkeys on Wayland
Global hotkeys aren't available to normal apps on Wayland. Two layers:
1. **The evdev reader itself watches for F8/F9/F10**. It already sees all keys, so the hotkeys work on every desktop.
2. Optional: register them with KDE as global shortcuts, so they show up in System Settings.

## 6. Steps (small, verified one by one, as before)

| Phase | What | How it's checked |
|---|---|---|
| **0. Spike on your PC** | Small test programs: (a) read keys from /dev/input, (b) move the cursor to an exact x,y with a uinput absolute device, (c) get the cursor position while recording (try the 3 options). | You run 3 short commands and report what happened. **Decides the record/play method; nothing else starts before this.** |
| 1 | CMake + empty Qt window + PKGBUILD | builds with `makepkg` on CachyOS |
| 2 | core: Steps + MakFile + key table | SelfTest: same results as the Windows version on the same `.mak` files |
| 3 | UinputPlayer (speed, loops, F10 stop, release held keys) | play `notepad_demo.mak` into Kate/KWrite |
| 4 | EvdevRecorder + RecordBuilder | record, save, play back, compare by eye |
| 5 | MainWindow (toolbar, state colours, hotkeys, Makro.ini in `~/.config/autonomous-makro/`) | screenshots |
| 6 | EditorDialog | same checks as on Windows |
| 7 | Release: Arch package (PKGBUILD) + AppImage, attached to a GitHub release | install on a clean CachyOS user |

## 7. One-time setup the user will need (honest)
- `sudo usermod -aG input $USER` and a udev rule that gives the `input` group access to `/dev/uinput`, then log out and back in.
  The PKGBUILD can install the udev rule; the group step is one command. Security note: any program in the `input` group can read every keystroke, which is the price of a macro recorder on Linux.

## 8. Questions for you
1. Which **desktop and session** do you use on CachyOS? (KDE Plasma Wayland is the default. Run `echo $XDG_SESSION_TYPE $XDG_CURRENT_DESKTOP`.)
2. Is **C++ / Qt 6** OK, or do you prefer Python (simpler to read, bigger install)?
3. Is the one-time setup (input group plus a udev rule) acceptable?
4. Do you want it in **this same repository** (a `linux/` folder, as planned) or a separate one?
