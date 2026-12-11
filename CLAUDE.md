# Autonomous Makro

## Purpose
TinyTask-like macro recorder: record / play / save / load / edit macros, speed, loop (exact count or forever).
Full plan and decisions: `doc/plan/PLAN.md` — read it first.

## Tech stack
- C# 5 WinForms, .NET Framework 4.8 (built into Windows). Goal: one exe < 100 KB, no dependencies.
- Compiler: `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` (C# 5 only — no `$""`, `?.`, `=>` members).
- No NuGet, no Python, no venv for this project.
- User has a tight usage budget: one build step per session, keep code small.

## Structure
```
doc/plan/        PLAN, GUI_PLAN, DEBUG_PLAN, LINUX_PLAN (design + decisions)
doc/guide/       USAGE.md, EDITOR_GUIDE.md (user guides; keep in sync with features)
output/          build results + Makro.ini (gitignored)
src/             Core/ Recording/ Playback/ Gui/ + Program.cs (see src/README.md for dependency rules)
tests/           SelfTest.cs (console test, no framework) + sample .mak files
.claude/         settings.json (permission deny-list) + rules/
```

## Commands
```
build.cmd                 # compile → output\Makro.exe + output\SelfTest.exe
output\SelfTest.exe       # run tests (exit 0 = all passed)
```
New .exe files start slowly the first time (antivirus scan): run builds/tests in the background.

## User decisions (keep)
- Loop count always starts at "Once" on every start of Makro.exe; it is never saved to Makro.ini (safety).
- Other settings apply to the session only, until Prefs > "Save settings as default".
- Buttons must always show state: Rec/Play turn into Stop; status line red = recording, green = playing.
- Commits use the GitHub noreply email (repo-local git config); repo is public, MIT.
- Open/Save dialogs start in the last folder used (Makro.ini lastFolder); first time or missing folder = Desktop.
- Debugger keys (editor only): F11 step, F12 run to breakpoint, F7 breakpoint, F10 pause/stop. F12 is caught by a keyboard hook (Windows reserves it as a hotkey).
- Releases: v1.0.0 (first, incl. custom speed), v1.1.0 (position helpers + debugger), v1.1.1 (playback fixes: macro can't stop itself, Forever loops). New features get a new version only when the user asks.

## Conventions
- Verify every change with tests or a real sample run, not only by reading code.
- Commit only after the suite passes, and only when asked.
- When corrected by the user, update this file instead of fixing silently.

## Rules
Auto-loaded from `.claude/rules/`:
- `safety-rules.md` — what Claude must NOT do (deletes, git, secrets, system).
- `project-governance-rules.md` — never guess, small verified steps, report faithfully.

Mechanical guard rails: `.claude/settings.json` (`permissions.deny` / `ask`).
