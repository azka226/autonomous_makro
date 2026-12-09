# template — starter Claude rules for a new project

Copy everything in this folder (including the hidden `.claude/` and `.gitignore`)
into a new project folder, then fill in the `<placeholders>` in `CLAUDE.md`.

```powershell
# <new_project> must NOT exist yet — this creates it as a copy of template
Copy-Item -Recurse D:\004_claude_project\template D:\004_claude_project\<new_project>
Remove-Item D:\004_claude_project\<new_project>\README.md   # optional
```

## What's inside
| File | What it does |
|---|---|
| `CLAUDE.md` | Project skeleton: purpose, venv, structure, commands. Fill in. |
| `.claude/rules/safety-rules.md` | What Claude must NOT do: recursive deletes, git rewrites, remote scripts, secrets, system changes, overwriting inputs. Auto-loaded. |
| `.claude/rules/project-governance-rules.md` | Never guess, small verified steps, report faithfully. Add project-specific items at the bottom. Auto-loaded. |
| `.claude/settings.json` | Mechanical guard rails: `deny` (destructive/secret), `ask` (commit, rm, curl, pip install), `allow` (read-only git). Bypass-permissions mode disabled. |
| `.gitignore` | Keeps `settings.local.json`, secrets, `.venv`, `output/` out of git. |

## Deliberately NOT included
The "workspace boundary" rule (only read/write inside the project folder) is
left out on purpose — it was annoying in practice. So the template has **no**:
- `workspace-boundary-rules.md`,
- `guard_paths.py` PreToolUse hook,
- `"blockReadsOutsideWorkingDirectories": true`,
- `sandbox` setting (it also restricts writes to the project folder).

If a project needs it back, copy those from `scraping_web/.claude/` or
`summary_per_cid/.claude/rules/`.

## Notes
- Deny rules are pattern matching on command text, not a sandbox — the
  `safety-rules.md` file is the real rule; settings are the guard rail.
- Personal tweaks go in `.claude/settings.local.json` (gitignored), not in
  `settings.json`.
- Sources from all projects merged here: `convert_to_md`, `copas_cmg_isian_ke_original`,
  `reformat_to_per_dt`, `scraping_web`, `cmg_r8r9_validator`, `summary_per_cid`
  (2026-11-17).
