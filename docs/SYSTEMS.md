# How the pieces work

What you cannot see from one file. For the layers and tests see `ARCHITECTURE.md`; for online, `NETCODE.md`.

## Enemies

- **An attack's height** is `AttackTuning.ReachUp`: 2.5, or 0.8 for small and large slimes, which a jump clears from
  step 5 to 28 of 33. The first *player* attack to author it must add it to the wire. Change an attack or enemy
  through its `With` methods.
- **A stun** (Earth's cast) makes one that no blow stops start its wind-up again, so its attack never comes unannounced.
- **Size** is `_bodyRadius`: the room it takes along the road, and how far out it is hit. However wide, it is no
  deeper than a player, so lanes stay open.
- **Element** is rolled by the host when the wave says `RollsElement`, and travels in every snapshot.
- **The drawing** is three poses (`_rest`, `_windup`, `_hurt`), each a back, a front and a face, with `_cardHeight` on the
  same asset. The front is drawn only over an elite's item. A wind-up with no body of its own swells the rest pose. The
  drawings are greys; `EnemyCard` colours them and each layer's `HitFlash` tints them.
- **Slimes move by code, not clips** (`_isJelly`; the numbers are on `EnemyCard`): a breath standing, a hop by the ground covered, a wobble when hit,
  landed or new. All of it stops at a wind-up, and nothing a blow can hit moves.
- **Large bodies turn 60% solid** while they hide a standing knight (`EnemyCard._overKnight`). The face stays solid,
  as the warning. A card writes depth, so a swing's white arc behind it stays hidden.
- **Growing and splitting:** `_growsInto` and `_splitsInto` name the neighbours, which must be in the stage's roster.
  `StageRunner.Grow` starts one growing, over `EnemyBrain.GrowSteps`. Two of the smallest that have been left alone
  for `LeftAloneSteps` walk together (`MergeTheNearest`), and `StepSizes` swaps them for one.
- **Several attacks** are a list on the definition, taken in turn (`EnemyBrain.NextAttack`). Which one is next is state,
  so a guest knows it.
- **Swallowing:** an enemy with a `_swallow` takes in the first standing player its first attack hits, so its
  `_maxTargets` must cover every player. The player owns being inside (`PlayerCondition.Inside`) and steps their own
  struggle; the enemy carries them and lets them out (`EnemyActor.CarryInside`). Full, it stands still; emptied, it staggers.
- The camera keeps the tallest body in the arena in view (`CameraFraming.RoomForHeight`).
- **A boss** is four fields on its definition. `_barFace` gives it the bar at the bottom of the screen (`BossBar`), `_leavesGoo` the
  puddle, `_signatureDrop` and `_signatureFloor` its item. That item is ticked `_signatureOnly`, so no other roll finds it. It
  replaces the boss's ordinary drop, and stands in the ground.
- **The champion's poses** are put together from his drawn parts by `ArtSource/bosses/champion/pose.py`. A new body means one
  new picture there. Its canvas is his `_cardHeight`, and that sets how far back the camera stands.
- **A beaten body leaves** through `EnemyActor.Gone`, raised on both PCs. Hang what it leaves behind on that.

## Stages

- **A story beat** is data: `ArenaAuthoring.Beats` lists cues and what starts them (steps into the arena, or a
  player near a spot). A cue's `Who` is a place in the stage's `_performers`. `BeatRun` says what is due, `StageBeats`
  finds the spot and tells the guest, `StagePerformer` acts on both PCs. A spot is an `NpcMarker` with nobody on it,
  called by its object's name. Sizes are percentages, and an Appear without one is invisible. A due beat cuts off the
  one before. A wipe starts them again.
- **What follows a last enemy** is a beat with `AfterClear`. In a stage's last arena the players stay in until its last cue has played,
  and the stage ends there, not at the exit. While a boss's own item lies on the ground it stays open instead. A `Watch` cue
  keeps a performer in the picture with the players, past the arena's edge too.
- **How a performer moves** is a timeline in `Data/Timelines`, opened and changed in Unity's Timeline window: `PerformerVisual._moving` plays it by the
  ground covered, once per `_stride`, and shows its first frame standing. `_stopping` plays once at the halt. For no jolt, the first and last frames
  match, and a run is a whole number of strides. A drawing replaces a grey shape under a joint; a joint's name is what the timeline finds it by.
- **What the big slime takes** is a performer that appears on its spot and leaves once the slime covers it. A test
  walks over every such thing in Chapter 1, so a new one is data.
- **A chapter's opening** (the prelude) is `_openingStages` at the front of the chapter: whoever has beaten the chapter starts past them. Its
  words are `_crawl`, a text file with a blank line between two passages, over `_crawlPictures`, one painting for each (the last stays for the rest);
  `FrontendScreen.Crawl` shows them on both PCs, a passage for 3 s and 0.3 s more for each word. Words go in the lowest fifth: keep it quiet.
- **The difficulty the page opens on:** `StageSelection.Meet` takes the lower level of the knights and points at the hardest open one whose second
  stage drops gear they can wear, or keeps the one a run in progress is on if they can play that. A harder one says so and stays open.
- **Playing a stage again:** `StageSelection.CanReplay` says which: any stage on a difficulty its chapter is beaten on, and the opening once
  it is past. The run then goes on from there, and `StoryProgress.SetReplayResume` keeps the player's place in the story unless the replay gets further.
  A chapter left halfway goes on only on the difficulty it was left on; on another it starts over and leaves that place alone (`LeavesPlace`).
- **A difficulty** is a `TierDefinition` row, and `TierSpec.Defaults` is the same rows on paper (a test compares them). `TierSpec.Arrange` turns a fight's
  waves into that difficulty's as the stage is built, so nothing is authored twice. A new row must also go into the `_tiers` of the Frontend and Gameplay
  scenes: a missing one plays as Normal without a word.
- **Who has beaten what:** `StoryProgress.WinnersOf`, a bit for each knight and difficulty. Each PC lights only its own players' heads.
- **A run's twist** is off (`_givesTwists` on the chapter's asset). `StageSelection.LaunchTwist` draws it, `TierSpec.With` applies it, and it travels in the
  launch message and the save. **An attack enemies learn** is one marked `_isLearned`, used where the row says `_knowsMore`: off everywhere. The
  champion has one, a quicker sweep.
