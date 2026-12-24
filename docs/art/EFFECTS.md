# Effects

What each effect shows and the rules it follows. Timings are in simulation steps, 60 a second, and a hero is 2
world units (u) tall. Prompts and sheets: `ArtSource/effects/brief.md`. How a spell is built: `docs/SYSTEMS.md`.

**Less is more.** Start sparse, grow by size, and add loose pieces late and few.

## Weight comes first

Every effect and impact must feel heavy.

1. **Anticipation, then release.** The caster leans back, magic gathers in the hand, and it bursts out. All of it plays
   inside the attack's own startup (a press cast 10 steps, the aura 16), so art never delays a hit.
2. **Squash and stretch.** A projectile stretches in flight and squashes on impact.
3. **Debris falls.** Sparks, shards and chunks fall. Light and smoke rise or fade.
4. **The receiver reacts:** a hurt pose, a flash and a squash on top of the knockback and hitstop the simulation gives.
5. **The show scales with the hit.** The flash and the camera shake (0.2 s at most) belong to hits that freeze for 3 or
   more steps, crits and boss slams. The hit event fires the shake, so both PCs play it.
6. **Follow-through.** Nothing stops dead: it melts, shatters or settles.

**The eight beats of a big moment:** charge in the hand; many pieces, not one; each bigger as it nears the target;
smaller ones fanned out at the sides; touch the world (pale cracks, chunks); one big finish; break up; linger.

**Ice's cast is a spike wave.** The simulation's bolt is its leading edge, at 14 u/s down one lane. Spikes pop up behind
it, and on the hit come the cracks, the cluster, the melt and the frost. It reads apart from Earth's wall by shape and
colour: blue spikes that travel, a brown wall that stays.

### Weapon trails

A trail traces the tip of the weapon through the swing and builds a strip from it, reaching almost to the hilt. The
strip carries a tiling slash texture times a mask that pans toward the centre, and its tail fades out. It shows the
reach the simulation hits with (1.6 u light, 2.0 u heavy); if blade and hitbox disagree, fix the animation.

## 1. How they are made

Most effects are single drawings that Unity's particles move, scale, spin and fade. **Fire and Air are drawn alive:** a
burst and a ground rush, eight moments each, played once and overlapping so that no two match, breaking up into smoke or
wisps and never fading.

## 2. Rules

1. Outline only solid things: rocks, ice, the heart. Flames, wind, dust and light are flat shapes with no outline.
2. Flat colour, one shade, a bright core. Only light may fade softly.
3. An element's effects use its palette and shapes (ART_BIBLE §5).
4. Nothing left on the ground is darker than the floor or outlives the effect, except Fire's smoke and the floor marks below.
5. No steady ring with a vertical beam: that is loot's. The aura is a ring, but huge, brief and made of element pieces.
6. Nothing covers a grounded shadow for longer than a flash.
7. Draw facing right. The game mirrors it.
8. Every effect starts from a simulation event that both PCs see.

## 3. Per element: the Magic kit (D39, D46) and statuses (D40)

| | Fire | Ice | Earth | Air |
|---|---|---|---|---|
| **Signature cast** (press) | Flames erupt along the ground in a line **3.2 u ahead** (1.6 hero heights). Builds over 10 steps (0.17 s), burns for 4, then dies down in about 0.4 s. Hits up to 3. | A **spike wave along the ground** travels down the caster's lane at **14 u/s** (7 hero heights a second), spikes growing as they near the target, and ends in a spike cluster on its one target (the eight beats above; mechanically D46's bolt). | A short wall of rocks **erupts 1.6 u ahead**, builds over 14 steps (0.23 s), stands for 4, then crumbles in about 0.3 s into pale dust. Hits up to 3. | A curling gust sweeps **2.4 u ahead** and lifts enemies skyward (launch speed 11). Hits up to 4. |
| **Aura** (stick down + press) | A ring of flames bursts outward along the ground to **2.6 u radius** (1.3 hero heights), then fades. Seen from the side, the circle is a flat ellipse on the floor. It expands in about 0.25 s and fades in 0.3 s. | A frost nova: shards and frost puffs spread outward to the same radius. | A shockwave: rock chunks pop up in a widening ring, then fall. | A whirlwind: swooshes spin outward around the caster. |
| **Leap** (press in the air) | A burst of flame under the feet at liftoff, then a short ember trail that follows the rise. | A burst of shards at liftoff, then a frost trail. | A burst of rock chips at liftoff, then a dust trail. | A burst of wind at liftoff, then a swirl trail. |
| **Status on the target** (players too, D40) | **Burn, 3 s**: small flames on the body and rising embers, with a flare on each damage tick (every 0.5 s). | **Chill, 3 s** (movement ×0.55): a frost crust at the feet, flakes drifting, and a cool tint on the sprite (engine side). | **Stun, 0.75 s** (a property of the hit, not a lasting mark): small pebbles orbit above the head. | **Launch** (a property of the hit): a swirl under the target as it rises. |
| **Hit spark** (casts and infused weapons) | A burst of flame tongues and embers, about 0.15 s | Shards bursting outward | Rock chips and a dust puff | A tight swoosh burst |

## Evolutions (D63): a better weapon, a grown spell

**Five looks for each spell.** The equipped weapon's quality rank picks the look, a new one
every second rank: any weapon, **Rusty, Clean, Pristine, Mythical**, each about 1.7 times better loot. The ranks are data.

**Every spell grows in the same ways, and never in move, timing, hits or reach:**
- **It gets bigger**, up to the size it had before: Fire, Earth and Air grow taller. Ice
  grows more spikes, and even at look 5 has fewer than before: gear makes them taller, never more.
