# Lane: Builder

**Mission:** build the engineering milestones in Unity, one task at a time, with both test gates green
before anything is called done. You hold **the sim** by default (PROTOCOL rule 4): you are the only lane
that writes under `Assets/` unless the orchestrator lends it out.

**Owns:** `Assets/`, `Packages/`, `ProjectSettings/` (while holding the sim) ·
`ArtSource/environments/castle-tavern/layout.json` · this file.

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file.

---

## RESUME POINT

The link between two PCs is finished, for development builds and the editor only. Earth's `_drawingColor` waits for Michael's
pick: one number.

**How the link works:** `LocalSocketTransport` hears this PC alone. Given what to hear, it also makes a new code, and whoever
does not send that code within two seconds is closed on before the session hears of them. `NetSession.HostLocal` fills `Invites`,
the lines the dev panel copies for a friend to paste. Until it is greeted, a host closes on anything but a greeting; that is for
every transport, Steam's too.

**The settings files are as Unity 6000.7 writes them,** so a build changes none of them. Its two new screen effects (surface
cache lighting and screen space reflections) are off in `DefaultVolumeProfile.asset`.

**Step 8, the champion, is in pieces 8a to 8e;** 8a, the swallow, and 8b, the sweep, are written. He wears the large slime's drawings
at 6 units. Next, each on the orchestrator's word: 8c his health bar and his end, 8d Stage 3 joins Chapter 1 (the
`Trial` chapter and its Dev menu entry go), 8e his own body. The room past the gate is plain, with a grey counter: its look waits for
Michael. The alien is a stand-in until Michael picks one. Build nothing that is only *Proposed* in `docs/world/CHAPTER_1.md`. The gear
that floats in the big slime is scenery.

**The see-through body over a knight is written, but its test fails** on the large slime: with the knight put in front of it, it is still
see-through 15 steps later. The fade needs 12, and a test draws one step a frame, so it is not just slow. Log where both knights
stand from that slime at that moment: the other one, or the arena's edge moving the one placed, may have left somebody behind it.
It is 60% solid: at 70% the sword is lost in the red flash of a hit. While its front is drawn as well, the back thins further, to the
same 60% in all. The white arc of a swing stays hidden, because a card writes depth, and the face stays solid, as the warning.

**Ideas for the champion's later pieces, not built:** a sword that always drops needs little. `GenerationContext` already forces an item
(`ForcedDefinitionId`) and a lowest quality (`MinQuality`); new is the item, and a mark that keeps it out of every other roll. For
Stage 3, the pit's road, verge, hills and sky must stop at its exit, x 70, and today they run on to 95.2. Measure first whether
Stage 3 has loaded before the camera sees that far, and only then draw pieces for "beyond".

**How the swallow works:** an enemy whose definition has a `_swallow` takes in the first standing player its blow hits, nearest first,
so its `_maxTargets` must cover every player, or one lying down shields the rest. The player owns the state (`PlayerCondition.Inside`,
in every snapshot) and steps their own struggle; the enemy carries them, and lets them out beaten, freed or out of time
(`EnemyActor.CarryInside`). Nobody who is down is inside. While it is `Full` it stands still, and once it is empty it is staggered.
The camera stays far enough back for the tallest body in the arena (`CameraFraming.RoomForHeight`); below 4.29 units nothing moves.

**How an enemy with several attacks works:** its definition lists them, each with its own wind-up drawing, and it takes them in turn:
the next one's turn comes whenever it is free to walk again, whatever ended the last one (`EnemyBrain.NextAttack`). Which it is at is
part of its state, so a guest knows it too. The first of them is the one that swallows. The champion's second, the sweep, reaches
every lane in front of him and 0.8 up, so it is jumped. The ground marker ends where the lanes do.

**How the slime takes a thing:** the thing is a performer that appears on its spot and leaves. The slime runs onto it, swells, and
only once it covers all of it does the thing leave; the yard it stood on stays, as part of the scene. The check on this walks over
every such thing in Chapter 1, so a new one is data. The shed follows the cart in the same beat, with a stand beside it first.

**Where the road ends:** Stage 2's inside reaches back over Stage 1 at z 8.6, and loads once the last gate opens. So the village's sky
stands at z 8.4 and starts at the ground, its sky and hills turn towards the players behind the last cottage, which hides the join, and the three pieces called "beyond"
fill what is seen past the end until then. The slime lies at x 68.6 to hide its own inside.

**How the crowd works:** a spectator is a prefab with `NpcLife` set to `_watchesFight`: one card, no arms, in a random element's
colour on each machine, paled by a fifth so that a brown one's face can be read. It listens to the driver's hits, so a guest's crowd does the same. `PitStand1` and `2` are a stand with 12
and 13 of them, and six `NpcMarker`s behind the fence bring them in. The wood is drawn unlit, a little darker than its drawing, because the
light would shade each angle differently. The slime from outside is its drawing cut off before the face, by the material's tiling.
The road, the hills and the sky run on past the exit, which only a chapter's last stage may do.

