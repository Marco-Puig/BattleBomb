# Lane: Builder

**Mission:** build the engineering milestones in Unity, one task at a time, with both test gates green
before anything is called done. You hold **the sim** by default (PROTOCOL rule 4): you are the only lane
that writes under `Assets/` unless the orchestrator lends it out.

**Owns:** `Assets/`, `Packages/`, `ProjectSettings/` (while holding the sim) ·
`ArtSource/environments/castle-tavern/layout.json` · this file.

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file.

---

## RESUME POINT

3c, merging, is finished. Earth's `_drawingColor` waits for Michael's pick: one number.

**Now a link between two PCs,** for development builds and the editor only; at most 50 changed lines. `LocalSocketTransport.Listen`
hears this PC alone, and nothing lets a player type an address.
- The dev panel gets a switch, off at every start: off as today, on hears every network and shows this PC's address and port.
  Join takes a typed address. Never in a release build, never by the Friends switch.
- A malformed first message must close the link and throw nothing: if it does not, tell the orchestrator before fixing it. A
  version mismatch must give both sides a clear line.
- Test it through this PC's own network address. If Windows shows a firewall prompt, leave it, stop and say so.
- Then rewrite `docs/team/netcode/collaborator-how-to-run.md` for Marco, no longer than it is now.

Then Unity's five rewritten settings files, as a DONE of their own; then step 4, whose brief comes with 3c's COMMITTED.

Deferred, build none: the sack while down (D64). Gear's spell damage adds whirls to Air, never leaves or bolts.

**How a look works:** a spell is one prefab. `CastFxBuilder.Looks` holds the rank that brings each look, a layer's
`Third`, `Fourth` and `Fifth` are its drawings from look 3 on, `Grows` makes it `Grown`'s share of its full size in each,
and `Each` gives a cue its pieces look by look. The game copies a system the first time a cast needs it in another drawing,
and every player shares the copy.

**How a floor mark works:** `CastFxBuilder.Mark` is one row of data a spell. Its drawing is greys, its colours by the second
are the four `cooling` textures kept in its material, and it is drawn with the floor so that shadows fall on it on every
renderer. A cue that `Covers` gives each piece a system to itself, so the newest mark lies on top.

**How high a blow reaches** is `AttackTuning.ReachUp`: 2.5, or 0.8 for the small and large slimes, which a jump is above from
step 5 to 28 of 33. The first player attack to author it adds it to the wire. Change an attack or enemy with its `With` methods.
**An enemy's size** is `_bodyRadius`: the room it takes along the road, and how far out it is hit. However wide, it is no deeper
than a player, so lanes stay open. **Its element** is rolled by the host when
its wave says `RollsElement`, and is in every snapshot, because an enemy has no message of its own when it appears.
**Its drawing** is three poses (`_rest`, `_windup`, `_hurt`), each a back, a front and a face, and `_cardHeight` on the same
asset. The back is the whole body; the front is only drawn over an elite's item. `EnemyCard` picks the pose and works out the colour laid over the greys; each layer's `HitFlash` does the tinting. A
wind-up with no body of its own swells the rest one. Another enemy is data. An elite's item crosses as its id.
**What it comes apart into** is `_splitsInto`, and the next size up is `_growsInto`: each must be in the stage's roster, where the
guest looks it up. `StageRunner.Grow` starts one growing, as the crown's shot will; it takes `EnemyBrain.GrowSteps`. Two smallest
ones that have neither struck nor been struck for `LeftAloneSteps` are set walking together, a pair every half second at most
(`MergeTheNearest`), and `StepSizes` swaps them for one when they meet.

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
- **Seeing an element or a look:** `BattleBomb/Dev/Element` and `BattleBomb/Dev/Look` in play mode. Neither is saved.
  `BattleBomb/Dev/Grow the nearest enemy` grows the one nearest Player 1.

## Unity, learned the hard way

- **The bridge drops after a recompile or on entering play mode.** Run `editor_status` once and send the call again.
- **A test run that meets a save prompt wedges the bridge** until Michael restarts the Pipeline server. Never start one
  with a dirty scene.
- **To run some classes,** `script_eval` a `TestRunnerApi.Execute` whose filter's `groupNames` is a pattern: `A|B` works there.
  Write nothing under `Assets/` while PlayMode runs: the recompile ends it.
- **A build saves where the real game does,** and Unity writes settings files as it starts. Give it another `productName`, then
  check `git status` for `ProjectSettings/` and `Assets/Settings/`. Two copies on one PC meet through `NetDevOverlay`.
- **Since Unity 6000.7** a shader includes URP's `Core.hlsl` before `Lighting.hlsl`, and `capture_game_view` draws overlays too.
- **URP Lit ignores a renderer's `receiveShadows`:** turn it off on the material, or a card takes its proxy's shadow.
- **Line endings are mixed in working copies.** A scripted edit keeps each file's own; count them in bytes.
- **A particle's height curve is in world units** once width and height have their own curves: its start size
  multiplies the width alone, unless it is given both.
- **`VerticalBillboard` draws a particle about 0.7 of its size.** To stand one upright at true size, use a plain
  billboard with its alignment set to `World`.
- **Any enemy a test spawns may roll elite.** Where that matters, `Hold(enemy, 0)` makes it ordinary.

## PlayMode tests

- Every fixture but `SeatJoinSmokeTests` (Input System's own base) derives from `SmokeFixture`: the front
  door, the waits, `Walk`, `Tap`, and a `Close` that clears the session and any headless guest.
- `SmokeFixture` draws one simulation step a frame (`Time.captureDeltaTime`), as fast as the machine can: the full run takes
  four minutes. `Time.unscaledTime` stays real, so `RealSeconds` waits out a menu's dwell, a stick's repeat or a silence.
- `Steps` and `Until` count simulation steps. `UntilFrames` is for loads, menus and handshakes.
- What to run when is in `ARCHITECTURE.md` §8. The game draws several steps in a slow frame: a test of that sets its own
  `captureDeltaTime` and records per-step facts from `Stepped`.
- A signature is checked through `OnlineHostSmokeTests.CastBothWays` and `WatchSignature`: host facing
  right, guest facing left. A new one adds only what is its own.
