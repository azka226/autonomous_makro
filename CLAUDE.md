# Autonomous Makro

## Purpose
TinyTask-like macro recorder: record / play / save / load / edit macros, speed, loop (exact count or forever).
Full plan and decisions: `doc/PLAN.md` — read it first.

## Tech stack
- C# 5 WinForms, .NET Framework 4.8 (built into Windows). Goal: one exe < 100 KB, no dependencies.
- Compiler: `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` (C# 5 only — no `$""`, `?.`, `=>` members).
- No NuGet, no Python, no venv for this project.
- User has a tight usage budget: one build step per session, keep code small.

## Structure
```
data/input/      original inputs — READ-ONLY
output/          generated files — the only place results are written
src/             code
tests/           pytest suite (+ small fixtures, no internet)
.claude/         settings.json (permission deny-list) + rules/
```

## Commands
```
build.cmd                 # (to be created) compile → output\Makro.exe + output\SelfTest.exe
output\SelfTest.exe       # run tests
```

## Conventions
- Verify every change with tests or a real sample run, not only by reading code.
- Commit only after the suite passes, and only when asked.
- When corrected by the user, update this file instead of fixing silently.

## Rules
Auto-loaded from `.claude/rules/`:
- `safety-rules.md` — what Claude must NOT do (deletes, git, secrets, system).
- `project-governance-rules.md` — never guess, small verified steps, report faithfully.

Mechanical guard rails: `.claude/settings.json` (`permissions.deny` / `ask`).