**How a gate falls:** the arena has `FallSteps` above 0, its scene has the spot `Gate`, and the second of the stage's `_performers`
is the gate, with the poses standing and flat. While one enemy is left and no more are to come (`StageRun.FallAhead`), that one does
not come apart: `EnemyActor.FallOnto` throws it onto the spot from wherever it is beaten, and its dying beat waits until it lies
there. `StageRunner.StepGate` holds the gate in its pose, also in the room past it. A guest who drops in there is told of it by
`StageBeats.Recall`.

**How a room throws its players on:** the arena after it has `FlightSteps` above 0, the stage has the spots `Opening` and `Landing`,
and the first of its `_performers` is the opening, with the poses stirring and clenched. `StageRunner.StepStrain` counts while all
the living are at the opening and draws them together. `CharacterActor.Throw` then sends each from where they are to a lane of their
own, all down at once (`MovementTuning.Thrown`). The floor, and with it the camera, flies with the last of them, so a body left
behind does not hold it back; out of any other room it waits at that room's edge, as it always did.

**How water works:** a `CheckpointRoomMarker` whose `_water` has a height is full of it. `SimulationDriver.TryGetWaterAt` judges it
by x, for each knight alone, and `MovementTuning.Swimming` makes their tuning from it: a held Jump rises to the top, letting go
sinks. A stage puts its chest, dummy and shopkeeper out as its scene lands, so they are there before the first knight walks in.
The floor in there is a see-through film that only takes shadows: its glow is set so that it vanishes in the light.

**How a beat works:** `ArenaAuthoring.Beats` is a list of cues and what starts it: steps into the arena, or a living player near
a spot. One set of beats plays the whole cast: a cue's `Who` is a place in the stage's `_performers`. `BeatRun` (Core) says which
cue is due, `StageBeats` finds its spot or target and tells the host's guest, and `StagePerformer` does it on both. A spot is an
`NpcMarker` with nobody on it, called by its object's name. Every size is said, in percent: an Appear without one is invisible.
A due beat cuts off the one before it. A wipe starts them again, and leaving the arena ends them. The cast belongs to its
`LoadedStage` and stands in its scene, so at a hand-over it stays behind in view, on the guest too.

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
guest looks it up. `StageRunner.Grow` starts one growing, as the alien's shot does; it takes `EnemyBrain.GrowSteps`. Two smallest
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
  `BattleBomb/Dev/Grow the nearest enemy` grows the one nearest Player 1, and `Fight the champion` starts his arena.

## Unity, learned the hard way

- **The bridge drops after a recompile or on entering play mode.** Run `editor_status` once and send the call again.
- **A test run that meets a save prompt wedges the bridge** until Michael restarts the Pipeline server. Never start one
  with a dirty scene.
- **To run some classes,** `script_eval` a `TestRunnerApi.Execute` whose filter's `groupNames` is a pattern: `A|B` works there.
  Write nothing under `Assets/` while PlayMode runs: the recompile ends it.
- **A build saves where the real game does,** and Unity writes settings files as it starts. Give it another `productName`, then
  check `git status` for `ProjectSettings/` and `Assets/Settings/`. Two copies on one PC meet through `NetDevOverlay`.
- **What only developers get** is inside `#if DEBUG || UNITY_EDITOR`. `DEBUG` follows the Development Build tick. The player
  setting Managed Code Variant must never be Debug: that puts it in a release too. `PlayerBuildInterface.CompilePlayerScripts`
  compiles the scripts a build would get, without a build.
- **Since Unity 6000.7** a shader includes URP's `Core.hlsl` before `Lighting.hlsl`, and `capture_game_view` draws overlays too.
- **URP Lit ignores a renderer's `receiveShadows`:** turn it off on the material, or a card takes its proxy's shadow.
- **`ScreenCapture.CaptureScreenshot` shoots at the end of the frame,** so it shows whatever changes later in that same step.
- **Deleting an asset and recompiling back to back** collide. Let the first finish.
- **To show that a change leaves the enemies alone,** record a scripted fight before touching anything, with each one's place, phase,
  health and counters on every step, then again after, and compare the two files byte for byte.
- **Line endings are mixed in working copies.** A scripted edit keeps each file's own; count them in bytes.
- **A particle's height curve is in world units** once width and height have their own curves: its start size
  multiplies the width alone, unless it is given both.
- **`VerticalBillboard` draws a particle about 0.7 of its size.** To stand one upright at true size, use a plain
  billboard with its alignment set to `World`.
- **Any enemy a test spawns may roll elite.** Where that matters, `Hold(enemy, 0)` makes it ordinary.
- **Never start a test run while the code does not compile.** It ends at once but leaves Unity's own `InitTestScene` open, and
  every press of play then runs those tests again. Open `Gameplay`, then delete that scene.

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
