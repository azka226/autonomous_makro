# GUI plan — toolbar window (build step 5)

Status: **draft for your review** (2026-12-09). No code has been written yet.

## Goal
You shouldn't need to remember F8/F9/F10. Every action is a **big button with an icon and a label**, and each button **shows its hotkey**.
It follows the same idea as TinyTask (one compact row of buttons), but uses our own icons and layout.

## Mockup

```
┌─ Autonomous Makro ─────────────────────────────────────────── _ ✕ ┐
│  ┌────┐  ┌────┐  ┌────┐  ┌────┐  ┌────┐  ┌────┐  ┌────┐  ┌────┐  │
│  │ 📂 │  │ 💾 │  │ ●  │  │ ▶  │  │ ✎  │  │ 1x │  │ ⟳1 │  │ ⚙  │  │
│  └────┘  └────┘  └────┘  └────┘  └────┘  └────┘  └────┘  └────┘  │
│   Open    Save    Rec     Play    Edit    Speed   Loop    Prefs    │
│                   F8      F9                                       │
│ Ready · 132 steps · 00:14                                          │
└────────────────────────────────────────────────────────────────────┘
```

| Button | Click does | Hotkey |
|---|---|---|
| **Open** | choose a `.mak` file | – |
| **Save** | save the current macro as a `.mak` file | – |
| **Rec** ● (red) | start recording. While recording it turns into **■ Stop**. | F8 |
| **Play** ▶ (green) | play the macro. While playing it turns into **■ Stop**. | F9 |
| **Edit** ✎ | open the step editor (step 6) | – |
| **Speed** | menu: 0.25x · 0.5x · **1x** · 2x · 5x · 10x · Max. The button shows the current speed. | – |
| **Loop** | menu: Once · 2 · 5 · 10 · Custom… · **Forever**. The button shows `⟳1`, `⟳5` or `⟳∞`. Also: pause between loops… | – |
| **Prefs** ⚙ | menu: Always on top ✓ · Simplify mouse moves ✓ · Hide window while playing · Help (hotkeys) | – |

**F10 always stops** recording or playing, even when the window is hidden.

## Showing what is running (added 2026-12-10)
You can always see at a glance whether it is recording, playing, or idle:

| State | Rec button | Play button | Status line | Title |
|---|---|---|---|---|
| Idle | ● red dot, "Rec F8" | ▶ green, "Play F9" | normal grey | `Autonomous Makro – file.mak` |
| **Recording** | **■ Stop icon, "Stop F8/F10"** | greyed out | **red background**: `● Recording… 42 steps · F8/F10 or Stop to end` | `… – Recording` |
| **Playing** | greyed out | **■ Stop icon, "Stop F9/F10"** | **green background**: `▶ Playing loop 3/5 · F9/F10 to stop` | `… – Playing 3/5` |

While one action runs, all other buttons are greyed out. The step counter updates live while recording.

## Hotkey reminders (so you never need to remember them)
1. The hotkey is printed **under** the Rec and Play labels (`F8`, `F9`).
2. Hovering a button shows a tooltip, e.g. "Record (F8): press again or F10 to stop".
3. While Rec or Play is running, the status line says: `● Recording… press F8 or F10 to stop`.
4. The window title shows the state: `Autonomous Makro – Recording` / `– Playing 3/5`.

## Icons: drawn in code, no image files
- Each icon is drawn with simple shapes (circle, triangle, square, folder, disk, pencil, arrows) in `src/Icons.cs`.
- This adds about **0 KB** of images. The `.exe` stays small (estimate: under 30 KB total).
- The icons look the same on every PC and stay sharp with Windows scaling at 125% or 150%.
- They have their own simple flat style, so they don't copy TinyTask's art.

## Behaviour details
- Window: small, fixed size, always on top by default (can be turned off in Prefs).
- During recording, clicks on Makro's own window are **not recorded**.
- During playback, all buttons except Stop are greyed out, so nothing can be changed mid-run.
- If the macro has unsaved changes, closing the window asks "Save changes?".
- Settings (speed, loop, prefs) are remembered in a small `Makro.ini` next to the `.exe`. It stays portable, with no registry.

## Files (added in steps 5–6)
```
src/Icons.cs       draws the button icons
src/Hotkeys.cs     global F8 / F9 / F10
src/MainForm.cs    the toolbar window above
```

## Questions for you
1. Are these 8 buttons OK, or do you want any removed or added? For example, a separate **Stop** button that's always visible, instead of Rec/Play turning into Stop.
2. Should Speed and Loop be **menu buttons** (compact, as shown above), or **visible boxes** on a second row (e.g. `Speed [1x ▼]  Loop [5] ☐ Forever`)?
3. Should the window hide itself while playing? This helps when the window would cover the spot the macro clicks on. Default: off.