- **An arrival:** the first arena has `FlightSteps`, the stage's first performer runs in with the knights aboard, and
  `StageRunner.StepArrival` throws them to `Landing` where it stops. The loading screen stays until they are aboard (`IsStageSet`). A wipe before
  the first chest stands them up at `Landing` with the ride standing by (`BeatSpec.Arrived`); a new launch plays it again. A `Quake` cue shakes the picture (`CameraRig`).
- **A place that is quiet at first:** an arena with a `QuietUntil` spot starts no wave until a knight walks past the spot, or has talked to somebody
  and left them. Somebody to talk to is a `WorldInteractable` of kind `Talk`: Light is their next line, and nothing opens.
- **While a foe is up** Light is a swing beside a chest, a shopkeeper or a villager. A screen that is open already stays open.
- **Prompts that teach:** a stage lists its `_lessons`, and an arena may list its own instead. `PlayerLessons` keeps them for each player, and one done once is over. `LessonHud` shows
  the button to that player only, on their own PC, from their own commands, and judges a press by the moment before the step: after it the
  knight has already jumped. Over a chest, a villager or loot it shows a word from afar and the button only in reach. One nobody answers rests after 8 s and comes back once. Nothing is sent. None show while a `Watch` cue has the camera.
  They last until the game scene closes. Stages after the opening teach only a player who has yet to beat the chapter. Over a chest
  close by it says how many points they have to spend, in every stage and for everybody.
- **Rules on trial** are one list on the chapter's asset, `Trials`, all off, handed to the driver at launch: waves thrown in from beyond the edge, a second wind for a
  knight alone, thrown bodies that bowl, wind-ups a Light does not stop, Mana points that make spells
  stronger, mana from a weapon's hits, a friend thrown higher, and bolts that go on through their lane. Three more are numbers beside what they change: the ladder's
  `PromotionChance` (0.02) and `Powers` (0) for each rank, and a difficulty's `_signatureLuck` (0). The save version goes up when `Powers` does. One that is chosen becomes the rule; one turned down is deleted.
- **A wave stands** on its arena's `_spawnPoints`, ahead of the players. A point with a knight within 3 gives way to the one across.
- **Two switches** sit on the chapter's asset: `_restAtChest` (on) and `_wonRoomsStayWon` (off, it argues with D49). Either can go alone.
- **Two players:** every enemy has half again the health (`EnemyScaling.HealthFor`), and a wave brings its `ExtraForTwo`. Never more damage.
- **Loot that is sure to drop:** a wave's `Elites`, for a place that teaches picking up.
- **Water:** a `CheckpointRoomMarker` with a `_water` height is full of it. `MovementTuning.Swimming` makes each knight's
  tuning there: held Jump rises, letting go sinks.
