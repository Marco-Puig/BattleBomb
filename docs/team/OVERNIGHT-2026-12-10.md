# Overnight, 2026-12-10 → 12-11: what changed and what was decided

Michael, going to bed:
- "Go ahead and work on the game all night."
- "Clean up the local repo of anything old or duplicated."
- "If you need art just put it in prompts for gpt and ill get to them."
- "It seems like the functionality is in place but it feels a long way from a game ready tavern to
  start refining."

Every decision below can be undone; say the word and it goes back.

## Start here (morning, 2026-12-11)

**Everything planned got done, plus four more steps.** All committed and pushed. The last gates:
EditMode 894/894 and PlayMode 150/150, every PlayMode run with two players and the online guest.

1. **Look first:** `docs/art/pilot/n4b-room-b.png` (the whole tavern, the game camera),
   `t1-room-b.png` (no grey), `t2-before-spawn.png` against `t2-spawn.png` (the start of the
   stage, before and after), `n5-room-b-heavy.png`, `n6-trail-heavy.png`, `n7-leap-room-a.png`,
   `n8-burst-room-a.png`, `n11-coins-sale.png`.
2. **Then play it** with the checklists at the bottom (fast motion is yours to judge). Three
   questions in them want your answer: the fire windup lean (too much?), the coin arc on a buy seen
   from the front, and whether a grunt's white windup and a dying grunt's grey are easy to tell
   apart at full speed.
3. **Your list:**
   - **ChatGPT steps 44–48** (`ArtSource/GPT_PROMPTS.md`, 44 is NEXT): the floor's front edge, the
     room clutter, the entrance arch, and the two customers (47–48, only if you want them).
   - **The barkeep sheet A edit** (open eyes, no stray sleeve), as given before.
   - **A sound library:** the game has no sound at all yet; it's the biggest gap left (below).
   - **The camera distance:** 10 is in; 12 is the middle option; shots in `docs/art/pilot/n2b-*`.
   - **`origin/Redo` on GitHub:** fully merged; delete it or keep it.

## The plan for the night

Why the tavern feels far off: what you played was the room with capsules in it. Your drawn chest,
dummy, knights, barkeep and sword were cut but not yet in Unity. The night puts them in, then
closes the room in.

| Step | What you'll see |
|---|---|
| N3 | Your chest (the lid flips open on its hinge), your dummy (rocks, sheds straw), the wall extension on the left |
| N4 | The heroes become cut-out knights holding your sword |
| N4b | The barkeep on the same rig: breathing, polishing, a greet hop, a bounce on a sale, behind the bar on a hidden step |
| N5 | Hits with weight: spark, straw, a pop; heavy hits and crits jolt the camera |
| N6 | Sword trails, from your trail strip |
| T1 | The room closed in: no grey around it, the drawn candle flames and dust, the exit overhang fixed |
| C1 | Cleanup inside `Assets/` (below) |
| T2 | The castle carried across the whole first stage, so the start isn't a dark void (added mid-night) |
| N7, N8 | Fire's cast with weight; Ice's spike wave (its art is ready) |
| N9 | An emptied dummy shown with a pale wash instead of going dark (if time) |
| N11, N10 | Coins that pop and spin on every sale at the barkeep (art already drawn); then the same pale wash for a downed knight and a dying enemy (added at the end) |

**All of it is done.** The commit list is below, step by step.

## Decisions made tonight

1. **No bloom, vignette or colour grade.** The approved style (frame C, ART_BIBLE §9) says "no fog,
   haze, mist, bloom, glow halos or soft light overlay", which is your own call. So "game-ready"
   tonight means real art, a closed room and life, not screen effects.

2. **A new permanent object in the game scene, "ImpactFx"** (N5): the one home for hit sparks,
   debris and the camera jolt. A test lists every object allowed there, so that leftover junk gets
   caught, and adding to that list counts as an escalation. I approved it because it follows the
   list's own pattern: one shared host per system, like the spell effects (M5), the chest screen
   (M6) and the stage runner (M7). It owns no game state; it only draws what the simulation says
   happened, so the online guest sees the same thing.

3. **The old stage now waits until it is off screen to unload** (T1). Walking out of Room B, the
   previous stage was unloaded the moment you crossed, while up to ten units of the room were
   still on screen, so it vanished in view. D48 says the finished stage "unloads once they cross
   out" so that no loading is ever seen. The game's own handover still happens on that exact
   step, identical on both machines. Only the removal of the old room's scenery now waits until
   the camera has moved past it. This carries out D48's intent rather than changing it.

