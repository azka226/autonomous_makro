# Editor & Debug guide

A step-by-step guide to the **Edit** window: changing steps, finding screen positions, and running a macro line by line.
For everything else (recording, playing, settings), see [USAGE.md](USAGE.md).

---

## 1. Open the editor
1. In the main window, **Open** a `.mak` file, or record a new macro.
2. Click **Edit** (or press **Ctrl+E**).

While the editor is open, **F8/F9 don't record or play**, and **F7, F11 and F12 belong to the debugger**.

## 2. The window at a glance
```
┌ Edit steps – my_macro.mak (40 steps) ───────────────────────────┐
│ ●➜   1  wait 3000                 │ Update (Enter)               │
│      2  move 812 440              │ Insert after                 │
│      3  click left press          │ Delete (Del)                 │
│      4  type Hello                │ Move up / Move down          │
│      ...                          │                              │
│   ① the step list                │ Mouse: 812, 440        ②     │
│                                   │ Show on screen / Go there /  │
│                                   │ Pick position / Open in      │
│                                   │ Notepad                      │
│                                   │ Debug                  ③     │
│                                   │ ▶ Step (F11)  ⏩ Run (F12)   │
│                                   │ ● Breakpoint (F7)            │
│                                   │ ➜ Set next line  ■ Stop (F10)│
│                                   │ ☑ Skip waits when stepping   │
├───────────────────────────────────┴──────────────────────────────┤
│ ④ status line: hints and messages                                │
│ ⑤ text box: the selected step's text            [OK] [Cancel]    │
└──────────────────────────────────────────────────────────────────┘
```
| Part | What it's for |
|---|---|
| ① Step list | The macro, one numbered step per line. ● = breakpoint, ➜ (yellow line) = next line to run while debugging. |
| ② Position helpers | Find and set screen positions (section 4). |
| ③ Debug | Run the macro line by line (section 5). |
| ④ Status line | **Read this when you're lost.** It always says what just happened or why something didn't run. |
| ⑤ Text box | Shows the selected step. Change it here and press **Enter**. |

**OK** keeps your text changes (then click **Save** in the main window). **Cancel** throws them away and asks first.

---

## 3. Editing steps

| I want to… | Do this |
|---|---|
| **Change a step** | Click it, change the text in the box at the bottom (⑤), press **Enter**. |
| **Add a step** | Click the line it should come **after**, type the new step in the box, click **Insert after**. (No line selected = it goes at the end.) |
| **Delete steps** | Select them, press **Del**. |
| **Reorder** | Select, then **Move up** / **Move down**. |
| **Select several lines** | Hold **Ctrl** (pick lines one by one) or **Shift** (a range). |
| **Edit as plain text** | **Open in Notepad** (only for a saved file with no unsaved changes). It reloads when Notepad closes. |

### What to type (cheat sheet)
```
wait 500              pause ½ second (1000 = 1 second)
move 800 400          move the mouse to x=800, y=400
click left press      left click            (down = hold, up = release)
click right press     right click           (middle also works)
scroll 0 -3           scroll down 3 notches (positive = up)
key press enter       press a key           (ctrl, shift, alt, tab, esc, f5, a, 1 ...)
key down ctrl         hold Ctrl ...
key press c           ... press C ...
key up ctrl           ... release Ctrl  = Ctrl+C
type Hello world      type text
```
If the text isn't a valid step, a message explains what's wrong (e.g. "must be one of: down, up, press") and nothing changes.

---

## 4. Screen positions: what do `move 812 440` numbers mean?

They are **pixels**: 812 from the **left edge** of the main screen, 440 from the **top**. You don't need to guess them:

| Tool | Use it when… | How |
|---|---|---|
| **Mouse: x, y** | "What are the numbers of *that* spot?" | Just point at the spot. The label updates live. |
| **Show on screen** | "Where does this line click?" | Select the line → **Show on screen**. A red crosshair flashes for 2 seconds. For a `click` line, it shows the `move` above it (that's where the click happens). |
| **Go there** | Same, but you want the real pointer there | Select the line → **Go there**. The pointer moves; nothing is clicked. |
| **Pick position** | "Make it click **here** instead." | See below. |

### Fixing a click that lands in the wrong place (Pick)
1. Select the `move` line that comes **before** the click (or the `click` line itself).
2. Click **Pick position**. The editor turns see-through, and the status line says **PICK**.
3. Click the right spot on screen. **That click is caught, so the app underneath doesn't receive it.**
4. Done. What changes depends on what you selected:
   - a `move` line → its numbers are replaced;
   - a `click` / `scroll` line → a new `move` is added **just before** it;
   - anything else → a new `move` is added **after** it.
5. A crosshair flashes at the new spot as confirmation.

**Changed your mind?** Right-click during Pick to cancel.

---

## 5. Debug: run a macro line by line

Think of Excel VBA: **F11** steps (VBA's F8), **F12** runs (VBA's F5), **F7** sets breakpoints (VBA's F9).

> ⚠ **Debugging really performs the actions** (moves, clicks, typing) in whatever app is under the mouse or active.
> Cancel only undoes **text edits**. It can't undo what a step already did.

### The keys
| Key | Button | What it does |
|---|---|---|
| **F11** | ▶ Step | Runs the **➜ line**, then stops at the next one. |
| **F12** | ⏩ Run | Runs from the ➜ line until the next **● breakpoint**, or the end. |
| **F7** | ● Breakpoint | Puts or removes ● on the selected line(s). |
| **F10** | ■ Stop | **While running:** pause. **While paused:** stop debugging (held keys are released). |
| – | ➜ Set next line | Makes the selected line the next one to run (jump forward or back). |

The keys work **even when another app is the active window**. That's the point: you click into your app and press F11 there.

### Walkthrough 1: step through a macro
1. Open the app the macro works in (e.g. Notepad), and open the macro's editor in Makro.
2. **Click into your app** (e.g. into Notepad's text area).
3. Press **F11**. Debugging starts at **line 1**. Line 1 runs, and the ➜ moves to line 2.
4. Keep pressing **F11**. Watch the yellow ➜ line and the status line:
   `Ran line 5.  Next: line 6 of 40  · held: ctrl`
5. At the end you'll see **"✔ Reached the end of the macro."** Debugging stops by itself. Press F11 again to start over from line 1.

### Walkthrough 2: jump to the interesting part with a breakpoint
1. Click the line where you want to stop (e.g. line 25) and press **F7**. A red ● appears.
2. Click into your app, then press **F12**. Lines 1–24 run, including their waits, and it **pauses before line 25**.
   The status line says `⏸ Paused before line 25: Breakpoint.`
3. Now step with **F11**, or press **F12** again to run to the next breakpoint.
   (If the ➜ line itself has a breakpoint, F12 runs past it, so you never get stuck.)

### Walkthrough 3: fix a line while paused
1. While paused, click the wrong line, change it in the text box, and press **Enter**. Inserting, deleting and moving lines also work.
2. The ➜ and ● markers stay on their lines.
3. To redo a line, select it → **➜ Set next line** → click into your app → **F11**.
4. When it works: **OK** in the editor, then **Save** in the main window.

### Waits while debugging
- **F11 (Step):** with **"Skip waits when stepping"** ticked (default), `wait` lines pass instantly. Untick it to really wait.
- **F12 (Run):** waits are **always kept**, at the speed chosen in the main window.
- Loops aren't used in debug mode: it runs the macro once.

### "Held" keys
A `key down ctrl` holds Ctrl until a `key up ctrl` line. If you stop in between, the status line shows `held: ctrl`.
Stopping debugging (**F10** while paused), reaching the end, or closing the editor **releases everything**, so no key stays stuck.

---

## 6. When something doesn't run: status-line messages

| Message (status line) | Why | What to do |
|---|---|---|
| `⏸ Line 4 not run: it types, but the editor is the active window…` | The line would type into the editor itself. | **Click into your app**, then press F11 (don't click the Step button, because that makes the editor active again). |
| `… it clicks at x 812, y 440, which is on Makro's own window…` | The editor (or the main window) is covering the spot. | Drag the Makro window out of the way, then press F11. |
| `⏸ Paused before line 25: Breakpoint.` | A ● breakpoint. | F11 to step, F12 to continue. |
| `⏸ Paused before line 12: Stopped.` | You pressed F10 while running. | F11/F12 to continue, F10 again to stop debugging. |
| `Select a line first.` | Show / Go there / Set next line need a selected line. | Click a line. |
| `Line 3 has no 'move' at or above it…` | No position is known yet for that line. | Add a `move` above it (Pick position does this for you). |
| `Pausing the debug run… close again when it has paused.` | You closed the editor while F12 was running. | Wait a moment, then close again. |

---

## 7. Quick reference card
```
EDIT                              POSITIONS                    DEBUG
Enter      update selected line   Mouse: x,y   live position   F11  step one line
Insert     add after selection    Show         red crosshair   F12  run to ● / end
Del        delete selected        Go there     move pointer    F7   breakpoint on/off
Move up/down  reorder             Pick         click to set    F10  pause / stop
Ctrl/Shift multi-select                        (right-click    ➜ Set next line
OK = keep · Cancel = discard                    cancels)       ☑ skip waits (F11)
```
Breakpoints are **not saved** in the `.mak` file. They disappear when the editor closes.