- **The launch:** the arena after the room has `FlightSteps`, the stage has the spots `Opening` and `Landing`, and the
  first performer is the opening. `StageRunner.StepStrain` draws the living together, and `CharacterActor.Throw` lands
  each in a lane of their own, all at once.
- **The falling gate:** the arena has `FallSteps`, its scene the spot `Gate`, and the second performer is the gate.
  `EnemyActor.FallOnto` throws the last enemy onto it.
- **The crowd** is `NpcLife` with `_watchesFight`: one card, a random colour on each PC, reacting to the driver's hits and to
  a sale at its stage's shop, and hopping while it is moved. Round the champion it is performers: `CrowdBehind` and
  `CrowdBefore`, 8 wide each. The front row stands below the nearest lane at every distance the camera takes. A
  `CrowdSneaker` turns into a big purple slime in pose 1.
- **The alien's size** is `_drawnAt` on `StandInAlien.prefab`, one number for every scene it is in. It hops as it moves (`_hop`),
  so its run is the standing drawing, tilted.
- **Joining stages:** Stage 2's inside reaches back over Stage 1 at z 8.6 and loads when the last gate opens, so the
  village's sky stands at z 8.4 and the slime, at x 68.6, hides the join. The pit and the road
  share one road, verge, hills and sky (`RoomKits/pit`) in lengths of 48, each a whole number of tiles, so any two meet. Stage 3
  begins with an empty arena, so the pit leaves the view as the fight begins. A stage walked out of is unloaded once no piece
  of it is on screen.
- **Stage scenes hold nothing that reacts** (`StageSceneAcceptanceTests`). People in a room are markers; `LoadedStage`
  puts out who stands there, with the chest and the shopkeeper. The chest of what a prestige kept (`StandInKeptChest`) is one of these markers, at Stage 1's start.

## Spells

- **A spell is one prefab,** built by `CastFxBuilder`. `Looks` holds the weapon rank that brings each look; a layer's
  `Third`, `Fourth` and `Fifth` are its drawings from look 3 on; `Grows` scales it look by look; `Each` sets a cue's
  pieces look by look.
- **A floor mark** is one row of `CastFxBuilder.Mark`: a grey drawing coloured by four `cooling` textures and drawn
  with the floor, so shadows fall on it.
- Gear's spell damage adds whirls to Air, never leaves or bolts.
- `VerticalBillboard` draws a particle at about 0.7 of its size. To stand one upright at true size, use a plain
  billboard aligned to `World`. A height curve is in world units once width and height have their own curves.

## Heroes

- **A hero is one `CharacterDefinition`:** a name, an element, up to 14 drawings (`HeroDrawing`) and how far their cape or scarf hangs
  back. The other numbers are the same for all four, and `ElementRosterTests` says so. The roster is on the front door in `Frontend.unity`.
- `HeroPuppet` puts the drawings of its actor's definition on one set of blank cards. The wire sends a roster index, so a guest needs no more.
- To add one: the parts in `Art/heroes/<name>/AI/`, the asset, **BattleBomb > Art > Rebuild hero puppet**.
- Two players never play the same hero (D59). `GuestLobby.FreePick` decides what an online guest gets, on both machines: the host's
  `NetSession.GuestPick` and `GuestReady` go through it, so nothing the guest sends is taken on trust.

## Art in the game

- PNGs are copied from `ArtSource/` to the same path under `Assets/_BattleBomb/Art/`, never with a `.meta`. The
  **BattleBomb > Art** menu rebuilds each prefab; the tavern is built from `ArtSource/environments/castle-tavern/layout.json`.
- `ArtImport` decides how a big drawing is stored. Unity leaves one with smaller copies of itself uncompressed, and does not say so, unless
  its sides are powers of two, so it is stretched to that. Size its card by `ArtImport.DrawnSize`, never by the texture.
  `NpcLife.Wear` still sizes a spectator by its texture, which is right only while those drawings stay below 512 × 512 pixels.
- **An item's pictures** are on its `ItemDefinition`: `_icon` for menus, cards and the ground, `_held` for the hand, a sprite of 800 pixels a
  unit with its pivot on the grip. Without them it is a cube on the ground and the plain sword in the hand. A new one goes in
  the driver's `_itemCatalog` in the Gameplay scene, and raises `NetProtocol.Version`.
- URP Lit ignores a renderer's `receiveShadows`: turn it off on the material, or a card takes its own proxy's shadow.
- **BattleBomb > Dev**, in play mode: Element, Look, Grow the nearest enemy, Fight the champion, Take both players to level 99. Nothing there is saved.
- **BattleBomb > Dev > Film**, out of play mode: two bots (`ClipBot`) play and `ClipMaker` leaves an MP4 with sound in `Builds/Clips`, about two
  minutes each. A new clip is a stage, a moment to wait for and a line in the menu. It needs ffmpeg on the path.

