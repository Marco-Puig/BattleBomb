# Lane: Builder

**Mission:** build the engineering milestones in Unity, one task at a time, with both test gates green
before anything is called done. You hold **the sim** by default (PROTOCOL rule 4): you are the only lane
that writes under `Assets/` unless the orchestrator lends it out.

**Owns:** `Assets/`, `Packages/`, `ProjectSettings/` (while holding the sim) ·
`ArtSource/environments/castle-tavern/layout.json` · this file.

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file.

---

## RESUME POINT

**Next: Fire's floor mark, sparks, and looks II and III in their own colours** (EFFECTS.md "Evolutions"), only on the
orchestrator's `CONTINUE`: it waits for Michael's yes and Art's files. Deferred, build none: the sack while down (D64).

**Waiting on Michael:**
- The playtest answers and the barkeep's sheet A edit, both in the board's queue. Sheet A re-cuts to the same names,
  canvases and pivots, so it is a file swap.
- The ranks that bring Fire's looks II and III: `_from` on `FireLine2.prefab` and `FireLine3.prefab`, set by the
  `Save` lines in `CastFxBuilder.Rebuild`. Change both places. Both play look I's sheets until their own are drawn:
  the same frames in other colours, named `<look>-blast` and `<look>-rush`, passed to `FireLine`.
- **Task 105** is Michael and Marco's sitting, on `QUIET`. What to confirm and close out is on the board.

**Recorders,** in the session's scratch folder while it lasts, each naming its files by the word in `fight-tag.txt`:
- `fight.cs` records a scripted two-player fight, and `fight-before1.txt` is what it must match.
- `many.cs` records 20 casts an element by both players, both ways. `many.py new4 <tag>` compares two runs.
  `cast-power.txt` is the spell damage both players' gear adds and `cast-rank.txt` the rank of the plain knife they
  hold: 0 for none. Enter play mode afresh for each run and start it at once, or some pieces land a frame later.
- `stress.cs` counts the most pieces alive under non-stop casting. `alive/record.cs` and `alive/final.py` make the
  sheet of Fire's cast, in the folder `alive/tag.txt` names.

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
- **A particle's height curve is in world units** once width and height have their own curves: its start size
  multiplies the width alone, unless it is given both.
- **`VerticalBillboard` draws a particle about 0.7 of its size.** To stand one upright at true size, use a plain
  billboard with its alignment set to `World`.
- **A test can see several steps in one render frame.** Record per-step facts from `Stepped`, never from
  `Frame` read between yields.

## PlayMode tests

- Every fixture but `SeatJoinSmokeTests` (Input System's own base) derives from `SmokeFixture`: the front
  door, the waits, `Walk`, `Tap`, and a `Close` that clears the session and any headless guest.
- `Steps` and `Until` count simulation steps. `UntilFrames` is for loads, menus and handshakes.
- A signature is checked through `OnlineHostSmokeTests.CastBothWays` and `WatchSignature`: host facing
  right, guest facing left. A new one adds only what is its own.
