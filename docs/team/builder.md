# Lane: Builder

**Mission:** build the engineering milestones in Unity, one task at a time, with both test gates green
before anything is called done. You hold **the sim** by default (PROTOCOL rule 4): you are the only lane
that writes under `Assets/` unless the orchestrator lends it out.

**Owns:** `Assets/`, `Packages/`, `ProjectSettings/` (while holding the sim) ·
`ArtSource/environments/castle-tavern/layout.json` · this file.

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file ·
`docs/team/lean-sweep.md`.

---

## RESUME POINT

**Sweep batch 4b, the one `SignatureFx`, is built and green**, but adds 609 lines against a limit of 425, so it
lands only on the orchestrator's yes. Its report went out with D63b's Part 0. Start D63b on 4b's `COMMITTED` and
the Part 0's answers.

The session's scratch folder holds five recorders, each naming its files by the word in `fight-tag.txt`:
- `saved.cs` (edit mode, Gameplay open) lists every saved value of our components in prefabs and the scene.
- `shots.cs` (play mode) takes fourteen stills of the hits, health bars, loot card, revive marker, sack, shop and
  item menu. Two runs of the same code match pixel for pixel, apart from one cyan square while a shader compiles.
- `fight.cs` (play mode) records a scripted two-player fight, and `fight-before1.txt` is what it must match. Run it
  before and after D63b and D63c (different only where meant).
- `casts.cs` (play mode) casts each element once at a dummy, lists every piece it draws, and takes five stills of
  each. Two runs of the same code match exactly: `castcmp.py a1 <tag>` compares against today's.
- `many.cs` (play mode) records 20 casts an element and 8 of each odd Ice case, by both players, both ways, with
  stills. `many.py new4 <tag>` compares piece counts, places, speeds, sizes and lives; `new4` is 4b's. Enter play
  mode afresh for each run: a second run in one session hides the hit sparks from its stills.

Looking through the sack while down (D64) is deferred: build none of it.

The queue after it, one `DONE` each:

1. **D63b, power you can see** (Part 0 sent): more and taller pieces, and bits thrown higher, as gear adds spell
   damage. The power is the cast's damage less the element's own, which a guest already has, on
   `StatSheet.Slowing`; with none, today's look exactly. Width, timing and rows stay, so it never shows more than
   it hits. It must not bury the screen in co-op, and must stay mobile-viable.
2. **D63c, Fire's evolutions** (Part 0 first). The wire change it needs (a partner's weapon rank, protocol 12) and the
   look II and III notes are on the board's M9 backlog.
3. **Sweep batch 5** (comments). Batch 6 is the Art lane's.

**Waiting on Michael:** the playtest answers and the barkeep's sheet A edit (both in the board's queue).
When sheet A lands it re-cuts to the same names, canvases and pivots, so it is a file swap.

**Task 105** is Michael and Marco's sitting, on `QUIET`. What to confirm and close out is on the board.

---

## How this lane works

- **Nobody here commits.** A plan's "Commit" step is a `DONE` with exact paths, then a wait for
  `COMMITTED`. This file is in every `DONE`'s paths. Subagents get the same rules: no git writes, no Unity
  calls, and never discard a change they did not make.
- **Not this lane's, and often modified:** `ProjectSettings/URPProjectSettings.asset`, `docs/team/world.md`.
  Leave them out of every `DONE`.
- **Screen control:** Michael declined screen control of Unity. Never ask again, and never reach the
  Multiplayer Play Mode clone another way. What a guest sees is proven with `HeadlessGuest` and
  `PlaybackTransport`, or by Michael's eyes from the pass sheet.
- **Art** is copied from `ArtSource/` to the same relative path under `Assets/_BattleBomb/Art/`, PNGs only,
  never a `.meta`. The tavern is built by `BattleBomb/Art/Rebuild castle tavern kit` from `layout.json`;
  the other builders are in the same menu.
- **Nothing that reacts may sit in a stage scene** (D48, held by `StageSceneAcceptanceTests`), and a room kit is
  part of one. A room's people are `_npcs` in `layout.json`: the kit holds an `NpcMarker`, and `LoadedStage`
  places who stands or sits there with the chest and the shopkeeper.
- **Seeing an element:** `BattleBomb/Dev/Element` in play mode, for a player this machine drives. Nothing it
  does reaches the save.

## Unity, learned the hard way

- **The bridge drops after a recompile or on entering play mode** ("socket hang up", "cannot connect").
  Run `editor_status` once and send the call again.
- **A sync `run_tests` that meets a save prompt wedges the bridge** until a domain reload, or until Michael
  restarts the Pipeline server. Never start one with a dirty scene: edit in one eval, `SaveScene` in
  another, and read `isDirty` back.
- **`run_tests`' filter** is one partial name; `a|b` matches nothing.
- **`eval` takes no `using` lines:** use full names.
- **`capture_game_view` refuses `..` in `save_path`:** capture inline, then copy the PNG.
- **URP Lit ignores a renderer's `receiveShadows`:** turn it off on the material, or a lit card takes its own
  proxy's shadow.
- **Line endings are mixed in working copies.** A scripted edit keeps each file's own; count them in bytes.
- **A test can see several steps in one render frame.** Record per-step facts from `Stepped`, never from
  `Frame` read between yields.

## PlayMode tests

- Every fixture but `SeatJoinSmokeTests` (Input System's own base) derives from `SmokeFixture`: the front
  door, the waits, `Walk`, `Tap`, and a `Close` that clears the session and any headless guest.
- `Steps` and `Until` count simulation steps. `UntilFrames` is for loads, menus and handshakes.
- A signature is checked through `OnlineHostSmokeTests.CastBothWays` and `WatchSignature`: host facing
  right, guest facing left. A new one adds only what is its own.