## The HUD

- `UI/Combat`, one canvas each, built from `UiBuild` like the menus: `PlayerHud` (a `PlayerPanel` for each player, their own first on a guest),
  `LootHud` (a `LootCard` over the drop a grab would take), `ReviveHud` (a `ReviveMarker` over whoever is down or swallowed, an arrow
  at the edge for a friend off the picture, and WIPED OUT). `NetBanner` says who is waited for at the way on.
- It only watches, and writes a text or a bar again only when it changed. Keep it so: a text that changes is drawn anew.
- `HudPrompt` is a button with a word beside it: `Over` puts a thing above a place in the world, `Part` moves two that overlap aside.
- `BadgeView` is the prestige badge (D24), on the HUD, in the chest and at character select. Its emblem is `Badges/1` to `Badges/10` in a Resources
  folder; without a drawing it is the number. The colour behind it comes from the code.
- **What a prestige keeps** (D24): `Inventory.TryLeaveBehindAllBut` moves the chosen pieces to `Kept`, a knight's own, and the rest to the shared sack in one
  step. The save counts its prestiges (`Sack.Age`), each piece carries the count it was found at and each knight the count at their last prestige: an older
  piece is left behind for that knight and nobody else. A combined piece is as old as its older half, so combining a whole pile never mixes ages. A knight who prestiged
  before the owner of a kept piece can wear it once it is taken out: accepted. How many are kept is on `Player.prefab`.
- `ItemComparison` is better-or-worse against what is worn, for the card and the chest alike.

## Sound

- **The sound buffer is 256** (`AudioManager.asset`), 21 ms of queue where 1024 was 85. A clip that lands with an action starts at once; one that warns may swell.

- **A sound is a slot, never a file.** `SoundId` names what happens; `Audio/Resources/SoundLibrary.asset` gives each one a clip or an Audio
  Random Container, a bus, a volume and how many may play at once. To change a sound, change its slot. An empty slot is silent. Give
  `SwingLight`, `DropPop` and `BowShot` a plain clip: the game sets their pitch, and Unity ignores that on a container.
- `FightSounds` (Presentation) compares each step with the one before and asks; menus ask through `MenuSounds`. A guest steps the same way,
  so it hears the same without a message of its own. What a guest cannot see for itself (a checkpoint, a cleared stage) comes with the host's moment.
- `SoundBoard` (Gameplay, made on first use, kept between scenes, holds the only `AudioListener`) plays the loudest of a step first, and
  gives a full slot's place only to a louder one. Far from the middle of the picture is quieter.
- **Which sound:** an enemy's telegraph, blow, hurt and death are on its asset, a spell's on its element, a place's music on its stage, or
  on one arena of it. Music follows the first knight on this PC and crossfades.
- `Audio/Mixer.mixer` has the buses Music, Effects and Menus, each exposed as a volume of the same name; Master sits at -6 dB so a crowd does not crackle.

## Menus

- They are built in code at 1920 × 1080 from `UiBuild` (`MenuCanvas`, `Page`, `Button`, `Caps`) and `PromptRow`. A hero's card reads its head from the `CharacterDefinition` and its four lines from the element.
- **The boss's bar is at the bottom:** the nearest lane ends 910 px down of 1080, so it hides no fighter and no warning, and the top is where a boss's face is.
- **Text size** (Large, or Normal in the settings): every `Label` is a `UiText`, which draws itself a quarter bigger, and at least 20, as far as its box has
  room. Judge a page at Large. The size in the code is Normal's, so give a small text a box taller than it. `PhoneSizes` checks that nothing is lost at Large.
  A word drawn at 19 has capitals 9 pixels high on a Steam Deck (1280×800), Valve's least: `PhoneSizes.AssertReadable` holds the chest and shop to it.
- **Sitting down on the couch in a checkpoint room:** `CouchJoin` (Gameplay) listens while Player 1 is alone in one, `SeatInput.AskForSeat` turns the first press on
  a device they were not playing with into the question, and `JoinPage` draws it. `SessionBinder.SitDown` seats them, `StopPlaying` lets them go. Turned down, that
  device is Player 1's until the next room.
- **Quality is never only a colour:** `QualityColors.MarkFor` is the first letter of its name, on every `ItemCell` and on the card over a drop.
- **An item shows its quality itself:** `ItemDefinition.Picture` gives an `ItemPicture`, the drawing and its look (`ItemLook.shader`): stained and dull below Clean,
  as drawn at Clean, richer above, a shine over the best. It is the same on the ground, in the hand and in the sack. An item's `_drawings` can hold
  a drawing for a range of ranks, which is shown as drawn.
