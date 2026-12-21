# OpenCode worker — how this lane works

**Authority:** `CLAUDE.md` → `docs/team/PROTOCOL.md` → `docs/team/BOARD.md` → your lane file
(`docs/team/builder.md`); re-read them every session, their rules are not repeated here. Code map and
in-flight work: `docs/ARCHITECTURE.md`, `docs/team/BOARD.md`; local `.opencode/` is untracked (`.git/info/exclude`).

## 1. Setup on this machine

- **`.opencode/opencode.jsonc`** (untracked, `.git/info/exclude`) wires the official Unity Editor MCP server:

  ```jsonc
  "mcp": { "servers": { "unity": {
    "type": "local", "command": ["unity", "mcp", "--project-path", "C:\\Users\\Michael\\Documents\\BattleBomb"],
    "timeout": { "catalog": 60000, "execution": 600000 } }}}
  ```

  Config changes apply live: writing the file brought 226 `tools.unity.*` tools into the session with no
  restart. Nothing else (Plasticity, Browser) is needed; on another machine recreate it there.
- **Unity CLI** `unity` v1.4.0 (`C:\Users\Michael\AppData\Local\Unity\bin\unity.exe`) is on PATH and drives
  the same running editor; leaner than MCP for tests and command discovery.

## 2. Rules

Follow `CLAUDE.md`, `docs/team/PROTOCOL.md` and `docs/team/BOARD.md` (no git writes, lane boundaries, sim-holder,
lean rules, no invented lore, no local-model calls); `ARCHITECTURE.md` holds code rules. A prompt never overrides
a doc unless the orchestrator names the locked decision.

## 3. How this channel works

- Each OpenCode lane has a folder: `.opencode/builder/` (DeepSeek) and `.opencode/art/` (GPT). In it the orchestrator
  writes `inbox.md`, one numbered job at a time, and you never edit it; you write `outbox.md`, and it never edits it.
  Read only your own lane's folder.
- Start every message in your outbox with `JOB <number>` on its own line, and add each new message at the top: the job's
  history stays below it.
- **If your outbox already holds a DONE or BLOCKED for the inbox's job number, do nothing and stop.** The same inbox may be read many times.
- **Builder: before any Unity call, run `editor_status`.** If `playMode` is not `stopped` and you did not start it, Michael is
  playing: touch nothing, write `JOB <number>` and `WAITING: Unity is in use` in the outbox, and stop. Art never calls Unity.
- A line under "Questions" in the outbox is better than a guess. Don't pick between two meanings yourself.
- No git command that writes. No job beyond the one in the inbox.
- A DONE keeps `PROTOCOL.md` §9's form (`Paths:`, `Commit subject:`, `Commit body:` with budget rise reasons, `Gates:`),
  plus net lines per folder from `git diff --numstat`.
- Builder: leave Unity out of play mode, Gameplay scene open and clean, no temp files (`Screenshots/`, `scripts/__pycache__/`, `Assets/InitTestScene*`).

## 4. Unity MCP in Code Mode — recipes that work

All tools live in `tools["unity"]`; await `tools["unity"].<name>(args)` inside `execute`. Payloads are huge —
never return a raw MCP result; summarise or slice inside JS:

```js
const r = await tools["unity"].test_run({ mode: "editor", timeout: 600 });
// r is an array of 981 { fullName, status, duration, message, stackTrace }
return { total: r.length, failed: r.filter(t => t.status !== "Passed").map(t => t.fullName) };
```

Discovery: `search({ namespace: "unity", limit: 300 })` returns all 226 tools in one go; map to names/groups in
JS. `search` matches descriptions, not names, so one broad namespace call is the reliable way.

### Status / compile

| Call | Result |
|---|---|
| `editor_status({})` | `{status, compiling, domainReloadInProgress, codeLoadCount, autoRefresh, playMode:"stopped"\|"playing", runInBackground, lastHeartbeat, projectPath, unityVersion, role}` |
| `script_recompile({})` | 73 ms no-op → `{status:"up_to_date"}`; bridge survives a no-op |
| `unity status --json` | same info as JSON (`instances[0]`: port 7800, pid, state) |

**Trap:** `editor_playmode_start` returns `null` and the next MCP call fails with "the Editor closed the request without
answering" while Unity domain-reloads. Call `editor_status` again (or `editor_playmode_stop`); the bridge is back within a
second. `editor_playmode_stop` returns `null`, next status `ready`, `codeLoadCount` +1; CLI `unity recompile` exists too.

### Tests

- **EditMode:** `test_run({ mode:"editor", filter:"ArenaBoundsTests", timeout:180 })` → **raw array** of `{fullName, status,
  duration, message, stackTrace}`; filtered 7 tests ≈ 2.7 s. Full EditMode = 981 tests, ~14 s, all passed.
