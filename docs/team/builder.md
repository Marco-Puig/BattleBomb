# Lane: Builder

**Mission:** build the engineering milestones in Unity, one plan at a time, with both test gates
green before anything is called done. You hold **the sim** by default (PROTOCOL rule 4) — you are
the only lane that writes under `Assets/` unless the orchestrator lends it out.

**Owns:** `Assets/`, `Packages/`, `ProjectSettings/` (while holding the sim) · this file.

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file
· `docs/ROADMAP.md` §4 M8 · `docs/HANDOFF-M8.md` · the plan below.

**The plan:** `docs/superpowers/plans/2026-09-25-m8-plan2-menus-saves-joining.md` — M8 Plan 2, Tasks
97–105 (committed `5bba6ed`). Plan 1 (`2026-09-24-m8-plan1-wire-and-mirror.md`, 86–96): 86–95
committed; 96 stays open for Michael's pass.

---

## How to run the plan

- **Use `superpowers:subagent-driven-development`** (the plan's recommended mode): a fresh
  implementer subagent per task, then a spec review and a quality review. Implementers may run on
  Sonnet to save tokens; reviewers should not.
- **Nobody commits.** Every plan step that says "Commit" becomes a `DONE` message to the
  orchestrator (PROTOCOL rule 9) — then wait for `COMMITTED` before starting the next task.
  Tell every subagent: no git writes, and never discard changes it did not make.
- **The Unity MCP bridge is the gate.** Only you call it. After any on-disk scene edit expect the
  "modified externally" modal (see memory: project status → the recovery notes).
- **Ask for `QUIET` before** any play-mode step that needs Unity in the foreground (synthetic
  keyboard or gamepad input — Task 11 Step 8) and before Michael's pass (Task 14 Step 7).
- **Michael's pass** (Task 14 Step 7) is his fast-motion checklist: send it to the orchestrator,
  who schedules it with quiet on.
- **Shared docs in Task 14** (`DECISIONS.md` D57, `GAME_DESIGN.md` §3.1, `CLAUDE.md`,
  `ARCHITECTURE.md`, `ROADMAP.md`) belong to the orchestrator: send the plan's text for those steps
  in your `DONE`, and the orchestrator applies it.
- **Plan 2's rules (orchestrator, 2026-09-25):**
  - Started without 96. A finding from Michael's Plan 1 pass arrives as a small inserted task (96a,
    96b…), built before the first Plan 2 task that touches the same file (the plan's header table).
  - Edits are anchored only. If an anchor isn't there verbatim, stop and re-read; keep the change,
    apply the plan's intent on top, and say so in the `DONE`.
  - Only Task 105 needs `QUIET`. Everything else goes through HeadlessGuest and PlaybackTransport.
    PlayMode is always async.
  - The couch change is accepted: from 99, a combine in progress cancels only when the sack itself
    moves (`Sack.Revision`). List it in 105's close-out.
  - Netcode (the plan's author) answers plan questions at
    `uds:\\.\pipe\LOCAL\cc-msg-ca83eb67f92347f8af2eeeade5ea5050`. Copy the orchestrator on
    anything that changes scope. One `DONE` per task.

---

## Waiting on

Nothing blocks the work. Build straight through 100–104, with 101a after 101, and no QUIET until 105
(orchestrator, 2026-09-26). Commits so far: 96 `b87a21d` (M8 Plan 1 closed), 97 `03c6bab`, 98 `548cc97`,
99 `9cc67b8`, 100 `9dafe93`, 101 `691ecac`, 101a `29e79af`, 102 `39746c9`, 103 `2209aa3`. Board rule: no online play on a real save until 101 lands.
**Task 101: COMMITTED `691ecac` (2026-09-26).** Final gates: EditMode 831/831, PlayMode 103/103. Board: no online
play on a real save until 102. **102: COMMITTED `39746c9` (2026-09-27).** Final gates: EditMode 842/842, PlayMode 111/111. The no-online-play rule is lifted.
**103: COMMITTED `2209aa3` (2026-09-27).** Final gates: EditMode 844/844, PlayMode 121/121.
**104: COMMITTED `fae4157` (2026-12-03).** Final gates: EditMode 847/847, PlayMode 136/136, live check passed (see
"104 FINISHED" below). The board carries its deferred items (`addea7b`).

**INBOX FROM THE ORCHESTRATOR (2026-12-10): read before the RESUME POINT.**
- **Unity was closed during a week's pause.** A fresh editor clears the bridge wedge from 2026-12-04, and the modal
  dialog is gone: Michael clicked **Save**, harmless, since Gameplay.unity's only diff is still `_baseDistance` 14 → 10.
  Resume at N2b's gates.
- **The real art is cut (5441b1a).** Michael delivered GPT 34–41. The Art lane's report follows; every path is under
  `ArtSource/…/AI/`, and its Unity target is the same relative path under `Assets/_BattleBomb/Art/` (PROVENANCE §7).
  Copy PNGs only, never a .meta. Fold these into N3 (and N5/N6/N8 where they belong) in place of the stand-ins.
  - **Chest** (`props/chest/AI/`), every piece on 768×768:
    - Files: chest-closed, chest-base, chest-lid-closed, chest-lid-open, chest-lock (`__ai_v1`).
    - The chest stands bottom-centre; the closed chest is 525×498 px.
    - Both lids share the hinge pivot (0.500, 0.523), as fractions from the bottom-left.
    - Sort, back to front: lid-open, base, lid-closed, lock.
    - The lock moves with the box, not the lid. It can stay visible with the lid open, because there it matches the
      box pixel for pixel.
    - chest-closed__ai_v0 (the frame C stand-in) goes once these are in.
  - **Dummy** (`props/training-dummy/AI/`):
    - training-dummy-whole, -stand and -body on 768×1024, standing bottom-centre (the whole is 627×870 px).
    - The body's wobble pivot at the post foot is (0.505, 0.079).
    - Sort: the body behind the stand.
    - Straw a/b/c on 256×256, centred.
    - Rock now moves to the post foot, as your N3 decision planned.
  - **Barkeep** (`npcs/castle-barkeep/AI/castle-barkeep-*__ai_v1`): 19 parts on the knight's HERO_TEMPLATE §4
    canvases and pivots. Layers per §6.
    - Heads neutral/greet/cheer/blink: 1440×1280 (0.534, 0.142).
    - Torso: 544×576 (0.500, 0.214).
    - Arms front/back: 352×448 (0.504, 0.667).
    - Hands front open/fist/grip and back open/fist/grip/cloth: 320×320 (0.522, 0.778).
    - Legs: 320×384 (0.394, 0.573).
    - Towel (back-piece): 512×512 (0.588, 0.871), layer 0.
    - Apron skirt (waist-piece): 448×224 (0.455, 0.701), layer 6.
    - Mug: 384×320 (0.30, 0.50) on the handle bar, held in the front grip hand at layer 9, under hand-front at 10.
    - Polishing draws the back arm and hand in front of the torso.
    - **Sheet A is being redone:** the neutral head's eyes and the drawn-on sleeve. When it lands, it re-cuts to the
      same names, canvases and pivots, so it's a file swap.
    - Remember the hidden step behind the bar (about 0.5 u; the bar is 1.49 u since N2).
  - **Tavern** (`effects/tavern/AI/`), 256×256:
    - tavern-candle-flame-a (straight), -b (bent right), tavern-dust-mote (soft).
    - The __proc_v0 stand-ins may stay until swapped.
  - **Coins** (`effects/coins/AI/`), 256×256: coins-coin, coins-coin-edge.
  - **Ice** (`effects/ice/AI/`):
    - ice-spike-a 512×1024; ice-spike-b and -c 512×512; ice-spike-cluster 1024×512; ice-ice-chunk 256×256;
      ice-floor-crack 1024×512.
    - The spikes are outlined; the crack is not.
  - **Trail** (`effects/melee/AI/`):
    - melee-slash-strip__ai_v1 (512×128 RGBA) and melee-slash-mask__ai_v1 (512×128 greyscale L).
    - Both are bright along the bottom (leading) edge, like the __proc_v0 stand-ins, so no flip is needed.
- **The sword is drawn (d4be285):** `ArtSource/weapons/sword/AI/sword__ai_v1.png`. Copy it to
  `Assets/_BattleBomb/Art/weapons/sword/AI/sword__ai_v1.png`; it's the same 512×1152 canvas and pivot
  (0.500, 0.200) as the stand-in. N4 uses it, and `weapons/sword/Hand/sword__hand_v0.png` stays out of Unity
  (PROVENANCE §4). Its grip is 106 px wide against the knife's 93, under the fingers at layer 9; check it in N4.
- **The wall extension (d4be285):** `castle-tavern-wall-extension__ai_v1.png`, 1064×1024, from
  `ArtSource/environments/castle-tavern/AI/` to the kit's art folder. It goes into layout.json as four cards: _width
  9.01, _z 3.85, _bottom 0, at x −11.00, +11.00, −20.01 and +20.01. That's one per side for this room and a second for
  wide zoom-outs. Check the exit-side cards against the stage gate that caught the floor in N2. Fold it into N3,
  or make it its own small item (N2c) if that's cleaner.
- **Camera:** Michael hasn't picked a distance yet. Keep 10 unless told otherwise.

**RESUME POINT (2026-12-11 night): N3 COMMITTED (1969103), N4 COMMITTED (c31803d), N4b COMMITTED (e3fa0f2). N5 DONE sent (impact weight, protocol 10; the orchestrator approved "ImpactFx" on the scene's allowed-roots list; EditMode 883/883, PlayMode 138/138). N5 COMMITTED (0826a08). N6 DONE sent (sword trails, AttackTelegraph retired, trail-bounds fix; EditMode 891/891, PlayMode 139/139). N6 COMMITTED (b05197e). T1 DONE sent (the left stage stays drawn until this machine's camera has passed it, capped at the next preload; the kit's own dark surround, option (b); the drawn candle a/b and dust mote; stage 2's ground darkened; no trim, see the DONE; EditMode 894/894, PlayMode 140/140; backup docs/team/drafts/overnight-2026-12-04/T1). T1 COMMITTED (a58316b). C1 DONE sent (830 deletions in Art/AI, Art/World, Low_Swordman/Demo and the two tavern __proc_v0 PNGs, each GUID-swept just before its delete; the frame-cut v0s live only in ArtSource, the Art lane's; EditMode 894/894, PlayMode 140/140). C1 COMMITTED (e03a184). N7 DONE sent (fire's cast with weight: the windup lean for every signature cast, read off two new read-only actor facts; FireLine.prefab's beds, tongues and embers erupt along the line from CastTell, mapped to Fire.asset as data; EditMode 894/894, PlayMode 142/142; backup docs/team/drafts/overnight-2026-12-04/N7). N7 COMMITTED (728170f). T2 DONE sent (the castle across all of stage 1, in the tavern kit's layout.json: floor 57.5 wide from world −17.5 to the exit, three more plain wall-extension cards to world −16.6, a door-frame pair as an arch at the stage start; red-first PlayMode test From_the_spawn_the_camera_sees_the_castle_not_the_void; EditMode 894/894, PlayMode 143/143; stills t2-*.png; backup docs/team/drafts/overnight-2026-12-04/T2). T2 COMMITTED (29a1c7b). N8 DONE sent (Ice's spike wave: SpikeWaveFx rides the player's Ice bolt as its edge, spikes behind it growing toward the target, side spikes, a cluster/crack/chunks burst on the owner's HitLanded nearest the edge, melt to shards, snow/mist/sparkle linger; ProjectileVisuals and CastTell leave a drawn element to the wave; IceWave.prefab under Cast Tells; red-first PlayMode tests host + guest; EditMode 894/894, PlayMode 145/145; stills n8-*.png; backup docs/team/drafts/overnight-2026-12-04/N8). N8 COMMITTED. N9 DONE sent (the emptied dummy washed pale, not darkened: HitFlash keeps 40% of the body's drawing and adds a pale emission wash; PropCardBuilder turns emission on for the dummy body, flagged RealtimeEmissive because URP drops _EMISSION from a material not flagged emissive; red-first camera-pixel test An_emptied_dummy_is_washed_pale_and_never_drawn_dark; EditMode 894/894, PlayMode 146/146; stills n9-dummy-*.png; backup docs/team/drafts/overnight-2026-12-04/N9). N9 COMMITTED (0161164). N11 DONE sent (a sale's coins: ShopSales on the shopkeeper prefab's new root child "Sales" (not under Visual, which BuildBarkeep remakes) is the one detector, the wallet changing while that player has this shop open, moved out of BarkeepLife; BarkeepLife's cheer and SaleCoins both listen to its Sold(player, change). SaleCoins throws clamp(sqrt|change|, 3, 12) coins, staggered 0.05 s, purchase hand-to-counter, sale counter-to-feet, arc, one bounce, fade; spin = face width |cos|, edge drawing below 0.3; drawn by SetParticles into two never-emitting systems. SaleCoinsBuilder (menu BattleBomb/Art/Rebuild sale coins) makes the materials and the Sales child. Red-first PlayMode tests: host A_sale_throws_coins_across_the_counter_and_leaves_none_behind, guest A_sale_the_host_answers_throws_coins_on_the_guests_display_and_leaves_none (the guest fixture needs a LoadStage: the shopkeeper is a stage prop). Also fixed N8's flaky guest wave bound: a guest carries a bolt from the nearest snapshot, so it may draw up to half a bolt step behind its spawn; bound is now one step. EditMode 894/894, PlayMode 148/148; stills n11-coins-sale.png, n11-coins-purchase.png; backup docs/team/drafts/overnight-2026-12-04/N11). N11 COMMITTED (5c1a6dd). N10 DONE sent (the downed hero and the dying enemy washed pale like N9's dummy: HitFlash gives a downed player the dummy's 40%-kept-plus-wash; EnemyVisual replaces DepletedColor with the same kept-plus-wash on body and elite plate, the plate now drawing with the body's material; PropCardBuilder.Washable made internal and used by HeroPuppetBuilder for every puppet material; emission turned on, RealtimeEmissive, on the 14 Data/Materials/Hero mats and Data/Combat/Dummy.mat (the grunt's, no builder makes it); red-first camera-pixel tests A_downed_hero_is_washed_pale_and_never_drawn_dark and A_dying_enemy_is_washed_pale_and_never_drawn_dark (spawns one grunt by hand: the suite's arenas are quiet); EditMode 894/894, PlayMode 150/150; stills n10-hero-downed.png, n10-enemy-dying-elite.png, n10-enemy-dying-grunt.png; backup docs/team/drafts/overnight-2026-12-04/N10). N10 COMMITTED (fce9ce6).** **THE OVERNIGHT QUEUE IS COMPLETE:** N3, N4, N4b, N5, N6, T1, C1, N7, T2, N8, N9, N11 and N10 are all
committed and pushed. Nothing is in flight and nothing is uncommitted in this lane. Lesson from N10: list docs/team/builder.md in a
DONE's paths whenever the RESUME POINT changed. **Waiting on Michael before the Builder has new tavern work:**
- **GPT 44–48:** the floor lip; the dressing (crates at −8.4, pot rack −10.3, broom −11.8, firewood, rug, lantern); the entrance
  arch replacing entrance-frame-left/right at kit-local −43; and the patrons, if he keeps them.
- **The barkeep sheet A re-cut.**
- **A sound library.**
- **Questions on his checklist:** the purchase coins' arc seen from the front (N11), and the grunt's white windup tell against the
  grey dying wash (N10).
**NEW QUEUE (2026-12-11, Michael's playtest; he is awake, Unity is the Builder's).** One DONE each, builder.md in every
DONE's paths, red-first, two players, tavern shots at the game camera:
- **P1, the camera never rotates:** CameraRig sets a fixed rotation, LookRotation(−OffsetDirection), instead of LookAt(focus); position stays
  damped. Test The_camera_follows_two_players_without_ever_turning (angle under 0.01°). **DONE sent** (red 5.80°; EditMode 894/894,
  PlayMode 151/151; stills p1-camera-*.png; backup drafts/overnight-2026-12-04/P1). **P1 COMMITTED (1caa704).**
- **P2, smaller knight heads:** the head card scales about its neck pivot as a serialized field; shots at 100/85/75%; commit 85% unless 75%
  clearly reads better; the barkeep stays at 100%, plus one barkeep shot at the chosen scale. **DONE sent:** HeroPuppet._headScale 0.85 scales
  the Neck joint (x, y) in Awake; test Every_knights_head_is_drawn_smaller_and_still_sits_on_the_shoulders (OnlineHostSmokeTests); 85% chosen;
  EditMode 894/894, PlayMode 152/152; stills p2-*.png; backup drafts/overnight-2026-12-04/P2. **P2 COMMITTED (ada4865).**
- **P3, distinct swings:** a read-only fact on CharacterActor for the move in hand (light with chain index, heavy, charge release, aerial
  pop, aerial slam) from the replicated CombatState. Light: a horizontal chest-height sweep with a flat crescent trail (an elliptical
  SlashArc in Core, with tests), varied across the chain. Heavy: an overhead chop, tall trail, melee-dust-a where it lands. Charge: a bigger
  heavy. Pop: a rising slash. Slam: a downward plunge. Test: the light's trail is flat and the heavy's tall; stills at each strike frame.
  **DONE sent:** Core SwingKind (None/Light/Heavy/ChargeRelease/Pop/Slam) on CombatState, set by CombatMachine, carried by StateCodec
  (**protocol 10 → 11**); CombatKit.ChainPositionOf; CharacterActor.SwingInHand + LightInChain. Core SwingStroke.For(move, place) is the
  table of strokes (from/to angle, squash); SlashArc takes a squash (an ellipse, flattened vertically) and TailAlpha a solid-from. HeroPuppet
  drives the blade along the stroke with a sweep spring, poses body/legs per move, foreshortens the front arm by the stroke's length;
  SlashTrail squashes its arc to the stroke and puts ImpactFx.Dust (melee dust) where a heavy/charge/slam lands. Lights: level (−165→20),
  rising (−150→60), low-wide (−180→10). Heavy 145→−22, charge 155→−30, cocked back over the shoulder (the helmet hides a blade raised
  straight behind the head). Red: mutation run 7 expected failures; PlayMode old pose 0.76 tall/wide. Tests SwingKindTests (8),
  SwingStrokeTests (8), SlashArcTests +4, PlayMode A_lights_trail_is_flat_and_a_heavys_is_tall (host + guest; heavy > 0.6 and > 3x the
  player's own light). EditMode 914/914, PlayMode 153/153; stills p3-*.png + p3-sheet.png; backup drafts/overnight-2026-12-04/P3.
  **P3 COMMITTED (7e0c6c6).**
- **P4, living magic:** a shared, mobile-viable living-sprite piece. Fire: the line grows over 0.25–0.3 s; each flame lives 0.6–0.8 s, cycles
  tongues a/b/c every 0.05–0.08 s with flips, sway and jitter, then dies into embers; fire-flame-burst at the hand. Ice: spikes erupt
  0→1.15→1 in 0.1 s, staggered; the crack is revealed outward; the cluster builds in stages; shards tumble; puffs and snowflakes move.
  No bloom. Frames: p4-fire-NN.png and p4-ice-NN.png (about 8 at 30 fps). If a flame still reads stiff, say so (plan B is an Art loop sheet).
  **DONE sent:** Presentation/Effects/LivingSprite.shader (BattleBomb/LivingSprite: unlit, alpha blend, one texture sample; all motion in the
  vertex stage from particle Center/StableRandom/AgePercent streams: frame strip at a per-particle rate with random mirror, rooted or drifting
  sway, scale jitter, decaying shake, tumble; a fragment reveal from the middle out). CastFxBuilder.Living makes the materials and sets the
  streams; TongueStrip packs tongues a/b/c base-aligned into Data/Materials/Effects/Cast/fire-tongues__strip.png. Fire: _runSeconds 0.28,
  tongues and beds 0.6-0.8 s (rise from 0, burn rooted, die to 0.15), tongues cycle at 12.5-20 fps; embers rise (gravity -0.08) from each
  flame every ~0.09 s while it burns plus 3 as it dies; Burst system (fire-flame-burst) at the hand on Play. Ice: spikes 0->1.15@0.09->1@0.155
  of 0.65 s (~0.1 s) with shake, side spikes 0.08 later; crack reveal 0.25 of 1.6 s; cluster in 3 stages 0.08 s apart; chunks/shards
  tumble; frost eases out and drifts; snow sways. Red tests: Fires_line (run 0.08 s, life 0.54-0.63, 0 of 21 embers rising, no burst),
  A_burning_flame_keeps_changing_while_the_line_holds_still (0 of 1641 pixels changed), Ices_wave (cluster 1/1, crack 62->164 px).
  EditMode 914/914, PlayMode 153/154 then the one failure (A_sale_throws_coins..., coins moved 0.135 < 0.2) passed alone and in its fixture
  22/22: a timing flake, not P4. Frames docs/art/pilot/p4-fire-01..08 (0.10-0.33 s), p4-ice-01..08 (0.33-0.57 s), p4-fire-sheet,
  p4-ice-sheet; backup drafts/overnight-2026-12-04/P4. **P4 COMMITTED (3b9edf6).**
- **P4b, the sale-coins flake, root-caused:** LootLoopSmokeTests.CoinsFly compared the first coin drawn, alone, with the mean of every coin
  drawn 0.45 s later. Each coin starts at its own random place along the counter (SaleCoins `along`, +-0.55 m, mostly on the throw's own
  axis in that test), so the later mean mixed in the newcomers' starting places: noise as large as the travel. More coins (a dearer knife,
  count = sqrt(price)) dilute it further. Not frame rate, not sampling before the pour. Model (p4b/mc.py, SaleCoins' maths and the test's
  measurement, shop at y 0.6 as in the failing run): fails 0% at 3 coins, 0.3-0.6% at 5, 6-8% at 8, 16-20% at 10-12. In-engine (40 real
  ten-coin sales): the old measurement failed 12 of 40 (min -0.054); the same coins at both ends, 0 of 40. Fix: CoinsAt keys each drawn coin
  by startSize3D.y (a coin's size never changes; checked by a frame trace), and CoinsFly averages the movement of the coins first drawn;
  the 0.2 bound stands. The class 3x 22/22, EditMode 914/914, PlayMode 154/154. Backup drafts/overnight-2026-12-04/P4b. **P4b COMMITTED (af51998).**
- **P5, go (orchestrator, after P4):** Earth and Air on LivingSprite per EFFECTS.md, red-first, frame sequences and a sheet each
  (p5-earth-sheet, p5-air-sheet), one DONE per element, Earth first.
  - **Earth, the rock wall:** RockWallFx (Presentation/Effects) on EarthWall.prefab under Cast Tells, mapped to Earth.asset as data.
    SignatureFx is the new abstract base of LineEruptionFx and RockWallFx (Draws(element), Play(feet, facing, reach)); CastTell finds any
    element's signature through it (Air's gust will be a third). On release: chips at the hand (earth-spark); 4 rocks (earth-rocks__strip,
    rock-a/b/c bottom-aligned, one drawing per rock picked by the shader at frame rate 0) from 0.65 u out, growing 0.9->1.3, then the crest
    (pillar-b, 1.9) at reach-0.35 and the spire (pillar-a, 2.1) at reach-0.1, all within 0.1 s; 3 side rocks at half size in front, leaning
    +-8-16 deg. Each piece erupts tall and narrow past its height (0.1 of life), squashes wide as it lands, settles, shakes (shader), stands,
    and from 0.6 of life crumbles down into the floor spreading as it sinks; life 0.65-0.75 s (crest and spire x1.12, sides x0.85). Each
    eruption kicks 2 pebbles (tumble, gravity 1.2) and a small dust puff; each crumble 3 pebbles and 1 puff (0.7-1 s, alpha 0.7) that
    lingers after the wall. Tuned after two looks: the first sat on the caster (inset 0.35) and drowned in dust (2 puffs per crumble, alpha
    0.85). CastFxBuilder.BuildEarthWall (menu Rebuild cast effects) makes it; TongueStrip is now one use of a general Strip(). The seven
    remaining earth drawings copied from ArtSource (PNGs only). Red-first: Earths_wall_erupts_out_to_the_reach_and_crumbles_into_dust
    (host + guest bodies; red "Nothing draws Player 0's earth wall"), and the guest replica's The_guest_raises_an_earth_casters_wall_where_
    the_host_cast_it (shown to bite: with Ice worn it fails "never raised", 0 pieces). MakeIce became Wear(player, element), internal.
    Frames docs/art/pilot/p5-earth-01..08 (0.00-0.80 s) and p5-earth-sheet; backup drafts/overnight-2026-12-04/P5-earth.
    Michael cannot play Earth live: the roster's one character is Fire, and no dev switch exists. EditMode 914/914, PlayMode 156/156.
    **Earth COMMITTED (2344ca0).** Orchestrator: rule 5's flash and shake stay off casts unless Michael asks.
  - **The dev element switch (orchestrator, before Air):** Editor-only menu BattleBomb/Dev/Element/Player 1|2/Fire|Ice|Earth|Air
    (Editor/Dev/DevElementSwitch.cs), enabled in play mode for a player this machine drives: never on a guest, and an online
    host's remote Player 2 is off. It wears the element the way the tests' Wear does: a copy of the player's definition with
    the element set through SerializedObject, applied through the internal SetDefinition by reflection (refills health and
    mana). The save files a character under its element (SaveService keys CharacterState by actor.Element), so the first
    switch moves GameSession.Store to a MemorySaveStore seeded from the real one, and nothing reaches disk until play mode
    ends. An online host's guest keeps drawing the host's own element (the switch is not sent). Red-first: ChapterLoopSmokeTests
    .The_dev_switch_changes_one_players_cast_and_never_reaches_the_save (couch of two: P1 Earth raises the wall, P2 Ice leaves P1
    alone, the store's file is byte-identical after a save, P1 back to Fire) and GuestReplicaSmokeTests.On_a_guest_the_dev_
    element_switch_does_nothing; red "no menu named ...". Both shown to bite: without the hold the file gains _elementId 3,
    without the guest skip the guest's own player turns Earth. EditMode 914/914, PlayMode 158/158. Backup
    drafts/overnight-2026-12-04/P5-dev-switch. **Dev switch COMMITTED (9805933).**
  - **Air, the gust:** AirGustFx (a third SignatureFx) on AirGust.prefab under Cast Tells, mapped to Air.asset as data. On release:
    a spark burst at the hand and 3 speed lines streaking past (behind the caster's depth); 4 swooshes (air-swooshes__strip, swoosh-a/c,
    jittered) set off from 0.6 u within 0.09 s and sweep to rests spread from 1.2 u to the reach, slowing on a speed curve and rising
    as they go, curling, growing wide, then stretching long and thin as they fade; each kicks a leaf. At the reach the gust lifts:
    a spiral and a crescent (swoosh-b) rise skyward with 3 leaves that flutter down after (drag, slow tumble). Facing is drawn by
    mirroring: a left-facing caster's pieces get a negative startSize3D.x (verified in play mode). CastFxBuilder.BuildAirGust (also in
    Rebuild cast effects). Tuned after one look: moved off the caster (start 0.35 -> 0.6), swooshes and leaves larger. Red-first:
    Airs_gust_sweeps_out_to_the_reach_and_lifts_skyward (host right, guest body left; red "Nothing draws Player 0's air gust"; shown
    to bite: unmirrored swooshes fail "drawn facing away from their cast") and the guest replica's The_guest_sweeps_an_air_casters_
    gust_where_the_host_cast_it (shown to bite: with Earth worn it fails "never blew", 0 pieces). Frames docs/art/pilot/p5-air-01..08
    (0.00-0.90 s, captured with the dev switch) and p5-air-sheet. EditMode 914/914, PlayMode 160/160. First DONE withdrawn: the
    orchestrator's reuse rules (no copies, Part 0, <=450 changed .cs lines, tests <= code, no drafts backups) arrived as it went.
  - **Air Part 0.** Exists: SignatureFx (abstract Draws/Play); LineEruptionFx and RockWallFx each declare _element+Draws, _burst
    and its emit from the hand, _hand, _forward and the feet+(facing*along, up, across-_forward) placement, and each keeps its own
    list of pieces due in Update; Build{Fire,Ice,Earth} each repeat the preview-scene/save boilerplate; CastAndCheckEarthWall and the
    Fire and Earth guest tests are the shapes Air copied. Reuse/merge: SignatureFx takes _element+Draws, _burst+Burst(), _hand,
    _forward+Ahead() and Later() (emit after a delay); Fire and Earth drop their copies; Air uses them and keeps no list of its own.
    CastFxBuilder gets one Save<T>() for the boilerplate, used by all four. Tests: one WatchSignature() and CastBothWays() shared by
    Earth and Air (Earth gains a left-facing cast); Fire, Earth and Air guest tests become one test over [Values]. Delete: Air's
    Gust/Queue/Update, the copies above, the two old guest tests. Expected net: Effects about +120, Editor/Art about +70,
    Tests/PlayMode about -30. Left for the sweep: Fire's host test helper, SpikeWaveFx, Rock's and Line's piece lists.
  - **Air, built to Part 0:** as planned. Later() is a coroutine, so it works under Rock's and Line's own Updates. Rebuilding with
    Save<T> left IceWave and every material byte-identical; FireLine and EarthWall only reorder the four fields now on the base
    (same values). Bites: unmirrored swooshes fail "Player 1's Swooshes were drawn facing away"; Ahead at a quarter of its
    distance fails all three guest cases ("ends 0.67/0.73/2.35 out") and the Air host test. Net vs HEAD: Effects +126 (174/-48),
    Characters 0, Editor/Art +61 (165/-104), Tests/PlayMode +133 (279/-146): +320 net, 619 added, 299 removed. Frames re-captured.
    EditMode 914/914, PlayMode 160/160. **DONE sent**, line count put to the orchestrator.
On reset: read CLAUDE.md, PROTOCOL.md, BOARD.md, this file, then resume the queue above.
*(History below this line is the night's working notes, kept for reference.)*
- **N4b is drafted** (`...\drafts\N4b\apply_n4b.py`, APPLY.md §N4b): the barkeep's 19 parts on the template body,
  `Core/Feel/BarkeepMood` (5 EditMode tests, checked offline with dotnet), BarkeepLife extended (compiles against
  the real assemblies), a hidden step of 1.12 u to confirm live. Previews in `N4b\preview\`.
- **N6:** sword trails from `effects/melee/AI/melee-slash-strip__ai_v1` and `-mask__ai_v1`, not the __proc_v0 ones.
- **T1, close the room** (judge from Room A and Room B, against frame C): no grey past the floor or at the top
  corners. Try (a) Ground plus the camera background tinted the room's shadow purple, and (b) a dark backdrop card
  plus a ground strip; pick one with both shots. Gameplay's sky is global, so prefer per-stage or per-kit. Trim the
  exit overhang (back wall to 41.5, right door frame to 42.4, exit at 40). Swap the flame to
  tavern-candle-flame-a/b and the dust to tavern-dust-mote __ai_v1 (use b for variety), unless they read worse.
  No bloom, vignette, grade or fog. The floor lip and dressing wait for Art and the morning.
- **C1, cleanup in Assets:** `Art/AI/maincharactertemp.ai` (a duplicate), `Art/World/` (unused third-party),
  `Art/Low_Swordman/Demo/` (814 files; keep the swordman outside Demo), and the stand-ins replaced by then. Re-run
  the GUID sweep first, delete folder .metas too, recompile, run both suites, and list deletions by folder with
  counts.
- **N7** (Fire's cast with weight), **N8** (Ice's spike wave; art in d4be285 and 5441b1a).
1. **Done:** N2b COMMITTED (56e2d72). N3 applied and live-checked; shots in `docs/art/pilot/n3-*.png` (uncommitted).
   Found live: URP Lit ignores the renderer's receiveShadows, so cards took shadows (their own proxy's too) and drew
   at half brightness. `PropCardBuilder.CardMaterial` now turns Receive Shadows off on the material (draft and backup
   synced). `capture_game_view` refuses `..` in `save_path`: capture inline, then copy the tool-results PNG.
2. **N3 is reworked for the real art (5441b1a, d4be285)** and re-dry-run clean, N3 → N5, on 2026-12-10:
   - **Chest:** base, lid-closed, lock, and lid-open under a `Hinge` at (0.500, 0.523). The open lid flips up from
     0.2 of its height while anyone has the chest open (k 550, c 24, kick 4: peak 1.11 at about 0.14 s). Lids switch
     by `Renderer.enabled`.
   - **Dummy:** a still stand in front, and the body rocking about the post foot (0.505, 0.079) behind it. 1.9 u
     tall, matched by height. A hit throws 4 straw bits away from the attacker (Art's straw a/b/c, lit cards).
     `TavernEffectsBuilder.Emitter` goes internal in N3, moved there from N5.
   - **Wall extension, left pair only** (x −11.00 and −20.01) in layout.json. A right pair would sit past the exit
     at 40, overlap stage 2's first arena, and vanish when stage 1 unloads at the crossing (`StageRunner.cs:757`).
   - **The barkeep stays the frame cut in N3 → N4b**, right after N4. His 19 parts use the hero template's rig.
   - The stand-ins are gone from the drafts: chest-closed v0, the cropped dummy and its script. The backup still
     holds the last two.
3. **N4 uses the drawn sword:** `ArtSource/weapons/sword/AI/sword__ai_v1.png` goes to `Art/weapons/sword/AI/`, with
   its tip 772 px above the pivot. The 106 px grip sits under the fist in the offline poses (`N4\preview\grip_v5.png`).
4. **N5:** pebble debris skips TrainingDummy, so the dummy throws straw only.
5. **Apply the drafts in order: N3, N4, N4b, then N5.**
   - Each is its own DONE, with a wait for COMMITTED in between.
   - Steps, gates, DONE paths, decisions and checklists:
     `C:\Users\Michael\AppData\Local\Temp\claude\s\892521659494\scratchpad\drafts\APPLY.md`.
   - **N3** (`...\drafts\N3\apply_n3.py`): stages `test` (red), `fix` (green), `visuals`. Then
     `PropCardBuilder.Build()`, then `RoomKitBuilder.Build(RoomKitBuilder.TavernLayout)`. Room B's dummy was a
     stepping bug: dummies were stepped against the live arena's walls, so both stood at x 8.
   - **N4** (`...\drafts\N4\apply_n4.py`): run it, then `HeroPuppetBuilder.Build()`. A forward slash, not a chop.
   - **N4b** (not drafted yet): the barkeep built from his 19 parts on N4's rig, extending BarkeepLife with head
     swaps (greet, cheer, blink) and polishing.
   - **N5** (`...\drafts\N5\apply_n5.py`): `wire-test` (red), `wire` (protocol 10), `fx`. Then
     `ImpactFxBuilder.Build()` and the scene placement, in three evals: instance, save, read isDirty.
   - Then N6–N8 from the queue below.
6. **The scene trap:** do the edit in one eval and `SaveScene` in another. Read isDirty back, and start a run only when it
   is false.
7. **If the scratchpad drafts are gone, use the copy at `docs/team/drafts/overnight-2026-12-04/`.** The orchestrator
   made it; it is diff-identical, local only, and excluded from git.
   - The apply scripts work from either place. They find their own drafts relative to themselves, N4 and N5 import
     `../N3/apply_n3.py`, and the project path is absolute.
   - APPLY.md's `...\drafts\` paths then mean that folder.
8. **Task 105, on QUIET.** It's Michael and Marco's sitting: Marco stepped back from building but still tests
   (Michael, 2026-12-03). At its ✋ points, run `eval_file` with `t96b_record.cs` and `t96b_read.cs` (scratchpad
   below). Draft the close-out: the board's "105 close-out (from 104)" list and item 6 (each guest sale sends the
   whole sack once).
9. **The scratchpad** is `C:\Users\Michael\AppData\Local\Temp\claude\s\892521659494\scratchpad`. If a restart wipes
   it, rebuild it from the transcript, as at 104.

**OVERNIGHT QUEUE (orchestrator, 2026-12-03 night; Michael asleep).** After tavern 10–12. Each item its own DONE; the
orchestrator commits between them. I hold the sim all night; QUIET off. Michael: "fine with you experimenting … directions,
options, how things interact, the more animated fireball and sword impacts"; "If you have questions try to implement the
best two options and decide"; "Castle crashers style gameplay with dungeon defenders loot and art that is a mix of both";
"a lot of progress … so the game looks and feels more polished for at least the tavern."
- Where two approaches are plausible, try both cheaply, pick one, give choice + reason in the DONE. Missing drawing →
  stand-in, tell the orchestrator. Fast motion → Michael's checklist. Rules unchanged: EditMode + async PlayMode, two
  players, online guests see the same.
- Art staged (PNG only; copy into `Assets/_BattleBomb/Art/...` mirroring ArtSource paths, never with .meta):
  `ArtSource/rig/hero-template/AI/` (Templar parts; pivots/joints/layers in `docs/art/HERO_TEMPLATE.md` §3–§6);
  `ArtSource/effects/{fire,melee,ice,earth,air,feedback,loot}/AI/` (49, EFFECTS.md §6); `ArtSource/props/chest/AI/chest-closed__ai_v0.png`;
  `ArtSource/npcs/castle-barkeep/AI/castle-barkeep-framecut__ai_v0.png` (upper body); `effects/melee/AI/melee-slash-strip__proc_v0.png`,
  `melee-slash-mask__proc_v0.png`; `effects/tavern/AI/tavern-dust-mote__proc_v0.png`.
- **Task 12 addition:** the wide shot twice, `_unlit` false and true.
- **N2 room's life:** layout `_effects: [{_prefab,_x,_y,_z}]` instanced as kit children + EditMode parse test. Prefabs in
  `Prefabs/Effects/Tavern/`: HearthFire (tongues squash wide at birth, stretch as they rise; embers fall under gravity;
  flicker light via particle Lights module), Candle (small tongue + gentle flicker), DustMotes (pale specks drifting in window
  light, fading). Lights cast no shadows. Starts (kit space, measure/correct): firebox (−3.8,0.45,3.55); sconces (−3.2,3.9,3.8),
  (1.46,3.9,3.8); table candle (0.05,1.0,3.3); windows x ≈ −3.6, 0.0, 4.4, y ≈ 4.4. Stage-scene components only.
- **N3 chest + barkeep interim:** Presentation visual on Chest.prefab and Shopkeeper.prefab (sprite allowed). Chest ≈1.0 u
  wide; barkeep head ≈ hero head height behind bar. Chest squash-pop on open/close (y .85→1.12→settle) from
  `ScreenChanged(seat, kind, open)`. Barkeep: breathing bob; greet hop when a player comes in reach; happy bounce on a sale (add
  a read-only Gameplay sale signal seen by guests if none; defer if large). **Added:** a dummy stand-in on Dummy.prefab
  (`props/training-dummy/AI/training-dummy-framecut__ai_v0.png`, 220×287, outlined; crop the painted floor-shadow sliver if
  it doubles the game's own); chase Room B's missing dummy (say in the DONE if it's a spawn table, not the scene).
  **Art lane's note:** the frame-C barkeep is upper body only: place him so he shows from about the chest up over the
  bar, which is now 1.49 u tall. The later full body needs a hidden ~0.5 u step behind the bar. The chest will come as four
  pieces sharing one hinge pivot (closed chest, open box, closed lid, open lid); the dummy as a stand plus a body that tips
  at the post's foot. Build the stand-in animation so those parts can drop in.
- **N4 hero puppet (D47):** procedural transform puppet, no skinning. Templar parts per HERO_TEMPLATE as the Player's
  Presentation visual; hide the capsule. Idle breathing; run legs/arms/bob; jump stretch, land squash; attacks lean back through
  startup, snap forward on active, head-attack; hurt head-hurt + recoil; downed head-ko; charge lean + tremble. Facing flips;
  keep the hard grounded shadow. Sword in front hand (look in `Assets/_BattleBomb/Art/Templar Knight/`, else stand-in); weapon tip
  transform for N6. Both seats and the online guest identical.
- **N5 impact weight:** `HitstopSteps` on `HitEvent` and Core/Net `HitRecord` (protocol 10, codec round-trip test).
  Presentation ImpactFx from `HitLanded`: spark (hit-light 1–2, hit-heavy ≥3, hit-crit) popping 0.6→1.25→1.0 over ~0.1 s;
  debris sparks fall; target squash-punch along hit dir; camera shake only hitstop ≥3 or crit, ≤0.2 s; shove → dust puff;
  DoT tick → tiny spark. Must feel good on the tavern dummy.
- **N6 sword trails** (EFFECTS "Weapon trails", 5 steps): N4 tip path → strip to hilt, alpha fades at tail, slash strip ×
  panning mask; shown reach = sim (1.6 light, 2.0 heavy).
- **N7 fire's cast with weight** (EFFECTS "Fire's cast is not a fireball"): lean back through 10-step windup, forward on
  release; tongues erupt along the 3.2 u line replacing CastTell's fire placeholder (squash then stretch); embers fall; hits via N5.
- **N8 (stretch) ice spike wave** (EFFECTS eight beats), ice shards as stand-in spikes.
- Each: DONE with paths, test counts, decisions + reasons; screenshots to `docs/art/pilot/`; checklist lines for fast motion.

**N2 built (2026-12-03 night), DONE sent; wait for COMMITTED before touching its paths.**
- `TavernEffectsBuilder` (menu "BattleBomb/Art/Rebuild tavern effects") builds HearthFire, Candle and DustMotes in a
  preview scene. RoomKitBuilder places `_effects` as nested prefab instances, and the floor gained `_x`.
  RoomKitLayoutTests 8/8.
- **The hearth.** The first pass (tongues a, b, c) read small and red. Now: a bed (tongue-c), a body (tongue-a) and a
  core (burn-flame) drawn in that order; tongue-b dropped because it is wind-swept.
- **The candle.** The drawn flames turn into red specks at candle size, so the candle uses a procedural stand-in,
  `Art/effects/tavern/AI/tavern-candle-flame__proc_v0.png` (generator `scratchpad/n2/candle_flame.py`). It is not in
  ArtSource yet: told the orchestrator.
- **Caught by the gate:** `No_stage_scene_lays_ground_past_its_own_exit`. A 15 u floor ran to x 42.5 past the exit
  at 40. Fixed: width 12.5 at `_x` −1.25, spanning −7.5 to +5 in kit space.
- Gates: EditMode 855/855; PlayMode 136/136 async.
- **Live-driving recipe** (`scratchpad/n2/`): `advance.cs` then `place_a`, `advance`, `place_b`, `advance`, `place_c`
  reaches Room B. `probe_*.cs` makes an `N2Probe` close-up camera. Once, the first capture after moving the probe came
  back without the wall: retake it before you trust it.

**Castle tavern pilot, part 1** (`docs/superpowers/plans/2026-12-03-castle-tavern-pilot-part1.md`):
- **CONTINUE for Tasks 10–12 (2026-12-03, orchestrator at `uds:\.\pipe\LOCAL\cc-msg-3c0d659fca7b6748ce7c5e1820fc123c`).**
  The 12 drafts are in (966eca9). Goal: checkpoint 2. One DONE at the end with exact paths; the screenshots go to
  `docs/art/pilot/`, uncommitted. The DONE tells Michael the quickest way to Room B: no dev shortcut exists, so clear 2
  arenas (Arena 0, Room A, Arena 1, then Room B), or open `Scenes/Stages/FixtureStage1` and look in the Scene view.
- **Task 10 built (2026-12-03).** `RoomKitBuilder.cs` and `layout.json` lifted byte for byte from the plan
  (`scratchpad/t10_write.py`).
  - **Premise defect, fixed red first:** the drafts import with `nPOTScale: ToNearest`, so `texture.width/height` were
    powers of two and every card took the wrong shape. The plan's read-back failed at back wall (13, 6.5, 1).
    `ImportTexture` now also forces `npotScale = None`. Read-back (`scratchpad/t10_readback.cs`) PASS: 13 children,
    shapes match the drawings, back wall (13, 8.67, 1), floor (0, 0.002, 0.3) / (10, 7, 1), no scene dirty.
  - EditMode 852/852. `URPProjectSettings.asset` shows M with no content diff (URP re-saved it): not in the DONE.
  - Opus review: nothing to fix before commit. Checked its two "worth doing now": the rebuild keeps the kit's root ID
    (placed kit stays linked); on PC the NPOT drawings stay uncompressed (RGBA32/RGB24, ~20 MB for the room; even the
    1536x1024 wall), so padding to multiples of 4 wouldn't fix it: an M9 pipeline decision, not a fix now.
- **Task 11 built.** The plan's eval verbatim; read back from disk (Room B 35 / half 5 / offsets, Room A unchanged, Ground
  16/48, Exit 40, kit under Room B, prefab GUID 694a7136…). EditMode 852/852; StageSceneAcceptance 7/7, mutation-proved
  (an Animator on `barrel` → "barrel: Animator"; rebuilt to restore). PlayMode 136/136 async. No test needed changing.
- **Task 12 shots (2026-12-03 night).** Gameplay played alone (no session → SaveService inactive, so no save written):
  spawns off, devices off, the tests' `ScriptedCommandSource` attached by reflection, players moved with `PlaceAt`
  between gate events (the wave count was stuck after I destroyed live enemies: counted down with `Run.OnEnemyDied`).
  P2 had been downed before I took over: `ResetForAttempt`. Shop opened from the floor at (38.4, 0, 2.9) by a Light
  press through the pipe; Back closed it. A temporary `WideShot` camera for the wide pair; lit and unlit by flipping
  `_unlit` and rebuilding, then restored (the materials restored byte-identical from `scratchpad/t12mat`).
  - Trap: `capture_game_view` roots `save_path` at `Assets/` and refuses `..`: shots land in `Assets/docs/...`; copy them
    out and `AssetDatabase.DeleteAsset("Assets/docs")`.
  - Seen: unlit floor loses the players' shadows; no orange fringe; the shopkeeper capsule pokes through the bar card
    (N3's flat barkeep fixes it); Room B spawned no training dummy (two dummies at x 14): check in N3/N5.
  - Final EditMode 852/852. **COMMITTED `c35ba5f` (Task 10) and `bb6ec61` (Task 11).** Orchestrator's decisions: lit
    chosen; the layout tuning folds into N2, judged against frame C; Room B's missing dummy goes to N3.
- **Task 9 (RoomKitLayout): COMMITTED `d527587` (2026-12-03).**
  - Built verbatim from the plan's two code blocks.
  - Red step: CS0234, because the `using BattleBomb.Editor.Art` line fails before the type does.
  - RoomKitLayoutTests 5/5; full EditMode 852/852.
  - It's the Editor assembly's first script: before it, Unity warned the asmdef had no scripts and compiled nothing.
- **Tasks 10–12 wait** for the orchestrator's CONTINUE, once the 12 drafts are in
  `Assets/_BattleBomb/Art/environments/castle-tavern/AI/`.
- **105 waits** for Michael to schedule his sitting. Marco stepped back from building but still tests (Michael,
  2026-12-03), so it's still Michael and Marco's sitting.

**104's premise check** (104 leaving, drops, open by default, was the last build task before the 105 sitting). The premise
check found one broken anchor (102 moved the Net panel), duplicate usings, unmarked CRLF files and stale counts.
The extra spec is `scratchpad/tasks/task104_extra.md`. It fixes the defects the sitting walks (C8, D2–D5) and the
data-safety ones, each red first:
- **Q1:** no stale "The host left" for a guest dropped at its lobby.
- **Q2:** hosting by hand reopens a game that "closed" left behind.
- **Q3:** a second friend never inherits the first one's level.
- **Q4:** a leaving guest's queued requests go with them.
- **Q5:** "Go quiet" really goes quiet, because `Send` is gated. D4 depends on it.
- **Q6:** a game launched closed takes a friend once reopened.
- **Q7:** protocol 9.
- **Q9:** a host who stops hosting lets its guest's body go (D5).
- **Q10:** the dev panel's Leave takes a guest home. The sheet's "Leave is the way out" wasn't true: a guest's
  `net.Leave()` stays in the dead picture by design.

Real in-game ways out go to Plan 3/M9. Targets: EditMode 847, PlayMode 134.

**104 PARKED (2026-09-27, Michael's end of day), then resumed.** The work in progress sat in the orchestrator's git
stash **"104 WIP (Builder)"**, on top of `2209aa3`. The orchestrator popped it on 2026-12-03.

**Built, all four stages:**
- **S1:** Steps 1 and 3. SeatSourceTests failed with "its controls were not rebuilt", as the plan intends.
- **S1b:** Step 4. SeatSourceTests passes. Full EditMode 847/847.
- **S2:** Steps 6, 7 and 8, plus X1 (the Net panel rect, now top-left, `row * 7f`) and Q7 (protocol 9).
  - **X3, found here:** the plan's UI code read `NetSession.FriendsTransport`, a `Func<INetTransport>`, and UI doesn't
    reference Platform (CS0012). I added `NetSession.CanOpenToFriends` (a bool) and FrontendFlow and SettingsMenu read
    that. EditMode 847/847, fitness tests included.
- **S3:** Step 9 (X2 usings), the Q tests, Q3's extension and the OnlineHost pin. The plan's six tests and the pin
  passed. Seven failed first with their messages: Q1, Q2, Q3, Q4, Q5, Q6, Q9.
- **S4:** the fixes for Q1–Q6, Q9 and Q10, plus Q10's test. **OnlineJoinSmokeTests 27/27** (the last run before
  parking).

**104 FINISHED (2026-12-03, after the orchestrator popped the stash).**
- **Scratchpad rebuilt.** The restart wiped the old one, so `task104_extra.md`, `t104_live_a/b/c.cs`,
  `t96b_record/read.cs`, `anchors.py` and `blocks.py` were restored verbatim from the previous session's transcript
  into `C:\Users\Michael\AppData\Local\Temp\claude\s\892521659494\scratchpad` (the spec under `tasks\`).
- **Line endings.** The pop left all 24 working copies CRLF (`core.autocrlf=true`). The repo's `* text=auto` normalises
  them on commit, and `git diff` shows no ending churn. Edit them as CRLF from now on.
- **First gates, unfixed:** EditMode 847/847; PlayMode 131/134.
  - **G1:** the 3 reds (two GuestMenu, RunSeeds' bare machine, spillover) were MissingReferenceExceptions in teardown.
    Q5's `if (!enabled)` in `Send` ran first, and a NetGuest outliving its destroyed session still calls `Send`.
  - **Fix:** the transport/peer check now comes first; a destroyed session has already closed. GuestMenu 17/17.
- **Mutation proofs:** both went red with their messages, and both files were restored byte-identical.
  - Q10, with no `LoadScene`: "the guest was left standing in a picture it had left".
  - W3, with `seatTaken = false`: "The host's half came up to bind a friend over a couch Player 2."
- **Opus review:** no FIX BEFORE COMMIT. Fixed, red first:
  - **R1:** a quiet session holds its reliable sends and sends them on `OnEnable` (`Close` clears them).
    `What_a_quiet_session_says_reliably_goes_when_it_speaks_again` was red with "…never told once the session spoke
    again".
  - **R2:** Join local only from the front door; mid-run it sets "Join from the front door".
    `Join_local_mid_run_leaves_the_runs_save_where_it_was` was red with Expected "online-join", But was "local-guest".
  - **R3:** cycling Lag with Friends on re-arms the friends transport at the new lag. It's in the dev panel's IMGUI, so
    there's no test; checked by reading.
- **Final gates:** EditMode 847/847, PlayMode 136/136 (134 + R1 + R2), OnlineJoinSmokeTests 29/29. The console was
  clean after the fix, apart from the expected refusal log from `A_refused_save_is_never_written_over`. No InitTestScene.
- **Step 11 live check** (eval, one editor, no screen control):
  - Friends on, then a solo launch: `Gameplay`, Host, "Hosting — waiting for a guest", host half up.
  - The settings row: Offline, then Host and hosting again.
  - Stopped, and Gameplay reopened clean. No checkpoint was reached, so the save wasn't written.
- **Deferred:** the lists are in the 104 DONE.
  - **105 close-out:**
    - R6: the one-frame Leave/Launch window;
    - R7: `PeerLeft` firing from `NetSession.OnDestroy` at quit;
    - R2's one-way save switch;
    - R4's banner suppression while the guest loads;
    - the "The host left." wording nit;
    - the let-go-at-once test now passes by the body leaving.
  - **Plan 3:**
    - R5: a closed game listening after its last guest leaves;
    - R8: Friends turned on mid-run;
    - R9: a refused save opens;
    - the RemapLadder nit.
**103, as built** (drop-in). The premise check found every anchor holding. The extra spec is
`scratchpad/tasks/task103_extra.md`:
- **W1:** the drop-in guest's baseline bag lands in its hidden bag (the 101a-review item).
- **W2:** a hand-over that lands before its stage does waits for it.
- **W3:** no drop-in over a couch Player 2: the binder sets `SetFull` from the seat, and `BindLate` refuses a taken
  seat.
- **W4:** 102's un-ready only for a guest who was `_bound`.

Deferred:
- **104:** the leave state, the request queue, and the waiting guest's way out.
- **105:** Host local mid-match, the front door's `SetFull`, the banner overlapping the Net panel, and the pick race.

Targets: EditMode 844, PlayMode 119.

**103 stages built (2026-09-27):** EditMode 844/844, PlayMode 119/119, OnlineJoinSmokeTests 12/12. W1–W4 each
failed with its message before its fix and passed after.

**Opus review: fix V1 before commit, and V2 is worth doing now.** Fixes are in `task103_fixes.md`, red first:
- **V1:** `SendMoment` only to a `_bound` guest. Before this, a guest who was sent the run but never appeared heard the
  chapter's end and kept its credit.
- **V2:** a guest whose un-ready crosses the Launch is sent SessionEnd back to their lobby. Before this, they waited
  hidden for the whole run.
- **V3:** NetHost's class summary.

**Carried from the 103 review:**
- **104 or later:** the LoadStage case still drops a hand-over that isn't ready (W2's other entry point). It needs a load
  that outlasts a whole stage and a third fixture stage to test.
- **105 close-out:**
  - the banner reads "waiting for the host to reach a checkpoint room" while the host is in one (Michael's wording
    call);
  - a refused `BindLate` retries and logs every step (only in a mis-wired scene);
  - the playback tests' lead-in margins (about 2–4 s);
  - W3's `IsFull` assert is also satisfied by the front door; the `NetHost == null` assert is the real proof. The premise check is in and every anchor holds. The extra spec is
`scratchpad/tasks/task102_extra.md`:
- **Y1:** the relaunch un-ready (carried b).
- **Y2:** a ready pick must bring a save (carried a, by construction).
- **Y3:** the front door's buttons follow the role, not the lobby object.
- **Y4:** the launch test waits for the launch to reach the guest.
- **Y5:** the guest saves on a clean SessionEnd (Netcode's answer (a), 2026-09-26).

Targets: EditMode 841, PlayMode 111.

**102 stages built (2026-09-27):** EditMode 841/841, PlayMode 111/111.
- Y1, Y2, Y3 and Y5 each failed before their fix and passed after.
- **Y6, found at S3:** the plan's `FrontendFlow.Update` reads `_session.Net` (a `GetComponent`) every frame, so it
  threw on a torn-down session. That failed every test that ended on the front door. It now returns early.
- **Opus review: approve after one fix.** Fixes are in `task102_fixes.md`:
  - **H1:** a pointer Launch in the frame the guest un-readies could still load the match. `SetRemote` now takes
    a Launching front door back to Chapters. The test goes red first.
  - **H2:** the dev Net panel moves to the top-left. An IMGUI click reaches the uGUI button beneath it, and in a
    small window the panel's Lag row sits over the front door's Primary button. Plan 1's sheet had Lag cycled at the
    title in both windows. **This is a concrete candidate for 96a.** The pass sheet's "bottom-right Net panel" text
    must change (the orchestrator's doc).
  - **H3:** the pin now checks that the next match's pick brings the save just written.
- **Carried from the 102 review:**
  - **103:**
    - Mid-run joiner: the host's lobby isn't republished during a match. `NetHost.cs:96`'s comment is wrong;
      the guest reads "choosing".
    - A guest already on its front door when SessionEnd arrives isn't re-sent its pick, so the un-ready strands
      it. Fix: re-send `LobbyPick`/`LobbyReady`.
    - `SetFull` is computed a frame late, so a Hello in the next frame can seat over a couch P2 who just joined.
      `IsFull` is also stale mid-match.
  - **104:** a second Hello inside the refusal window keeps `_refusedAt` armed, so that guest is dropped.
  - **105 close-out:**
    - The SessionEnd save can be up to 15 steps behind: no copy is sent before SessionEnd.
    - The guest's lobby only follows seat 0's device.
    - A host mashing A launches the default chapter the frame the guest readies.
    - The couch-pair test runs unlagged, so the refusal grace is never exercised.

**101a: COMMITTED `29e79af` (2026-09-26).** Gates: EditMode 831/831, PlayMode 106/106. Spec
`scratchpad/tasks/task101a.md`, from Netcode's rule. The XP test was red before the
rule and green after. Review: approve, with G1 (tests for the coins and the flags in the print) and G2 (one sack
path).

**Carried to 103, red first, from the 101a review:** a drop-in guest's own body is hidden, so `InventoryOf` is
null and NetGuest drops its baseline whole copy.
- Since 101a, every later copy is partial until the sack, coins or flags move.
- The guest then shows an empty bag and never saves (`MirroredFromHost` stays false).
- Fix at the root: NetGuest's Participant case falls back to the hidden actor's `PlayerInventory`.
- Test: after the drop-in guest appears, with no pickup, its bag holds what it brought and a checkpoint writes
  its save.

**Task 101, as built:** every anchor holds, and the premise check is in. The extra spec is
`scratchpad/tasks/task101_extra.md`, in four stages. It folds in:
- **Z1:** the guest records the chapter's credit only (`StoryProgress.RecordCredit`), so its own resume point
  survives;
- **Z2:** the save version is tied to the protocol (a tripwire test, and a doc line);
- **Z3:** the host's bags are pinned to the couch stash before the Guest Stash exists. `FindAnyObjectByType`
  could otherwise hand the host the guest's sack;
- **Z4:** the guest saves again when the host's close arrives. Its own close saved before the host's answer,
  so it could miss the last sale. The host already forces a copy on every answer, the close's included.
  This makes the `ParticipantMinSteps` doc true;
- **Z5:** the plan's resume tests seed a guest resume, so they can fail.

Deferred to 102, which closes both (its lobby gates the launch on a ready pick, and re-sends the pick from a
freshly re-read save whenever the front door comes back):
- a guest who brought nothing (the host launched first) would have an empty stash saved over them;
- a second match on one connection restores from the join-time save.

Nobody plays between 101 and 102. **Targets: EditMode 831, PlayMode 103.** 101a follows (the participant
fingerprint).

**101 stages, all built (2026-09-26):** EditMode 831/831 and PlayMode 103/103.
- Z1's and Z4's tests were red before their fixes and green after.
- **Z6, found at S3:** the plan's checkpoint test assumed the set-up's walk to the chest banks a checkpoint. It
  doesn't: no Moment was ever sent. The test now pushes both players on to a real checkpoint and asserts the copy
  is directly before the moment.
- **Mutation-proved:** without `SendMoment`'s copy, the test fails.

**Opus review: approve** (no bug in 101's scope). Fixes applied, each mutation-proved:
- F1: the not-ready pick test now carries a real save.
- F2: the guest's hero is restored at level 5 wearing a knife.
- F3: "Leave the game" saves first.
- F4: on a guest, the HUD reads no numbers from a sack it doesn't hold (the potion count and the refused-grab slots). This was a 101 regression. The HUD is OnGUI with no test seam.
- F5: SharedStash's summary names the second stash.

Not changed: SaveService's `_stash` fallback lookup (wired in Gameplay.unity; noted for the board).

**Carried to 102, red first:**
- **(a) A guest who brought nothing:** 102's ready gate closes it.
- **(b) Relaunch race:** `GuestReady` and `GuestBrought` survive the match's end. The host's front door comes back on Chapters, so one Confirm can launch match 2 from match 1's starting save before the guest's fresh pick arrives. Fix: un-ready the guest (keeping the pick) beside NetHost's SessionEnd send.

**96a/96b — no separate sitting** (orchestrator, 2026-09-26). Michael and Marco (his collaborator)
test together at 105.
- **96a:** Task 102 is the fix. Its `DONE` says why I'm confident: the seats are identical at
  launch, and the Player 2 window's live front door is the likely cause, which 102 closes. The 105
  sitting confirms it: host at the title, Join local, then press Enter in the Player 2 window.
- **96b, before 105:** send the orchestrator the logger check as text for `docs/team/m8-plan2-pass.md`,
  section "Also in this sitting (with Marco)". The sheet is theirs, so I send the text and don't edit
  it. Include:
  - the four holds, each in a different direction;
  - the ✋ points where I read the log (`eval_file t96b_record.cs` / `t96b_read.cs`);
  - a one-line workaround in the sheet's keyboard note: "use WASD".
  If the log shows the game is at fault, the fix becomes an inserted task before 105 closes.
  **Sent (2026-09-27):** the text went to the orchestrator after 102's DONE. The guest's front door is a lobby now,
  so the old Part 3 folds into Part 1, and there is a new Lag-cycling check for the panel fall-through (H2). Both
  logger scripts compile and run against 102's tree. Scratchpad copy: `t96b_sheet.md`.
  The orchestrator placed it in m8-plan2-pass.md (`432f66e`). **The logger scripts for the ✋ points** (use `eval_file`
  with these full paths):
  - `C:\Users\Michael\AppData\Local\Temp\claude\C--Users-Michael-Documents-BattleBomb\ade5bb1a-f547-4910-97c8-60399f402c06\scratchpad\t96b_record.cs`
    (at "in game": it hooks the driver's steps and logs both players' commands, the host's keys and focus, and the positions);
  - `C:\Users\Michael\AppData\Local\Temp\claude\C--Users-Michael-Documents-BattleBomb\ade5bb1a-f547-4910-97c8-60399f402c06\scratchpad\t96b_read.cs`
    (at "done": it prints the log).

## Current state

**Now (2026-09-26): Unity is open, and Michael's Plan 1 pass is in (Stages A and B pass). 96's
close-out is final, and its `DONE` is sent. Next come the baseline and Task 97 as staged. The two
inserted bugs, 96a and 96b, get their root causes read between 97's stages.**
- **96a — hosting at the title.** Host local / Join local clicked before Continue gives the wrong
  players or controls. Fix before 102, unless 102 provably removes the cause.
  - Netcode's read (2026-09-26): on the guest side, 102's lobby likely removes it, because a
    connected guest's front door stops moving its own FrontendState and seats. On the host side,
    102 changes nothing.
  - A third suspect: the IMGUI dev panel overlaps the front door's uGUI pointer buttons in the small
    clone window, so one click lands on both. A title advanced by the mouse homes nobody (G6).
  - A cheap check: log `FrontendState.Screen` right after clicking Host/Join local at the title.
- **96b — the arrow keys cross windows** (MPPM, two editors, one keyboard). Is it the rig or the
  game? Suspects: runInBackground=1 since Task 90, and no InputSystem settings asset, so background
  behaviour is at its defaults. Fix or explain, and give a workaround in the pass sheet, before 105.
- Bandwidth re-measured (in the close-out): paper case 2.9 KB, 86 KB/s with no statuses, up to 3.9 KB
  / 117 KB/s with two statuses each; worst 56 KB (129 KB at the codec's status cap). Sent to Netcode.

**Task 97 progress (2026-09-26):**
- **Baseline:** EditMode 791, PlayMode 65.
- **S1–S6 are byte-identical** to the plan (`<scratchpad>/blocks.py 97`), and every file kept its line
  endings.
- **Reds were as predicted:**
  - SackRevision: 2 fail on behaviour until the Touch calls go in.
  - OnlineMenuSmokeTests: 0/4 ("host never answered") until the host is wired.
- **Mutations** (all restored):
  - Removing the runner's NoScreen check fails 2 tests, and removing its stale check fails 1.
  - Removing NetHost's `.For(guest)` fails all 4 hosted tests: an unstamped request is never answered.
- **Gates:** EditMode 806/806; PlayMode 69/69, with LootLoop unchanged at S4.
- **Review "Yes with fixes"** (spec: `<scratchpad>/tasks/task97_fixes.md`):
  - A real-guest test of `RemotePlayerRequests` over PlaybackTransport, which gained `Deliver`.
  - A close lets go of what was out, and a setting nobody waits on isn't held up. Red first for both.
  - The verb table test, the worn-slot test and the act-as-itself `Ok` assert, pinned by mutation.
  - Final gates: EditMode **808**, PlayMode **70**.
  - **`DONE` sent.** The carried items (blind press at 99; request queue and route at 103/104) are in
    the `DONE` and go on the board.
- **96a/96b:**
  - Michael's answers: the "wrong hero" is a hero, and only the arrows misbehave (WASD is right).
  - The roster has one hero and there's no per-seat tint, so the stand-in is invisible and can't be
    what he saw.
  - His sitting is drafted in `<scratchpad>/t96ab_steps.md`, to send after 97's `DONE`. The logger
    is `t96b_record.cs` and its reader `t96b_read.cs`; both compile-checked, run with `eval_file`.
  - Correction: runInBackground has been 1 since the first commit, not since Task 90.

**Task 100 (2026-09-26), started:**
- `anchors.py 100`: every anchor holds except CameraRig's summary sentence, which is wrapped across two
  `///` lines. The change is only "a single character" → "a single local player" at CameraRig :128.
- **Carried in:** D43's Clean ceiling on the junk sweep, enforced in Core's `Inventory.PreviewJunk` and
  `SellJunk`, with ChestScreen's `JunkRankCeiling` reading the Core constant. Red first in
  JunkSaleTests. My 98 runner test `At_the_shopkeeper_the_sweep_runs…` sweeps a Shiny helmet with
  `Legendary` and must change: a Torn piece goes and the Shiny one stays.
- **Premise check clean.** Extra spec: `<scratchpad>/tasks/task100_extra.md`.
  - Y1: the wrapped CameraRig line.
  - Y2: the Clean ceiling in Core, red first.
  - Y3: OnlineHostSmokeTests' `PausedForScreen` assert goes vacuous online, so it asserts `MenuPauseHeld`.
  - Stages S1–S6. Targets: EditMode 824, PlayMode 95.
- **Built:** S1–S6, byte-checked.
- **Reds seen first:**
  - catch-up: "Steps ran after a menu paused… extra 151, 152, 153";
  - ceiling ×2;
  - with Steps 6 and 8 still out: chapter-end, world-runs-on (IsOnline is set in Step 6), guest results,
    auto-flags, session row.
- **Mutation:** narrowing the runner grant's `#if` fails the new release test.
- **Two timing fixes to the plan's own tests:**
  - "world runs on" had a 120-render-frame bound that was only borderline for 30 steps; it is now 600.
  - GuestMenuSmokeTests' `AdvanceSteps` stops once its driver is gone. The session-row test went from
    28 s to 3 s.
- **Gates:** EditMode 824/824; PlayMode 95/95.
- **Review "Yes with fixes"** (spec: `<scratchpad>/tasks/task100_fixes.md`):
  - **F1 (Important):** online, the chapter can end under an open settings menu, and the results
    covered it while it still took A. On a guest that sent SetAutoEquip, or even "Leave the game".
    `ResultsScreen.Open` now dismisses the settings (`SettingsMenu.Dismiss`). Red: "The results opened
    over the guest's settings menu…".
  - **F2:** the guest's dead Continue button is hidden. Red: "…offer a Continue…".
  - **F5:** ResultsScreen's comments now say the pause is offline only.
  - **F4:** four tests were never seen failing for their feature. Mutation-proved:
    - `SoleLocalPlayer` → `Count == 1` fails the camera test;
    - dropping the idle block fails "the host walked 2.2";
    - dropping the results' IsLocal skip fails "the host's A never left";
    - dropping `!IsOnline` fails "the host's menu paused an online game".
  - **F3 → 101:** on a replica, `RecordCompletion` clears the guest's own resume point (D61: the
    resume stays the host's). Record the credit only. The checkpoint and stage handlers would also
    `SetResume` the host's position into the guest's save.
- **For the board, in 100's `DONE`:**
  - On the host both players still share one sack until 101, so the guest's auto-flag toggle and its
    debug grant also hit the host's flags and sack.
  - A guest at its results has no way out while the host stays on its own results (Leave is a no-op on
    a replica, and settings won't open under MenuPauseHeld). This is for 104.
  - `IsOnline` is set only in `NetHost.Begin`; 103 must set it on a late bind or rejoin.
  - `SaveService.OnChapterCompleted` mutates in-memory progress on the guest; this is for 101.
  - The guest's pointer "Continue" still shows on its results.

**Task 99 (2026-09-26), started:**
- **Premise check:** anchors all hold; Core's asmdef allows `System.IO.Compression` (.NET Standard 2.1).
  It found:
  - Mono throws `IOException` for corrupt deflate data, not the `InvalidDataException` the plan
    catches (X1).
  - A racy Find in the plan's close test (X2).
  - The plan cites LootLoop combine tests, but none exist; X3 adds one.
  - The split rule (`LocalCount`) makes the LootLoop fixture's P1 screen wide, and CameraRig catches up
    only at 100.
  - A transitional save risk: a guest equips gear onto the stand-in body, and the host's save
    deduplicates by element. 101 closes it (local players only).
- **Extra spec:** `<scratchpad>/tasks/task99_extra.md`.
  - X4 is the blind press: `RemotePlayerRequests.Pending` holds through the frame an answer lands.
  - X5 guards the replica's ClearRack. X6 fixes NetHost's summary.
- **Declined, with evidence:**
  - One flash on refusals: the last Flash wins before the screen draws; NoScreen can't reach a live
    screen, because ScreenClosed comes before the answer; Busy is gated by Waiting.
  - "Capacity spent": the guest's sack moves only through its own requests while a screen is open,
    since grabs and quick-use need orders.
  - The rack clamp: only a hostile host sends more than 4 pieces, and the version handshake rules out
    a mismatched one.
- **Stages S1–S6.** Expected totals: EditMode 820, PlayMode 86.
- **Built:** S1–S6, all byte-checked.
- **Reds, as predicted:**
  - X1: the plan's own not-a-save test failed with "IOException: Corrupted data ReadInternal".
  - X3: the combine pick was cancelled by XP.
  - X4: the answer frame left the screen free.
  - X5: the replica's local OpenScreen wiped the rack.
  - All green after their fixes.
- **Full sack on the wire:** ~172 KB of JSON; 1.5 KB deflated when identical, 17 KB when varied (the
  realistic worst).
- **Gates:** EditMode 820/820; PlayMode 86/86.
- **Review "Yes with fixes"** (spec: `<scratchpad>/tasks/task99_fixes.md`):
  - **R1:** B that closes the guest's chest reached the host as Magic. MenuGate now also counts the
    guest's own open screen. Red at "Frame 133 … as Magic".
  - **R2:** a potion drink raised no `Changed`, so the guest's copy went stale.
    `CharacterActor.PhaseQuickUse` now calls `Stash.NotifyChanged`, which also fixes the couch repaint.
    Red at "The drink never reached…".
  - **R3–R5 tighten tests:** the full-sack test uses varied pieces; the partner test checks for the
    knife; the guest test opens the host's own chest (mutation: without `IsLocal` the guest draws
    "Chest Screen P1").
- **Carried from the review:**
  - The save risk before 101 needs a board rule: no online sitting on a real save until 101.
  - Findings 5 and 6 (the combine result assumed last; the one-frame hold covers only answers) are
    moot once 101 splits the stashes.
  - Nit: tie `SaveCodec.CurrentVersion` to `NetProtocol.Version`.
- **Bandwidth (review 4): Netcode's call is 101a**, an inserted task after 101, before 102.
  - Send the full copy only when the fingerprint moves: sack revision, `Wallet.Balance`,
    `Sack.AutoEquip`, `Sack.AutoSell`.
  - `Watched` keeps the last full print and a has-sent-full flag, so the first copy is always full.
  - A screen opening still Forces a send, but sends a partial when the print hasn't moved. `SendMoment`
    follows the same rule. No protocol bump.
  - Tests: the chest-open test accepts either form, and the newest full copy must carry the current
    revision (the same change goes into 101's moment test). New: an XP-only change sends a partial; a
    sale sends a full copy with the new revision. Mutation: always-full turns the XP test red.
  - **For 105's close-out (plan header item 6):** each guest sale still sends the whole sack once
    (≤ ~17 KB). This is accepted for M8, and it's the first suspect if D6 at Bad lag finds the menus
    sluggish.
- **For 101's premise check:** the `ParticipantMinSteps` doc says an autosave forces a bag send, but
  nothing calls Force at a moment. The guest's copy may lag up to 15 steps when it saves.

**Task 98 (2026-09-26):**
- **Staging:** T1 is the runner test, red on behaviour ("Expected NoScreen but was Refused"). T2 is the
  rest; it can't compile in parts, because `RequestBuy` goes internal.
- **Build:** byte-identical to the plan.
- **Live check** in the Gameplay scene, by eval:
  - A rack of 4 is drawn with its prices.
  - Buying through `RunBuy` took 200 → 163 coins; the helmet went into the sack; the rack went 4 → 3;
    the screen flashed "Bought for 37."
  - Closing cleared the rack.
- **Review "Yes with fixes":** the tests had holes. Spec: `<scratchpad>/tasks/task98_fixes.md`.
  - The purchase test now buys the last slot and checks which piece moved.
  - New tests: each player has their own rack; a refused purchase takes nothing; the sweep runs at
    the shop.
  - The rack-lasts test asserts the screen stayed open, and `RackChanged` is counted.
  - A comment in PlayerRequest was corrected.
  - Six mutations were run; each is caught by its own test.
- **Gates:** EditMode 810; PlayMode 74.

**Earlier (2026-09-25): M8 Plan 2 started — Task 97 prepped while Unity was closed.**
- The plan is split into `<scratchpad>/tasks/p2_preamble.md`, `task97.md`…`task105.md` and
  `p2_tail.md` (Michael's checks, the self-review, the test-count table). The implementer briefing
  is `<scratchpad>/tasks/p2_context.md`.
- `<scratchpad>/anchors.py <task>` checks every anchor a task quotes against the current tree; it
  flags method-scoped "from X to the end of the method" anchors that also occur elsewhere, so check
  those by hand. At `5bba6ed`, 97's 40 anchors are all verbatim.
- **Task 97's premise check is clean.** Every API it uses exists as the plan assumes, the nine Touch
  calls cover every change to the sack in Core, and the couch sees no difference in the chest
  screen: same flashes and cursor moves. No extra spec is needed. The staging (behavioural reds:
  Touch calls held back to S2, the host unwired until S6) is in `<scratchpad>/tasks/task97_stages.md`.
  Mutations to run after S3: remove the runner's NoScreen check, then its stale-sack check.
- **Task 98 pre-checked** (the parts 97 doesn't touch):
  - RollRack makes the same draws as today's `RollShopStock` (SimulationDriver :348).
  - The only `RequestBuy` caller is ChestScreenHost :54, so making it internal is safe.
  - No EditMode or PlayMode test opens a shop today, so rolling on open can't hit a bare driver's null
    fields.
  - Every member the task uses exists: ChestScreenHost `_screens`/`OnScreenChanged`/`MenuStepped`,
    ChestScreen `IsShop`/`OnBagChanged`/`FinishBuy`/`StockCursor`, the LootLoopSmokeTests helpers,
    `GrantCoins`, `BuyPrice`.
  - Run `anchors.py 98` after 97 lands. Step 6 is a settled-state live check I drive myself, with no
    QUIET.
- Baseline to take once Unity is open: EditMode 791, PlayMode 65. Plan 2's expected counts per task
  are at the end of `p2_tail.md` (97 → 806 / 69).

**Now (2026-09-26 00:05): M8 Plan 1 built through 95 and committed (`5e586a4`..`f393d98`).**
- Task 96 Step 1 is done at `f393d98`: EditMode 791/791, PlayMode 65/65; nothing uncommitted under
  `Assets/`. The four uncommitted docs belong to the orchestrator.
- Step 3's close-out is drafted in "M8 Plan 1 close-out draft" below.
- Blocked on Michael's pass and on Plan 2. `READY TO COMPACT` sent.

**Resume notes (after a compact):**
- **Orchestrator:** `uds:\\.\pipe\LOCAL\cc-msg-e4fdbd589a82ce7d4a7fdf41546e0095` ("Battlebomb").
  First line of every message: `[Builder] TYPE — summary`.
- **Scratchpad:** `C:\Users\Michael\AppData\Local\Temp\claude\C--Users-Michael-Documents-BattleBomb\ade5bb1a-f547-4910-97c8-60399f402c06\scratchpad`.
  - `tasks/` holds the plan split (task86–96.md), the implementer briefing `m8_context.md`, and the
    `taskNN_extra.md` specs.
  - The check scripts are `tNN_check.py`. `t95mut/` is empty, so every mutation is restored.
  - Nothing there is needed to finish 96. Plan 2 needs a fresh split and a new briefing.
- **Method per task:**
  1. A premise check (Explore agent), then an extra spec.
  2. A Sonnet implementer working in gated stages. I verify each stage by script: byte-identical to
     the plan or spec, snippets present, line endings kept.
  3. I see the reds first, then an Opus review.
  4. Fixes go in red-first or mutation-proved, then the full gates, then the `DONE`.
- **Bridge traps:**
  - An async PlayMode `run_tests` "times out" but keeps running. Wait with a background `sleep`
    (~300 s for the full suite), then read `test_status`.
  - "Network error" or "Cannot connect" just after a recompile is a domain reload: check
    `editor_status`, then retry.
  - Big results spill to a file: read it with `head -c 200` and `grep -c '"Status": "Failed"'`.
  - The testName filter matches substrings.
  - Check the open scene isn't dirty before a sync run.
- **Line endings:** count them with Python bytes (Git Bash grep miscounts CR). `git show HEAD:` gives
  normalised LF, so compare working copies.
  - CRLF: StageRunner, SimulationDriver, TrainingDummy, LoadedStage, GameSession, SessionBinder,
    SaveService, FrontendFlow.
  - LF: the Net files and all the tests.
- **PlayMode timing:** the editor can run several steps in one render frame. Record per-step facts
  from `Stepped`, never from `Frame` read between yields.
- **Screen control:** Michael declined screen control of Unity. Never ask again, and never reach the
  Multiplayer Play Mode clone another way. Clone-side checks split into what the harness proves
  (HeadlessGuest, PlaybackTransport) and what needs his eyes. The pass sheet is the orchestrator's.

**M8 Plan 1 — started (17:00, 2026-09-25).** F5.2 committed (`cc7a9fe`); the pre-M8 batch is done.
Plan: `docs/superpowers/plans/2026-09-24-m8-plan1-wire-and-mirror.md`, Tasks 86–96, one `DONE`
per task. Prerequisite hashes (its "Before you start"): Groundwork `56e4be5..527df2b`, G14
`5f3799a`; F1 `15778dd`, F2 `724d44e`, F3 `5abd671`, F5 `2610ef0` + `cc7a9fe`. **Stale premise
in the plan's header:** "destroyed enemies unregistered immediately" is true via Destroy's
immediate OnDisable (Unity 6.5), not via a Despawn helper — F1 never built one; apply the plan's
intent on top. **Two-editor runs (Task 90 on):** `QUIET REQUEST` first; `DONE` + a note after.
Michael's Groundwork pass may call QUIET ON any time → stop at the next clean point. Netcode is
being reopened as my reference; until then questions go to the orchestrator.
Baseline EditMode 694, PlayMode 35 (F5.2 gates; only docs since). Plan split into
`<scratchpad>/tasks/m8_preamble.md` + `task86.md`…`task96.md` (89 is 1,647 lines); briefing
`m8_context.md` (rules + "plan predates Groundwork and F1–F5: keep their changes, apply intent,
report"). **Task 86 (the wire) phase 1 dispatched (17:15)** — CommandButtons/PlayerCommand shapes
verified; red = compile errors (no BattleBomb.Core.Net).
**Task 86 code in (17:30):** tests + 8 Core/Net files byte-identical to the plan (script). New
fixtures 14/14; EditMode 708/708 (fitness green). Review running, then DONE (paths incl. the folder
metas Core/Net.meta, Tests/EditMode/Net.meta and each file's .meta).
**Task 86 DONE sent (17:45).** Review "Yes with fixes" → applied: the >4-commands test now sends five
whole commands (mutation-proved: guard removed → "Expected NetFormatException but was null");
WireCommand.Equals exact (`Move.Equals`); count-at-bound + buffer-reuse asserts. NOT applied, flagged
for **Task 92**: NetWriter has no MaxMessageBytes cap — an Events batch (≤512 events, ≤8 KB item
JSON each) could exceed 256 KB; LocalSocketTransport drops it as Lost() silently while Loopback
delivers it — split/limit batches there. EditMode 708/708 after.
**Task 86 COMMITTED `5e586a4`** (A–C accepted). Orchestrator on the oversized batch: (1) in 87, the
loopback enforces the socket's frame limit (Disconnect both sides, deliver nothing) so no test passes
on loopback and fails on the socket; (2) at 92, bound/split the Events batch + a test that sends a
batch past the limit and shows it arrives whole. **Leave NetWriter uncapped.**
**Task 87 started (18:00):** addition spec `<scratchpad>/tasks/task87_extra.md` (loopback limit +
3 tests: loopback past-limit drops / at-limit arrives / socket past-limit drops). Phase 1 dispatched.
Expect EditMode 708 + plan's 11 + 3.
**87 progress (18:25):** tests = plan + extra (script-verified); 8 Platform/Net files verbatim, compile.
With the plan's loopback: loopback past-limit red as expected ("Data 262145B"). Socket past-limit
first timed out — a **race**: the connect wait only checked the host's Connected; the guest's connect
completes a pump later, so Send(guest.Peer) sent nothing → added `&& !guest.Peer.IsNone` to that wait
AND to the plan's same wait in Two_sockets… (deviation). Socket tests 2/2 after. Phase 2b (section A)
dispatched. Trap: run_tests testName filter is a substring, not a regex ("A|B" matches nothing).
**87 code complete (18:35):** section A applied; Net fixtures 27/27; EditMode 721/721; socket tests
stable 4 runs. Review running, then DONE.
**87 review → 4 fixes applied (18:55):** (1) `SendTimeoutMs = 1000` on both sockets (a paused peer
can't freeze a blocking Write); (2) `Listen` keeps the listener only once `Start` succeeds — red-first
test `Listening_on_a_busy_port_throws_once_and_leaves_nothing_behind` (red: "Not listening…");
(3) a second peer is accepted-and-closed at once, not left in the backlog as a phantom join;
(4) loopback `Disconnect` ignores a peer it isn't talking to, as the socket does — red-first
`Disconnecting_a_peer_that_is_not_there_does_nothing_as_on_the_socket`. Net 29/29; EditMode
723/723; socket tests stable 3 runs. **For Task 89 (finding 2, second half):** `NetSession.Host`
must `Listen()` before committing `Role = Host`, or catch `SocketException` → `Close()` → "Port
7777 is busy". **Task 87 DONE sent (19:00)** → waiting for COMMITTED.
**Task 87 COMMITTED `4f42e0c`** (A–C accepted; skipping PlayMode OK). Orchestrator for 89: do
**both halves** — `NetSession.Host` calls `Listen()` before committing `Role = Host`, and a
`SocketException` closes cleanly + shows "Port 7777 is busy" on the dev panel.
**Task 88 started (19:10):** premises checked — PlayerCommand/WireCommand shapes,
`NetProtocol.InputBufferTarget/Max` (2/6), `PlayerRegistry.Register/Unregister(PlayerId)`,
`CharacterActor.OnEnable` line 950 `_source = GetComponent<…>()` all as the plan quotes.
CharacterActor.cs is CRLF. RemoteCommandSource looks up only SimulationDriver (the local source
also falls back to CommandSampler — not needed on the host; verbatim). Phase 1 (tests) dispatched.
Expect EditMode 723 + 10.
**88 code in (18:00):** 5 new files byte-identical to the plan; CharacterActor (a)–(c) only, CRLF kept.
Red = compile errors as planned. EditMode 733/733, PlayMode 35/35 (OnEnable changed → ran it).
Review "Yes with fixes" → applied: 3 tests (overlapping redundancy dedupe; held-through-starvation
not re-pressed; release re-primes + re-presses), **mutation-proved** (round 1: last-only dedupe /
starvation clears held / Release keeps primed → exactly the 3 new tests fail, all plan tests pass;
round 2: Release keeps held → the release test fails); `[System.NonSerialized]` on
`RemoteCommandSource._bound` + `CharacterActor._sourceBound` (hot reload kept the bool but reset
`_id` → remote would register as Player 1); blank lines round BindSource. EditMode 736/736.
**Flagged, not built:** (1) buffer depth never drains back to target after a stall (+~83 ms for
the session) → 96's lag pass or a decision; (2) a silently-dropped guest's body repeats its last
stick for up to 10 s (DropAfterSeconds) → cap starved steps, or NetHost releases on HasProblem
(89/Plan 2); (3) **89:** the driver's PausedForScreen branch samples every render frame → drains
the remote stream while paused; (4) Plan 2: Unregister-by-id can remove a newer source (both
source types) → unregister only if TryGet returns this; (5) **92:** flood path acks dropped frames
(LastTakenFrame moves on drop; Add returns true for the dropped one); (6) **94:** HoldForPeer
floods the buffer → Release when the hold clears; (7) merge starts at 8 buffered, not "past 6".
**89 note:** SessionBinder.Awake already finds `_driver` (F3) before the guard — the plan's (c)
repeat lookup is redundant; skip + report. Binder is DefaultExecutionOrder(-100), so UseSeat runs
before the sources' OnEnable as the plan assumes.
**Task 88 DONE sent (18:20)** → waiting for COMMITTED.
**Task 88 COMMITTED `5fd0920`.** Orchestrator's calls, all built **in 89**, red-first in Core: (1) slow
drain (merge one step after N above target; N = `NetProtocol.InputBufferDrainSteps`); (7) merge
threshold = the documented 6 (boundary test 6/7); (2) let go after `StarvedRepeatSteps` = 15;
(3) repeated hostFrame consumes nothing (+ drop the pause backlog on resume). 4 → Plan 2, 5 → 92,
6 → 94 (on the board). Skip 10(c)'s repeat lookup, report it.
**Task 89 started (18:40):** extra spec `<scratchpad>/tasks/task89_extra.md` — X1 busy port (Listen
before Role; SocketException → Dispose, Offline, "Port 7777 is busy"; test on a squatted port),
X2 skip 10(c) lookup, X3 stream (constants + 5 red-first tests + full RemoteCommandStream).
Design choices: a repeat returns held with **no edges** (same presses again = double press);
resume trims to target instead of `Release` (Release re-accepts old redundant copies + re-presses
held buttons); let-go keeps last-heard held as the edge base (no invented press on return).
Stages: S1 X3a+X3b (see 5 red) → S2 X3c (green) → S3 Step 1 + X1a (compile red) → S4 Steps
3, 5–12 with the plan's Host (NetSessionHost red at runtime) → S5 X1b → S6 Steps 14–15 → PlayMode.
Files CRLF: GameSession, SessionBinder, SaveService, SimulationDriver, StageRunner, FrontendFlow;
LF: InputSystemCommandSource, NetProtocol, stream + tests.
**89 progress (18:35):**
- **S1:** the 5 X3b tests were red as predicted.
- **S2:** the stream matches X3c (script); Net 47/47.
- **S3:** compile red, as expected.
- **S4:** every new file is byte-identical to the plan; NetSession = plan + Step 12. All snippets present, X2 applied, line endings intact. Handshake tests 4/4. NetSessionHost was red: SocketException out of Host.
- **S5:** X1b applied → green.
- **EditMode 746/746.** No new compile warnings.
- **S6** (HeadlessGuest + OnlineHostSmokeTests) dispatched; then PlayMode, filtered and full.

**89 gates (18:40):** S6 is byte-identical to the plan. OnlineHostSmokeTests 6/6; full PlayMode 41/41.

**89 review: "Yes with fixes" (19:00).**

Applied:
- **I1.** SaveService's guard is now `_driver.IsReplica`, not the live role. A guest who pressed Leave mid-match stayed in the replica with the role Offline, and the settings menu's return-to-chapters or quitting could then write the replica's empty stash over their real save.
- **I2, host side.** SessionBinder picks the stand-in locally (`seat = hosting && i == guest ? 0 : i`) instead of writing `Characters[1]`. NetHost.SendLaunch sends the host's pick for the guest's seat. Test `The_stand_in_hero_never_enters…` was red first.
- **I2, guest side.** NetSession holds `_couch` (a Clone taken in FollowLaunch). `RestoreCouch()` runs from ReturnToFrontend and NetGuest.OnDestroy. No test yet: the guest harness arrives at Task 95.
- **M3.** Start skips restoring saved gear into `_remoteSeat`; a copy of the host hero's gear could otherwise have reached the shared sack.
- **M7.** New test `A_guest_who_leaves_is_let_go_at_once…`, mutation-proved: with NetHost's Release removed, the new test fails and the plan's leave test still passes.

Flagged, not fixed:
- M1: the refusal reason gets overwritten.
- M2: the guest's own settings menu drives Player 2 on the host.
- M4: SocketException is caught in Gameplay.
- M5: UseSeat relies on Player 2 being authored active.
- M6: NetDevOverlay calls Find in OnGUI.
- M8: LocalLagNames is a mutable static array.

EditMode 746/746; OnlineHost 8/8; **full PlayMode 43/43**. **Task 89 DONE sent (19:05)** → waiting
for COMMITTED. Next: Task 90 (two editors) — QUIET REQUEST before any two-editor run.
**Task 89 COMMITTED `fd33bea`** (A–G accepted). Orchestrator's calls:
- **M2 → build in 95, red-first:** while a screen is open on the guest, NetGuest sends neutral; after it closes, a held button counts only once it has been released (D57's held-across rule), so the A that closes a menu isn't a jump.
- **M6 + M8 → the next task touching those files, 95 at the latest:** NetDevOverlay caches the session (a debug panel must never destroy one); LocalLagNames goes read-only.
- **Tests carried to 95:** a guest who leaves mid-match writes no save; the guest's couch is restored after a match.
- **Deferred:** M1 → Plan 2 lobby; M5 → Plan 2 seats; M4 → Plan 3.
**Task 90 started (19:15):** steps 1–3 (package via `Client.Add`, runInBackground, both suites) need no QUIET; QUIET REQUEST before step 4 (Art idle → granted at once).
**90 progress (19:15):**
- **Step 1:** com.unity.multiplayer.playmode 2.0.2 is in the manifest and lock. The Package Manager also re-sorted `com.unity.pipeline` (fine per orchestrator).
- **Step 2:** runInBackground was already on (1 on disk, true in the editor), so nothing was written.
- **Step 3:** EditMode 746/746; PlayMode 43/43.
- **QUIET ON granted.**
- **MPPM 2.0:** the code lives in UnityEditor.MultiplayerModule. The Window/Multiplayer/Multiplayer Play Mode menu exists. Activate from code with `MultiplayerPlaymode.PlayerTwo.Activate(out err, new List<string>())` via reflection; `PlayerState` goes NotLaunched → Launching → Launched. Deactivate with `.Deactivate(out err)`. Clone data lives in Library/VP.
- **Step 4 BLOCKED (19:15):** Join local exists only in the clone's window. The bridge reaches the main editor only, and Michael declined screen control of Unity (do not re-ask). I sent BLOCKED with (a) Michael clicks Join once, or (b) fold into his step 6 (recommended). Holding QUIET with Player 2 launched.
**CONTINUE (b) (19:15):** I deactivated Player 2 (NotLaunched); the main editor never entered play mode. QUIET OFF sent. Activation created `ProjectSettings/VirtualProjectsConfig.json` (the player-tag list); it goes in the commit. **Task 90 DONE sent (19:20)** with step 6's checklist for Michael.
**Standing rule, from the orchestrator:** Michael's "no" to screen control holds for this session; never reach the clone another way. For **93–95**, split the clone-side checks into (1) what a harness can prove (HeadlessGuest; 95's guest harness) and (2) what needs Michael's eyes or a click. Group 2 goes in that task's checklist; the orchestrator batches them (one pass at 95, the lag table at 96). If a task would block mid-build on a click, say so in its DONE rather than waiting in QUIET.
**Task 90 COMMITTED `d00c552`** (A–C accepted). The orchestrator keeps clone-side checks in `docs/team/m8-plan1-pass.md` (theirs); I send each later task's checks in the same shape. A Stage A failure from Michael comes as a separate item; keep going unless 91 builds on it.
**Task 91 started (19:25):** a read-only premise check (Steps 1, 3, 4, 6 anchors; every field of the travelling structs, against the field-coverage test) is running before the implementer is dispatched.
**91 progress (19:30):**
- **Premise check clean:** every anchor, member and field matches; no extra spec. The Step 3 Core files and all 7 Step 6 Gameplay files are CRLF.
- **S1:** 4 test files byte-identical to the plan; compile red (WorldSnapshot).
- **S2:** 5 Core/Net files byte-identical, Step 3 snippets present. Coverage 13/13, Snapshot 3/3, ItemWire 4/4.
- **S3:** Step 6 snippets all present; the three pickup call sites now go through SpawnPickup; CRLF intact.
- **EditMode 766/766.**
- Full PlayMode and the review are running.

**91 gates:** PlayMode 43/43.

**Review "Yes with fixes" (19:40). Applied:**
- **1 (Important).** FieldCoverage filled every bool `true` and every enum with its last value, so a codec swapping two same-typed fields passed; the named example is writing `IsRadial` for `IsRadialAuthored`.
  - Bools: each takes a distinct 3-bit code (1–6) across seeds, read at bit (seed-1)%3. A seventh bool throws.
  - Enums: each rotates through its non-zero values, per type.
- **2 (Minor).** Fill now does arrays (length 2). New test `Every_entity_travels_whole_and_a_reused_snapshot_keeps_none_of_the_last` gives full coverage of 2 players, enemies, dummies and bolts, read twice into one snapshot.
- **5 (Minor).** `Array.Empty` for zero statuses (StateCodec.ReadStatuses, 2 Snapshots ctors).
- **6 (Minor).** Id docs say "launch", not "session".
- **Mutation-proved:**
  - Round 1: writing `IsRadial` fails `AttackTuning._radial` (and nested in CombatState); dropping `DropIds.Clear` fails only the new test.
  - Round 2: swapping the cast fields fails `CombatState.BufferedCast`.
  - Round 3: swapping GrabCount/RefusedSteps fails the new test and the plan's own round trip.
- **EditMode 767/767; PlayMode 43/43** on the final code. **Task 91 DONE sent (19:50)** → waiting for COMMITTED.

**Task 91 COMMITTED `5be281c`** (A–D accepted). Orchestrator's calls:
- **92:** cap each list at its bound in Capture. **For drops over the cap, keep the ones nearest the players, not the oldest.** No Stepped subscriber may throw on normal play. Do this alongside the Events-batch bound (+ a test sending a batch past the limit that arrives whole) and the flood-ack fix (88 item 5: InputBuffer's drop moves LastTakenFrame / Add returns true for a dropped command, so AckGuestFrame reports unplayed frames).
- **93:** carry the stage in the dummy ref (`stage << 16 | prop`, or cleaner), per planning decision 8.
- **96:** bandwidth numbers are on the board; nothing to do now.
**Task 92 started (19:55):** read-only premise check running (anchors after 88–91's deviations; Events batch, Capture caps, ack source).

**92 premise check.** Found:
- The plan's NetHost replacement brings back the pre-89 `SendLaunch` loop, which would break `…told_which_run_to_load`.
- The plan's "all nine" is 12 (8 existing + its 3 + X3a).
- Statuses can't pass 16: one mark per element, 4 elements.
Everything else matches.

**Ack fix, done by me (X4, red-first):**
- `InputBuffer.Add` returned true for a command the same call dropped as the oldest. New test `A_command_the_same_flood_drops_is_not_reported_kept` failed first; InputBufferTests now 6/6.
- `LastConsumedFrame`'s doc now says skipped frames count on purpose: the host will never take them, so the guest must not replay them. Tell the orchestrator this is the whole fix: acking skipped frames is the right replay semantics.

**Extra spec** `<scratchpad>/tasks/task92_extra.md`:
- X1: NetHost keeps 89's stand-in loop.
- X2: `EventCodec.WriteBatches` / `FitFrom` / range `Write`; NetHost sends through it. Tests: 600 hits and 40 big drops over the loopback, both arriving whole.
- X3: Capture caps every list; drops over the cap keep the nearest to players. PlayMode test red-first.

Stages:
- S1: Step 1 + X2a (compile red).
- S2: Step 3 + X2b (EventCodec green).
- S3: Step 5, Step 6 + X1 + X2c, SessionBinder, Step 7 + X3a (X3a red).
- S4: X3b (green); then both suites.

**92 progress (20:10):**
- **S1–S4 all script-verified.** NetHost = the plan + exactly X1/X2c/X3b.
- **EventCodec 4/4.** Mutation: dropping the count bound, or the byte bound, fails only its own test.
- **X3a red on the plan's Capture:** "Count 277 is outside 0..256", thrown in NetHost.OnStepped. Green after X3b.
- **Mutation:** keeping the oldest drops cuts id 277, the one at the guest's feet → the test fails.
- **EditMode 772/772; OnlineHost 12/12.** Full PlayMode and the review are running.

**92 gates:** full PlayMode 47/47.

**Review "Yes with fixes" (20:20). Applied:**
- **1 (Important).** No test checked that events carry their step; without `.At(frame)` every drop would vanish on the guest at 93. The drop test now asserts `drop.HostFrame == spawnedAt`.
- **3.** The drop-cap test uses two at-feet drops, one spawned first and one last, so keeping the oldest or the newest cuts one. (The reviewer's own fix, moving the single drop to first, would have let "keep the oldest" pass.)
- **2 (comment).** Capped-out drops are "left out of this snapshot", not "wait for a later one".
- **4.** `StatusTrack.ToArray` returns `Array.Empty` when empty: one fix instead of two call sites.
- **Mutation-proved:** removing the stamp fails the drop test (expected 5, got 0); keeping the newest fails on id 1; keeping the oldest fails on id 278.
- **EditMode 772/772; OnlineHost 12/12; full PlayMode 47/47** on the final code. **Task 92 DONE sent (20:35)** → waiting for COMMITTED and the call on DropRemoved (at 93 or later).
**Task 92 COMMITTED `07a8c64`** (X1–X4, R1–R4 accepted; the X4 correction is noted and off the board).
**93 calls from the orchestrator:**
- **DropRemoved at 93.** Removal becomes a reliable event and the absence rule goes: since 92's caps, absence means either "gone" or "not in this snapshot".
  - Both the grab and the despawn raise it, so grabbed drops still disappear promptly.
  - Red-first test: a capped-out drop survives on the guest; a grabbed one goes.
- **Dummy stage in EntityRef** (planning decision 8).
- Task 103 (drop-in baseline) and Task 107 (Jump in a skipped frame) are on the board for Netcode.
**Task 93 started (20:40):** premise check running.
**93 answer (A), from the orchestrator:**
- Pull 95's PlaybackTransport forward into 93 **verbatim**. **→ 95 Step 2 is "already present".**
- Guest-side DropRemoved test, red-first against the absence rule: a hand-built recording plays into a real guest scene; a capped-out drop survives, a grabbed one goes.
- Move whatever of 93 Step 11's live check the playback can honestly prove (the picture follows recorded snapshots; the dummy ref carries its stage). Leave only the eye checks (smoothness, looks) for Michael at 95. The DONE lists what moved and what stayed.
- Host removal paths for PickupRemoved: grab (SimulationDriver :801), wipe clear (:1172–1181), StepPickups null sweep (:1104).

**93 premise check.** Found:
- The NetGuest replacement drops 89's RestoreCouch.
- Leave/Close never clear `_held`/`_holding`.
- **The plan's own RenderClock "ahead" test fails against the plan's clock.** It moves the newest snapshot back 100→90, and the never-past-newest rule wins (stride −4). The clock is right; the test changes to a newest that lags (96).
- On the guest, StageRunner doesn't run at 93, so ReplicaDummy is always null. Guest-side dummy resolution is only provable once 94 streams stages; at 93 the encoding is proven in EditMode.
- Cosmetic: the guest's drop bounce starts from RestHeight+0.2.
- ApplyReplicaPlayerSide skips ScreenChanged (Plan 2's guest screens).
- The plan adds no PlayMode tests. Step 11's eval runs in the Player 2 editor, which is impossible.

**Extra spec** `<scratchpad>/tasks/task93_extra.md`:
- X1: keep RestoreCouch.
- X2: Close clears the held messages.
- X3: the clock test fix.
- X4: `EntityRef.Dummy(stage, prop)` with DummyStage/DummyProp; NetHost.RefOf becomes an instance method; NetGuest.Resolve.
- X5: DropRemoved.
  - Core kind 3 + codec.
  - Driver `PickupRemoved` on grab, sweep and wipe; NetHost queues it.
  - Guest: the absence rule goes; RaiseDue removes.
  - Host tests: grab, sweep, and a capped drop never announced.
- X6: PlaybackTransport (95 Step 2 verbatim) + GuestReplicaSmokeTests (hand-built recording). Three tests: kept vs removed drop (red-first against the absence rule); the picture follows the snapshots; hits at the render frame.

Stages:
- S1: tests (compile red).
- S2: Core (the plan's clock test fails as traced).
- S3: the plan's guest code + X1/X2/X4 + tests (red: kept drop, grab, sweep).
- S4: X5 wiring → green.

**95 Step 2 (PlaybackTransport) is "already present" after 93.**

**93 progress (21:00):**
- **S1** red (compile).
- **S2** EditMode 783/784: only the plan's "ahead" clock test (−4.0), as traced.
- **S3** script-verified. My spec used `Does.Not.Contain(int)`, which NUnit only takes as a string, so I switched to `Has.No.Member`. EditMode 784/784.
- **Reds as predicted:**
  - Guest: the kept drop is deleted by the absence rule.
  - **Guest picture and hit tests pass on the plan's code**: the first automated proof of a real guest scene.
  - Host: grab and sweep have no DropRemoved; the capped-drop guard passes.
- **S4** (X5 wiring) dispatched.
- **S4 done:** script-verified (ReplicaWorld = plan + X5c exactly; the three PickupRemoved raise sites are correct). GuestReplica 3/3, OnlineHost 15/15.
- **Mutation:** a guest ignoring DropRemoved → "A drop the host said had gone is still drawn".
- **EditMode 784/784; full PlayMode 53/53.** Review running.

**Review "Yes with fixes" (21:15), all Minor. Applied:**
- **#1.** A teleport slid for one drawn step: ApplyReplica set previous = old spot. Now `teleported ? new : old` in all 3 actors, using the new `NetProtocol.ReplicaTeleportDistance` = 3 (Blend uses it too).
  - Red-first test `A_teleport_is_drawn_as_one_never_as_a_slide`, sampled via guest `Stepped`: red "sliding 10.20", then green.
- **#6.** A failed replica enemy spawn warns once per id.
- **#7.** New wipe test `A_wipe_announces_every_drop_it_clears_as_gone` (DebugDownPlayers + 140 steps). Mutation: removing the wipe raise fails it.
- **#8.** Picture test: 0.1/0.05 per step, tolerance 0.05, and it asserts newest == Start+Length. Mutation: no interpolation → "0.09 from the snapshots".
- **#9.** The hit must be raised before HitAt+2.
- **#10.** Launch and drops at Start−120 (LoadMargin), so the load never eats the recording and the drops still arrive held.
- **#11.** The ahead test uses a stalled newest (delay 20, newest stays 100) to reach the 0.75 clamp without going backwards.
- **EditMode 784/784; full PlayMode 55/55** on the final code. **Task 93 DONE sent (21:35)**, including Step 11 split into moved-to-harness vs. Michael's-eyes (a checklist for 95's pass) → waiting for COMMITTED.
**Task 93 COMMITTED `c8744bc`** (X1–X6 and R1–R11 accepted). The eyes-only checklist is Stage B in `docs/team/m8-plan1-pass.md` (theirs).
**Orchestrator's calls:**
- **95 (the tidy task):** remove `DropIds` from snapshots, with a NetProtocol.Version bump (Task 103's baseline goes through DropSpawned). If that makes Capture's drop cap and the NearestFirst sort (CaptureDrops, `_drops`, DistanceToNearestPlayer) dead code, remove those too, along with their test (the drop-cap test) and the host test that names DropIds. Also at 95: M6 (NetDevOverlay caches the session) + M8 (LocalLagNames read-only), and M2 (guest menu → neutral + held-across rule).
- **94:** fix the handover dummy stage (store the stage on the dummy, or deactivate before Destroy, whichever reads cleaner), plus a guest-side dummy-ref check once stages stream.
- The 96 / Plan 2 / M11 items are on the board.
**Task 94 started (21:40):** premise check first.

**94 premise check.** Found:
- The plan's Step 4(a) redeclares `session` (CS0136).
- Stale docs: `_replica`, the NetHost summary.
- Nothing releases the stream when the launch hold clears (88 item 6).
- HandOver is applied on arrival, ~6 steps before the picture reaches it.
- The handover dummy-stage mislabel is live once the guest streams stages.
- No guest-scene test.
- The plan's "all nine" count is off again: EditMode 785, PlayMode 57, before my additions.

**Extra spec** `<scratchpad>/tasks/task94_extra.md`:
- Y1: rename the local to `launched`; fix the two docs.
- Y2: `TrainingDummy.StageIndex` + `SetPlace(stage, prop)`, set by LoadedStage.SpawnProps; `CaptureReplica()`; NetHost's Capture/RefOf read the dummy's own stage. Plus a host test.
- Y3: `_remote.Stream.Release()` when the hold clears. Test: after the hold, `Buffered <= InputBufferMax`.
- Y4: NetGuest queues HandOver (stage, NewestFrame at arrival) and applies it when render ≥ that.
- Y5: GuestStageSmokeTests (two-part recording; the second part is written after the guest loads stage 0, naming the real dummy prop and exit X). Tests: streams + hand-over timing + FixtureStage1 unloaded; the dummy moved by its (stage, prop) snapshot, a decoy of the same prop in stage 1 ignored, and only the stage-0 hit raised.

Stages:
- S1: codec test (red).
- S2: codec.
- S3: plan Steps 3–8 + Y1 + Y3's test lines + Y5's tests (red: Buffered; hand-over timing).
- S4: Y2 + Y3's fix + Y4.

**94 progress (21:55):**
- **S1** compile red → **S2** StageCodec 1/1.
- **S3** script-verified; EditMode 785/785. Reds as predicted:
  - Guest hand-over at render 1153.5 (< 1160).
  - Hold Buffered 31 (> 6).
  - The guest dummy test passes: it streams stage 0 and resolves (stage, prop), and the decoy is ignored.
- **Found a race in the plan's airlock test:** it scanned HeadlessGuest.Received for HandOver in the same frame the host handed over, before the guest's Update read its inbox. I added `Steps(2)` before the scan → it passes (report as a deviation).
- **S4** dispatched.
- **S4 done**, script-verified. GuestStage 2/2, LaunchHold 1/1, OnlineHost 18/18.
- **Mutation:** SetPlace not storing the stage → the host dummy test fails ("expected 0, was −1").
- **EditMode 785/785; full PlayMode 60/60** (the M7 airlock tests are unchanged offline). Review running.

**94 review "Yes with fixes" — applied red-first (22:25):**
- **1 (Important):** a LoadStage inside the ~6-step wait wiped the pending hand-over → guest stranded. NetGuest applies a pending hand-over before a non-launch load, drops it on a launch. Test `A_stage_load_hard_on_a_hand_over_does_not_strand_it` (red "expected 1, was 0").
- **3:** HandOver carries the host's step (`WriteHandOver(w, stage, hostFrame)` / `ReadHandOver`; host sends `_driver.Frame - 1` — raised inside the step, clock already past). Guest test now loses the two snapshots round the hand-over (red: render 1157 < 1160).
- **2:** the hold samples commands + raises MenuStepped, so the host's menus stay live (red: 0 menu steps).
- **4 (half):** `_guestReady.Remove(stage)` on a non-launch re-request. **6:** RefreshBounds skips a Complete stage. Neither has a test (no fixture path re-requests mid-run; one-condition guard) — said so in the DONE.
- **7–9:** airlock test waits for FixtureStage2 + checks the stage-1 LoadStage (not launch, FirstArenaMinX = exit X); guest test Assumes set-up beat the second half; HeadlessGuest keeps whole LoadStage messages.
- **Proposed for the board:** 4's generation half (stale BeginLoad completion) → Plan 2; 5 (mid-match rejoin deadlocks the airlock) → Plan 2 + Task 96 step 7 note (relaunch, don't re-host in place); 10 accepted.
- **Gates:** EditMode 785/785; full PlayMode **61/61**. Line endings held. **Task 94 DONE sent (22:30).**
**Task 94 COMMITTED `3d567b1`** (Y1–Y5 + fixes 1–9 accepted; the two Plan 2 items are on the board; the 96 step 7 note goes in 96's checklist; (a)–(c) join Stage B in `m8-plan1-pass.md`).
**Task 95 started (22:40).** Scope = plan Steps 1–5 (record/replay + whole chapter; Step 2 already present) **plus** the board's carried items: DropIds out + Version bump (+ dead cap/NearestFirst and their tests); M2 (guest screen open → neutral; held-across after close), red-first; the two 89 tests (a leaving guest writes no save; the couch comes back); M6 (dev panel caches the session); M8 (LocalLagNames read-only). **Tell the orchestrator before any two-editor run**; the DONE says what's left for Michael's pass. Premise checks running.
**95 premise checks (22:55):** plan holds — PlaybackTransport identical (skip Step 2); vetted Stepped list = exactly the guest's subscribers; snapshot HostFrame = Stepped's frame; whole chapter needs no kills (spawns off). Risks: Record() has spawns on → a respawn teleport breaks the 0.3 tolerance (Z1: skip frames near a truth jump); D57's rule is about scene changes (the menu extension is the orchestrator's). Extra spec `<scratchpad>/tasks/task95_extra.md`: Z1 teleport skip; Z2 M2 = Core `MenuGate` (neutral while `MenuPauseHeld`; held-across after) + 5 EditMode tests + a PlayMode wire check (PlaybackTransport keeps `Sent`); Z3 the two 89 tests (mutation-proved); Z4 DropIds out, Version 2, cap/sort + test edits; Z5 M6/M8. Stages S1–S4.
**95 S1 (23:10):** Steps 1, 3+Z1, 4 script-verified. Replay 1/1 — worst player 0.023 (tol 0.3), enemy 0.007 (0.5), 2377 frames compared, 0 jumps, 315 messages; whole chapter 1/1. S2 dispatched.
**95 S2–S3 (23:15):**
- M2 test's boundaries rewritten per step (Stepped recorder: `openAfter[f-1]` = menu state at f's send), since the editor can run 2 steps per render frame.
- Reds (stub): MenuGateTests 3 fail / 2 pass as predicted; PlayMode "Frame 119: the guest's own menu was open and a held button reached the host… Jump, Confirm".
- S3 → MenuGateTests 5/5; M2 PlayMode green.
- Deviation: the Frontend roster has one entry, so the couch is a throwaway `CharacterDefinition`.
- **Mutations** (restored, `git status` clean on all three):
  - SaveService's IsReplica guard gone → "wrote the replica's empty stash… But was: guest-replica".
  - RestoreCouch no-op → "lost its couch".
  - ReplicaWorld skips ApplyPlayers → replay "A replica player was 6.71 from the truth".
- S4 dispatched (+ ReplicaWorld's stale drop comment).
**95 S4 (23:25):** DropIds out (Snapshots, codec, NetHost's `_drops`/CaptureDrops/NearestFirst/DistanceToNearestPlayer — 43 lines), Version 2; `Past_the_snapshot_bound…` deleted, its keeps-sending check merged into `Hundreds_of_drops_keep_the_host_sending_and_none_is_announced_gone`; `A_drop_reaches_the_guest_with_its_item`; `A_drop_stays_until_the_host_says_it_is_gone`; stale drop comments reworded (ReplicaWorld, DropRecord). M6 overlay caches via FindAnyObjectByType; M8 IReadOnlyList. `DropIds` etc. → 0 hits. Gates: EditMode 790/790, PlayMode 65/65.
**95 review "Yes with fixes" (23:30), applied:**
- 1 (Important): replay could pass on a stalled render clock → asserts it drew the end + ≥ RecordSteps/4 distinct steps. **Mutation:** NetGuest render clock capped at host step 300 → "The replica never drew the end of the recording…" (restored; NetGuest diff = the 2 wiring lines).
- 2: `enemiesCompared > 0`, 2 players. 3: jump threshold = the tolerances (a 0.6–3 u respawn would have flaked). 4: Stepped check repeated after the loop.
- 5: SimulationDriver.PickupRemoved doc reworded. 8: couch = `Instantiate(Roster[0])`. 9: guest seat from `NetSession.GuestPlayerId`.
- Nit: MenuGate re-normalised the stick → explicit edges; red-first `With_no_menu_the_stick_goes_out_exactly_as_it_came` (red: "(0.80, 0.60) vs (0.80, 0.60)").
- **To the board:** 6 — D60 makes HoldMenuPause a no-op online → keep a menu-open count apart from the world pause (the M2 test will catch it); 7 — pre-existing: the host's results screen waits on a remote P2's frozen held buttons (only the pointer leaves).
- **Final gates:** EditMode **791/791**, PlayMode **65/65** (61 + 5 new − 1 deleted). Line endings held; no InitTestScene. **Task 95 DONE sent (23:45)** — with HANDOFF-M8 :104/:105/:133 text, a D57 amendment offer, and Stage A check 9 for `m8-plan1-pass.md`.

**Carried forward:**
- **#2 (96):** the teleport threshold is fixed, so under loss a fast move over a wider pair snaps. Scale it by (to−from)/SnapshotEverySteps.
- **#3 (96):** a host pause/menu stops snapshots, the guest's clock climbs to newest, and the jitter cushion is gone for ~0.4 s after resume; after a 7–30-step gap it catches up at 1.25×. Hold at newest−delay while newest isn't advancing.
- ~~**#4 (Plan 2):** DropIds is unread since X5…~~ — done in 95 (Version 2).
- ~~**#5 (94):** snapshot dummies take `_runner.StageIndex`…~~ — done in 94 (Y2: the dummy stores its stage).
- **Plan 2:** ApplyReplicaPlayerSide skips ScreenChanged.
- **Cosmetic, for Michael's eye:** the guest's drop bounce starts from RestHeight.
- **M11 (Endless):** the enemy absence rule would bite past 256 enemies.

**Carried forward:**
- **93:** a drop cut by the cap is deleted on the guest by ApplyDrops' absence rule and can't come back (no item left) → add a reliable `DropRemoved` event rather than inferring removal. Plus the dummy stage in EntityRef.
- **Plan 2 Task 103:** the drop-in baseline must send a DropSpawned for every drop still on the ground before the first snapshot.
- **Task 107 (Plan 3):** a press landing in a skipped frame is registered by the host at N+1 while the guest's log has it at the skipped frame; if the feel pass shows it, snapshots carry the host's held baseline.

**Carried forward:**
- **92:** SnapshotCodec throws on >256 inside the host's step; cap each list at the bound in Capture. DropIds can exceed 256 (drops outlive stages).
- **93:** `EntityRef.Dummy(prop)` drops the stage, so dummy ids collide across stages; carry the stage (pack `stage << 16 | prop`).
- **96:** the paper case is about 3.5 KB per snapshot (about 105 KB/s), not 2.5 KB.

**Pre-M8 fixes — started (11:00, 2026-09-25).** G14 committed (`5f3799a`), every shared-doc change
applied; **Groundwork built**. Plan: `docs/superpowers/plans/2026-09-24-pre-m8-fixes.md`, F1–F3,
then F5 (grid scrolling; do not clamp). One `DONE` per task. **QUIET ON may come any time** for
Michael's pass → reach a clean point (compiles, out of play mode, no half-written script under
Assets/, finished work sent as `DONE`) and leave Unity alone until QUIET OFF — keep F-tasks small
enough to stop between. Checklist item 12 (partner's sale slides an item under the cursor) is
Michael's call; the orchestrator's recommendation (cursor follows its item + X ignores presses
briefly after a partner-caused change) would ride F5 — **do not build until he says so**.
Baseline: EditMode 680, PlayMode 28 (G14 gates; only docs changed since). Plan split into
`<scratchpad>/tasks/f_preamble.md`, `taskF1.md`, `taskF2.md`, `taskF3.md`; briefing
`f_context.md` (Groundwork's rules + "keep each file's line endings"). F1's quoted code verified
against the tree (ResolveDeaths, ResetBrood, Unload — `_brood`/`_props` are `List<GameObject>`).
**F1 phase 1 dispatched (11:10):** the tripwire `SameStepRemovalSmokeTests` (3 tests; expect all 3
red with a "still a target" violation — if one passes, stop and report: premise wrong).
**F1 STOPPED (11:40): premise wrong on Unity 6000.5.8f1.** Tripwire (verbatim, byte-checked) is
3/3 GREEN on today's code; harness reaches 5 steps/frame (80/80 frames). `Object.Destroy(go)` runs
OnDisable at once here: live, a destroyed dummy left TargetRegistry in the same eval
(isActiveAndEnabled false, still non-null until frame end); the reset step's own Stepped already
showed 0 of the old brood. **Real remaining bug (plan Step 4):** ResolveDeaths walks
`Targets.Ordered` (the registry's own List) and Destroy removes each corpse mid-walk → the next
enemy is skipped that step. Live: Grunt 001/002/003 killed in one step (ApplyStatusDamage via
reflection) → deaths resolved 001+003 in one step, 002 the next. QUESTION sent (A/B/C).
Tripwire file uncommitted under Assets/ (compiles, passes). Implementer agent paused at phase 1.
**Trick:** `System.AppDomain.CurrentDomain.SetData/GetData` carries handlers/lists between evals.
**F1 revised brief:** `<scratchpad>/tasks/taskF1_revised.md` (phase 1b = reworded class doc + new
test `Every_corpse_whose_beat_ends_in_a_step_is_settled_in_that_step_in_order` + `Living()`;
phase 2 = `_dying` + ResolveDeaths collect-then-settle with `Destroy` kept). F1 implementer on
phase 1b. **F2:** phase 1a done — `SettingsMenuReleaseAcceptanceTests` byte-identical to the plan;
recompile deferred until F1's phase 1b lands (never compile a half-written file). F2 notes:
Repaint's `bool autoEquip/autoSell` originals (l.367–368) must go; release proof = compile player
scripts in release (`PlayerBuildInterface.CompilePlayerScripts`, no DEVELOPMENT_BUILD) instead of a
full build.
**Reds confirmed (12:00):** F2 acceptance "SettingsMenu.cs:191 mentions GrantTestLoot( outside…";
F1 fixture 3 guards green + new test red "settled across several steps … < 75, 75, 76 >".
F1 phase 2 and F2 phase 1b+2 dispatched in parallel (disjoint files); recompile only after both
report.
**Code in (12:20):** F1 = `_dying` + collect-then-settle, `Destroy` kept (diff checked). F2 =
SettingsRows.cs + SettingsRowsTests.cs byte-identical to the plan; SettingsMenu diff checked (bools
once, Groundwork's prompt row untouched). Recompiled clean. F1 fixture 4/4; F2 tests 6/6 (the
"Settings" name filter also caught 2 unrelated tests). EditMode 686/686 (680 + 6). PlayMode full
running (expect 28 + 4 = 32). Then: F2 live check (Step 6) + release compile proof (Step 7 via
CompilePlayerScripts), reviews, two DONEs.
**F2 DONE sent (12:35):** PlayMode 32/32; live walk equip → sell → return → grant → overlay → wrap;
release compile (StandaloneWindows64, options None) — Cecil read of the release UI.dll shows no
GrantTestLoot/DebugGrantQuality/_overlay on SettingsMenu; review Yes. (Trap: `eval` has a 5 s
main-thread limit — long work still finishes; check its output afterwards. Cecil is loaded twice —
reach Mono.Cecil by reflection.) **F1:** review pending, then its DONE (with builder.md).
**F2 COMMITTED `724d44e`** (A–C accepted). **F3 waits for F1's commit** — it edits
SimulationDriver.cs too. F3 prep: quoted code verified (seeds l.40/43/47, OnEnable's three
`new DeterministicRandom((uint)_…Seed)` l.586–588 after `_clock = …`; GameSession `LoadOutcome`
l.54, no `using System;` yet; SessionBinder Awake guard l.42–45, `[DefaultExecutionOrder(-100)]`,
`_driver` serialized; FrontendFlow `LaunchNow` l.272, LoadScene l.286).
**F1 done (12:50):** review Ready: Yes; applied its low finding (the new test's corpse match skips
already-settled corpses — Destroy leaves them non-null to frame end). Fixture 4/4 after.
`DONE` sent with builder.md. **Next: F3 on `COMMITTED`** (brief: `taskF3.md`; its quotes verified).
**F1 COMMITTED `15778dd` (13:00)** — A–C accepted; review findings → board watch items.
**F3 started (13:00):** phase 1 = RunSeedsTests + RunSeedsSmokeTests (red = compile errors:
RunSeeds / SimulationDriver.Seeds / GameSession.Seeds missing). Expect EditMode 686 + 3 = 689,
PlayMode 32 + 2 = 34.
**F3 progress (13:10):** both test files byte-identical to the plan; red = compile errors
("RunSeeds does not exist") — **the editor is NOT at a clean point until phase 2 lands** (if QUIET
ON arrives now: finish phase 2 or remove nothing — say so to the orchestrator). Front-door path
checked by the implementer: solo Confirm×2 reaches chapters; LaunchNow still fires with devices
disabled (CommandSampler returns Idle); RejoinTheCouch lands on chapters. Phase 2 dispatched.
**F3 code in (13:40):** RunSeeds.cs byte-identical; diff matches Steps 4–5 (DeterministicRandom is
already in Core.Loot; SimulationDriver already had `using BattleBomb.Core.Loot;`). Recompiled
clean. RunSeedsTests 3/3, RunSeedsSmokeTests 2/2, EditMode 689/689. Full PlayMode running (expect
34); review running. Editor left on an untitled empty scene by a test run — reopen Gameplay after.
**F3 done (13:55):** PlayMode 34/34. Review Ready: Yes; applied its low finding as comments only
(Seeds/_runSeeds are lost on a mid-play domain reload → the run rolls the constants, editor only;
fixed GameSession's stale "Alone among the fields" wording on Characters). Recompiled clean.
`DONE` sent. **Next: F5** (grid scrolling for >40 stacks; do not clamp; say if bigger than one
task) — needs a plan: no plan file exists yet, ask the orchestrator who writes it.
**F3 COMMITTED `5abd671`.** **F5: I write the plan** (orchestrator, 14:00) —
`docs/superpowers/plans/2026-09-25-f5-chest-grid-scrolling.md` (my lane for this one file; send as
QUESTION with the path, not DONE; build only after approval). Written (14:30): two tasks — F5.1
model (`ChestLayout.Rows`, `ChestNavigation.TopRow/KeepCursorInView/IsCursorDrawn`, Move→Step
wrapper; 5 EditMode tests → 694), F5.2 drawing (draw from TopRow, GridAnchor on the drawn cell,
scroll bar, X/Y refuse an undrawn cursor; 1 PlayMode case → 35; live check couch/solo/shop).
Not done: wheel/touch (M13 pointer). Item 12 placed in OnBagChanged, ~1/3 of F5. After F5: M8
Plan 1 (Tasks 86–96), Netcode reopening as reference.
**F5 plan APPROVED + committed `ded6e1e` (14:40).** Scroll bar yes; no guard on A (if the live
check finds the menu opening off its item, guard A too and say so). Build F5.1 then F5.2, one
DONE each. Task files `<scratchpad>/tasks/taskF5_1.md`, `taskF5_2.md`. **F5.1 started.**
F5.1 phase 1 verbatim; red = compile errors (no `rows`, TopRow, KeepCursorInView, IsCursorDrawn) —
**editor not at a clean point until phase 2 lands**. Phase 2 dispatched (14:50).
**F5.1 code in (15:00):** diff = plan verbatim. Recompiled clean (clean point again).
ChestNavigationTests 34/34; EditMode 694/694. Review running; then DONE, then F5.2.
**F5.1 DONE sent (15:10)** — review Ready: Yes. **F5.2 phase 1 dispatched** (the 45-stack PlayMode
case + helpers in LootLoopSmokeTests; expect red "Expected < "Cell 4x0" > But was <empty>").
**F5.1 COMMITTED `2610ef0`.** Orchestrator: F5.2's live check must include one move that skips
`Move` — a combine's reroll past 40 (RecollectOnto → SelectCell) or a tab switch back to the sack —
to confirm Refresh's KeepCursorInView catches it.
**F5.2 red confirmed (15:25):** test + helpers verbatim; the new case fails "…0 elements… Missing:
< "Cell 4x0" >". Phase 2 dispatched.
**F5.2 code in + live check done (16:15):** diff = plan verbatim; LootLoopSmokeTests 15/15;
EditMode 694/694. Live (probe `<scratchpad>/f5_probe.cs`): couch 45 → TopRow 1 at row 5, ring
Cell 4x0, thumb 71/356 of 427, menu y −435 = under Cell 4x0; couch 200 → TopRow 20, ring Cell
4x7, thumb flush at the bottom, menu under Cell 4x7; **skip-Move path**: RB→Hero→RB→Sack (SwitchTab
resets cursor 0 while TopRow 20) → the repaint pulls TopRow to 0, ring Cell 0x0; solo 200 → TopRow
1 at row 5; **shop Sell mode** 200 → TopRow 1, bar clear of the junk bar; **X guard**: cursor 199
before a repaint (TopRow 1) → X sold nothing; after the repaint (TopRow 20) → X sold exactly it.
A needs no guard (Confirm repaints → scrolls to the cursor before anchoring). Captures taken.
Trap: CloseScreen + OpenScreen in one eval leaves the old screen alive to frame end — find the new
one in a later eval. Full PlayMode next (expect 35), then review, DONE.
**Gates + review (16:45):** PlayMode 35/35. Review "Yes with fixes": the menu check compared only y,
and the old bug (cell 39 = Cell 4x7) is on the same row → added an x assertion (deviation — the
plan's test was verbatim). Mutation-proved: old GridAnchor → "menu opened in another column,
expected 69.1 but was 594.2"; fix restored (production diff byte-identical to the reviewed one).
LootLoopSmokeTests 15/15 after. **F5.2 DONE sent (16:55).** Note for item 12 (from the review): "identical values stack" holds
only for potions — gear never stacks; Equals still finds the right stack via the affix array ref.
Board candidate from F1's review: `TargetRegistry.Ordered` hands out its live list — any future
mid-walk despawn (self-destructing enemy, a reaction that despawns what it kills) brings the skip
back in StepEnemies/StepStatuses.

**Groundwork Task 14 — started (10:30, 2026-09-25).** G13b committed (`527df2b`), changes 1–5
accepted; close ✕ on the couch Hero tab → M9 backlog; ultrawide → Later. Task 14 is text for the
orchestrator (D57 corrections, GAME_DESIGN §3.1, CLAUDE.md rule 3 + ARCHITECTURE, ROADMAP §4/§9),
final gates (EditMode 680, PlayMode 28), and Michael's checklist — the plan's 10 items plus: X
sells the whole stack; partner's sale can slide an item under the cursor; no menu left open after
combine-all; held stick through the opening X; results ¾ s dwell; Start only on the title; join
line says only A with P1 on the keyboard; couch Hero-tab strip shows the cursor; bottom-row item's
menu shows Sell/Lock; A on a worn piece opens its menu on the couch Hero tab; pad reconnect keeps
the seat.

**G14 `DONE` sent (10:55)** — final gates EditMode 680/680, PlayMode 28/28, no InitTestScene,
git clean but this file. Waiting for `COMMITTED`; Michael's pass is the orchestrator's to schedule
(quiet on). Next after Groundwork: pre-M8 fixes F1–F3 (`docs/superpowers/plans/2026-09-24-pre-m8-fixes.md`),
then F5 (grid scrolling — do not clamp; say if bigger than one task), then M8 Plan 1.
**G14 handover text (drafted 10:45 — sent in the DONE):**
- *D57 corrections* (checked against the code): (1) "Start still leaves any screen outright" →
  any in-game screen (chest, shop, settings); the results screen is left only with A (any player)
  or the pointer's button, once every hand is off and it has been up ¾ s; Start and Esc do nothing
  there (`ResultsScreen.Tick`). (2) "X sells instantly" → the whole stack under the cursor.
  (3) Prompts: before a player's first press they guess the most recently used device; the
  character-select join line names only the devices a newcomer can join on. "X does nothing at the
  shop rack" verified (Buy focuses `Stock`; `RunOption` acts only on Grid).
- *GAME_DESIGN §3.1*: the plan's paragraph, after l.151 ("…out by construction (D17).").
- *CLAUDE.md* l.56–57 rule 3: "only `InputSystemCommandSource`, with the `SeatInput` it owns,
  touches a device". *ARCHITECTURE*: no occurrence (grep) → no change; optional §4 bullet offered.
- *ROADMAP*: §4 heading "— built (2026-09-25, 56e4be5..<G14>); Michael's pass pending" (→
  complete with his verdict); §9 P2 row paid in G5 `3e6b3bb`, overlap row paid in G13 `7c3014f`;
  optional: §6 menu-map row → done (D57); §10 items 1–2 done; §4 table's "Buy at the rack" is
  superseded by D57.

**Groundwork G13b — started (09:15, 2026-09-25).** G13 committed (`7c3014f`), deviations A–B
accepted. Orchestrator's task (no plan text — I design it): (1) the SACK/HERO strip is built
outside the sack panel so Tabs focus shows on the Hero tab (couch); (2) the item popover clears the
compare panel — rows 2 and 3 must show Sell and Lock in solo and couch (SetAsLastSibling or flip
above the cell, whichever the code favours). Same gates; `DONE` as G13b. Finding 3 (>40 stacks) =
**F5** on the backlog after Groundwork — grid scrolling; do NOT clamp the cursor as a stopgap; say if
F5 is bigger than a normal task. Then Task 14.
**G13b progress (09:45):** code in, one file (`ChestScreen.Visuals.cs`): `gridArea.SetAsLastSibling()`
after compare/junk; split hero panel inside a "Body" rect inset 42 from the top; SACK/HERO tabs on
a root "TabStrip" (same insets as the sack pad), built after the hero, before the prompt row;
`SetTab(tab, on, cursor)` — Bone when `Focus == Tabs` (the chips' idiom). Live (scratchpad
`popover_row2.cs`/`popover_row3.cs`): couch + solo, rows 2 and 3, Sell/Lock drawn over by nothing;
moving CompareArea last reproduced the bug in the same check. Couch Hero tab: strip visible, HERO
Bone, hero title 12 units under the strip. Captures taken. EditMode 680/680. PlayMode running;
combined spec+quality review running.
**Review (10:05) "Yes with fixes":** finding 1 (regression) — split hero doll is 42 shorter, so a
bottom-row worn piece's 5-row upgrade list slid under the opaque Stats panel → `doll.SetAsLastSibling()`
at the end of the HeroPanel ctor. **Found while verifying (pre-existing, fixed, flag as deviation):**
split on the Hero tab the worn popover NEVER showed — `RefreshWornPopover` is reached only via
RefreshSack, which Refresh skips there; A on worn gear opened an invisible list and Upgrade spent
coin on an invisible row. Fix: `if (!sack) RefreshWornPopover();` in Refresh's hero branch. Live:
menu [Upgrade][Take off][Lock] shows; Mythical Steel Boots (4 affixes) upgrade list 5 rows, none
drawn over; Stats-last mutation reproduces the overlap. EditMode 680/680; PlayMode + re-review
running. Reviewer also noted (pre-existing, board): split Hero tab hides the close ✕ with the
sack half — no visible pointer/touch way out there.
**Re-review 1 (10:15):** my new call showed a stale worn menu on Stats/Tabs (`OnWorn` stays true) →
`RefreshWornPopover` now hides unless Focus is Menu or Upgrade (solo unchanged: its only other
state there is Loadout). Live walk: Loadout hidden → A Menu SHOWN → B hidden → Stats hidden → Tabs
hidden → Upgrade SHOWN, 5 rows clear. **Re-review 2: Approved.** EditMode 680/680, PlayMode
28/28 on the final code. `DONE` sent — waiting for `COMMITTED` before Task 14.
**Task 14 prep (checked 09:10):** D57 "X does nothing at the shop rack" holds — Buy mode focuses
`ChestFocus.Stock` and `RunOption` returns unless Focus == Grid. Still to check: "Start leaves any
screen outright" vs the results screen (only Confirm leaves it; Start/Esc do nothing there) and the
front door (Start = title only — already amended); results bullet should gain the ¾ s dwell.

**Groundwork Task 13 — started (08:40, 2026-09-25).** G12 committed (`ad189cb`), deviations A–G
accepted. Brief: `task13.md` + `task13_extra.md` (solo filter-row guard + test). Phase 1 = the solo
test (red); phase 2 = plan Steps 1–2 + the guard. Then: recompile, EditMode 680 (async/assembly),
Step 3 measurement in play mode (Gameplay alone, two players, P1 placed at the chest via
`CharacterActor.PlaceAt` by reflection before opening), capture, PlayMode 28 for safety, reviews, DONE.
**Progress (08:50):** test red first ("Expected: Filters But was: Tabs"); code in (plan Steps 1–2 +
guard, verbatim; files CRLF on checkout, LF in git). EditMode 680/680. Step 3 live (Gameplay alone,
2 players, ScreenSpaceCamera canvas): chip bottom → first cell top = **32.0 canvas units** (clear
True; was −10); cell top flush with GridArea top. Couch cells now 79 units (were 87 — grid is
height-bound, fixed 5 rows); solo/shop keep 128 (HasTabs = split && !shop). Capture taken. PlayMode
running async; spec + quality reviews running.
**Done (09:05):** PlayMode 28/28. Spec ✅. Quality "Ready: Yes"; applied its finding 1 (rack
`offsetMax` = `GridTop - FilterTop`, same 62 at a shop; the dead `20f` branch would have gone stale).
EditMode 680/680 after. Pre-existing findings 2–4 (popover under compare panel; couch Tabs focus
invisible on the Hero tab; >40 stacks walk into undrawn cells) → orchestrator for the board.
`DONE` sent — waiting for `COMMITTED` before Task 14.

**Task 12 gates done (08:25, 2026-09-25):** bridge back. **Dirty-scene cause:** the only undo
record was my own font assignment ("Modified 3 properties in Frontend"); re-saving produced a
byte-identical file (sha1 cccd6cdf…), so the dirty flag carried no change — most likely the
property-edit undo record is flushed after `SaveScene` inside the same eval and re-marks the scene.
Practice from now: save in a **separate** eval call, and check `isDirty` before any sync run.
Fonts test 1/1; EditMode 679/679 (assembly filter, async); PlayMode 28/28 (async). No
InitTestScene leftovers. Step 8 captures (source: screen): title row "WASD Move · Enter Choose";
character select "P1 (Enter: ready) / P2 press A to join" + "WASD Pick · Enter Ready · Esc Back".
Live font proof: in a fresh play domain UiBuild.Display/Ui/Mono = PassionOne-Bold / Archivo /
SpaceMono, badge keys in PassionOne-Bold. Re-review: approved. **`DONE` sent — waiting for
`COMMITTED` before Task 13.**

**Task 12 (00:05, 2026-09-25):** phase 2 code verified line by line against task12.md +
task12_extra.md (only deviation: the plan's duplicate `actors` declaration in
`ResultsScreen.Repaint` dropped — the existing one at l.255 is the same `_driver.Characters.Ordered`).
Recompiled clean. **Fonts assigned in `Frontend.unity`** via eval + SerializedObject + SaveScene —
on disk exactly 3 lines added (the three GUIDs, fileID 12800000). Step 6 greps: grep 1 none; grep 2
only the `ChestScreen.cs:193` comment (accepted). **Bridge wedged:** the first `run_tests` (fonts
test) hit a "Scene(s) Have Been Modified — Frontend" save prompt (Frontend went dirty again after
the save — cause unknown, investigate with `scene.isDirty` once back). I pressed Cancel (did not
save unseen changes). **Bridge bug:** a sync `run_tests` that times out calls
`InvalidatePreviousRun` but never completes its awaited task, so `/api/exec`'s one-slot gate
(`BasePipelineServer.m_ExecGate`) is never released — every later command times out, even
`console`. Unity itself is responsive; `/api/status` answers 401 fast; `/api/progress` =
`{"active":true}`. Fix = Window → Pipeline → Stop Server + Start Server (new server object, new gate)
or any domain reload. **Trap: never start a sync `run_tests` with a dirty scene** — check
`EditorSceneManager` dirty state first. New scratchpad tools: `unity_dialog_text.ps1` (reads a
dialog's body + buttons), `unity_dialog_click.ps1 -Title … -Button …`.
Still to do: the three new tests green, EditMode 679, PlayMode 28, Step 8 capture, reviews, DONE.
**Reviews (00:20):** spec ✅ compliant. Quality "Yes with fixes": (1) Important — the join line said
"A or Enter" even with P1 on the keyboard (Enter is P1's → readies P1); **fixed**: Enter named only
when `FamilyOf(0) != Keyboard`. (2) Minor — `FamilyOf` null-guards `_input` (**fixed**). (3) Minor —
the fonts test doesn't prove `UseFonts` runs: prove it live in Step 8 instead (play mode reloads the
domain, so only FrontendFlow can have set `UiBuild.Display`; read a badge "Key" Text's font = Passion
One). (4) Minor — loot card names only the first player's button when both stand at a drop: not
fixed, report as a known limit (M9 HUD rebuilds these cards). No recompile yet (bridge down).
Orchestrator (00:10): cancelling the save prompt was right; find what dirtied Frontend and put it in
the DONE; run EditMode async or filtered by assembly, not one long sync call.

**Groundwork Task 12 — in progress (01:45).** G11 committed. Additions spec:
`<scratchpad>/tasks/task12_extra.md` (A Start title-only + test; B results dwell + test change;
C Frontend fonts + acceptance test — then I assign PassionOne-Bold / Archivo-Variable /
SpaceMono-Regular in `Frontend.unity` via eval; D IMGUI shadow strips colour tags). Phase 1 = the
three tests (red), phase 2 = plan Steps 1–5 + additions. Then: scene fonts, Step 6 grep (a comment
hit is fine — say so), suites (PlayMode 27 + 1 = 28; EditMode 678 + 1 = 679), Step 8 front-door capture.

**Groundwork Task 11 — committed.** 4 paths. EditMode 678/678,
PlayMode 27/27. Row built last in Build() (was hidden under the split hero board). **Next: Task 12**
— the biggest UI task: settings/results/front-door rows, loot/revive inline, plus the four
additions: results dwell (~0.75 s unscaled, test), Start on the title only (test), Frontend calls
`UseFonts`, IMGUI shadow pass strips colour tags. Read task12.md fresh.

**Task 11 progress (01:25):** code in (plan Steps 1–6 + Grid/Loadout-only-when-they-act), EditMode
678/678, PlayMode 27/27. Captures done in play mode (Gameplay alone): keyboard row "WASD Move ·
Enter Actions · J Sell · K Lock · Q/E Hero · Esc Leave the chest"; pad row (P1's SeatInput
`_lastDevice` set to a 2nd virtual pad by reflection — the 1st goes to P2's stand-in) brass Move ·
green A · blue X · yellow Y · square LB/RB Hero · red B; item-menu row "Move · A Choose · B Back · ≡
Leave the chest" (≡ renders via Archivo). Capture recipe traps: the driver CLOSES a screen whose
player is not at an interactable — place P1 at the chest with `CharacterActor.PlaceAt` (internal →
reflection) before `OpenScreen`; `capture_game_view save_path` is relative to **Assets/** (it made
`Assets/Screenshots/` — deleted via AssetDatabase); use inline captures only. Next: reviews, DONE.

**Groundwork Task 11 — started (01:20).** G10 committed. Addition:
`<scratchpad>/tasks/task11_extra.md` (Grid/Loadout prompts only when they act). QUIET for the
virtual-gamepad step was pre-approved by the orchestrator (01:18) — plan: use reflection for the
pad capture instead, so no quiet needed; say so in the DONE. Task 12 also gets: Frontend calls
`UseFonts` (orchestrator, 01:18 — list as a deviation there).

**Groundwork Task 10 — committed.** EditMode 678/678, PlayMode 27/27. Task 11 notes: Its Step 8 capture: keyboard family via
eval-opened chest + `capture_game_view` (settled — no quiet needed). For the pad capture, prefer
setting the screen's `_family` by reflection + `Refresh()` (visual check only) over QueueStateEvent,
which needs Unity foregrounded (→ QUIET REQUEST); the real "icons follow the hands" path is
Michael's checklist item 2. Note: a ScreenSpaceOverlay canvas is invisible to capture_game_view —
check the chest canvas's render mode (use `source: screen` in play mode).

**Groundwork Task 9 — committed.** EditMode 678/678. **Next: Task 10** (the badge row: `UiBuild` pad colours + RoundedSquare sprite,
`PromptRow`) — read task10.md fresh; apply the ≡-in-Archivo decision in `PromptRow.Draw` and a
dedupe-order comment (see "For Task 10" below). Nothing uses the row until Task 11, so gates are
recompile + EditMode (+ PlayMode for safety since UiBuild is shared).

**Groundwork Task 8 — started (23:30).** G7 committed. Addition: the Start twin test
(`<scratchpad>/tasks/task08_extra.md`). Expect PlayMode 23 + 3 = 26. The ChapterLoop results test
only checks open/pause (never presses to leave), so the results change will not break it.
**Task 13 gains (orchestrator, 23:28):** the solo filter-row bug — `&& !layout.HeroBeside` guard on
the Up-from-Filters→Tabs branch + a solo EditMode test; list under Deviations in G13's DONE.
**Task 14's checklist gains:** X sells a whole stack; a partner's sale can slide an item under your
cursor; no menu left open after combine-all.

**Groundwork Task 7 — committed.** 5 paths. EditMode 672/672,
PlayMode 23/23. **Next: Task 8** (settings + results on the new map; Escape never double-fires) —
read task08.md fresh; plan's PlayMode count says 21 but our base is 23 → expect 25 (+2), +1 if the
"start" twin is added. Watch: results screen all-hands-off swallow vs a scripted partner holding a
button (G2 note).

**Task 7 progress (23:20):** all code in (plan Steps 1, 3, 5, 6 + the stick fix). Stick test pushes
**up**, not right — with the partner the chest is the couch layout (hero = tab), so right from a
one-item sack cannot move; with right it passed without the fix. Proven: plan code → fail;
`_lastMove` alone → fail; both lines → pass. Nav 28/28, loot 9/9, EditMode 672/672. Full PlayMode
+ spec review running; then quality review, `DONE`.

**Groundwork Task 7 — started (22:55).** G6 committed (`4b602b7`). Addition spec:
`<scratchpad>/tasks/task07_extra.md` — the held-stick fix is TWO lines in the swallow branch
(`_lastMove = command.Move; _repeatAt = float.MaxValue;` — the reviewer's one-liner alone would
still move at once because `_repeatAt` starts at 0) + a PlayMode test (hold right through the
opening X; Y must lock the knife in cell 0). Expected PlayMode after Task 7: 18 + 1 route + 2 plan
tests + 1 = 22. EditMode: 668 + 4 nav tests = 672.

**Groundwork Task 6 — committed.** 9 paths. EditMode 668/668,
PlayMode 18/18, spec ✅, quality Yes. Raised to the orchestrator: Start-confirms vs D57 (open
question), stale front-door help text until Task 12, pointer-start homing side effect, same-frame
slot presses, Escape at the title now does nothing. **Next: Task 7** (chest on the new map) — read
task07.md fresh; carry the G2 note (held stick jumps the cursor after the opening press:
`_lastMove = command.Move;` in the swallow branch). PlayMode count after Task 7 per plan: 18 + 3 =
21 (plan said 19 from 16 — our base is 18).

**Groundwork Task 6 — started (22:30).** G5 committed. Additions spec:
`<scratchpad>/tasks/task06_extra.md` (A: FrontendState.Back(0)→Title releases slot 1 + test;
B: `UiBuild.PointerOnly` — Navigation.Mode.None — on the 3 runtime buttons, verified against
`Selectable.OnPointerDown` which only selects when mode != None; PlayMode asmdef also gets
`UnityEngine.UI`; C: 2 more SeatJoinSmokeTests — solo re-home on another pad, buttons pointer-only).
Expect PlayMode 15 → 18 (plan's 1 + 2). EditMode 667 → 668.

**Groundwork Task 5 — committed.** 20 paths (incl. 2 metas +
`ProjectSettings/EditorBuildSettings.asset`). EditMode 667/667, PlayMode 15/15, live eval ids 0/1,
spec ✅, quality Yes after the cross-scene reconnect fix (seed `_vanished` from
`InputSystem.disconnectedDevices`). **Next: Task 6** — read task06.md fresh; handle the UI-module
double-confirm note below *before* its PlayMode test; FrontendState.Back(0)→Title must release
slot 1; seating must use `LastDeviceOf` (= last press).

**Task 5 progress (21:58):** code + tests in (plan Steps 1–8 + extra A/B/C; the reconnect test
reaches the fixture's internal `runtime` by reflection — `runtime` is internal in this package).
Step 10 migration DONE via eval (prefab: PlayerInput removed, `_controls` + seat 0; Gameplay:
Player 2 `_seat` override 1; Frontend: Keyboard→seat 0, Gamepad→seat 1; no dialogs; Frontend
reopened). Verified on disk: 0 PlayerInput refs. Prefab re-save also serialized PlayerInventory's
five M6 fields at their code defaults (harmless). **Project-wide actions cleared**
(`EditorBuildSettings.asset` `m_configObjects: {}`). EditMode 666/666. PlayMode run in progress;
then Step 13 live check, reviews, `DONE`.

**Groundwork Task 5 — started (21:00).** Committed: G1 `56e4be5`, G2 `c73ef97`, G3 `66e8492`,
G4 `aaeaa1f`. EditMode before Task 5: 661; PlayMode 15.
Plan: phase 1 (implementer) = plan Steps 1–3 + the Reclaim tests from
`<scratchpad>/tasks/task05_extra.md` → red (Reclaim missing). Phase 2 (implementer) = plan Steps
4–8 + extra.md A/B/C. Then me: Step 9 recompile (acceptance tests red until migration), Step 10
eval migration of prefab + Gameplay + Frontend (check for a modal after each eval; reopen
Frontend at the end), Step 11 grep on disk, **clear the project-wide actions**
(`InputSystem.actions = null` in edit mode; verify `ProjectSettings/EditorBuildSettings.asset`
loses `com.unity.input.settings.actions`), Step 12 both suites, Step 13 live eval check.
**Project-wide actions evidence (for the G5 DONE):** our code never reads `InputSystem.actions`;
both runtime UI modules (`ChestScreenHost.EnsureEventSystem`, `FrontendFlow` ~l.308) are added with
`AddComponent<InputSystemUIInputModule>()` and no actions → `OnEnable` → `HasNoActions` →
`AssignDefaultActions()` = the package's `DefaultInputActions`, not the project-wide asset
(`InputSystemUIInputModule.cs:1647`); the editor Reset hook also loads the package default
(`InputSystemEditorInitializer.cs:91-100`). Only PlayerInput used the project-wide copy.

**Task 4 plan for the evidence requirement (decided, not yet built):** in `SeatInput`, make
`LastDeviceId` mean *the device of this seat's last button press edge* (`held & ~before`, from
our own held/previouslyHeld — not `WasPressedThisFrame`, since sim steps ≠ frames), persistent,
cleared in `Own` when that device leaves the seat; stick moves and the most-recently-updated guess
feed only `Family`. Keeps Task 5's `IInputDeviceReport`/`LastDeviceOf` names unchanged (update the
doc to "last pressed"). Add SeatInputTests: no press → `LastDeviceId` NoDevice while `Family`
still guesses; a button held on another device does not steal the last-press device.
**Remember: new files need their `.meta` paths in the `DONE`.**

Done so far: baseline EditMode 626/626, PlayMode 15/15. **G1** — menu vocabulary; also fixed
Pause/Heavy duplicate binding ids (since c253a83) and made the unique-id test read the raw file
(`InputActionAsset.FromJson(File.ReadAllText(..))`) because the importer silently re-rolls
duplicates. Gates at G1: EditMode 627/627, PlayMode 15/15.

**For Task 5:** `BattleBombControls` is the project-wide actions asset
(`ProjectSettings/EditorBuildSettings.asset`); Unity enables every map of `InputSystem.actions` on
all devices at startup. See the orchestrator's instruction under Answers (2026-09-24 20:08).

**For Tasks 4–6 (from G3's quality review — plan defects in the wiring):**
- **Follow must get evidence, not a guess.** `SeatInput.LastDeviceId` falls back to
  `MostRecentlyUpdated(owned)` when nothing was pressed (right for prompts), but Task 6 feeds it to
  `Seats.Follow` via `PlayerRegistry.LastDeviceOf`. Pointer start or a noisy HID pad → P1 homed on a
  guess; and after a title round trip P2 gets seated on seat 1's guess. Fix in Task 4/5: track a
  separate *last pressed* device (set on a press edge, cleared when the device leaves the seat) and
  have `LastDeviceOf` / the front door use that; keep the guess for `Family`.
  **HARD REQUIREMENT (G3 re-review):** it must be *persistent* — the last press, kept while that
  device stays in the seat — never "pressed this frame". G3's Follow unhomes P1 whenever their
  reported device is `NoDevice`, so a per-frame value would unhome P1 on every idle frame at
  character select and turn the next press on any device into P1's instead of a join. Until this
  lands, lost-home recovery re-homes P1 on a guess (most recently updated device), not a press.
- **Minor (Task 4):** `Sample` remembers the *last held action in list order*, so someone holding
  LB/Esc on another seat-1 device while P2 presses A seats P2 on the wrong device. Use the action
  pressed this sample.
- **Task 6:** `FrontendState.Back(0)` from Characters → Title keeps slot 1 joined/ready
  (`FrontendState.cs:~108-127`), while `Follow(Title)` forgets the seat → P2 re-seated on a guess.
  Make Back-to-Title clear slot 1 (+ a `FrontendStateTests` case). Consider one EditMode test driving
  `FrontendState` + `SeatAssignment` together in Task 6's order; extend the PlayMode test: after P2
  leaves, ready P1 → Chapters, B on pad 2 → Characters, A on pad 2 must ready P1, not join P2.
- **Reconnect (scope question sent to the orchestrator):** a reconnected pad keeps its
  `InputDevice` object but gets a **new `deviceId`** (`InputManager.cs:2762`, then
  `InputDeviceChange.Reconnected`). P2's pad waking from sleep mid-run would become P1's; P2
  stranded. PlayerInput re-paired regained devices, so this would be a regression.

**For Task 5 (from G4's quality review):**
- `IInputDeviceReport.LastDeviceId`'s doc in the plan says "the device that last did anything" —
  wrong since G4: it is the device of the last button *press* (see `SeatInput.cs` doc). Fix the doc.
- Reclaim: capture each device's id at `InputDeviceChange.Disconnected` (unchanged until re-added);
  on `Reconnected` call `Seats.Reclaim(old, device.deviceId)`. **Test it with
  `runtime.ReportNewInputDevice<Gamepad>()` / `runtime.ReportInputDeviceRemoved(pad)` +
  `InputSystem.Update()`** — `AddDevice<Gamepad>()` devices never go on the disconnected list, so
  they cannot test a reconnect (`InputTestRuntime.cs:278-298`, `InputManager.cs:2853-2877`).
  Two identical pads with no serials can come back as each other's objects. The stand-in's
  `FirstGamepad` (lowest id) swaps P1/P2 pads after a reconnect (Gameplay-scene-alone only).
- `PlayerActions.cs`' class doc still says PlayerInput clones the asset per player — update.

**Known limits reported, not built (G4 review):** taps shorter than one Input System update (or
inside frames with no sim step at >60 fps) are lost — pre-existing; fix would record presses
between samples via `performed`/`onAfterUpdate`. The pre-input prompt guess picks a PS pad
(streams reports) over an idle keyboard. Runtime binding overrides are not copied to seat copies
(matters at M13 rebinding). Steam Input may expose a PS pad twice (raw + virtual) — check before EA.

**For Task 6 (from G5's quality review) — MUST handle before its PlayMode test:** the runtime-added
`InputSystemUIInputModule`s (`FrontendFlow.cs:305-312,326-328`, `ChestScreenHost.cs:128-148`) get
`DefaultInputActions`, whose Submit/Navigate answer on *every* device (`*/{Submit}` = pad A, Enter),
and uGUI buttons default to Automatic navigation, so a mouse click *selects* a button — after any
click on Primary/Back, A or Enter also submits it, unseen by the seats. With Task 6 putting the
seat's Confirm on A/Enter, one press confirms twice (and P2's A fires `Confirm(0)`). Fix: pointer
buttons get `navigation = new Navigation { mode = Navigation.Mode.None }` (Frontend `MakeButton`,
the chest close button), or null the module's move/submit/cancel after adding it.
**Known limits (G5 review, report in DONE/D57 notes):** P1's own pad sleeping at character select
→ P1 unhomed → next press on any device is P1's (never a lockout; a would-be join in that window is
P1's). Two identical serial-less pads asleep at once can wake swapped; a pad that returns as a
brand-new device (`Added`, not `Reconnected`) loses its seat until the title. Gameplay-alone
stand-in follows the lowest-id pad (dev only).

**For Task 10 (from G9's review) — decided:** the "≡" Start label is NOT in Passion One
(`UiBuild.Display`, the badge font) nor Space Mono; only `Archivo-Variable.ttf` (`UiBuild.Ui`)
has U+2261. Windows substitutes it from Arial, so the plan's Task 11 "empty box → MENU" check
would pass here and still fail on console/Deck. In `PromptRow.Draw`, draw a badge label in
`UiBuild.Ui` when it is "≡" (Display otherwise) — deterministic, keeps the real icon. Also: the
dedupe keeps the *first* badge, so "Esc Back" wins only because screens list Back before Pause —
add a line saying so (or prefer Back explicitly).

**For Task 11 (from G10's review):** Step 8's expected keyboard row shows a bone "WASD" key cap
for Move (not a brass disc — that is pad only). Its "≡ → MENU" fallback is moot (≡ is drawn in
Archivo) and would not compile anyway (`System` is now `SystemButton`); a Windows capture cannot
prove ≡ renders. Layout fits (longest chest rows ~560–630 units vs ~790).
**For Task 12 (from G11's review):** the plan's Step 6 grep 2 (`'Light to\|Esc / Start\|Heavy: back'`)
will match an old *comment* at `ChestScreen.cs:~193` ("X, which is Light to the fight…") — accept
that hit (it is a comment, not a prompt) or exclude comments; don't "fix" the comment.
**For Task 12 (from G10's review):** (1) `LootHud.DrawLine` and `ReviveHud` draw each string twice
(black shadow, then colour); a `<color>` tag overrides the shadow colour, so the inline X/J would
draw twice in colour with no dark edge — strip the colour tags for the shadow pass. (2) Front-door
fonts: `UiBuild.UseFonts` is only called by `ChestScreenHost.OnEnable` (Gameplay scene), so on
first boot the front door uses the built-in font, and Archivo/Passion One only after a trip into
Gameplay — have something in `Frontend.unity` call `UseFonts`. (PromptRow now falls back to the
built-in font when the fonts are null, so letters are never blank.)

**For Task 8 (from G7's review):** `_busyBefore` must also cover Start closing the chest (Pause
alone — same race as Escape); add a "start" twin to `Escape_out_of_the_chest_does_not_open_the_settings`.
**For Task 11 (from G7's review):** show X Sell / Y Lock only when they act (a visible item on the
Grid; a non-empty worn slot on the Loadout) — as planned the row would advertise dead buttons.
The chest footer says Light/Magic/Heavy until Task 11 (on a pad, following it sells).
**For Michael's Task 14 checklist (G7's review):** item 5 — "and no menu stays open" after X
combines the pile; X sells a *whole stack* (menu Sell row shows the unit price); couch shared sack:
a partner's sale can slide another item under your cursor just before X.
**Pre-existing bug reported to the orchestrator (G7's review):** solo, Up from Filters goes to an
invisible Tabs strip (`ChestNavigation.cs:~260-267`); sideways there flips `Tab` to Hero unseen and
grid movement then goes via `MoveInHero`. Fix = `&& !layout.HeroBeside` guard + solo test.

**For Task 7 (from G2's quality review):** a stick held through the chest-opening press moves the
cursor — during the swallow `StepCursor` is skipped, so `_lastMove` stays zero and a still-held
stick reads as a fresh push on release (pre-existing since M6). Suggested one-liner inside the
swallow branch before its `return`: `_lastMove = command.Move;`. Decide in Task 7; add to Michael's
checklist ("walk into the chest holding right, tap X").

**For Task 8 (from G2's quality review):** the results screen's swallow needs *every* player's hands
off in the same step. In PlayMode a `ScriptedCommandSource` partner left holding a button (`Set`
holds until told otherwise) would stop the results screen from ever closing — watch for it in the
Task 8 smoke runs.

Prep done: whole plan read; split into one file per task at
`<scratchpad>/tasks/taskNN.md` + `preamble.md` (scratchpad is session-specific — re-split after a
reset if it is gone). Task 1's assumptions verified against the code (7 tests today, `Pause = 1 << 5`,
only the Gameplay map, highest binding id `…151` < the script's `0x200`, `Unity.InputSystem.
TestFramework.dll` already compiled). `.cs` files are LF/no BOM; the `.inputactions` is CRLF.

**How each task runs (my approach):**
- Implementer subagent writes the files — **no Unity MCP calls, no git writes, never touch paths it
  did not change**. Two phases: (1) write the test, report → I `recompile` and confirm the red;
  (2) continue the same agent (SendMessage) to write the implementation → I run the fixture + suite.
- **I run every Unity gate myself** (recompile, run_tests, eval, scene edits, captures) — the bridge
  wedges on one bad `filter_type` and jams on the external-edit modal, so it stays in one hand.
- Then spec review, then quality review (not Sonnet), then `DONE` to the orchestrator → wait for
  `COMMITTED` before the next task.

## M8 Plan 1 close-out draft

*Task 96 Step 3 — final, with Michael's pass of 2026-09-26. HANDOFF-M8 is the orchestrator's to
write, from this. Step 1 gates (2026-09-25, at `f393d98`): EditMode 791/791, PlayMode 65/65, tree
clean under `Assets/`.*

### Build log

| Task | Commit | What landed |
|---|---|---|
| 86 | `5e586a4` | **The wire (Core/Net).** NetWriter/NetReader, quantisation (NetQuantize), WireCommand, CommandCodec (the command packet, last 4 commands for redundancy), NetProtocol, NetFormatException. |
| 87 | `4f42e0c` | **The seam (Platform/Net).** INetTransport; LoopbackTransport (enforces the socket's frame limit); LagProfile/LagSimulator; LocalSocketTransport (one peer, send timeout, a busy port throws and leaves nothing behind). |
| 88 | `5fd0920` | **The host plays a remote Player 2.** InputBuffer, RemoteCommandStream, RemoteCommandSource; CharacterActor binds to whatever source its seat has. |
| 89 | `fd33bea` | **Session and handshake.** NetSession (Host/Join, "Port 7777 is busy"), HandshakeCodec (Hello/Welcome/Refuse/Launch/SessionEnd, version check), NetHost/NetGuest halves, NetSeats. The stream got drain-to-target, let-go after 15 starved steps, and "a repeated frame consumes nothing". SaveService never writes from a replica. The guest's couch is restored. Also the dev panel (NetDevOverlay), plus HeadlessGuest and OnlineHostSmokeTests. |
| 90 | `d00c552` | **Two editors.** Multiplayer Play Mode 2.0.2, runInBackground, VirtualProjectsConfig; Host local / Join local on the dev panel. |
| 91 | `5be281c` | **Ids and the snapshot.** Net ids for enemies and pickups; EntityRef; ItemWire; WorldSnapshot with StateCodec/SnapshotCodec for every travelling struct; a field-coverage test that gives every field a distinct value. |
| 92 | `07a8c64` | **The host speaks.** 30 Hz snapshots on the unreliable channel. Events are stamped with their step on the reliable channel, split into batches under the frame limit (EventCodec.WriteBatches). Each list is capped in Capture. The flood-ack fix. |
| 93 | `c8744bc` | **Replica mode.** The guest draws the host's world from snapshots, 6 steps behind (RenderClock, SnapshotBuffer, ReplicaWorld). Hits are raised at their step, and teleports snap. DropRemoved replaces the absence rule. `EntityRef.Dummy(stage, prop)`. PlaybackTransport and GuestReplicaSmokeTests (pulled forward from 95). |
| 94 | `3d567b1` | **The stage follows.** StageCodec (LoadStage/StageReady/HandOver), and the launch hold and the airlock wait for the guest. HandOver carries the host's step, and a load right behind a hand-over no longer strands the guest. The host's menus stay live during the hold, and dummies know their stage. GuestStageSmokeTests. |
| 95 | `f393d98` | **Proof.** Record a hosted fight, replay it into a real guest, and compare with the truth frame by frame; a remote Player 2 walks the whole chapter. MenuGate keeps the guest's own menu off the wire. The two tests carried from 89. DropIds are out (protocol v2). The dev panel caches its session, and the lag names are read-only. |
| 96 | *this commit* | **Close-out.** Gates at `f393d98`; Michael's pass (Stages A and B pass) and the lag table; bandwidth re-measured; two bugs from the pass (96a, 96b) raised as inserted tasks. |

Replay numbers at 95: worst player error 0.023 (tolerance 0.3), worst enemy error 0.007 (tolerance 0.5),
2377 frames compared.

### Where the plan was wrong

M7's close-out warned that plans are more often wrong than right about the hard parts. This one was
wrong in three recurring ways.

**It was stale.** It was written before Groundwork and F1–F5 landed, so every task began with a
premise check, and most checks found something.
- The header's premise, "destroyed enemies unregistered immediately", holds because Unity 6.5 runs
  `OnDisable` inside `Destroy`, not because of a Despawn helper. F1 never built one.
- Whole-file replacement blocks silently reverted later work. 92's NetHost brought back the pre-89
  SendLaunch loop, and 93's NetGuest dropped 89's RestoreCouch.
- Small slips: 94 Step 4(a) redeclared `session` (CS0136), and "all nine" test counts were off
  (twelve at 92).

**Its own tests were wrong or racy.**
- 93's RenderClock "ahead" test moved the newest snapshot backwards. The clock's never-past-newest
  rule rightly won, so the test was wrong, not the clock.
- 87's socket test waited only for the host's Connected, but the guest connects a pump later.
- 94's airlock test scanned the headless guest's inbox in the same frame the host sent.
- 91's field-coverage fill set every bool true and every enum to its last value, so two swapped
  fields of the same type passed.
- 95's replay test could pass on a stalled render clock, or with no enemy ever compared.

**It inferred what should have been told.** Twice the design deduced an event from absence or
arrival order, and both broke:
- **Drop removal** was read from a drop missing in a snapshot. Once 92 capped the lists, missing
  meant either "gone" or "left out". DropRemoved became a reliable event at 93, and DropIds were
  deleted at 95.
- **The hand-over step** was taken from when the message arrived, which is wrong when snapshots are
  lost. From 94 it carries the host's step.

The rule now: anything that happens is told, with its step.

**Smaller gaps, by task:**
- **Ids.** `EntityRef.Dummy(prop)` had no stage, so dummy ids collided across stages. At the
  hand-over, dummies were captured with the runner's stage and not their own.
- **Frame limits.** NetWriter was uncapped, so an Events batch could pass the socket's 256 KB frame.
  The socket would drop it silently while the loopback delivered it. SnapshotCodec threw past 256
  entries inside the host's step.
- **89.** Role was committed before Listen (the busy port). SaveService's guard read the live role, so
  a guest who pressed Leave could write the replica's empty stash over their real save. The stand-in
  hero leaked into the guest's session. The guest's own menu drove Player 2 on the host (fixed at 95).
- **88.** Buffer semantics were under-specified:
  - no drain back to target after a stall;
  - a dropped guest's body repeated its last stick for 10 s;
  - the paused-for-screen branch drained the remote stream;
  - the launch hold flooded the buffer;
  - the merge threshold was off by one;
  - InputBuffer.Add reported a command dropped by a flood as kept.
- **94.** The hold froze the host's menus. A LoadStage arriving inside the hand-over delay wiped the
  pending hand-over, stranding the guest on the old stage.
- **Checks in the Player 2 window.** 90 Step 4 and 93 Step 11 asked for clicks or eval there, which the
  bridge cannot reach. Screen control was declined. From 90 on, every such check was split into what
  a harness proves and what needs Michael's eyes.

### What felt wrong to build

- **Players on the clone were out of reach.** Only harnesses could prove guest-side behaviour.
  HeadlessGuest arrived at 89, and PlaybackTransport was pulled from 95 to 93. Building the
  PlaybackTransport harness two tasks early paid off immediately. Guest code before that point was
  proven only in EditMode.
- **Timing in PlayMode tests.** The editor runs several steps in one render frame. Any test that
  decides per-step facts by reading `Frame` between yields is flaky. 95's menu test records from
  `Stepped` instead, and 94's airlock test waits two steps.
- **Mixed line endings.** Working copies mix CRLF and LF, so every edit needed a byte-level check.
- **Plan and code drifting in parallel.** Nearly every task needed an "extra spec" on top of the plan.
  The plan was a direction, not a script. Whole-file replacement is the riskiest shape a plan step can
  take.

### Deferred

Everything deferred is on the board, under "Carried into later tasks". The main items:

- **Task 96 / Plan 3 (feel):**
  - scale the teleport threshold by the gap between snapshots;
  - hold the render clock at newest − delay while a host pause stops snapshots;
  - tune the let-go and drain numbers, including StarvedRepeatSteps (a Heavy charged through a stall
    fires on let-go, by design);
  - bandwidth: re-measured at 96 (below). Whether snapshots need deltas is Plan 3's call.
- **Plan 2:**
  - a load generation, so a stale BeginLoad can't unload a stage asked for again;
  - a guest who rejoins mid-match deadlocks the airlock;
  - unregistering a source by id can remove a newer source;
  - the refusal reason is lost;
  - UseSeat assumes Player 2 is active;
  - ApplyReplicaPlayerSide skips ScreenChanged;
  - D60's `HoldMenuPause` no-op would switch MenuGate off, so keep a "menu open" count apart from the
    world pause;
  - the host's results screen waits on a remote Player 2's frozen held buttons;
  - Task 103: the drop-in baseline;
  - Task 107: a press in a skipped frame.
- **M11:** the enemy absence rule bites past 256 enemies.
- **Cosmetic:** the guest's drop bounce starts from RestHeight.

### Michael's verdicts and the lag table

**Michael, 2026-09-26, in one sitting from `docs/team/m8-plan1-pass.md`: Stages A and B pass**
(A1–A4 and B1–B6, with B2 and B6 also at Bad). The Groundwork pass passed in the same sitting; its
item 7 is untested, because there is only one pad.

| Lag | Moving feels | Attacking feels |
|---|---|---|
| None | fine | fine |
| Normal (100 ms) | noticeable but OK | noticeable but OK |
| Bad (200 ms, 2 % loss) | too late | too late |

At Bad the guest's own hero is unplayable without Plan 3's prediction, so prediction is a must. It
was not an optional polish.

**Two bugs found in the pass**, raised as inserted tasks:
- **96a — hosting at the title.**
  - The bug: clicking Host local / Join local before Continue on the title screen starts the game
    with the wrong players or controls. Pressing Continue first in both windows works.
  - The dev panel is meant to be used at the title, and Plan 2's pass D1 hosts there.
  - Fix before Task 102, the first task that edits FrontendFlow, unless 102 provably removes the cause.
- **96b — the arrow keys cross windows.** In the two-window test, the arrow keys in one window moved
  the other window's player. Find whether the rig or the game causes it. Plan 2's pass is keyboard-only
  in both windows, so it must be fixed or explained, with a workaround, before 105.

**Bandwidth, re-measured 2026-09-26** at `f6fb6b0` (protocol v2):
- Method: SnapshotCodec is fixed-size, so a snapshot's bytes depend only on how many of each thing it
  holds. Encoding one of each gives the table below.
- Bytes per piece: header 33; player 186; enemy 86; bolt 40; dummy 50; each status on a player or
  enemy 24.
- **The paper case** (2 players, 20 enemies, 20 bolts), at 30 Hz:

  | Statuses | Per snapshot | Per second |
  |---|---|---|
  | none | 2,925 B (2.9 KB) | 86 KB/s |
  | one on every player and enemy | 3,453 B (3.4 KB) | 101 KB/s |
  | two on every player and enemy | 3,981 B (3.9 KB) | 117 KB/s |

  The paper said 2.5 KB and 75 KB/s. Enemies are 60 % of the no-status figure.
- **Drop ids didn't affect the paper case**, which has no drops. They cost 4 B for each drop on the
  ground, up to 1 KB. Task 91's "~3.5 KB" matches about one status each.
- **Worst case**, with every list at its 256 cap and 4 dummies:
  - 56 KB with the game's real ceiling of four statuses each (one mark per element);
  - 129 KB (131,933 B) at the codec's cap of 16 statuses each.
  Both are under the 256 KB frame.

ROADMAP §4 M8 line, for the orchestrator: *Stages A–B (the remote controller, the mirror) complete —
`5e586a4`..`<96's commit>`; Michael's pass 2026-09-26 (prediction is a must at Bad).*

## Next steps

1. **Tasks 97 and 98 — done. Task 99 next**, on 98's `COMMITTED`. 99 is 1,890 lines: the guest's
   screens and bag.
   - Before starting: run `anchors.py 99` and a premise check.
   - Fold in, red first:
     - the blind press on the answer frame;
     - one flash for StaleSack, Busy and NoScreen that skips the verb's callback;
     - "capacity spent" after a shrunk bag;
     - the replica branch of OpenScreen must not call ClearRack (98 review, Minor 7);
     - clamp the guest's rack to `RackSize` (98 Nit 3).
   Task 97's notes:
   - Take the baseline: EditMode 791, PlayMode 65, async.
   - The premise check is done and clean, so there is no extra spec.
   - Stage it from `C:\Users\Michael\AppData\Local\Temp\claude\C--Users-Michael-Documents-BattleBomb\ade5bb1a-f547-4910-97c8-60399f402c06\scratchpad\tasks\task97_stages.md`.
     The implementer briefing is `p2_context.md` in the same folder. If the scratchpad is gone,
     re-split the plan at its `### Task NN:` headings. The staging, in short:
     - **S1:** Step 1 tests, the `Sack.cs` insertion only, and Step 4 whole. Expected: RequestCodec
       5/5; SackRevision 2 pass, 2 fail ("Adding a knife…" and the restore test).
     - **S2:** the nine `Inventory.cs` Touch insertions and the `SaveMapper` one. Expected: 4/4.
     - **S3:** Steps 6 and 8. Expected: the runner 6/6, then mutate out the NoScreen check and the
       stale check in turn.
     - **S4:** Step 10. Expected: EditMode 806, PlayMode 65, LootLoop unchanged.
     - **S5:** Steps 13–14 with the host unwired. Expected: OnlineMenuSmokeTests 0/4 ("never
       answered").
     - **S6:** Step 12. Expected: 4/4; EditMode 806, PlayMode 69.
     - Line endings: CRLF are Sack, Inventory, SaveMapper, SimulationDriver, ChestScreen and
       ChestScreenHost; LF are NetMessageKind, NetProtocol, NetHost, NetGuest and HeadlessGuest.
   - Then the review and the `DONE`.
2. **96a and 96b: root cause first** (systematic debugging: evidence before any fix), read between
   97's stages.
   - The clone side goes to harnesses, the code, settings reads, or a precise one-minute check put to
     Michael as a `QUESTION` (he declined screen control).
   - 96a lands before 102, and 96b before 105, each as its own `DONE`.
3. **Tasks 98–104** in order, one `DONE` each. Premise-check each task on the tree its predecessor
   left, and run `anchors.py` first. Task 105 needs `QUIET`: it's Michael's pass and the close-out.

## Answers and decisions

- 2026-09-26 (Netcode, orchestrator copied): **96a against 102.**
  - Guest window: 102 likely removes the cause, because a connected guest goes straight to
    `UpdateAsGuest` and never touches its own title state or seats.
  - Host window: 102 doesn't change it.
  - A third suspect: the IMGUI dev panel overlapping the front door's uGUI buttons in the clone
    window. Check `FrontendState.Screen` just after Host/Join local.
- 2026-09-26 (Orchestrator): **CONTINUE — Unity is open, and Michael's Plan 1 pass is in.**
  - The pass: Stages A and B pass; the lag table is None fine/fine, Normal noticeable-but-OK, Bad too
    late; Groundwork passed (item 7 untested, one pad).
  - Order of work: 96's close-out, with bandwidth re-measured and sent to Netcode too, then 96's
    `DONE`; then the baseline and 97; then 96a (before 102) and 96b (before 105) as inserted tasks,
    root cause first.
  - QUIET is off.
- 2026-09-25 (Orchestrator): **CONTINUE — M8 Plan 2 committed (`5bba6ed`); start at 97 without 96.**
  96 stays open, and a finding from Michael's Plan 1 pass arrives as 96a, 96b… before the first Plan 2
  task touching the same file. Edits are anchored only. Only 105 needs `QUIET`. The couch change is
  accepted: a combine cancels only when the sack itself moves. Netcode answers plan questions (copy
  the orchestrator on scope). The sim is mine; one `DONE` per task.
- 2026-09-25 23:50 (Orchestrator): **COMMITTED `f393d98` — Task 95.** Everything accepted (Z1,
  review 1–9). HANDOFF-M8 rows (protocol v2) and a D57 amendment for the guest's menu applied; the
  Stage A check is in `m8-plan1-pass.md`. **Task 96:** Step 1, the close-out draft here, then
  `PREPARE TO COMPACT` — blocked on Michael's pass and on Netcode's Plan 2. HANDOFF-M8 is the
  orchestrator's to write, from my draft plus Michael's verdicts and lag table.
- 2026-09-25 22:35 (Orchestrator): **COMMITTED `3d567b1` — Task 94**, then Task 95 with the board's
  carried items: M2, the 89 tests, DropIds, M6/M8. Tell it before any two-editor run.
- 2026-09-25 00:50 (Orchestrator): **COMMITTED G8.** **Task 12 adds a results dwell:** in
  `ResultsScreen`, a minimum time on screen of ~0.75 s of *unscaled* real time (the world is
  paused), starting when the panel opens; A before the dwell does nothing, after it leaves. Pin it
  with a test; list under Deviations — the "NOT SAVED" warning must not be skippable by accident.
  Per-player arming, owner-only settings close, and the catch-up loop = board's later list (the
  catch-up item sits with F1/F4 for Netcode). Don't fix now.
- 2026-09-24 22:50 (Orchestrator): **COMMITTED G6.** **Start = title only** ("Press Start"); elsewhere
  in the front door it does nothing. D57 amended. **Do it in Task 12** (back in FrontendFlow for the
  prompts): condition becomes `slot == 0 && press.Pause && _state.Screen == FrontendScreen.Title`;
  pin with a test (SeatJoinSmokeTests or FrontendState): Start at chapter select does not launch.
  Pointer-start homing side effect + same-frame cross-slot presses = accepted limits (board's later
  list) — don't fix. Escape-at-title and stale help text: the orchestrator tells Michael.
- 2026-09-24 20:25 (Orchestrator): **Reconnect approved for Task 5.** Add
  `SeatAssignment.Reclaim(previousId, returnedId)` in Core + EditMode tests, fed from
  `InputSystem.onDeviceChange` in the **Gameplay layer next to `SeatInput`** (rule 3: only the
  source and its SeatInput touch devices). **Cover the front door too**: a pad that sleeps during
  character select keeps its seat. List it under "Deviations" in the Task 5 `DONE`.
  **D57 amended by the orchestrator (08f7c40)**: P1 is held to "the device they came into
  character select on", plus a line that a seat's controller that sleeps and wakes keeps its seat.
- 2026-09-24 20:08 (Orchestrator): **COMMITTED G1** (`56e4be5`, pushed). Its session restarted —
  **reply address now `uds:\\.\pipe\LOCAL\cc-msg-e4fdbd589a82ce7d4a7fdf41546e0095`** (name
  "Battlebomb"); the old pipe is dead. Only the Builder is running; the sim is mine uninterrupted.
  **Task 5:** decide the project-wide actions asset with evidence — default is to clear the
  project-wide assignment once PlayerInput is gone, unless something (e.g. the UI input module)
  needs it. Check whether `InputSystemUIInputModule` falls back to it before changing anything, and
  report either way in the Task 5 `DONE`.
- 2026-09-24 (Orchestrator, 5758b03): **D57 is already in `DECISIONS.md`** (recorded early from the
  plan's text, because M8 took D58–D62). Task 14 Step 1 is now: re-read D57 against what was
  actually built and send the orchestrator any correction. Re-split `task14.md` from the plan
  before Task 14 — the scratchpad copy predates this change.
- 2026-09-24 (Orchestrator, 853ad08): **message the orchestrator at the `from=` address of its
  last message, not by name** — Michael renames sessions. Last known:
  `uds:\\.\pipe\LOCAL\cc-msg-a5467c87452d77bccc60c704d3ef83a9` (session name then: "Battlebomb").
- 2026-09-24 (Orchestrator): until the bridge answers, read-only prep only — no Unity calls, no
  writes under `Assets/`. Once `editor_status` answers, run Step 0 + baseline, send `STATUS`, and
  start Task 1 without waiting. The orchestrator replies to whatever address my messages come from.
- 2026-09-24 (Michael, Groundwork kickoff): X = Sell (Combine-all mid-pick), Y = Lock, LB/RB =
  switch tab or mode — as proposed. X sells **instantly**; locks are the only safety. **Xbox
  letters only** on every controller.

## Log

- 2026-09-26 — Orchestrator: no 96a/96b sitting; build 99–104 straight through. 96a → 102;
  96b's logger steps go to the orchestrator for the Plan 2 pass sheet before 105.
- 2026-09-26 — **Task 98 complete** (the rack in the simulation, plus the review's test fixes):
  EditMode 810, PlayMode 74. `DONE` sent.
- 2026-09-26 — **Task 97 complete:** requests seam plus review fixes; EditMode 808, PlayMode 70. `DONE`
  sent, and 96a/96b's sitting steps sent as a QUESTION. Next: Task 98 on `COMMITTED`.
- 2026-09-26 — Unity open; Michael's Plan 1 pass in. Bandwidth re-measured; 96's close-out final and
  `DONE` sent. Next: baseline, then 97's S1.
- 2026-09-25 — **M8 Plan 2 started** (CONTINUE, `5bba6ed`). The Unity editor is closed, so I sent
  `BLOCKED`. The plan is split and the briefing written; Task 97's anchors all hold, and its premise
  check is running.
- 2026-09-26 00:05 — **Task 96 Step 1:** EditMode 791/791, PlayMode 65/65, tree clean at `f393d98`.
  The close-out is drafted here, and the lane file is complete under rule 11. `DONE` for builder.md
  plus `READY TO COMPACT` sent. Blocked on Michael's pass and on Plan 2.
- 2026-09-25 23:45 — **Task 95 complete** (replay + whole-chapter proofs; M2 MenuGate; the two 89
  tests; DropIds out, Version 2; M6/M8; review fixes): EditMode 791/791, PlayMode 65/65. `DONE`
  sent; waiting for `COMMITTED`. Next: Task 96.
- 2026-09-25 22:30 — **Task 94 complete** (guest streams stages; airlock + launch hold; review
  fixes incl. hand-over carries the host's step and no stranding): EditMode 785/785, PlayMode
  61/61. `DONE` sent; waiting for `COMMITTED`. Next: Task 95.
- 2026-09-25 10:55 — **G14 sent** (D57 corrections ×3, GAME_DESIGN/CLAUDE/ROADMAP text, Michael's
  15-item checklist): final gates EditMode 680/680, PlayMode 28/28 at eb016a5. `DONE` sent —
  Groundwork built (56e4be5..527df2b); waiting for `COMMITTED` and Michael's pass. Next: F1–F3, F5.
- 2026-09-25 10:20 — **G13b complete** (tab strip on the screen + focus cursor; sack and hero
  popovers draw over the panels they overhang; couch Hero-tab worn menu now shows at all):
  EditMode 680/680, PlayMode 28/28, review approved. `DONE` sent. G13 committed as `7c3014f`.
- 2026-09-25 09:05 — **G13 complete** (chips clear the grid in couch co-op: 32 units, was −10; solo
  filter-row guard): EditMode 680/680, PlayMode 28/28, spec ✅, quality Yes. `DONE` sent. G12
  committed as `ad189cb`.
- 2026-09-25 08:30 — **G12 complete** (every other prompt; Start title-only; results dwell;
  front-door fonts; shadow strips tags; join line names only the free device): EditMode 679/679,
  PlayMode 28/28, spec ✅, quality approved after fixes. `DONE` sent. Next: Task 13 on `COMMITTED`.
- 2026-09-25 06:50 — Bridge still wedged after a 6 h watch (no server restart). Re-armed (6 h; also
  exits if Unity closes). Task 12 reviews done + fixed; Task 13 brief ready.
- 2026-09-25 01:40 — **G11 complete** (chest/hero badge row; prompts only for buttons that act;
  row over the split hero board): EditMode 678/678, PlayMode 27/27. `DONE` sent. G10 committed.
- 2026-09-25 01:15 — **G10 complete** (PromptRow + pad colours + rounded badge; ≡ in Archivo;
  null-font fallback): EditMode 678/678, PlayMode 27/27. `DONE` sent. G9 committed.
- 2026-09-25 01:00 — **G9 complete** (PromptGlyphs + tests; Assert.Multiple rewrite; Move explicit):
  EditMode 678/678. `DONE` sent. G8 committed.
- 2026-09-25 00:45 — **G8 complete** (settings/results on the new map; three double-fire races
  closed): EditMode 672/672, PlayMode 27/27. `DONE` sent. G7 committed.
- 2026-09-24 23:25 — **G7 complete** (chest on the new map + held-stick fix + combine-menu fix):
  EditMode 672/672, PlayMode 23/23. `DONE` sent. G6 committed as `4b602b7`.
- 2026-09-24 22:45 — **G6 complete** (front door hands out seats; title forgets P2; pointer-only
  buttons): EditMode 668/668, PlayMode 18/18. `DONE` sent. G5 committed.
- 2026-09-24 22:20 — **G5 complete** (seats replace PlayerInput + Reclaim + project-wide actions
  cleared): EditMode 667/667, PlayMode 15/15. `DONE` sent. G4 committed as `aaeaa1f`.
- 2026-09-24 20:50 — **G4 complete** (SeatInput): 13/13, EditMode 661/661; seats by real presses;
  held-through-plug-in fixed. `DONE` sent. G3 committed as `66e8492`.
- 2026-09-24 20:28 — **G3 complete** (SeatAssignment): 14/14, EditMode 648/648; home-device fix.
- 2026-09-24 20:06 — **G2 complete** (MenuPress): 7/7, EditMode 634/634, both reviews passed.
  `DONE` sent. G1 committed as `56e4be5`.
- 2026-09-24 20:00 — **G1 complete**: EditMode 627/627, PlayMode 15/15, both reviews passed. Found
  and fixed Pause/Heavy duplicate binding ids; hardened the unique-id test. `DONE` written here —
  the orchestrator is unreachable, so paused before Task 2.
- 2026-09-24 19:33 — Editor open; Step 0 passed (`editor_status` ready, stopped, no console
  errors). Plan re-split (only task14 had changed). EditMode baseline 626/626. Traps: `run_tests`
  `mode` takes `editor` / `playmode` (the tool's schema); an async PlayMode `run_tests` **times out
  on the request** (the play-mode reload drops the reply) but the run starts — poll `test_status`.
- 2026-09-24 18:56 — Still no editor after a 3h watch (Unity Hub is open, the editor is not; the
  bridge still reports 0 tools). Re-armed the watch (6h).
- 2026-09-24 — ANSWER from the orchestrator: prep read-only until the editor is up. Plan split
  into per-task files; Task 1's assumptions checked.
- 2026-09-24 — ONLINE (session "BattleBomb Builder lane"). Step 0 failed: editor not open. BLOCKED
  sent. The orchestrator now lists as **"BattleBomb Orchestrator"** — "BattleBomb Planning" no
  longer resolves.
- 2026-09-24 — Lane seeded by the orchestrator.
