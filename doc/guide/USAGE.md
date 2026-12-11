# How to use Autonomous Makro

## 1. Get the program
- **Easiest:** download `Makro.exe` from the [Releases page](https://github.com/azka226/autonomous_makro/releases/latest). It's a single file. Put it anywhere and double-click it; there's nothing to install.
- Windows may show "Windows protected your PC" the first time, because the file is not code-signed. Click **More info → Run anyway**. You can check the download against the SHA-256 shown on the release page.
- **Build it yourself:** double-click `build.cmd`. The program appears at `output\Makro.exe`.

## 2. Record a macro
1. Start `Makro.exe`. A small window opens, and it stays on top of other windows.
2. Press **F8**, or click **Rec**. Now do what you want to repeat: move, click, type.
3. Press **F8** again to stop recording.
4. Click **Save** and choose a name, for example `daily_report.mak`.

## 3. Play a macro
**With the window:** click **Open**, then choose the speed and the loop mode, then press **F9** or click **Play**.

**From the command line (works now):**
```
Makro.exe play <file.mak> [speed] [loops]
```
| Example | Meaning |
|---|---|
| `Makro.exe play test.mak` | play once, at normal speed |
| `Makro.exe play test.mak 2` | twice as fast |
| `Makro.exe play test.mak 0.5 3` | half speed, 3 times |
| `Makro.exe play test.mak 1 0` | loop forever (until F10) |
| `Makro.exe play test.mak 0` | max speed (no waits) |

Exit codes: `0` = finished, `1` = stopped with F10, `2` = error (a message box shows the reason).

**Stop at any time: hold F10.**

## 4. Speed and looping
- **Speed** changes only the `wait` steps. Mouse moves and clicks still happen in the same order.
- Pick a preset (0.25x to 10x, Max), or **Speed → Custom speed...** and type any value from 0.01 to 100, e.g. `1.5` or `0.3` (a comma such as `1,5` works too).
- If the target app can't keep up at high speed, use 1x or add `wait` steps.
- **Loop:** use an exact number (e.g. 5) and it stops by itself, or 0 to repeat forever until F10. Any other count: **Loop → Custom count...**; the menu then shows it, e.g. `Custom count... (7) ✔`.

## 5. Edit a macro
A `.mak` file is plain text, so you can open it in Notepad. Each line is one step:

| Line | What it does |
|---|---|
| `wait 500` | pause 500 milliseconds (½ second) |
| `move 800 400` | move the mouse to x=800, y=400 (pixels from the top-left of the screen) |
| `click left press` | click the left button (`down` = hold, `up` = release, `press` = both) |
| `click right press` | right-click (`middle` also works) |
| `scroll 0 -3` | scroll down 3 notches (positive = up) |
| `key press enter` | press and release a key |
| `key down ctrl` … `key up ctrl` | hold a key while other steps run (e.g. Ctrl+C) |
| `type Hello world` | type text |
| `# anything` | a comment, which is ignored |

Key names include letters `a`–`z`, digits `0`–`9`, `f1`–`f24`, `enter`, `esc`, `tab`, `space`, `backspace`, `del`,
`ctrl`, `shift`, `alt`, `win`, `left`, `right`, `up`, `down`, `home`, `end`, `pageup`, `pagedown`.

If a line is wrong, the program refuses to play the file and tells you the line number, e.g. `Line 4: unknown command 'jump'`.

**In the program:** click **Edit** (Ctrl+E). Select a step, change its text in the box below, and press **Enter**. You can also **Insert after**, **Delete** (Del key), **Move up** or **Move down**; several steps can be selected with Ctrl or Shift. **OK** keeps the changes (then click **Save**), **Cancel** throws them away. **Open in Notepad** edits the saved file as text instead.

> Step-by-step walkthroughs for the editor and debugger: **[EDITOR_GUIDE.md](EDITOR_GUIDE.md)**.

**Understanding the numbers in `move x y`** (in the editor):
- **Mouse: x, y** shows where the pointer is right now. Point at something to read its numbers.
- **Show on screen** flashes a red crosshair where the selected line acts. A click line uses the `move` above it.
- **Go there** moves the pointer to that spot without clicking.
- **Pick position**: click anywhere on screen to set the spot. It updates a selected `move` line, or adds a `move` before a selected click. That click isn't passed on to the app. Right-click cancels.

**Debug: run a macro line by line** (like stepping through Excel VBA):

| Key | Action |
|---|---|
| **F11** | Step: run the ➜ line (shown yellow), then stop at the next one |
| **F12** | Run until the next ● breakpoint or the end (waits are kept) |
| **F7** | Breakpoint on/off for the selected line(s) |
| **F10** | While running: pause. While paused: stop debugging (held keys are released). |

- **Before stepping, click into your target app** (e.g. Notepad), then press F11. The keys work even when the editor isn't the active window.
- If a line would type into the editor, or click on Makro's own window, it is **not run**. The editor tells you why, so you can move the window or click your app first.
- While paused you can edit, insert or delete lines, then continue. **Set next line** makes the selected line run next (jump forward or back).
- **Skip waits when stepping** (on by default) passes over `wait` lines instantly with F11.
- While the editor is open, F7, F11 and F12 belong to the debugger (other apps don't receive them), and F8/F9 don't record or play.

## 6. Settings file (`Makro.ini`)
- Defaults: speed 1x, loop **once**, no pause, always on top, simplify mouse moves on.
- **Loop always starts at "Once" every time you open Makro.exe**, for safety. It is never saved, so a forgotten "Forever" can't surprise you.
- Changing speed, pause or a preference applies **to this session only**. To keep your choices as the new defaults, pick **Prefs → Save settings as default**.
- The last-used folder is remembered automatically: Open and Save start in the folder you last opened or saved in. The first time (or if that folder was deleted) they start on the **Desktop**.
- Settings are saved in `Makro.ini` **next to `Makro.exe`** (e.g. `output\Makro.ini`). If that folder is read-only, they go to `%APPDATA%\AutonomousMakro\Makro.ini` instead.
- It's plain text, so you can edit it in Notepad. To reset everything, delete it.

## 7. Tips and limits
- **Replay at the same screen resolution and Windows scaling** that you recorded with, otherwise clicks land in the wrong place.
- Apps that run **as Administrator** can only be controlled if Makro.exe also runs as Administrator.
- **Don't type passwords while recording.** Everything is saved as plain text.
- Some antivirus programs are suspicious of tools that send keyboard and mouse input. That's normal for this kind of tool.