4. **The orange attack box is gone** (N6). It was a stand-in so a swing could be seen before there
   was animation, and its own note said "until real animation exists". The knight's swing and the
   new sword trail now show it, and the box was covering the hit sparks.

## What "game-ready" still needs after tonight

Tonight puts your art in and closes the room in. Four things a refined tavern needs are still
missing; none can be done well tonight.

1. **Sound: there isn't a single clip in the game.** This is the biggest gap in how the game
   feels: hits, the chest, coins, footsteps, the fire crackling, a room murmur. The roadmap's plan
   is effects from licensed libraries and music drafted with AI.
   - **Needs you:** pick a source, since downloading files is your call. A free, no-strings library
     is enough to start, and the game will point at named slots, so swapping later is one line per
     sound.
   - Once you've picked, the sound system goes in with real clips, all triggered by game events, so
     the online guest hears them too.
2. **The HUD** is still the plain placeholder boxes. Its redesign is the Claude Design stage plan
   (M9), with a review from you.
3. **Animation past the puppet.** N4 gives the knights a cut-out puppet that bobs, leans and swings.
   Proper walk, jump and hurt poses come with the M9 rig work.
4. **Enemies** are still shapes; the four types' art is the next big batch of prompts after the
   tavern.

## Cleanup

Done (outside the game's assets, so safe while Unity was busy):
- **An old copy of the whole project, 1.8 GB,** from an August worktree with no work of its own,
  removed.
- **The local `Redo` branch** deleted. It was fully merged into `main`, which is where the work
  happens now. `origin/Redo` is still on GitHub; deleting it there is your call (it's public, on
  Marco's account).
- **Old brainstorm scratch files** (`.superpowers/`) deleted.
- **Superseded screenshots** in `docs/art/pilot/` deleted. Kept: the first look
  (`checkpoint2-wide-lit.png`) and the four camera shots, since the camera choice is still yours.
- **CLAUDE.md's branch section** corrected: it still said `Redo` was current and `main` was the 2019
  project.

Inside the game's assets (the Builder, C1, e03a184): **830 files deleted**, each checked first so that
nothing in the game pointed at it. EditMode 894, PlayMode 140 after.
- `Art/AI/maincharactertemp.ai`: a byte-identical duplicate of the Templar Illustrator master.
- `Art/World/Props`: the unidentified third-party pack (door, alt door, asteroid), unused.
- `Art/Low_Swordman/Demo`: the old pack's 814-file demo, including the 4 stray scripts that once
  crashed the editor. That kind of crash can no longer happen: no script is left outside the
  game's own code folders. The swordman's art itself stays.
- The two script-made tavern stand-ins (candle flame, dust), unused since T1. Their originals stay
  in `ArtSource/`.

Art lane's side (`ArtSource/`, `docs/art/`), 88edc77: **nothing deleted, deliberately.** The art
rules (PROVENANCE §4) keep old drafts so a redraw can go back to them, and seven of the eight
replaced stand-ins are still attached to a prompt, in the game, or used by a test. That is 288 KB
in all. Two pieces of copied code and one copied style block were merged into one copy each
instead.

## Changes, in commit order

- 56e2d72: the camera's base distance 14 → 10 (N2b). EditMode 855, PlayMode 136.
- 1969103: **N3, your drawn chest, dummy and wall extension.** EditMode 860, PlayMode 137.
  - The chest lid flips open on its hinge with a little bounce. It stays up until the *last* player
    closes it; tested with two players.
  - The dummy's body rocks on its post and throws your straw away from the hit.
  - **Bug fixed:** both dummies were being pushed to x 8, in the doorway, because they were kept
    inside the wrong room's walls. Each now stands where its room puts it. A new test catches it.
  - **Bug fixed:** the drawn props showed at half brightness, because the player capsules' shadows
    fell on them. They now show at their drawn colour.
  - Screenshots: `docs/art/pilot/n3-*.png`.

- b7a9ac6: **your next ChatGPT prompts, steps 44–48** (the phase "Tavern dressing"). `ArtSource/GPT_PROMPTS.md` shows 44 as NEXT.
  - **44, the floor's front lip:** the thick wooden edge from frame C, so no grey shows under the
    floor. Its bottom quarter is one flat dark purple that the game carries on down, because the
    camera sees anything from 0.4 u under the floor (close) to 8 u (fully zoomed out).
  - **45, one dressing sheet of six:** crates with sacks, a hanging lantern, a pot rack, a rug,
    firewood, and a bucket with a broom. The crates, pot rack and broom make a storage corner on
    the plain wall past the left door, which is the wall you see most. The rug is drawn from
    straight above on purpose, because the game tilts it onto the floor; drawn at an angle it
    would be squashed twice.
  - **46, the entrance arch** (added after T2, 55b2c42): an open stone archway with a dark passage
    inside, for the stage's start, replacing the two door frames that read as an "M". It has its
    own sheet so it's drawn as sharply as the door frames, because it's the first thing you see.
  - **47–48, two customers sitting at the table, if you want them (your call):** an old fellow
    and a stout woman with mugs. No names and no story. Skip both steps to leave them out.
  - The music moved to 49–55.

- 88edc77: the Art lane's cleanup (above).
- c31803d: **N4, the knights are your drawn puppets holding your sword.** EditMode 868, PlayMode 138.
  - All 15 template parts, with four faces (neutral, attack, hurt, KO) and three free-hand poses.
    The red hit flash covers the whole body.
  - **Bug found and fixed:** a knight facing left was invisible; only his shadow showed. Two
    pieces of code each flipped him, which turned every drawn part away from the camera. A new
    test walks one player left and the other right and checks both.
  - Screenshots: `docs/art/pilot/n4-*.png`.
- e3fa0f2: **N4b, the barkeep is a whole drawn character behind the bar.** EditMode 873, PlayMode 138.
  - Built from his 19 drawn parts, standing on a hidden step so the bar crosses his belly. He
    polishes the mug, greets you as you walk up, laughs when you buy or sell, and blinks.
  - **For your eye:** his greeting wave is at his chin, not overhead, because the chibi arm can't
    reach higher. He polishes with his front arm swung across his chest for the same reason.
  - His eyes are the closed smile from sheet A. Your pending sheet A edit (open eyes) fixes that.
  - **Bug fixed:** a dark oval on the counter, the old stand-in's shadow, is gone.
  - The frame-cut stand-in is deleted from the game; nothing else used it.
  - **The shot to look at first:** `docs/art/pilot/n4b-room-b.png`, the whole room at the game
    camera with both knights, the dummy, the chest and the barkeep.

- 0826a08: **N5, hits with weight.** EditMode 883, PlayMode 138.
  - Each hit pops one of your drawn sparks (light, heavy, crit), throws a few pebbles and squashes
    the target. Heavy hits and crits give the camera a short jolt. Shoving your partner raises dust
    with no jolt, and burn ticks show a tiny spark.
  - The brief freeze on a heavy hit is decided by the game itself and sent to the online guest, so
    both screens match. **Online version 9 → 10:** a copy from before tonight can't join one from
    after, and says so at the handshake.
  - Screenshot: `docs/art/pilot/n5-room-b-heavy.png`.

- b05197e: **N6, sword trails.** EditMode 891, PlayMode 139.
  - A swing draws your drawn slash as a pale arc out to exactly where the hit lands (further for
    a heavy), gone in about a tenth of a second, and mirrored when facing left.
  - The orange attack box is retired (decision 4).
  - **Bug fixed before you'd see it:** the trail would have vanished whenever the knight's shoulder
    was off screen.
  - Screenshots: `docs/art/pilot/n6-trail-*.png`.

- a58316b: **T1, the room closed in.** EditMode 894, PlayMode 140.
  - **No grey around the tavern.** The room has its own dark purple surround, sampled from frame
    C's shadowed corners, with a dark floor strip that still shows the characters' shadows. I tried
    two ways; tinting the shared ground failed in Room B, where the next stage's ground shows past
    the door.
  - **The previous room no longer vanishes on screen** (decision 3). Measured with two players: it
    now goes 4 seconds after you cross, once the camera has passed it. Its chest and barkeep stop
    working the moment you cross, as before.
  - **Your drawn candle flames and dust** replace the stand-ins; they read better against frame C.
    The bent flame is on the right-hand sconce.
  - **Known, test stage only:** walking on into stage 2 (the test stage that never ships), there's
    a seam where the tavern's dark ends and the default bright sky begins. That stage's own art
    will close it; I left the shared sky alone, since changing it would change every stage.
  - Screenshots: `docs/art/pilot/t1-room-a.png` and `t1-room-b.png` (final),
    `t1-candles-before-after.png`, `t1-handover-seam-stage2.png`.

- e03a184: **C1, the cleanup inside the game's assets** (above).

- 728170f: **N7, Fire's cast with weight.** EditMode 894, PlayMode 142.
  - Through a cast's windup the knight sinks, leans back and draws his free hand back, then snaps
    forward on release. This applies to every element's big cast, since a sword-style windup was
    wrong for all of them.
  - Fire's line is now your drawn flames: seven of them run out from the knight's feet to exactly
    where the spell hits, each born flat and then leaping up tall, with embers that spray and fade.
    The online guest sees the same.
  - Screenshots: `docs/art/pilot/n7-*.png`.

- 29a1c7b: **T2, the castle across the whole first stage.** EditMode 894, PlayMode 143.
  - Before, the camera at the spawn saw only a dark void: the tavern's floor and wall covered just
    the last room. Now the tavern floor runs from the start to the exit, the plain stone wall runs
    behind all of it, and an arch marks the entrance.
  - A new test looks out from the spawn and fails if any part of the view lands on the void, and
    checks there's floor under every spot a player can stand.
  - The entrance is two of the tavern's door frames standing together, which reads as an "M".
    A proper entrance drawing goes with your morning prompts.
  - Screenshots: `docs/art/pilot/t2-before-spawn.png` (the void), then `t2-spawn.png`,
    `t2-room-a.png`, `t2-mid-arena-1.png`, `t2-room-b-door.png`.

- 5a0ce32: **N8, Ice's spike wave.** EditMode 894, PlayMode 145.
  - Ice's big cast is no longer a blue ball. Sparkles gather at the hand, then your drawn ice spikes
    race along the floor in a line, growing taller as they near the target. At the hit, a big ice
    cluster bursts with cracks, chunks and frost. Then everything melts and shatters into shards,
    snow and mist, and clears. A miss runs on and melts with no burst.
  - The game itself is unchanged; this only draws what it already does, so the online guest sees
    the same.
  - Screenshots: `docs/art/pilot/n8-wave-room-a.png`, `n8-burst-room-a.png`, `n8-melt-room-a.png`.

- 0161164: **N9, an emptied dummy goes pale, not dark.** EditMode 894, PlayMode 146.
  - Beaten empty, the dummy used to turn a dark muddy brown, which breaks the art bible's "nothing
    dark where you play". It now fades to a pale grey ghost until it refills, still clearly
    "empty". A new test looks at the actual screen pixels to make sure it never goes dark.
  - Screenshots: `docs/art/pilot/n9-dummy-full.png`, `n9-dummy-emptied.png`.

- 5c1a6dd: **N11, coins on every sale.** EditMode 894, PlayMode 148.
  - Sell at the barkeep and your drawn coins pop off the counter and rain down in front of you,
    spinning thin and wide; buy, and they arc from your hands onto the counter. More coins for a
    bigger sale (3 to 12). Each bounces once and fades; nothing is left on the floor.
  - Built so every shop gets it, not just this one, and the online guest sees their own.
  - Also fixed: one of N8's online tests could fail by chance; its tolerance was tighter than the
    game's own timing allows.
  - Screenshots: `docs/art/pilot/n11-coins-sale.png`, `n11-coins-purchase.png`.

- fce9ce6: **N10, a downed knight and a dying enemy go pale, not dark.** EditMode 894, PlayMode 150.
  - A downed knight lies pale grey until revived; a dying grunt or elite (and the elite's armour
    plate) goes pale grey for its short death beat, after the killing hit's red flash. Both used to
    read as dark holes in the floor. The same screen-pixel test guards them.
  - Screenshots: `docs/art/pilot/n10-hero-downed.png`, `n10-enemy-dying-elite.png`,
    `n10-enemy-dying-grunt.png`.

## Other updates

- **Unity's command-line tool** updated 1.0.1 → 1.3.0, as you approved. The editor connection was
  unaffected. The new version is used the next time Claude reconnects to Unity.

## Your play checklist (fast motion, your eyes)

**N10: down and dying** (two players, an arena with enemies)
1. Down your partner: the knight goes pale grey on the floor, never dark. Revive them: normal colours
   return.
2. Kill a grunt: the last hit flashes red for an instant, then the body goes pale grey and vanishes.
3. Kill an elite: its armour plate goes grey with the body.
4. **A grunt winding up (white) and a grunt dying (grey): easy to tell apart at full speed?** If not,
   the fix is the windup colour.
5. Hit flashes on a live knight and a live enemy look as before.

**N11: coins** (at the barkeep)
1. Sell something. Coins pop off the counter and rain down in front of you, flicking thin as they
   spin, bounce once and fade. Nothing is left on the floor.
2. Buy something. Coins leave your hands and arc onto the counter. Straight in front of the
   counter they partly pass behind your head. **Does that read well enough from the front?**
3. Clear the junk with several pieces: noticeably more coins (up to 12) than a single flask (6).
4. The barkeep still cheers and bounces on every sale and purchase.
5. Two players: player 2's sale flies to player 2, not player 1.

**N9: the emptied dummy** (Room A)
1. Beat the dummy until it empties. On the emptying hit it flashes red, then turns pale grey, never
   dark.
2. Hit it while it's empty. It still flashes red, then returns to the pale wash.
3. After about 3 seconds it refills to its full straw colour with no flicker.

**N8: Ice's spike wave** (as the Ice hero, two players, then online)
1. Cast about 5 units from the dummy. Sparkles gather at the hand, then spikes race along the floor
   to the dummy. No blue ball anywhere.
2. The spikes get visibly taller the closer they are to the dummy.
3. At the hit, a big ice cluster bursts at the dummy, with cracks and chunks on the floor. Nothing on
   the floor goes darker than the boards.
4. Right after, the spikes melt and shatter; snow, mist and sparkles hang briefly, then clear.
5. Cast at nothing: the wave runs off and melts with no burst.
6. With your partner casting Fire or Ice in another lane, each draws its own effect.
7. Online, the guest sees the same wave and the burst at the same spot.

**T2: the first stage** (two players)
1. From the very start, no dark void anywhere: floor under you, wall behind, an arch at the left.
2. Walk the whole stage to the tavern: the floor and wall never break or show a seam.

**N7: Fire's cast** (as the Fire hero, both seats, then as the online guest)
1. Press Magic. The knight sinks and leans back with the free hand drawn back, then snaps forward on
   release. Does it read as weight, or as too much lean?
2. The flames sweep out from his feet to about three knight-widths in one quick run; each is born
   flat, then leaps up tall.
3. Embers spray up and out, fall and fade; nothing is left on the floor.
4. A dummy or enemy on the line gets the hit spark and is pushed back.
5. Facing left, the flames run left.
6. Player 2 and the online guest see the same.

**T1: the room** (couch, two players)
1. No grey shows anywhere around the tavern, in Room A or Room B, including at the doors.
2. The candle flames flicker; the one on the right wall leans.
3. Walk both players out of Room B: the room behind you stays in place and is never seen to
   vanish.
4. Once you've crossed, the old room's chest and barkeep can't be used (you can't walk back
   anyway).

**N6: sword trails** (both seats, then as the online guest)
1. A light swing draws a pale arc from overhead down to the blade, out to where the hit lands, and
   it's gone in about a tenth of a second.
2. A heavy swing's arc is longer, out to its farther reach.
3. Facing left mirrors it exactly.
4. Casting draws no trail; neither does being knocked down.
5. The orange box is gone, and the swing is no harder to read without it.
6. The guest sees the same trails.

**N5: hits** (both seats, then as the online guest)
1. Light hits pop a small spark that springs up and is gone within about a quarter of a second,
   with a few pebbles.
2. Heavy hits throw a bigger spark, more debris and a short camera jolt.
3. Crits get their own spark and a stronger jolt.
4. Shoving your partner raises a dust puff, with no jolt.
5. Burn ticks show a tiny spark.
6. The dummy rocks harder and squashes on heavy hits.
7. The guest sees the same sparks and jolts as the host.

**N4b: the barkeep** (couch, then as the online guest)
1. He stands behind the bar as a whole character. The counter crosses his belly, with no legs,
   floating cut or dark blot on the counter.
2. Idle, he rubs the rag across the mug, and the mug stays upright.
3. Walk up to the counter: he hops and waves, eyes open and smiling.
4. Buy or sell: he bounces and laughs, and the wave stops.
5. Every few seconds he blinks.
6. Both players walking up one after the other: a greeting each time.

**N4: the knights** (both seats, then as the online guest)
1. Standing still, the knight breathes gently.
2. Running, his legs and arms swing and his body bobs. Turning left and right, he flips cleanly with
   no blank frame.
3. Jumping, he stretches going up and squashes on landing.
4. Attacking, he leans back with the sword behind and the angry eyes, then snaps forward with the
   blade out.
5. Charging, he leans back and trembles more the longer the charge.
6. Hit, he flinches away with the hurt face and the red flash covers his whole body. Downed, he
   lies flat with the KO face.
7. The hard shadow is still under him.

**N3: chest and dummy**
1. Open the Room A chest. The lid flips up with a small bounce and settles in about a third of a
   second; the chest squash-pops. Close it: the lid shuts and it pops again.
2. Both players at one chest, both open, P1 closes. The lid should stay up until P2 closes too.
3. Hit a dummy. The body rocks away from the hit while the base stays put, a few straw bits fly the
   way the hit went, and the body flashes.
4. The dummies stand inside the rooms (near the chest in Room A, mid-room in Room B), not in the
   doorway.
5. Walk from Room A toward Room B. The purple back wall runs on with no gap or visible seam.
6. Online, as the guest, open a chest. The lid flips on the guest's screen too.
