# Effects: what each shows, for how long, and what it is built from

**v0 · 2026-09-24 · Art lane.** Covers ROADMAP M9's effect list: hits per element, the four
signature casts, aura, leap, statuses, level-up, and the revive heartbeat, plus the drop glow
and the melee basics. Timings and sizes come from the game data: **60 steps a second**, and
**a hero is 2 world units (u) tall**. Prompts: `ArtSource/effects/brief.md`.

---

## Weight comes first (Michael, 2026-12-03)

Michael's direction, taken from the classic Disney animation principles: **every effect and every
impact must feel like it has weight.** Read everything below through these rules. Where a v0 entry
falls short of them, these rules win.

### The six rules

1. **Anticipation, then release.** Every cast and heavy swing gathers before it fires. The caster
   leans back while charging and leans forward on release. The magic gathers in the hand quickly
   and bursts out on the cast.
   - The windup already exists in the simulation: every attack and cast has startup steps. The
     press cast has 10 (0.17 s) and the aura has 16.
   - The lean-back plays inside that window and never longer, so the art never delays a hit.
2. **Squash and stretch.** A projectile stretches along its flight and squashes on impact. A burst
   squashes before it pops. Bible §8 asks the same of the characters.
3. **Debris falls.** Sparks, embers, shards and chunks fly off and **fall** under a little gravity.
   Light and smoke do not fall: they rise or fade.
4. **The receiver reacts.** Every hit pushes its target back a little.
   - The simulation already does the push: each attack carries a knockback speed (3–12) and a
     hitstop, a freeze of 1–4 steps on contact.
   - The art sells it with a hurt pose, a flash, and a squash on the target.
5. **The show scales with the hit.** A light jab gets a small spark. The biggest finish (a flash and
   a camera shake) is kept for the heaviest hits:
   - the ones the simulation already freezes for 3 or more steps: heavy, charged heavy, the
     launcher, and the aura;
   - crits;
   - boss slams.

   If everything shakes, nothing feels heavy, and two players and a crowd must stay readable. Keep
   shakes short (≤ 0.2 s). A shake is fired by the simulation's hit event, never by an animation,
   so both machines play it online.
6. **Follow-through.** Nothing stops dead. An effect lingers and dissolves: it melts, shatters, or
   settles into mist, dust, or sparkles.

### The eight beats: the template for a big moment

Michael's ice example is the template for each element's biggest moment. M9 writes each element's
version from it.

| Beat | Michael's ice example | The principle |
|---|---|---|
| 1. Charge | Gather magic in the hand quickly; burst out on the cast | Anticipation |
| 2. Many, not one | Spikes pop out of the ground instead of one icicle | Volume |
| 3. Grow | Each spike is bigger the closer it is to the enemy | The effect builds toward the hit |
| 4. Fan out | Smaller spikes on the sides, tilted outward | Secondary shapes |
| 5. Touch the world | Crack the ground around the enemy; kick up little chunks | The impact lands somewhere |
| 6. Big finish | A huge cluster around the enemy; a flash and a camera shake | The peak (rule 5 decides which moves get it) |
| 7. Break up | Melt the spikes from the top and break them into shards | Follow-through |
| 8. Linger | Snow, mist, and tiny sparkles in the air | The tail |

**Cracks stay pale.** Beat 5 must not break rule 4 of §2 below (nothing on the ground darker than
the floor), because the grounded shadow is the game's depth cue. Draw cracks as bright lines: frost
white, glowing ember, or pale stone. They fade with the effect.

**Decided (Michael, 2026-12-03): Ice's signature cast is a spike wave along the ground.** It is a
look, not a new move. It works exactly as D46's bolt does:
- it travels down the caster's lane at 14 u/s;
- it hits its one target for low damage;
- it chills.

What changes is the art. The simulation's bolt is the wave's leading edge, and the wave plays the
eight beats:
- spikes pop up behind the edge as it travels, growing as they near the target, with small spikes
  fanned out on the sides;
- on the hit come pale cracks and the cluster, then the melt, the shards, and the frost.

The flash and camera shake still follow rule 5, so the wave gets them only on a crit. If the target
is off the ground, the cluster erupts up to reach it. Earth's rock wall also rises from the
ground: the two read apart by shape and colour (ice-blue spikes that travel, a brown wall that
stays put).

### Weapon trails (Michael, 2026-12-03)

Trails replace §4's drawn crescent arcs for every swinging weapon:
1. **Trace the tip.** Follow the tip of the weapon through the whole swing. The rig's weapon bone
   gives its position every frame.