- **The mouse in the chest:** a first click goes to a thing (`ChestNavigation.PointAt`), a second does what A does there; the wheel moves the sack.
  `ItemDrag` drags: onto the knight's half wears it, onto the sack takes it off, by the menu's own requests. On the couch the two tabs take the drop.
- `GameSession.EnterMatch` is the one way into a match, for a host and a guest, and raises `Entering`, which puts up `LoadingScreen`.
- **On a phone** (D5): `Page` keeps clear of the notch and round corners, `MinText` is the smallest text and `Tappable` gives a button
  its unseen margin. `PhoneSizes` measures all of it in the PlayMode tests: call it on every new menu.
- A save the disk will not take is logged and tried again at the next save; one it will not give is **refused, never "no save"**, and a
  refused save stops all saving until the game is started again. The save before the last lies beside it (`.bak`) and is opened when the last
  is damaged. The title says all of this.
- `LocalSettings` is the machine's own file beside the save: volume, damage numbers, the display, the fight buttons, and which of the shopkeeper's lines
  are still to come. What belongs to a save (auto-equip, auto-sell) stays in the save.
- **Buttons:** `MachineButtons` holds the machine's `ButtonChoices`. Every seat binds them and every prompt draws them: `PromptGlyphs` goes
  from an action to its buttons, and from a button to its picture. Buttons go by the Input System's names; one that is not there cannot be chosen.
  The pictures are `Art/UI/Buttons/Resources/Buttons/<family>/<Input System name>`; `PromptGlyph.Picture` is null where a name is drawn instead.
- `DisplayModes` tries a new screen mode for 10 s and puts the old one back unless it is kept. Only a build changes its screen or its pace.
- `BugReport` (F8, the settings' row, a run's first unhandled error) writes `reports/<date and time>` beside the `saves` folder: picture,
  end of the log, save copy, notes. The newest ten stay. It sends nothing and never writes to the save.
- What the shopkeepers say is `Data/Dialogue/shopkeeper-lines.txt`, one line each, for Michael to edit in Notepad. The host
  picks and tells the guest its number. `SpeechBubble` draws it.

## Builds and developer tools

- **The numbers** (XP, gear, tiers, prices): **BattleBomb > Dev > Measure the balance** plays Chapter 1's data a thousand times in ten seconds
  and writes `BALANCE.md`. Run it before and after changing an enemy, a wave, a tier or a price. When a chapter is added, the XP curve's
  base on `Player.prefab` has to follow: the table shows the right one beside it.
- **The demo:** **BattleBomb > Dev > Make the demo build** puts it in `Builds/Demo-<version>`, without the test chapter, with saves of its own.
- **The version** is `0.1.<commits>-<commit>`, with a + when the folder held uncommitted work. The build tool sets it for the build only; the title and the F8
  report show it, and a guest of another version is told which of the two games is older.
- **When the save's version goes up,** add a made-up save of the old one to `Tests/EditMode/Saves`: every version there must open with everything in it.
- What only developers get is inside `#if DEBUG || UNITY_EDITOR`. Never set Managed Code Variant to Debug: that puts
  it in a release.
- **A cube, ball or card made in play** comes from `PlainShape`. Unity's own come with a material only the editor has, and a build draws
  them bright pink. Every PlayMode test ends by looking for one.
- **To check a build, start it with `-saves <folder>`,** or it plays in the real saves of the player on this PC. After building, check `git status` for changed
  `ProjectSettings/` and `Assets/Settings/`. `PlayerBuildInterface.CompilePlayerScripts` checks a build's scripts
  without building.
- The two new screen effects of Unity 6000.7 are off in `DefaultVolumeProfile.asset`, on purpose.

## Testing by hand

- `script_eval` with a `TestRunnerApi.Execute` whose filter's `groupNames` is `A|B` runs several classes at once.
- Writing under `Assets/` while PlayMode runs ends the run. Deleting an asset and recompiling back to back collide.
- `ScreenCapture.CaptureScreenshot` shoots at the end of the frame.
- An enemy a test spawns may roll elite; `Hold(enemy, 0)` makes it ordinary.
- To prove a change leaves fights alone, record a scripted fight before and after and compare the two files.
- What a guest sees is proven with `HeadlessGuest` and `PlaybackTransport`. A signature cast is checked through
  `OnlineHostSmokeTests.CastBothWays`.