- **The floor remembers it** for 3–4 seconds. A stronger look's mark starts hotter, then cools through the weaker ones.
- **Pieces fly out in every direction:** none at first. What flies can change, not only how many.
- **A second colour creeps in,** in Fire and Earth: one piece near the caster, then more of them.

| Look | Fire: hotter | Ice: colder | Earth: richer | Air: stormier |
|---|---|---|---|---|
| **1** | Charred floor | A frosted path | Cracked, dusty ground | A swept swirl; **no leaves** |
| **2** Rusty | Sparks | **A couple of shards**, and never more | Stone chips | Only bigger; still no leaves |
| **3** Clean | One blue-tipped burst; a glowing burnt floor | **Snowflakes**; slick blue ice | One rock with an emerald; the cracks shine green | A paler swirl on the floor |
| **4** Pristine | Every burst blue-tipped; twice the sparks; the glow holds longer | More snowflakes | **Rubies** join: a gem in every rock, and among the chips | **2 leaves** |
| **5** Mythical | Blue throughout, blue sparks; a white-hot floor | The most snowflakes; mirror-white ice. **No purple anywhere** | **Diamonds** join: gems throughout, small ones along the cracks | 5 leaves and **2 lightning bolts**, the only lightning there is; a yellow swirl |

| Size by look | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|
| Fire's flames, Earth's stones and Air's gusts, share of their full size | 55% | 66% | 77% | 88% | 100% |
| Ice's spikes over its full reach / small ones beside each / clusters in the finish | 4 / 0 / 1 | 5 / 1 / 1 | 6 / 1 / 2 | 8 / 2 / 2 | 10 / 2 / 3 |

**Rules for a floor mark:**
- **It is only for show.** It never hurts anyone, so it cools fast: hot for under a second, glowing for one or two.
- **Shadows fall on it** (D14), and no part larger than a crack is darker than 40% brightness. Measured on the
  tavern floor: a shadow stays half as bright as the ground around it on all three of Fire's marks.
- **It is flat colour with a ragged edge:** no glow, no bloom, never a ring.
- **One drawing is every stage of it:** three greys, light edge, mid inside, dark cracks. The game swaps each grey for
  a colour and moves the colours as it cools. The files hold them as white, half grey and black.

| Edge / inside / cracks | Looks 1, 2 (and every mark's end) | Looks 3, 4 start at | Look 5 starts at |
|---|---|---|---|
| Fire | `#CE7A3C` `#B46E42` `#9C5C38` | `#CE682C` `#C4421E` `#FFCE60` | `#FF9630` `#FFE28C` `#FFFFF4` |
| Ice | `#E4F6FF` `#BFE4F5` `#8CC6E4` | `#D4F1FF` `#8CCBEE` `#F2FCFF` | `#FFFFFF` `#D6F2FF` `#7FB8E8` |
| Earth | `#D9A066` `#BE7F4A` `#9A623A` | `#D9A066` `#B87A46` `#3FD37A` | `#E0AC72` `#B87A46` `#7DF0A8` |
| Air | `#F2C08C` `#E4A468` `#F7DDBB` | `#F5CFA2` `#DDA26E` `#E6FBFF` | `#FFE08A` `#D99E6C` `#FFC928` |

**The second colour needs no new drawings,** except Air's lightning: `ArtSource/evolve_casts.py` colours look 1's.

| Kit | One piece, then every piece (looks 3, 4) | Look 5 |
|---|---|---|
| `effect/fire` | blast-tips | blast-blue · rush-blue · ember-blue |
| `effect/earth` | rock-a-gem · pillar-a-gem (emerald) · rock-b-gem · pillar-b-gem (ruby) · pebble-emerald · pebble-ruby | rock-a · rock-b · rock-c · pillar-a · pillar-b, all `-gems` · pebble-diamond |

**Air's lightning** is two of `bolt-a/b/c` a cast, each shown once for 0.2 s: leaves are the particles, never tiny bolts. The arcs and static stay in `ArtSource/`, unused.

## 4. The rest

| Effect | What it shows |
|---|---|
| Hit sparks | Light: a small white-yellow star. Heavy: bigger, with speed lines. Crit: the biggest, sharpest star, never a skull. About 0.12 s |
| Dust | Pale puffs at jump-off, landing and hard turns. About 0.3 s |
| Drop glow | A soft ring under the item, plus a beam at the top of the ladder. Greys tinted by `QualityColors` |
| Level-up | A starburst round the hero, then rising sparkles. About 1 s |
| Revive heartbeat | An outlined heart beating every 45 steps. A press on the beat gives a big bright pulse, a rushed one a small dim one; silence dims it |
| Stars when down | Chunky gold stars circle the head until the revive, a fifth of a hero's height |
| Empty mana | A sputter of grey-lilac smoke at the hand. About 0.3 s |
| A sale's coins | They pop up one after another and arc across the counter, spinning |

## 6. Kits

One slot per kit, because a kit is redrawn together. Files: `ArtSource/effects/<kit>/AI/<kit>-<piece>__ai_v1.png`.
What each holds is in its folder and in `MANIFEST.csv`. Unused drawings stay in `ArtSource/` as a record.

**Canvases** (transparent, the piece fills about 85%): 256 × 256 for small particles; 512 × 512 for most; 1024 × 512
for long pieces; 512 × 1024 for tall ones; 512 × 128 for the slash strip and mask, which tile with no margin. Fire's
frames keep their cells: blast 384 × 512, rush 768 × 256. Spikes and the cluster stand on the bottom edge, centred: that is
where they leave the floor.
