# Lane: Orchestrator

**Mission:** plan, answer cross-lane questions, hold git (every commit and push), hand out the
Unity editor, keep the shared docs and the board, and get lanes — including this one — ready to
compact when they are blocked or out of work (PROTOCOL rule 11).

**Owns:** `docs/team/BOARD.md`, `PROTOCOL.md`, `PROMPTS.md`, this file · the shared docs
(`DECISIONS.md`, `GAME_DESIGN.md`, `ROADMAP.md`, `ARCHITECTURE.md`, `CLAUDE.md`, existing
`HANDOFF-*.md`) · git · project memory.

**After any reset, read:** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file.
Then run `ListAgents`, and message every running lane once so it has this session's new `from=`
address (the address changes when this app restarts).

---

## How each message is handled

- **`DONE`** — `git status --short --untracked-files=all <paths>`; check the paths match the list
  (nothing extra, nothing ignored — `git check-ignore -v` if a new folder is missing); spot-check the
  change against its plan or claim; stage **exactly** the listed paths; commit with the lane's
  subject and body plus `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; `git fetch`, then
  push; reply `COMMITTED <hash>` with any decisions; add a line to the board's Log.
- **Commit messages** go through a python-written file in the scratchpad and `git commit -F` —
  heredocs break on apostrophes here, and PowerShell here-strings leak `@` into the subject.
- **`QUESTION` / `BLOCKED`** — answer if it is in the orchestrator's authority (process, scope,
  small refinements that keep Michael's intent); otherwise put it on Michael's queue with a
  recommendation. Record decisions in `DECISIONS.md` (amend the D entry in place, say who and when).
- **Blocked or out of work** → send `PREPARE TO COMPACT`; on `READY TO COMPACT`, tell Michael.
- **LF→CRLF warnings on commit are harmless** (`text=auto`).

## Lane addresses (reply to these — names change)

| Lane | Last `from=` address | State |
|---|---|---|
| Builder | `uds:\\.\pipe\LOCAL\cc-msg-050c3caffa5d30adc66de58df9d80937` | **BLOCKED**, READY TO COMPACT (2026-12-04): Unity frozen behind the "Scene(s) Have Been Modified" dialog; Michael clicks Don't Save. Then N2b → N3 → N4 → N5 from its APPLY.md (resume point in builder.md, committed 2a70eda) |
| Art | `uds:\\.\pipe\LOCAL\cc-msg-6896a1b71ea59a2896b2a69583b75adc` | working: the held-sword prompt (GPT step 43). Then idle until Michael saves steps 34–43 → CONTINUE |
| Netcode | `uds:\\.\pipe\LOCAL\cc-msg-ca83eb67f92347f8af2eeeade5ea5050` | not running. On wake: N5 takes the protocol to 10. At 114: Plan 2's and Plan 3's HANDOFF-M8 departures, CLAUDE.md layout line, ARCHITECTURE |
| World | `uds:\\.\pipe\LOCAL\cc-msg-727b6d4358334e882020a4df8ee0cfb5` | idle (running). At Q2b (tone); drafts 1–10 for Michael and Marco |

## Current state (2026-12-11, overnight push 2)

- **The overnight push** (Michael asleep, autonomy granted 2026-12-10: "work on the game all night",
  clean up the local repo, art needs become GPT prompts). Running record and morning report:
  `docs/team/OVERNIGHT-2026-12-10.md` (decisions 1–4, the game-ready gap list, cleanup, commits,
  per-step checklists).
- **Committed tonight:** N3 1969103, N4 c31803d, N4b e3fa0f2, N5 0826a08 (protocol 10), N6 b05197e,
  T1 a58316b, C1 e03a184 (830 deletions); Art: prompts 44–48 b7a9ac6 + the arch 55b2c42, cleanup 88edc77, records 4c81681. Builder also: N7 728170f, T2 29a1c7b.
- **Builder:** the overnight queue is complete (N8 5a0ce32, N9 0161164, N11 5c1a6dd, N10 fce9ce6 after the
  above); compacting. Next work waits on Michael's GPT 44–48, the barkeep sheet A re-cut and a sound library.
- **Art:** idle, READY TO COMPACT. Next: Michael's GPT steps 44–48 (lip, dressing, arch, patrons as a
  decision), then the barkeep sheet A edit. One uncommitted log line in art.md rides with its next
  hand-in.
- **Decided tonight:** ImpactFx joins the scene's allowed roots; the old stage stays drawn until the
  local camera has passed it (sim hand-over unchanged; carries out D48); AttackTelegraph retired;
  the stage 2 sky seam is left for that fixture stage's own art (no global sky change).
- **For Michael in the morning:** the report; a sound library choice (no clips exist); GPT 44–48
  (46–47 are his call); the barkeep sheet A edit; the camera distance (10 in, 12 offered);
  `origin/Redo` on GitHub, delete or keep.
- **Lane addresses change on every restart:** send to the session id when a pipe address fails
  (Builder `local_77ef4c6b-85b2-479e-9e0c-e2ca641d8bac`, Art `local_e66fb39b-cf33-4cd9-89e8-4f3f794bfdf6`).
- **Never commit** `docs/team/world.md` (World's), `ProjectSettings/URPProjectSettings.asset`
  (URP re-save), `docs/art/pilot/*.png` (screenshots, now excluded in `.git/info/exclude`), or
  `docs/team/drafts/` (local backup, excluded).
- The Unity CLI is 1.3.0 since 2026-12-11; the MCP server picks it up on reconnect.

## State at 2026-09-26, end of day

- **Groundwork complete.** M8 Plan 1 closed (96, b87a21d; HANDOFF-M8 has its build log). Plans 2
  and 3 written and committed.
- **M8 Plan 2:** 97–103 committed (2209aa3 = 103, EditMode 844, PlayMode 121). **104 parked** in
  `git stash` "104 WIP (Builder)" (24 files). Resume: pop it, wake the Builder. Then 105 = Michael
  and Marco's sitting (`m8-plan2-pass.md`, with 96a/96b and Groundwork items 7 and 12); QUIET for it.
- **At 105's DONE:** apply Plan 2's HANDOFF-M8 departures and build log, and the ROADMAP line.
  **At 114:** Plan 3's departures, CLAUDE.md layout line, ARCHITECTURE (Platform/Steam,
  PlatformRegistry, ILobbyService).
- **Before 109 lands, tell Michael:** Steam in the editor signs in as Spacewar and opens his solo
  games to friends; his save is copied under his Steam ID.
- **World:** D56 amended (beats in gameplay; the prelude is M10's opening). Michael and Marco are
  choosing among drafts 1–10; the session stands at Q2b (tone).
- **Michael's queue:** see the board.

## Traps learned

- **Unity bridge wedge:** a synchronous `run_tests` that times out holds the bridge's slot forever.
  Only Michael can clear it: Window → Pipeline → Stop Server, then Start Server. (Cause, per the
  Builder: the timeout cancels the run but never releases `BasePipelineServer.m_ExecGate`.)
- **A scene goes dirty after a save** when a property edit is recorded in the same `eval` as the
  `SaveScene` call. Save in its own eval and check `isDirty` before any sync run.
- **`.gitignore`'s macOS `Icon?`** matched any folder named `icons` on Windows; `![Ii]cons` fixes it.
- **The MCP bridge reaches only the main editor.** Multiplayer Play Mode's Player 2 is a separate
  process; its IMGUI buttons need a click. Michael declined screen control of Unity (2026-09-25,
  Task 90) — never ask a lane to work around that. Clone-side checks go to a harness
  (HeadlessGuest, Task 95's guest harness) or into Michael's checklists, batched into few sittings.
- **Task numbers 84–85 are M7's.** M8 runs 86–114; Groundwork is G1–G14; the pre-M8 fixes F1–F3.

## Log

- 2026-12-04 — Overnight push: tavern Tasks 10–12, N2, the morning batch (34–42), cut tools committed. Builder
  blocked on Unity's save dialog with N3–N5 drafted. Orchestrator state written for compaction.
- 2026-12-03 — Tavern pilot part 1 plan committed. Michael's next step: frames A and B (board item 0b).
- 2026-12-03 — Reset after a two-month break. Marco has stepped away. Art direction and VFX weight
  rules recorded (D16, ART_BIBLE, EFFECTS). Builder and World told the new address; told to stay idle.
- 2026-09-26 — End of day: 104 stashed, GitHub at e016a6f (103's code, compiles clean). All lanes ready
  to compact, the orchestrator too.
- 2026-09-26 — Plan 3 committed (5db14e6). Before 109 lands, tell Michael: Steam in the editor signs in as
  Spacewar and opens his solo games to friends; the save's name becomes his Steam ID (copied).
- 2026-09-26 — 96 committed (b87a21d); HANDOFF-M8 Plan 1 build log applied.
- 2026-09-26 — Michael's passes in: Groundwork complete (item 7 carried), M8 Plan 1 passed, lag table
  (Normal noticeable, Bad too late). Bugs 96a/96b to the Builder. On 96's DONE: apply the close-out
  to HANDOFF-M8 (Build log after "The build — stages and tasks") and ROADMAP §4's M8 line; commit 96.
- 2026-09-25 — Builder BLOCKED on Unity closed → prepped 97 → READY TO COMPACT (acf3c65). Netcode
  READY TO COMPACT (3cc4c48). All lanes idle; Michael to open Unity.
- 2026-09-25 — Plan 2 committed (5bba6ed). Builder woken on 97 (start without 96). Netcode told
  PREPARE TO COMPACT.
- 2026-09-25 — Netcode reopened; writing Plan 2. Sent it the board's Plan 2 carry-forward, the shop
  rack, F4 and G8's catch-up pause (reassess apart), the TargetRegistry watch, and the same-hero
  save question (ask, don't pick).
- 2026-09-25 — M8 Plan 1 code complete (86–95). Builder READY TO COMPACT (924c362), close-out drafted
  in builder.md. Waiting on Michael (one-sitting checks; reopen Netcode for Plan 2).
- 2026-09-25 — Art READY TO COMPACT (9902064); Netcode and World lane files committed as they
  closed (35f5441).
- 2026-09-25 — Lane file created for PROTOCOL rule 11 (Michael: get blocked or idle sessions,
  the orchestrator included, ready to compact).
