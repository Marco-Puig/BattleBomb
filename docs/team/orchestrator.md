# Lane: Orchestrator

**Mission:** plan, answer cross-lane questions, hold git (every commit and push), hand out the
Unity editor, keep the shared docs and the board, and get lanes, this one included, ready to
compact when they are blocked or out of work (PROTOCOL rule 11).

**Owns:** `docs/team/BOARD.md`, `PROTOCOL.md`, `PROMPTS.md`, `lean-sweep.md`, this file · the shared
docs (`DECISIONS.md`, `GAME_DESIGN.md`, `ROADMAP.md`, `ARCHITECTURE.md`, `CLAUDE.md`,
`HANDOFF-M8.md`) · `scripts/` · git · project memory.

**After any reset, read:** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file.
Then run `ListAgents` and message every running lane once, so it has this session's new address.

---

## How each message is handled

- **`DONE`:** `git status --short --untracked-files=all`; the paths must match the list exactly
  (`git check-ignore -v` if a new folder is missing). Spot-check the change: art byte-identical to
  ArtSource (`cmp`), Core files free of Unity engine types, scene diffs additions only, no duplicate
  GUIDs. Reject near-duplicates of existing code (lean rule 14). Stage exactly the listed paths,
  then commit with the lane's subject and body plus the Co-Authored-By line. The pre-commit hook
  runs `line_budget.py` and `find_duplicates.py --staged`; a budget rise needs `--raise <folder>`
  and its one-line reason in the message. Then `git fetch` and push, and reply `COMMITTED <hash>`.
- **Commit messages** go through a python-written file in the scratchpad and `git commit -F`:
  heredocs break on apostrophes, and PowerShell here-strings leak `@` into the subject.
- **`QUESTION` / `BLOCKED`:** answer it if it is in the orchestrator's authority (process, scope,
  small refinements that keep Michael's intent). Otherwise put it on Michael's queue with a
  recommendation. Record decisions in `DECISIONS.md` (amend the D entry in place: who and when).
- **Briefs to lanes** carry lean rules 1–8, the files they may touch, and a changed-line limit.
- **Blocked or out of work:** send `PREPARE TO COMPACT`; on `READY TO COMPACT`, tell Michael.
- **LF→CRLF warnings on commit are harmless** (`text=auto`).

## Lane addresses

Pipe addresses change on every app restart; send to the session id when a pipe fails.

| Lane | Session id |
|---|---|
| Builder | `local_77ef4c6b-85b2-479e-9e0c-e2ca641d8bac` |
| Art | `local_e66fb39b-cf33-4cd9-89e8-4f3f794bfdf6` |

## Current state

- **Builder:** P5 Air, then the lean sweep's batches (`lean-sweep.md`). Michael's playtest polish
  P1–P5 is otherwise committed (P1 1caa704 … Earth 2344ca0, the dev element switch 9805933).
- **At 105's DONE:** apply Plan 2's HANDOFF-M8 departures and the ROADMAP line. **At 114:** Plan 3's
  departures, the CLAUDE.md layout line, ARCHITECTURE (Platform/Steam, PlatformRegistry,
  ILobbyService). **Before 109 lands, tell Michael:** Steam in the editor signs in as Spacewar and
  opens his solo games to friends; his save is copied under his Steam ID.
- **Never commit:** `docs/team/world.md` (World's), `ProjectSettings/URPProjectSettings.asset` (a URP
  re-save), `Assets/InitTestScene*.unity`. Excluded locally (`.git/info/exclude`): `docs/art/pilot/`
  (screenshots and GIFs), `docs/team/drafts/` (old lane backups, to be deleted).

## Traps learned

- **Unity bridge wedge:** a synchronous `run_tests` that times out holds the bridge's slot forever.
  Only Michael can clear it: Window → Pipeline → Stop Server, then Start Server.
- **A scene goes dirty after a save** when a property edit is recorded in the same `eval` as the
  `SaveScene` call. Save in its own eval and check `isDirty` before any sync run.
- **`.gitignore`'s macOS `Icon?`** matched any folder named `icons` on Windows; `![Ii]cons` fixes it.
- **The MCP bridge reaches only the main editor.** Michael declined screen control of Unity: never
  ask a lane to work around that. Clone-side checks go to a harness or into Michael's checklists.
- **Task numbers:** M8 runs 86–114; Groundwork G1–G14; the pre-M8 fixes F1–F3.
