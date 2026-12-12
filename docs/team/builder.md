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

**Sweep batch 1 (the test helpers): DONE sent,** waiting for `COMMITTED`. Don't touch its paths until then.

The queue after it, one `DONE` each:

1. **D63a, the reach curve** (limit 120 changed lines with tests; tests no larger than the code).
   - Today `MagicKit.ScaledByGear` → `Boosted` (`Core/Combat/MagicKit.cs`) adds the summed Magic Range
     straight to the splash length and aura radius. One affix rolls 0.5–1.5.
   - One Core function: zero at zero, always rising, each step smaller, never above an authored ceiling
     (suggested: `ceiling × (1 − e^(−stat / scale))`). Ceiling and scale sit on a tuning asset the kit
     already reads.
   - Match today's reach at about one affix, so nothing gets shorter. State the numbers chosen.
   - Red-first EditMode tests in the nearest MagicKit or stat test class. Check that a guest draws the
     capped reach.
2. **The tavern's dressing and patrons.** The art is cut (183aa55); the orchestrator sends the brief.
3. **Sweep batches 2, 3 and 4** (`lean-sweep.md`). Batch 4 starts with its Part 0, which sets its limit.
   Ice joins `SignatureFx` there, and `CastAndCheckIceWave` joins `WatchSignature`.
4. **D63b, power you can see** (Part 0 first): more, taller and faster pieces as spell power grows, on the
   same kind of capped curve. It must not bury the screen in co-op, and must stay mobile-viable.
5. **D63c, Fire's evolutions.** The wire change it needs (a partner's weapon rank, protocol 12) and the
   look II and III notes are on the board's M9 backlog.
6. **Sweep batch 5** (comments). Batch 6 is the Art lane's.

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