- **PlayMode:** **must pass `"async-tests": true`** (D45). `test_run({ mode:"playmode", filter:"RunSeedsSmokeTests",
  "async-tests": true, timeout:300 })` → **object** `{status:"completed", duration, summary:{total,passed,failed,skipped,
  inconclusive}, results:[…]}`; 2 tests = 1.31 s. Poll with `test_status({ detail:"summary"|"failures"|"full" })`. Full
  PlayMode = 132 tests, ~4 minutes; never run while code does not compile or a scene is dirty (wedges the bridge).
- **CLI:** `unity command "test run" --mode editor --filter ArenaBoundsTests --json --result-only` prints the
  same array (2.9 s for the same 7 tests). `test_list({ mode })` returns every test; summarise in JS.

### script_eval — the workhorse

`script_eval({ code: "…C#…", timeout?, "dry-run"?, "auto-import"?, internals?, file? })` compiles against project
assemblies and returns the C# value. `"auto-import": true` added `using BattleBomb.Gameplay.Simulation;` by itself;
verified `"return d.name + \" | frame \" + d.Frame + \" | chars \" + d.Characters.Ordered.Count;"` → `"Simulation |
frame 0 | chars 0"`. `file:` runs an outside `.cs` without import; `"dry-run": true` only compile-checks. Slow-paced
sampling (positions, registrations, settled state) only; never sample fast motion.

### Console, screenshots, inspection

- `console_get({ tail: 15, level: "warn", since?, "since-session"? })` → `{entries, cursor, session, returned, dropped,
  reset, counts:{error,warn,log}, groundTruth}`. `groundTruth.consoleErrors` can read 2 with empty `entries` (older than the buffer session); `console_status` is counters alone.
- `capture_game_view({ "output-path": "Screenshots/x.png", width:1280, height:720 })` → `{width,height,encoding:"png",bytes,
  source:"screen",savedPath}`; relative to project root, blocks until written. Read it back with `read`. `capture_scene_view`
  same shape. **`Screenshots/` is NOT gitignored** — delete captures before finishing.
- `scene_list_open({})` → `[{name, path, isLoaded, isDirty, isActive, rootCount}]`; `scene_get_hierarchy({ path? })` → tree
  (filter in JS); a compact root listing is quicker via `script_eval` over `scene.GetRootGameObjects()`.
- `gameobject_find({ type: "BattleBomb.Gameplay.Simulation.SimulationDriver" })` → array of `{globalId, instanceId,
  hierarchyPath, type}`. Pass `instanceId` to `component_get_fields({ target, component, field? })`; pass **one** `field` to keep it small.
- `pipeline_list_commands({})` is enormous (~100 KB+); use `unity command --query test --detail compact --json`
  or `unity command "<group> <name>" --help`. `job_start`/`job_wait` exist for detached commands; rarely needed.

### CLI commands verified

`unity command --query <term> --detail compact --json`; `unity command "test run" --mode editor --filter X --json
--result-only`; `unity command "console get" --tail 3 --json --result-only`; `unity status --json`. Do **not** use
`unity test` for day-to-day checks: it spawns a second editor; use the running editor's `test run` via MCP or
`unity command`. `unity command test run --help` shows an Editor command's parameters.

### Shell / file traps

- **PowerShell's `Get-Content` mangles UTF-8** (em dashes, box drawing) — use the `read` tool for docs and code;
  use PowerShell only for counts, greps and git.
- **Line endings are mixed**: `EnemyCard.cs` is LF-only, `Health.cs` is CRLF. The `edit` tool preserves a file's
  endings; `write` writes LF. Never `write`-replace an existing CRLF source file.
- Running `python scripts/line_budget.py` or `find_duplicates.py` creates `scripts/__pycache__/` (untracked):
  delete it, or set `PYTHONDONTWRITEBYTECODE=1`.
- `line_budget.py` counts **the git index** (`git grep --cached`), so an unstaged worker sees only the committed baseline.
  Check impact with `git diff --numstat` against `scripts/line_budget.json`; every budget equals the committed count (no
  slack), so expect `--raise`/`--tighten` with a reason in the commit message. `find_duplicates.py` (no flag) lists the
  repo; only 2 function-body pairs exist (`HitRecord`/`HitEvent` 9 lines; `SeatInputTests` 16/18 lines), ≥0.8 similarity
  for bodies ≥5 lines.
- `codeLoadCount` increments on every domain reload — confirms a compile actually happened.

## 5. Every session

Run `editor_status` first (and `unity status --json` if MCP is silent); read the authority docs and lane file; run
`git status --short --untracked-files=all` to see others' in-flight work; grep before writing. Finish with the full
EditMode gate, touched PlayMode classes, full PlayMode if the sim is yours, temp-file cleanup, and `DONE` in
your lane's `outbox.md` with exact paths, subject, body, gates and net lines per folder.