2. **Make an arc.** Build it around the tip's path, reaching almost down to the hilt.
3. **Turn it into a mesh** (a strip), so a texture can go on it.
4. **Fade the tail.** Paint the alpha to 0 at the start of the swing and blend it in toward the
   blade.
5. **Texture it.** Tile a slash texture and multiply it by a mask that pans along the strip and
   flows to the centre.

What this changes:
- **The trail shows the reach the simulation hits with:** 1.6 u for light hits and 2.0 u for heavy
  ones. If a blade and its hitbox disagree, the hitbox wins and the animation is fixed (rule 2).
- **The `effect/melee` kit shrinks.** Five crescent drawings (arc-level, arc-down, arc-up,
  arc-heavy, arc-launcher) become one tileable slash texture and one mask. A tileable strip is also
  easier for ChatGPT to draw consistently than five matching crescents.
- **A projectile gets a trail along its flight path,** such as an arrow. Nothing
  swings, so there is no tip to trace.

### Fire's cast is not a fireball

Michael's fireball tips still apply to Fire's ground line of flames:
- the caster leans back through the 10-step windup and forward on release;
- embers spray out and fall;
- targets are pushed back (the cast's knockback is already 4).

---

## 1. The approach: a sprite kit that Unity animates

ChatGPT draws single images well, but not a loop that stays the same from frame to frame. So **most
effects are a kit of single drawings** (shards, rocks, swooshes, sparks) that **Unity's particle
systems move, scale, spin and fade**. A hand redraw replaces the drawings; the motion stays.

**Fire is drawn alive instead** (Michael, 2026-12-12: the kit's flames look like repeating images). A
burst and a ground rush are each drawn at eight moments of one life. Each plays once, the next starting
before the last has gone, so no two match at any moment, and they break up into smoke, never fade.

---

## 2. Rules for every effect

1. **Outline only solid things:** rocks, ice, the heart. Flames, wind, sparks, dust and light are
   flat shapes with no outline (bible §5, SF5).
2. **Flat colour, one shade, a bright core.** Only light (glows, beams, flashes) may fade softly;
   nothing else uses a gradient.
3. **Element effects use their element's palette and shapes** (bible §5).
4. **Nothing an effect leaves on the ground is darker than the floor, or outlives the effect.**
   No scorch marks, craters, or dark cracks (bible §4: nothing dark in the play band). Fire's smoke
   is dark, so it lifts off the floor and is gone with the effect.
5. **No ground effect is a steady ring with a vertical beam.** That shape belongs to loot
   (bible §5). The aura is a ring too, but it is huge, lasts half a second, and is made of
   element pieces. The loot ring is small, steady, and plain light.
6. **No effect covers a grounded shadow for longer than a flash.**
7. **Draw everything facing right**; the game mirrors it for the left.
8. Every effect fires from a simulation event both machines see. That is M9's side (online).

---

## 3. Per element: the Magic kit (D39, D46) and statuses (D40)

| | Fire | Ice | Earth | Air |
|---|---|---|---|---|
| **Signature cast** (press) | Flames erupt along the ground in a line **3.2 u ahead** (1.6 hero heights). Builds over 10 steps (0.17 s), burns for 4, then dies down in about 0.4 s. Hits up to 3. | A **spike wave along the ground** travels down the caster's lane at **14 u/s** (7 hero heights a second), spikes growing as they near the target, and ends in a spike cluster on its one target (the eight beats above; mechanically D46's bolt). | A short wall of rocks **erupts 1.6 u ahead**, builds over 14 steps (0.23 s), stands for 4, then crumbles in about 0.3 s into pale dust. Hits up to 3. | A curling gust sweeps **2.4 u ahead** and lifts enemies skyward (launch speed 11). Hits up to 4. |
| **Aura** (stick down + press) | A ring of flames bursts outward along the ground to **2.6 u radius** (1.3 hero heights), then fades. Seen from the side, the circle is a flat ellipse on the floor. It expands in about 0.25 s and fades in 0.3 s. | A frost nova: shards and frost puffs spread outward to the same radius. | A shockwave: rock chunks pop up in a widening ring, then fall. | A whirlwind: swooshes spin outward around the caster. |
| **Leap** (press in the air) | A burst of flame under the feet at liftoff, then a short ember trail that follows the rise. | A burst of shards at liftoff, then a frost trail. | A burst of rock chips at liftoff, then a dust trail. | A burst of wind at liftoff, then a swirl trail. |
| **Status on the target** (players too, D40) | **Burn, 3 s**: small flames on the body and rising embers, with a flare on each damage tick (every 0.5 s). | **Chill, 3 s** (movement ×0.55): a frost crust at the feet, flakes drifting, and a cool tint on the sprite (engine side). | **Stun, 0.75 s** (a property of the hit, not a lasting mark): small pebbles orbit above the head. | **Launch** (a property of the hit): a swirl under the target as it rises. |
| **Hit spark** (casts and infused weapons) | A burst of flame tongues and embers, about 0.15 s | Shards bursting outward | Rock chips and a dust puff | A tight swoosh burst |

---

## Evolutions (D63): a better weapon, a grown spell

**Fire's looks are in the game, but look I is being redrawn (§1); II and III follow once Michael likes it.**
The ranks, and the other three elements' looks, are still proposals.
The equipped weapon's quality rank picks the look:

| Look | Lowest rank | Ordinary enemies' drops this good or better (Normal), test stage 1 / stage 2 |
|---|---|---|
| I (today's) | none, or no weapon | all |
| II | Shiny | 45% / 80% |
| III | Legendary | 0% / 27% |

- **The odds are the catch.** On today's test numbers both looks arrive within the first chapter. Real
  stages have no loot numbers yet: set them so look III stays a late moment, or raise its rank.
- **The ranks are data: the lowest rank for each look.** Mythical, and Godly when it comes, then keep
  look III without anything naming a top rank.

**What a look changes, and what it never does:**
- **The same spell:** same move, timing, hits and reach, over in the same time. D63's two curves set
  its size and how many pieces fly. A look sets only the drawings and the layers.
- **Each look adds one step.** II redraws the pieces and adds a layer. III redraws them again and
  adds a **crown** (one big piece at the peak) and a **second wave** (lower, a beat later).
- **Hotter means a bigger pale core, never light.** No glow, bloom or halo. Shapes and colours stay
  the element's own (§3, bible §5), and never take the rank's colour: that belongs to loot.
- **It gets denser, not bigger.** Only the crown breaks look I's outline, for at most 15 steps
  (0.25 s). The test: two players cast look III into a group, and in a still frame both heroes and
  every enemy's windup can be found at once. If not, the second wave goes first.

| | Look II adds | Look III adds |
|---|---|---|
| **Fire** | **Hotter.** Bigger pale cores; tongues fork into hooked tips. *Layer:* licks, small curls torn off the tips, rising. | **Twin flames.** Tongues twist in pairs around one pale core, with deep red flames behind. *Crown:* a fan of five tall flames at the line's far end. *Second wave:* a low row of flames runs the line as the first dies. |
| **Ice** | **Sharper.** Clear crystals with frost-white tips, some double-pointed. *Layer:* needle frost between the spikes, so the wave is one unbroken ridge. | **A breaking wave.** Spikes curve toward the target. *Crown:* the cluster opens in two tiers like a flower, low in front so the target still shows. *Second wave:* short spikes chase the first. |
| **Earth** | **Denser.** Rough rocks become square-cut columns with pale sand bands. *Layer:* a skirt of rubble along the wall's foot. | **A rampart.** Columns lock into one stepped wall with pale ore seams. *Crown:* a split slab thrusts up through the middle. *Second wave:* a lower row rises behind the wall. |
| **Air** | **Stronger.** Swooshes double into paired ribbons with more teal-grey edge. *Layer:* small curls peel off them, carrying more leaves. | **A whirlwind.** More teal-grey again, never more white, so it reads on a bright sky. *Crown:* three stacked spirals, widening upward, where the targets lift. *Second wave:* a thinner gust follows. |

**Each look is its own kit and slot** (§6), named like look I's pieces, so the game swaps a folder and
adds the new pieces. Fire is first; the others wait until Michael has seen it in the game.

---

## 4. Melee and movement (no element)

| Effect | What it shows | Timing, size |
|---|---|---|
| **Slash arcs**: Light 1–3 *(retired 2026-12-03: tip-traced trails, see "Weapon trails")* | A crescent swipe, pale white with a faint tint, facing right. Three shapes: level, down-diagonal, up-diagonal. | Visible during the 4-step damage window (0.07 s) plus a 0.1 s fade; reach 1.6 u |
| Heavy, charged Heavy *(retired, as above)* | A wider, thicker crescent | 6-step window; reach 2.0 u |
| The L-L-H launcher *(retired, as above)* | A rising crescent that sweeps upward | Launches (speed 9) |
| **Kinetic hit sparks** | Light: a small white-yellow star. Heavy: bigger, with speed lines. **Crit: the biggest, sharpest star.** Not a skull, which is Castle Crashers' mark. | About 0.12 s |
| **Movement dust** | Pale puffs at jump-off, landing, and hard turns. Never dark. | About 0.3 s |

---

## 5. Loot, progression, and co-op

| Effect | What it shows | Notes |
|---|---|---|
| **Drop glow** (GAME_DESIGN §5.4) | A soft ring of light on the ground under the item, plus a **vertical beam** at the top of the ladder. Faint at low ranks, a real light source at the top. | **Greyscale drawings, tinted at runtime by `QualityColors`**, so one texture serves every rank. The pop and bounce are motion, not art. |
| **Level-up** | A bright starburst around the hero, then rising sparkles | About 1 s. Not a ring-and-beam. |
| **Revive heartbeat** (D31) | A heart above the downed partner, beating every 45 steps (0.75 s). A press **on the beat** gives a big, bright pulse; a **rushed** press a small, dim one. Silence dims the heart. | The heart has an outline (it is a solid object); the pulses are light. |
| **KO stars** (D64) | Chunky gold stars circle a downed player's head until the revive, on every display | One outlined drawing, about a fifth of a hero's height. The game sets the number, the circling and the spin. |
| **Mana fizzle** (D39: an empty pool) | A sputter of grey-lilac smoke at the casting hand | About 0.3 s |

---

## 6. The kits: slots, pieces, sizes

One slot per kit, because a kit is redrawn together (PROVENANCE §5). Files:
`ArtSource/effects/<kit>/AI/<kit>-<piece>__ai_v1.png`.

| Slot | Pieces |
|---|---|
| `effect/fire` | flame-tongue-a · flame-tongue-b · flame-tongue-c · flame-burst · ember · burn-flame · spark · blast and rush (8 frames each) |
| `effect/fire-2` · `effect/fire-3` | the cast's looks II and III: flame-tongue-a · flame-tongue-b · flame-tongue-c · flame-burst · ember · flame-lick-a · flame-lick-b, and for III flame-crown |
| `effect/ice` | spike-a · spike-b · spike-c · spike-cluster · floor-crack (pale) · ice-chunk · shard-a · shard-b · shard-c · frost-puff · snowflake · frost-crust · spark |
| `effect/earth` | rock-a · rock-b · rock-c · pillar-a · pillar-b · dust-puff · pebble · spark |
| `effect/air` | swoosh-a · swoosh-b · swoosh-c · spiral · leaf · speed-line · spark |
| `effect/melee` | slash-strip · slash-mask · hit-light · hit-heavy · hit-crit · dust-a · dust-b |
| `effect/loot` | glow-ring · glow-beam · sparkle-a · sparkle-b *(greyscale)* |
| `effect/feedback` | levelup-burst · sparkle-rise · heart · heart-pulse · fizzle-puff · ko-star |
| `effect/tavern` | candle-flame-a · candle-flame-b · dust-mote *(the castle tavern's room life; the hearth reuses `effect/fire`)* |
| `effect/coins` | coin · coin-edge *(a sale's coins: they pop up and fall, spinning; every shop uses them)* |

**Retired drawings (2026-12-03).** Their files stay in `ArtSource` as a record, and nothing in the
game uses them:
- **`effect/melee`'s five arcs** (`melee-arc-level`, `-down`, `-up`, `-heavy` and `-launcher`,
  `__ai_v1`). Tip-traced trails replace them ("Weapon trails"), textured by `slash-strip` and
  `slash-mask`.
- **`effect/ice`'s bolt** (`ice-bolt__ai_v1`). Ice's cast is a spike wave now (D46 amended).

**Canvas sizes** (transparent; the piece fills about 85%):
- **256 × 256:** small particles: ember, snowflake, leaf, pebble, sparkles, sparks, hits, the ice
  chunk, the flame licks, the candle flames, the dust mote, the coins and the KO star.
- **1024 × 512:** long horizontal pieces: the speed line, the spike cluster and the floor crack.
- **512 × 1024:** tall pieces: the glow beam and spike-a.
- **512 × 128:** the slash strip and its mask. They are tiling textures: no margin, and they
  repeat seamlessly left to right.
- **512 × 512:** everything else. Fire's frames keep their grid cell: blast 384 × 512, rush 768 × 256.
- **Spikes and the cluster stand on the bottom edge of their canvas**, centred left to right. Their
  pivot is the base, where they burst out of the floor.

Effects are shown at gameplay size, never in the hero panel, so these canvases are generous.
