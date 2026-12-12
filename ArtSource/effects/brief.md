# Brief: effect kits (`effect/<kit>`)

**What:** the drawings every effect is built from. Unity animates them (`docs/art/EFFECTS.md`
§1), so each prompt asks for **separate still pieces on one sheet**. Fire's burst and rush are the
exception: frames of one life.
What each effect does, how long it lasts, and its rules: `docs/art/EFFECTS.md`.

**Before you start:** SF5 (the four casts) must be approved. The element kits attach it.

**Pipeline:** save each sheet into the inbox `ArtSource/_raw/` (`fire.png`, `ice.png` and so
on). The Art lane cuts each piece onto its canvas (EFFECTS.md §6) with `ArtSource/cut_sheets.py`, as
`effects/<kit>/AI/<kit>-<piece>__ai_v1.png`, and sends back a contact sheet for approval.

**The shared rules, already written into each prompt:** facing and moving right; outlines only
on solid things (rock, ice, the heart); flat colour, one shade and a bright core; nothing dark on
the ground; no rings with vertical beams.

---

## Fire (`effect/fire`, 7 pieces)

**Attach:** your approved SF5.

```
A sheet of separate fire effect pieces for a side-scrolling action game, matching the fire in
the attached image exactly. A 4x2 grid of equal cells, one piece per cell, each piece centred
with clear empty space around it, no piece touching another:
Top row: (1) a tall licking flame tongue, (2) a second flame tongue leaning right, (3) a short
wide flame tongue, (4) a round burst of flame exploding outward.
Bottom row: (5) a single glowing ember, (6) a small flame that could sit on a character's
shoulder, (7) a spark: a small burst of flame shards and embers, (8) leave empty.
Colours: red-orange (#FF4A1C) flames, pale yellow-white (#FFF1B0) hot cores, deep red (#9E1B0F)
shadow tone. Style: bold flat graphic shapes with no outline, one hard-edged shade, bright
cores, no gradients, no smoke, nothing on the ground.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

## Fire, look II (`effect/fire-2`, 7 pieces)

**What:** Fire's cast when the equipped weapon reaches look II's rank (EFFECTS "Evolutions"): hotter
flames, and licks that tear off the tips.
- **Pieces 1–5 replace look I's, so they keep its poses and proportions.** The game swaps the whole
  set, and the line keeps its length and height.
- **The check after cutting:** each tongue has more pale core than look I's, and more deep red along its
  outer edge, so it stands out on the tavern's orange floor. Look at it there, at gameplay size.

| Tongues a / b / c | Look I | Look II | Look III |
|---|---|---|---|
| Pale core, of the whole tongue | 13 / 19 / 20% | 22 / 23 / 28% | 22 / 21 / 19% |
| Deep red, of its outer edge | 27 / 26 / 26% | 46 / 36 / 30% | 54 / 35 / 38% |


**Files:** save the sheet as `fire-2.png`. The pieces are `effects/fire-2/AI/fire-2-<piece>__ai_v1.png`:
`flame-tongue-a`, `-b`, `-c`, `flame-burst`, `ember`, `flame-lick-a`, `flame-lick-b`.

**Attach, in this order:** (1) your approved fire sheet, `ArtSource/effects/AI/_raw/fire.png`; (2)
your approved SF5, `ArtSource/_style/AI/_raw/sf5.png`

```
A sheet of separate fire effect pieces for a side-scrolling action game. It is a stronger, hotter
version of the fire in the first attached image: the same spell, grown. Keep that sheet's style,
colours, poses and proportions. A 4x2 grid of equal cells, one piece per cell, each piece centred
with clear empty space around it, no piece touching another:
Top row: (1) a tall licking flame tongue, its top forked into two hooked tips; (2) a second flame
tongue leaning right, with hooked tips; (3) a short wide flame tongue with a row of small hooked
tips; (4) a round burst of flame exploding outward in hooked points.
Bottom row: (5) a single ember; (6) a small curl of flame, torn loose and flying up, like a
comma; (7) a second, thinner curl of flame, curling the other way; (8) leave empty.
Hotter means the pale core is twice as big as in the first image and fills about a third of each
flame. Every flame keeps a clear deep red edge along its lower and outer sides, so it stands out on
an orange floor.
Colours: red-orange (#FF4A1C) flames, pale yellow-white (#FFF1B0) hot cores, deep red (#9E1B0F)
shadow tone, and no other colours. Style: bold flat graphic shapes with no outline, one hard-edged
shade, no gradients, no glow, no halo, no smoke, nothing on the ground.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

## Fire, look III (`effect/fire-3`, 8 pieces)

**What:** Fire's cast at look III's rank: twin flames, and a crown that bursts at the line's far end.
The second wave reuses piece 3, so it needs no drawing of its own.
- **Pieces 1–5 keep look I's poses and proportions,** as in look II. It is told apart by its twist and
  its crown, not by a hotter core.
- **The twist blurs when the flames overlap** at gameplay size, so look III's line wants its tongues
  spaced wider than look I's.
- **The crown is the only tall piece.** It shows for 0.25 s at most, so it can be the boldest shape.

**Files:** save the sheet as `fire-3.png`. The pieces are named like look II's, plus `flame-crown`.

**Attach, in this order:** (1) your approved look II sheet, `fire-2.png`; (2) your approved fire
sheet, `ArtSource/effects/AI/_raw/fire.png`

```
A sheet of separate fire effect pieces for a side-scrolling action game. It is the final, strongest
version of a fire spell: the first attached image is the version before it, and the second is the
first version. Keep their style, colours, poses and proportions. A 4x2 grid of equal cells, one
piece per cell, each piece centred with clear empty space around it, no piece touching another:
Top row: (1) a tall flame made of two tongues twisted around each other like a rope, with hooked
tips; (2) a second twisted pair of flames, leaning right; (3) a short wide row of small twisted
flames; (4) a round burst of flame exploding outward in paired, hooked points.
Bottom row: (5) a single ember with a small tail of flame; (6) a small double curl of flame, torn
loose and flying up; (7) a second, thinner double curl, curling the other way; (8) the crown: five
tall flames fanning out from one base, the middle one tallest, like a crown of fire.
Each twisted pair shares one large pale core, which fills about a third of the piece. Behind each
pair stands a plain deep red flame shape, showing all along its outer edge, so the piece stands out
on an orange floor. Keep the shapes large and few, so they still read when small.
Colours: red-orange (#FF4A1C) flames, pale yellow-white (#FFF1B0) hot cores, deep red (#9E1B0F)
shadow tone, and no other colours. Style: bold flat graphic shapes with no outline, one hard-edged
shade, no gradients, no glow, no halo, no smoke, nothing on the ground.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

## Fire burst, drawn alive (`effect/fire`, round 2, 8 frames)

**What:** one burst of fire drawn at eight moments of its life, so it changes shape as it burns (EFFECTS §1).
The game plays it three or four times down the cast's line, each a beat after the last.
- **Cut by the grid, never piece by piece:** every frame keeps the sheet's scale and ground line.
- **Check it playing at 15 frames a second,** at gameplay size, on the tavern floor and against its wall.
- **The stronger looks** are these frames in other colours (`ArtSource/evolve_casts.py`).

**Files:** save the sheet as `fire-blast.png`.

**Attach, in this order:** (1) your approved fire sheet, `ArtSource/effects/AI/_raw/fire.png`; (2) your
approved knight, `ArtSource/_style/AI/_raw/sf1.png`

```
A sprite sheet for a side-scrolling action game: one burst of fire, drawn eight times as it is born,
burns and dies. A 4x2 grid of equal cells, read left to right, top row first. It is the same single
burst a moment later each time, so each drawing grows out of the one before it, but its outline is
different in every drawing.

The first attached image gives only the colours and the flat, crisp finish: do not copy its shapes.
The second attached image is the hero who casts it: the fire must look drawn by the same hand, with
shapes as big, simple and chunky as his.

The wildness comes from one big, lopsided, billowing shape that rolls, curls and tears apart. Fat
round lobes tumble over each other, with a few thick hooked curls whipping off them. Never a row of
separate pointed tongues, never a campfire, never a neat teardrop, never lots of small detail.

Top row:
(1) Born: a small, tight ball of fire, nearly all pale core, with two short hooked tips. It is about
a third as wide as the cell.
(2) Swelling: a fat, round ball, twice as big, half of it pale core, with three thick curls whipping
off the top and the right.
(3) At its biggest: it nearly fills the cell, lopsided and bulging to the right, with heavy lobes
rolling over each other. The first two or three round holes open on its left side, showing dark
smoke inside.
(4) Burning through: just as big, but the holes have grown and joined. Thick curling bands of fire
wrap around round balls of dark smoke. The pale core is left only on the right side.
Bottom row:
(5) More smoke than fire: a cluster of round, dark smoke balls of different sizes, with fat crescents
of flame hugging their top and right edges, and one curl of flame torn off and flying up.
(6) Smoke: the cluster has lifted clear of the ground. Only three or four thin crescents of flame are
left on it, with a few round ember dots around it.
(7) Breaking up: five or six separate round smoke puffs, big and small, drifting up and apart, with a
few ember dots.
(8) Almost gone: three or four small smoke puffs, far apart, and two ember dots.

Placement: the burst stands on the same invisible ground line, near the bottom of every cell, and on
the same centre line. All eight drawings share one scale: do not enlarge the small ones. Nothing
touches or crosses into the next cell.

Colours, flat and solid: red-orange (#FF4A1C) fire, pale yellow-white (#FFF1B0) core with a thin
band of amber (#FFB84C) around it, deep red (#9E1B0F) shade on the fire's lower left; smoke in dark
warm brown (#3B2226) with one darker shade (#2A181B). No other colours, no grey, no pure black.
Style: bold flat graphic shapes with clean hard edges, no outline, no gradients, no glow, no halo, no
blur, no texture. Nothing is see-through: the burst disappears by breaking into smaller pieces, never
by fading. No ground, no shadow on the ground.

Output: a single image, landscape 1536x1024, transparent background, no grid lines, no text, no
numbers, no labels, no watermark, no border.
```

## Fire rush, drawn alive (`effect/fire`, round 2, 8 frames)

**What:** the low flame that races along the ground under the bursts and ties them into one fire.
Without it, the bursts are a row of balls. It shows the cast's reach, 3.2 u, so its longest frames fill the cell.
- **Cut and checked as the burst is,** then together with it.

**Files:** save the sheet as `fire-rush.png`.

**Attach:** the burst you approved in the step before, `fire-blast.png`

```
A second sprite sheet, in exactly the style, colours, chunkiness and finish of the attached fire
burst, and part of the same spell: one low rush of fire that races along the ground from left to
right, drawn eight times as it is born, burns and dies. A grid of 2 columns and 4 rows of equal wide
cells, read left to right, then down. It is the same single rush a moment later each time, so each
drawing grows out of the one before it, but its outline is different in every drawing.

It is one long, smooth, heavy shape, like a wave of liquid fire with a fat round front. Never a row
of separate pointed flames, never a fence of tongues, never lots of small detail.

(1) Born: a short, fat blob of fire at the far left of the cell, nearly all pale core, with a round
nose pointing right. It is about a quarter as long as the cell.
(2) Stretching: long, low and smooth, reaching half-way across, with a heavy round front and one
thick curl whipping off its back.
(3) Full length: it reaches almost to the right end of the cell. The front is the tallest part, and a
long ribbon of pale core runs through it. The first dark holes open in its tail.
(4) The front rears up into a thick curling crest, hooked forward like a breaking wave. Behind it,
bands of fire wrap around round balls of dark smoke.
(5) The crest curls right over. The tail is now a low row of smoke balls of very different sizes, with
fat crescents of flame on their tops.
(6) The crest is only a big open crescent of flame around dark smoke. The rest is smoke that has
lifted off the ground, with a few thin crescents of flame and round ember dots.
(7) Breaking up: seven or eight separate round smoke puffs, big and small, unevenly spaced, drifting
up, with a few ember dots.
(8) Almost gone: four small smoke puffs, far apart, and two ember dots.

Placement: the left end stays at the same spot near the left edge of every cell, and the flat bottom
of the fire sits on the same invisible ground line near the bottom of every cell. All eight drawings
share one scale: do not enlarge the small ones. Nothing touches or crosses into the next cell.

Colours, flat and solid, as in the attached image: red-orange (#FF4A1C) fire, pale yellow-white
(#FFF1B0) core with a thin band of amber (#FFB84C) around it, deep red (#9E1B0F) shade; smoke in dark
warm brown (#3B2226) with one darker shade (#2A181B). No other colours, no grey, no pure black.
Style: bold flat graphic shapes with clean hard edges, no outline, no gradients, no glow, no halo, no
blur, no texture. Nothing is see-through: the rush disappears by breaking into smaller pieces, never
by fading. No ground, no shadow on the ground.

Output: a single image, landscape 1536x1024, transparent background, no grid lines, no text, no
numbers, no labels, no watermark, no border.
```

## Ice (`effect/ice`, 8 pieces)

*Round 2 (2026-12-03): the bolt (1) is retired, because Ice's cast is now a spike wave along the
ground (D46 amended). The spike wave's own pieces are in "Ice spike wave" below; the shards, mist,
snowflake, crust and spark stay.*

**Attach:** your approved SF5.

```
A sheet of separate ice effect pieces for a side-scrolling action game, matching the ice in the
attached image exactly. A 4x2 grid of equal cells, one piece per cell, each piece centred with
clear empty space around it, no piece touching another:
Top row: (1) a long, sharp ice bolt pointing right, (2) a large faceted ice shard, (3) a medium
shard, (4) a small shard.
Bottom row: (5) a soft puff of frost mist, (6) a single snowflake, (7) a crust of frost and small
icicles, wide and low, as if coating the ground around a character's feet, (8) a spark: a small
burst of ice splinters.
Colours: sky blue (#59BFFF), white-cyan highlights (#E8FBFF), deep blue shadow tone (#1F6FA8).
Style: solid ice pieces (bolt, shards, crust) have a bold near-black (#1A1917) outline; mist,
snowflake and spark have no outline. Flat colours, one hard-edged shade, crisp highlights, no
gradients.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

## Earth (`effect/earth`, 8 pieces)

**Attach:** your approved SF5.

```
A sheet of separate earth effect pieces for a side-scrolling action game, matching the rocks in
the attached image exactly. A 4x2 grid of equal cells, one piece per cell, each piece centred
with clear empty space around it, no piece touching another:
Top row: (1) a large chunky angular rock, (2) a medium rock, (3) a small rock, (4) a tall rock
pillar with a pointed top, as if erupting from the ground.
Bottom row: (5) a shorter, wider rock pillar, (6) a pale, soft puff of dust, (7) a single small
pebble, (8) a spark: a burst of rock chips.
Colours: ochre stone (#8C6B40), pale sand highlights (#E3C99A), dark umber shadow tone
(#4A3320); the dust is pale sand, never dark. Style: rocks, pillars and pebble have a bold
near-black (#1A1917) outline; dust and spark chips have none. Flat colours, one hard-edged shade,
no gradients, no cracks or marks on any ground.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

## Air (`effect/air`, 7 pieces)

**Attach:** your approved SF5.

```
A sheet of separate wind effect pieces for a side-scrolling action game, matching the wind in
the attached image exactly. A 4x2 grid of equal cells, one piece per cell, each piece centred
with clear empty space around it, no piece touching another:
Top row: (1) a long curling swoosh of wind moving right, (2) a swoosh curling upward, (3) a short
tight swoosh, (4) a spiral of wind like a small whirlwind.
Bottom row: (5) a single leaf tumbling, (6) a long thin speed line, (7) a spark: a tight burst
of short swooshes, (8) leave empty.
Colours: pale mint-white (#D9F2FF) with teal-grey edges and shade (#5FA3A0) so it reads against a
bright sky; the leaf is fresh green. Style: bold flat graphic shapes with no outline, one
hard-edged shade, no gradients.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

## Melee (`effect/melee`, 10 pieces)

*Round 2 (2026-12-03): the five crescent arcs (1–5) are retired. Swinging weapons now get
tip-traced trails (EFFECTS "Weapon trails"), textured by the strip and mask in "Sword trail"
below. The hit stars and dust (6–10) stay.*

**Attach:** your approved SF2 (the knight mid-swing).

```
A sheet of separate melee combat effect pieces for a side-scrolling action game, in the flat
graphic style of the attached image. A 5x2 grid of equal cells, one piece per cell, each piece
centred with clear empty space around it, no piece touching another. Every piece faces right.
Top row: (1) a crescent sword-swipe arc, level; (2) a crescent arc slashing down diagonally;
(3) a crescent arc slashing up diagonally; (4) a much wider, thicker crescent for a heavy
blow; (5) a crescent sweeping upward in a rising curve.
Bottom row: (6) a small hit star, white with a pale yellow core; (7) a bigger hit star with
short speed lines; (8) the biggest, sharpest hit star, bold and spiky, for a critical hit;
(9) a small pale dust puff; (10) a flatter, wider pale dust puff.
Colours: the arcs are white with a faint pale-blue tint and a bright leading edge; stars are
white and pale yellow; dust is pale sand. Style: bold flat shapes with no outline, one hard
shade, no gradients, nothing dark.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

## Loot glow (`effect/loot`, 4 pieces, greyscale)

**Attach:** nothing. These are plain light shapes, tinted by the game.

```
Four separate light-glow textures for a game, in pure greyscale (white on transparent) because
the game tints them with colour. Arrange them in a row of four equal cells, each centred, not
touching:
(1) a soft glowing ring seen at a low angle, so it is a flat ellipse, bright at its rim and
fading softly in and out; (2) a tall vertical beam of light, brightest in its centre line and
fading softly to its sides and top; (3) a four-pointed sparkle star; (4) a smaller six-pointed
sparkle.
Style: clean and simple, soft light falloff only, no outline, no colour, no texture.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

## Feedback (`effect/feedback`, 5 pieces)

**Attach:** your approved SF1.

```
A sheet of separate game feedback effect pieces, matching the style of the attached image. A row
of five equal cells, one piece per cell, each centred with clear empty space, not touching:
(1) a bright golden starburst of rays, as if a hero just levelled up; (2) a column of small
rising golden sparkles; (3) a plump cartoon heart, red with a bold near-black (#1A1917)
outline, one hard-edged shade and a white highlight; (4) a bright pulse burst of short radiating
lines, pale pink-white, as if the heart just beat; (5) a small sputtering puff of grey-lilac
smoke, as if a spell fizzled.
Style: flat colours, one hard-edged shade; only the heart is outlined; no gradients except the
soft glow of the burst.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

---

## Round 2: the tavern's polish (2026-12-03)

Three more sheets, for the castle tavern pilot (spec:
`docs/superpowers/specs/2026-12-03-castle-tavern-pilot-design.md`) and the weight rules (EFFECTS
"Weight comes first").

## Tavern life and coins (`effect/tavern`, `effect/coins`, 5 pieces)

**What:**
- **The tavern's own small effects** (spec §3, piece 10): the candle flame for the wall sconces
  and the table, and the dust that drifts in the window light. The hearth reuses `effect/fire`'s
  flame tongues and embers.
  - Two flame shapes: the game swaps and stretches them, so the flicker never repeats.
- **Coins, for the sale.** When a sale goes through, a few coins pop up over the barkeep and fall,
  spinning, while he cheers (weight rule 3: debris falls). A spin is the face-on coin squeezed
  thinner and thinner, with the edge-on drawing at its thinnest. Every shop sells, so the coins
  get their own slot, `effect/coins`, rather than the tavern's.
- **The dust speck.** The script-made stand-in, `effects/tavern/AI/tavern-dust-mote__proc_v0.png`,
  may already be as good as a drawing: whichever reads better in the room wins.
- **The candle flame has to survive being tiny** (the Builder, N2, 2026-12-03).
  - In the room a candle flame is about 0.25 u tall, about 20 pixels on a 1080p screen.
  - At that size every drawn flame the Builder tried turned into a red speck. What read was a
    script-made teardrop of three flat colours with no outline:
    `effects/tavern/AI/tavern-candle-flame__proc_v0.png`, which the Builder made in Unity and
    copied here.
  - So the prompt asks for that shape: one plump teardrop, a large pale core, one orange edge, and
    no tongues or detail. It attaches the stand-in to show it.
  - As with the dust, whichever reads better in the room wins.
- **Since T1 (a58316b, 2026-12-11) the game uses the drawn `__ai_v1` flames and speck.** C1
  (e03a184) took both stand-ins out of Unity; they stay here in ArtSource.

**Files:**
- `effects/tavern/AI/tavern-<piece>__ai_v1.png`, where the piece is `candle-flame-a`,
  `candle-flame-b` or `dust-mote`;
- `effects/coins/AI/coins-<piece>__ai_v1.png`, where the piece is `coin` or `coin-edge`.

All five go on 256 × 256 canvases (EFFECTS §6, small particles). Save the sheet as
`effects/AI/_raw/tavern.png`, then run `python ArtSource/cut_sheets.py effects/tavern` and
`python ArtSource/cut_sheets.py effects/coins`. Both cut the same sheet, each keeping only its own
pieces.

**Attach, in this order:** (1) your approved fire sheet, `ArtSource/effects/AI/_raw/fire.png`;
(2) tavern frame C, `ArtSource/reference/castle-tavern-frame/AI/castle-tavern-frame__ai_v1.png`;
(3) the candle flame stand-in, `ArtSource/effects/tavern/AI/tavern-candle-flame__proc_v0.png`

```
A sheet of small separate effect pieces for the cosy tavern in the second attached image, in the
flat graphic style of the fire pieces in the first attached image, but simpler. A 3x2 grid of
equal cells, one piece per cell, each piece centred with clear empty space around it, no piece
touching another:
Top row: (1) a candle flame, drawn big enough to fill its cell, because the game shrinks it to a
few pixels high: one plump, simple upright teardrop made of just three nested flat shapes, like
the third attached image: a thin orange outer edge, a warm yellow-orange body, and a large pale
yellow-white core filling its lower half. No separate tongues, wisps, sparks or inner detail;
(2) the same candle flame flickering: the same three shapes, a little taller and thinner, its tip
bending to the right; (3) a single floating dust speck caught
in window light: a tiny round dot of pale gold.
Bottom row: (4) a plain gold coin seen face-on: round, with a raised rim and a smooth plain
centre, with no symbol, face or writing on it; (5) the same coin seen exactly edge-on, a thin
upright sliver, as if caught mid-spin; (6) leave empty.
Colours: the flames are warm yellow-orange (#FFB43C) with pale yellow-white (#FFF1B0) cores and
an orange (#E8741E) shade; the dust speck is pale gold (#FFF1B0); the coins are gold (#EDC65A)
with a deeper gold shade (#B08A3A) and one small white highlight.
Style: the flames are bold flat graphic shapes with no outline, one hard-edged shade and a bright
core, and no glow halo around them; the dust speck is the only piece that may fade softly at its
edge; the coins are solid objects with a bold, warm near-black (#1A1917) outline, like the
characters. No gradients, no texture, nothing on the ground.

Output: a single image, landscape 1536x1024, transparent background, no text, no labels, no
watermark, no border.
```

## Sword trail: the strip and the mask (`effect/melee`, round 2, 2 textures)

**What:** the two textures for EFFECTS "Weapon trails", step 5.
- The trail is a strip of mesh following the blade's tip. The game tiles the **slash strip** along
  it, multiplies it by the **mask**, and slides the mask along the strip, so the trail streams
  instead of sitting still.
- The game fades the trail's tail itself (step 4), so neither texture fades at its left or right
  end. Both must repeat seamlessly left to right.

**The stand-ins:** script-made, `effects/melee/AI/melee-slash-strip__proc_v0.png` and
`melee-slash-mask__proc_v0.png` (512 × 128 each). The strip's bright edge runs along its bottom.
They were never in Unity; since N6 (b05197e) the game uses the drawn `__ai_v1` pair.

**Drawn on black, not on a transparent background.**
- A soft fade is where ChatGPT's transparency is least reliable.
- White on black converts exactly, because brightness becomes the see-through value.
- The prep:
  1. cuts the two bands apart;
  2. makes each one seamless left to right (`_tools/imgprep.py`);
  3. turns the strip's brightness into transparency;
  4. scales both to 512 × 128, like the stand-ins.
- Files: `effects/melee/AI/melee-slash-strip__ai_v1.png` and `melee-slash-mask__ai_v1.png`.
- Save the sheet as `effects/AI/_raw/trail.png`, then run `python ArtSource/effects/melee/prepare.py`
  (ready 2026-12-03, tested on made-up sheets).
  - It splits the sheet at the widest black gap in its middle half, and refuses a sheet without one.
  - If the strip's brightest line came out along its top, it flips the strip.

**Attach:** your approved melee sheet, `ArtSource/effects/AI/_raw/melee.png` (for the colour of its
slash arcs)

```
Two seamless horizontal texture strips for the trail a sword leaves as it swings in a 2D
side-scrolling action game, stacked one above the other on a pure black background. Each strip
fills the full width of the image, with a clear band of black between them. Both must tile
seamlessly left to right: the left edge continues exactly into the right edge, with no change in
brightness or pattern from one end to the other.
(1) Top half: the slash texture. Long, sweeping horizontal streaks of white and pale icy blue,
like a fast blade's motion drawn as clean graphic shapes. A solid, bright white edge line runs
along the bottom of this strip, where the blade's edge passes; above it the streaks get thinner,
fewer and more broken toward the top, fading into the black.
(2) Bottom half: the mask, in pure greyscale only: long, wispy white streaks of different lengths
and thicknesses running left to right on the black, brightest and densest along the middle line
of the strip and breaking up into thin wisps toward its top and bottom edges.
Colours: the slash texture matches the white and pale blue of the slash arcs in the attached
image; the mask is white and grey only.
Style: clean, flat graphic shapes with crisp tapered ends, no outline, no noise, no texture, no
sparkles, no sword drawn.

Output: a single image, landscape 1536x1024, pure black background (not transparent), no text, no
labels, no watermark, no border.
```

## Ice spike wave (`effect/ice`, round 2, 6 pieces)

**What:** the pieces for Ice's cast, a spike wave along the ground (D46 amended; EFFECTS "The eight
beats").
- **As the wave travels:** spikes pop up behind its leading edge, each bigger as it nears the
  target, with small ones fanned out at the sides (beats 2–4).
- **On the hit:** pale cracks, chunks kicked up, and a huge cluster (beats 5–6).
- **Then:** the melt into shards and frost (beats 7–8), which reuse round 1's shards, frost puff
  and snowflake.

**Choices:**
- **The cluster is also drawn whole,** as well as being built from single spikes. The peak should
  be the strongest shape on screen, and five spikes scattered by a particle system rarely look as
  good as one drawing.
- **The cracks stay pale** (EFFECTS: nothing on the ground is darker than the floor). They are
  frost-white lines with no outline, drawn from directly above so the game can lay them flat on
  the floor.

**Files:** `effects/ice/AI/ice-<piece>__ai_v1.png`, where the piece is `spike-a`, `spike-b`,
`spike-c`, `spike-cluster`, `ice-chunk` or `floor-crack`.
- Spikes and the cluster stand on the bottom edge of their canvas. Their pivot is the base, where
  they burst out of the floor.
- Save the sheet as `effects/AI/_raw/ice-spikes.png`, then run
  `python ArtSource/cut_sheets.py effects/ice-spikes`. That leaves round 1's ice sheet alone, which
  `effects/ice` would cut again.

**Attach, in this order:** (1) your approved ice sheet, `ArtSource/effects/AI/_raw/ice.png`; (2)
your approved SF5, `ArtSource/_style/AI/_raw/sf5.png`

```
A sheet of separate ice effect pieces for a side-scrolling action game, matching the ice in the
first attached image exactly. They build an ice spell that runs along the ground: a wave of ice
spikes bursts up out of the floor, each spike bigger than the last, and it ends in a huge cluster
of spikes around the target. A 3x2 grid of equal cells, one piece per cell, each piece centred
with clear empty space around it, no piece touching another. Every spike stands on a flat, broken
base where it bursts out of the floor; no floor is drawn.
Top row: (1) a tall, sharp, faceted ice spike pointing straight up, with a broad base; (2) a
medium spike, a little stubbier, leaning slightly to the right; (3) a small, short, stubby spike.
Bottom row: (4) a huge cluster of five spikes of different heights bursting up together from one
spot, the tallest in the middle and the outer ones tilted outward; (5) a chunky, angular lump of
ice, as if knocked loose and flying; (6) cracks in the floor, seen from directly above as a flat
decal: a few pale frost-white crack lines branching out from a centre, like a star of cracks,
drawn as bright lines with nothing dark.
Colours: sky blue (#59BFFF), white-cyan highlights (#E8FBFF), deep blue shadow tone (#1F6FA8); the
cracks are white-cyan (#E8FBFF) only.
Style: the spikes, the cluster and the ice lump have a bold near-black (#1A1917) outline; the
cracks have no outline. Flat colours, one hard-edged shade, crisp highlights, no gradients, no
snow on the ground, no dark marks.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a
clear margin, nothing cropped, no text, no labels, no watermark, no border.
```

## Floor marks (`effect/fire`, `ice`, `earth`, `air`, round 2, 4 pieces)

**What:** the mark each cast leaves on the floor for 3–4 seconds (EFFECTS "Evolutions"). **It is drawn in three greys
on purpose:** the game swaps each grey for a colour, so one drawing is every stage from white-hot to charred.
- **The game lays it flat,** which squashes it to about 40% of its height on screen. Thin lines vanish.

**Files:** save the sheet as `floor-marks.png`. The pieces are `effects/<kit>/AI/<kit>-floor-mark__ai_v1.png`.

**Attach:** the fire burst you approved, `ArtSource/effects/AI/_raw/fire-blast.png`

```
Four marks that magic spells leave behind on a floor, for a side-scrolling action game. Each one is seen
from directly above, like a flat decal. The attached image gives only the finish: big, chunky, flat
shapes with crisp edges. Do not copy its fire, its smoke or its colours.

Layout: one column of four equal wide cells, one mark in each cell. Every mark is a long patch, about
two and a half times as wide as it is tall, and fills most of its cell, with clear empty space all round
it. No mark touches another.

Use exactly three flat greys, because the game recolours them later:
- light grey (#D0D0D0): the outer edge of the patch, an uneven band all the way round
- mid grey (#8A8A8A): the inside of the patch
- dark grey (#3C3C3C): the cracks and lines drawn on the inside, never touching the outer edge

(1) Burnt floor: fire raced over it from left to right. The edge is ragged, with big uneven bites and a
few thick hooked licks that point right. The inside is broken into about twelve large uneven plates by a
network of thick cracks, like dried mud.
(2) Frozen floor: a path of ice. The edge is made of big pointed frost feathers and angular corners. The
inside is smooth, crossed by only five or six long, straight cracks that meet at sharp angles.
(3) Cracked earth: the edge is made of broken, angular slabs, with a few loose chips of light grey just
outside it. One very thick crack zigzags along the whole inside from left to right, with short, thick
side cracks branching off it.
(4) Swept floor: wind curled over it. The patch is made of long curved sweeps that flow from the left and
wrap into one loose spiral at the right end. Four or five thick curved lines follow the sweeps. No leaves.

The cracks and lines are thick and bold, at least as thick as a finger on this page, because the game
shows each mark small and squashed flat. Few big shapes, never fine detail. Each outline is uneven and
natural: never a neat oval, never a ring, never a rectangle.
Style: flat solid shapes with clean hard edges, no outline, no gradients, no shading, no texture, no
glow, no shadow, no perspective. No other colours.

Output: a single image, portrait 1024x1536, transparent background, every mark whole with a clear margin,
no grid lines, no text, no numbers, no labels, no watermark, no border.
```

## Lightning (`effect/air`, round 2, 6 pieces)

**What:** Air's second colour (EFFECTS "Evolutions"). A crackle is different bolts shown for a blink each, so they
must not look alike. Yellow is weak on the orange floor and on the pale wind: the dark edge carries it.

**Files:** save the sheet as `lightning.png`. The pieces are `effects/air/AI/air-<piece>__ai_v1.png`: `bolt-a`,
`bolt-b`, `bolt-c`, `arc-a`, `arc-b`, `static`.

**Attach:** your approved air sheet, `ArtSource/effects/AI/_raw/air.png`

```
A sheet of separate lightning pieces for a side-scrolling action game. They crackle inside the wind in the
attached image, so they must look drawn by the same hand: bold, flat, chunky shapes. A 3x2 grid of equal
cells, one piece per cell, each piece centred with clear empty space around it, no piece touching another.
Top row, three clearly different bolts, each running from the top left to the bottom right of its cell:
(1) a fat zigzag bolt with four sharp bends and one short branch; (2) a longer, thinner zigzag with six
bends of uneven length and two branches; (3) a short, very fat bolt with two bends, split into a fork.
Bottom row: (4) an arc of lightning, bent like the letter C, jagged all along, as if it hugs a ball of
wind; (5) a second, smaller arc, bent the other way, with one branch; (6) static: five short, separate
jagged sparks, scattered.
Every piece tapers to a sharp point at each end. Few big bends, never thin, hairy or finely branched lines.
Colours, flat and solid: strong yellow (#FFD21F) bodies, with a thin pale yellow (#FFF6C2) streak along the
middle of the fattest parts, and a clear deep teal (#2E6E73) edge along the lower and left sides, about a
quarter as thick as the bolt, so it stands out on both an orange floor and pale wind. No other colours.
Style: flat graphic shapes with clean hard edges, no black outline, no gradients, no glow, no halo, no
blur. No wind, no clouds, no leaves, no ground.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear margin,
no grid lines, no text, no numbers, no labels, no watermark, no border.
```

## Wind whirl, drawn alive (`effect/air`, round 2, 8 frames)

**What:** Air's answer to Fire's burst: one whirl of wind at eight moments of its life, played two or three times
down the cast's line (EFFECTS §1). Today's swooshes repeat, fade see-through and have leaves painted in; the game
throws the leaves itself. Cut and checked as the fire burst is.

**Files:** save the sheet as `air-whirl.png`.

**Attach, in this order:** (1) the fire burst you approved, `ArtSource/effects/AI/_raw/fire-blast.png`; (2) your
approved air sheet, `ArtSource/effects/AI/_raw/air.png`

```
A sprite sheet for a side-scrolling action game: one whirl of magic wind, drawn eight times as it is born,
spins up and flies apart. A 4x2 grid of equal cells, read left to right, top row first. It is the same single
whirl a moment later each time, so each drawing grows out of the one before it, but its outline is different in
every drawing.

The first attached image is another spell from the same game. Match how it is drawn: the same big, fat, chunky
shapes, the same flat, crisp finish, the same wild change from one drawing to the next. Do not copy its fire,
smoke or colours. The second attached image gives only the wind's colours and its hooked curls: leave out its
leaves.

The wildness comes from a few very thick ribbons of wind that roll around each other, swell and tear loose.
Never thin lines, never a neat symmetrical spiral, never a ring, never lots of small detail.

Top row:
(1) Born: a small, tight, fat curl, like a snail shell, with one short hooked tip. It is about a third as wide
as the cell.
(2) Swelling: twice as big, two thick ribbons rolling over each other, one hook whipping off the top right.
(3) At its biggest: it nearly fills the cell, lopsided and bulging to the right. Three or four very thick ribbons
wrap around an open, off-centre hole, and two big hooks whip off the top and the right.
(4) Lifting: just as big but taller, and leaning right. It has left the ground on its left side, and the ribbons
have opened up, with big gaps between them.
Bottom row:
(5) Uncoiling: the whirl has come apart into four thick hooked curls that still circle the same middle, higher up.
(6) Torn: five or six separate fat crescents of different sizes, flying up and outward.
(7) Breaking up: six or seven small curved wisps, big and small, further apart and higher.
(8) Almost gone: three small wisps, far apart.

Placement: drawings 1 to 3 stand on the same invisible ground line, near the bottom of every cell, and all eight
keep the same centre line. All eight share one scale: do not enlarge the small ones. Nothing touches or crosses
into the next cell.

Colours, flat and solid: pale mint-white (#D9F2FF) ribbons, a white (#FFFFFF) streak along their brightest side,
and a wide teal-grey (#5FA3A0) shade along their lower left, with a thin deep teal (#2E6E73) line where one ribbon
passes behind another. No other colours, no grey, no black.
Style: bold flat graphic shapes with clean hard edges, no outline, no gradients, no glow, no halo, no blur, no
texture. Nothing is see-through: the whirl disappears by breaking into smaller pieces, never by fading. No
leaves, no dust, no sparks, no lightning, no ground, no shadow on the ground.

Output: a single image, landscape 1536x1024, transparent background, no grid lines, no text, no numbers, no
labels, no watermark, no border.
```

## Wind rush, drawn alive (`effect/air`, round 2, 8 frames)

**What:** the low gust that races along the ground under the whirls and shows the cast's reach, as Fire's rush does.

**Files:** save the sheet as `air-rush.png`.

**Attach:** the whirl you approved in the step before, `air-whirl.png`

```
A second sprite sheet, in exactly the style, colours, chunkiness and finish of the attached whirl of wind, and
part of the same spell: one low gust that races along the ground from left to right, drawn eight times as it is
born, rushes and flies apart. A grid of 2 columns and 4 rows of equal wide cells, read left to right, then down.
It is the same single gust a moment later each time, so each drawing grows out of the one before it, but its
outline is different in every drawing.

It is one long, smooth, heavy shape made of two or three very thick ribbons, like a wave rolling along a beach,
with a fat curling front. Never a bundle of thin lines, never lots of small detail.

(1) Born: a short, fat curl at the far left of the cell, about a quarter as long as the cell, its nose pointing
right.
(2) Stretching: long, low and smooth, reaching half-way across, with a heavy round front.
(3) Full length: it reaches almost to the right end of the cell. The front is the tallest part, rolling over like
a wave, and a white streak runs along the whole top.
(4) The front rears up into one big hooked curl that bends back over the gust. The tail splits into two ribbons.
(5) The curl opens upward and lifts off the ground. The tail breaks into three long, curved pieces.
(6) Five or six separate fat crescents, unevenly spaced along the cell, the biggest at the right, all rising.
(7) Breaking up: seven or eight small curved wisps, big and small, unevenly spaced, higher up.
(8) Almost gone: four small wisps, far apart.

Placement: the left end of drawings 1 to 4 stays at the same spot near the left edge of every cell, and their flat
bottom sits on the same invisible ground line near the bottom of every cell. All eight share one scale: do not
enlarge the small ones. Nothing touches or crosses into the next cell.

Colours and style exactly as in the attached image. Nothing is see-through: the gust disappears by breaking into
smaller pieces, never by fading. No leaves, no dust, no sparks, no lightning, no ground, no shadow.

Output: a single image, landscape 1536x1024, transparent background, no grid lines, no text, no numbers, no
labels, no watermark, no border.
```

## KO star (`effect/feedback`, round 2, 1 piece)

**What:** the star that circles a downed player's head (D64), only 21–46 pixels wide on a 1080p screen. A
thicker outline than the heart's eats the gold at that size. **File:** `feedback-ko-star__ai_v1.png`.

**Attach:** the heart, `ArtSource/effects/feedback/AI/feedback-heart__ai_v1.png`

```
One chunky cartoon star, the kind that circles a knocked-out hero's head. Draw it in exactly the style of
the attached heart: same outline weight, flat colour, one hard-edged darker shade, a small white highlight.
Five short, fat points of equal size with rounded tips, one pointing straight up, seen flat from the front.
Plump like a toy, never thin or spiky: it is shown very small. Bright gold (#FFDD57), darker gold (#D9961E)
along the lower right edges, near-black (#1A1917) outline. No face, glow, sparkles, motion lines or shadow.
Output: one square 1024x1024 image, transparent background, a single star, centred and filling about 80% of
it, nothing cropped, no gradients, no text, no watermark, no border.
```
