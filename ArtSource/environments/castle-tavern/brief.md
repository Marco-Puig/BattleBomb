# Brief: the castle tavern (`environment/castle-tavern`), the art pilot

**What:** the home castle's tavern, dressed as a checkpoint room (D42), where players open the chest and trade with the
barkeep. It took one room all the way from ChatGPT to the game. Where each card stands is in `layout.json` here.

**The space** (from the game):
- The room is **10 u wide** (5 hero heights) and its walkable band is **6 u deep** (z −3 to +3).
- A hero is **2 u tall**.
- The camera looks from the side and slightly above.
- The barkeep stands behind the bar on the right, and the chest sits on the left by the hearth.

**How it is drawn:** every piece attaches the approved style frame C, which was an edit of a hazier first version. That
version's prompt is in git at `3535ea3`.

**Pipeline:**
1. Save each result into `ArtSource/_raw/` (see GPT_PROMPTS.md).
2. `make_gpt_prompts.py --sort` files it.
3. `cut_sheets.py tavern` cuts the prop sheets, and `prepare.py` here makes the floor and the wall.
4. `prepare.py --unity` copies the drafts into the game.

## The interior style block (approved, C): paste into every tavern piece

```
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.
```

## 3. Tavern frame C: A made crisp, with the touchable things outlined (edit of frame A)

**Attach:** tavern frame A (`tavern-frame-a.png`), or ask in the same ChatGPT chat that made it

```
Edit the attached image. Keep everything exactly the same (the layout, every object, every
character and pose, every colour, and the camera) and change only these two things:

1. Remove all fog, haze, mist, glow and bloom: no light halos around the fire, the candles or the
windows, and no soft warm overlay on the room. Every edge is crisp and every colour clear, like a
clean flat-colour painting. The fire and the candles still look bright and warm, painted as clean
shapes.

2. Give the two knights, the barkeep, the treasure chest and the straw training dummy bold, clean,
warm near-black (#1A1917) outlines, the same weight as the knights' outlines. The room itself
(walls, beams, floor, fireplace, windows, banners, candles, barrels, table, bench, stools, bar,
shelves and doorways) keeps no black outlines.

Output: a single image, landscape 1536x1024, no UI, no text, no watermark, no border.
```

## Michael approved frame C (2026-12-03)

"The correct direction, obviously not final." It is attached to every piece below, which is drawn
to match it: three windows, the ceiling beams, logs in the fireplace, a pair of barrels, the dressed
table, and stools at the bar. The fire and the candle flames are left out of the paint, because the
game adds them as effects in part 3.

## The celebration hall

**Attach:** `ArtSource/reference/castle-tavern-frame/AI/_raw/tavern-frame-c.png`.
**Judge:** can two players see the same clear floor, the little crown handoff at the back, and the front-wall break without one obscuring another?

```
Make one wide comparison sheet, three equal panels with clean gutters. Show three floor plans for the same castle celebration, each drawn at the reference's slightly elevated side-on gameplay angle. Keep a broad, evenly lit, low-contrast floor for two players between a rear tier and a short front wall section near the screen edge. Show the front section intact, with a readable breakaway seam, as a separate piece that does not cover the floor. Leave the space at the breach empty; no aliens. Each rear tier has a small spot for the butler holding the crown, visible beyond the players but clearly unreachable from the play band. Do not draw the butler or crown here. Use a few celebrating, closed-helmet knights for scale. Left: long timber banquet hall with a shallow rear dais. Middle: tall rounded stone hall with an open rear gallery. Right: compact celebration hall with a broad side stair rising outside the play band to a rear landing.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.
Output: one wide sheet, no vignette, colour grade, writing, watermarks or outer border.
```

## 4. Back wall (landscape 1536×1024)

**Attach:** tavern frame C (`tavern-frame-c.png`)

```
The back wall of the storybook castle tavern in the attached image, painted flat-on as one wide
wall section for a side-scrolling game, with nothing in front of it: the same lavender-grey stone
blocks, three round-topped windows showing a deep-blue night sky with a distant castle skyline, two
plain hanging banners (one blue, one red) with no symbols or writing, two wall sconces holding
unlit candles with no flames, and the chunky curved timber ceiling beams across the top. No
fireplace, no furniture, no shelves, no floor, no people. The wall fills the whole image from edge
to edge.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.

Output: a single image, landscape 1536x1024, no text, no watermark, no border.
```

## 5. Floor (square 1024×1024)

**Attach:** tavern frame C (`tavern-frame-c.png`)

```
A seamless, tileable wooden floor texture seen from directly above, for the walkable floor of a
side-scrolling game: wide, light, honey-coloured planks running left to right, painted in a few
large, clean shapes of flat colour with gentle painted edges, evenly lit, LOW contrast. No dark
gaps, knots, nails, stains, rugs or shadows, so a character's dark shadow on it is always the
darkest thing in view. The left edge must continue seamlessly into the right edge, and the top
into the bottom.
Match the colour of the floor planks in the attached image, but lighter and calmer.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.

Output: a single image, square 1024x1024, no text, no watermark, no border.
```

## 6. Furniture sheet A (landscape 1536×1024)

**Attach:** tavern frame C (`tavern-frame-c.png`)

```
Four separate pieces of tavern furniture from the attached image, each alone in its own quarter of
the image with clear empty space around it, on a transparent background, each drawn straight-on
from the front as the game's side view sees it: (1) top left: the long curved wooden bar counter;
(2) top right: the tall wooden shelf unit of mugs and coloured bottles, with its curved top, that
stands behind the bar; (3) bottom left: the big rounded stone fireplace with its chimney, with a
few logs in the firebox and no flames; (4) bottom right: the pair of chunky barrels, one just
behind and beside the other. No floor, no wall, no people, no painted shadows under them.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no watermark, no border.
```

## 7. Furniture sheet B (landscape 1536×1024)

**Attach:** tavern frame C (`tavern-frame-c.png`)

```
Four separate pieces of tavern furniture from the attached image, each alone in its own quarter of
the image with clear empty space around it, on a transparent background, each drawn straight-on
from the front as the game's side view sees it: (1) top left: the round wooden table with a jug,
two mugs and a candle with no flame on it; (2) top right: the long wooden bench; (3) bottom left: a
single chunky barrel; (4) bottom right: a round wooden bar stool. No floor, no wall, no people, no
painted shadows under them.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no watermark, no border.
```

## 8. Door frames (square 1024×1024)

**Attach:** tavern frame C (`tavern-frame-c.png`)

```
Two separate doorway frames from the left and right edges of the tavern room in the attached image,
side by side with clear space between them, on a transparent background: (1) on the left, the
room's left doorway: the tall chunky timber post and the curved timber arch above it, open, with no
door; (2) on the right, the matching right doorway. They are close to the camera, so they are a
little darker, larger and simpler than the rest of the room, drawn as a few bold shapes.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.

Output: a single image, square 1024x1024, transparent background, both frames whole, no text, no
watermark, no border.
```

## 9. Wall extension (landscape 1536×1024)

**Why (the Builder, N2, 2026-12-03):** the back wall is one 13 u card. Past its ends the camera
shows grey sky, and players spreading apart pull the camera
further out. A plain stretch of the same wall, repeated on both sides, fills the gap.

**Attach:** the back wall, `ArtSource/environments/castle-tavern/AI/castle-tavern-back-wall__ai_v1.png`

```
A plain stretch of the same castle tavern wall as in the attached image, painted flat-on for a
side-scrolling game, to be repeated on both sides of it. It must look like the same wall carrying
on: the same lavender-grey stone blocks, at the same size and in the same colours, laid in the same
straight horizontal rows at the same heights, and the same chunky timber ceiling across the top at
exactly the same height: the thick horizontal beam, the ends of the rafters above it against the
dark ceiling, and the curved wooden arch braces hanging below it, evenly spaced. Plain wall only:
no windows, no banners, no sconces, no candles, no doors, no furniture, no floor, no people, and no
symbols or writing. Evenly lit from end to end. The stretch must repeat seamlessly left to right:
its left edge continues exactly into its right edge, so that copies placed side by side form one
endless wall with no visible join. The wall fills the whole image from edge to edge.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.

Output: a single image, landscape 1536x1024, no text, no watermark, no border.
```

### The prep (Art lane, ready and tested 2026-12-03)

`python ArtSource/environments/castle-tavern/prepare.py wall-extension`. It:
1. brings the stretch to the back wall's 1024 px height;
2. moves it up or down so its ceiling beam meets the back wall's, and prints by how much;
3. **joins its ends with a cut, not a crossfade.**
   - `seamless()` crossfades the image's two ends. Tried on the back wall's stone, it left
     half-see-through doubled stones across the blend.
   - `imgprep.loop_cut` overlaps the two ends and switches from one to the other along the line
     where they match best. On stone that line runs along the mortar, so every stone stays whole.
   - It prints how much the ends differ along that line, in levels of 255. A few is invisible.
     Above about 10, look at the join, and if it shows, ask for an edit in the same chat.
   - **How much the ends overlap is chosen by the worst stretch near the line** (2026-12-10). On
     the drawn stretch, the overlap with the best line ran through the one point where two arch
     braces crossed, and left a small wedge of bracing hanging under the beam in every copy. The
     cut now compares the ends within 8 px of the line, over its worst 16 rows, and may overlap
     up to a third of the width. It picked 472 px, where the braces line up.
4. saves `AI/castle-tavern-wall-extension__ai_v1.png`, and prints its width in u at the back
   wall's height and the x positions of its cards.

## 10. Floor lip (landscape 1536×1024)

**Why:** frame C ends its floor in a thick wooden stage lip: a beam with notched board joins,
square posts under it, and dark space below. The game's floor is a flat sheet that just stops, so
below its front edge the camera sees grey.

**How much the camera sees below the floor.** This is worked out from the camera's settings: a 50°
view, aimed 1.4 u up at z 0, looking down 24°. At the floor's front edge (z −4.05) it sees down to:

| Camera distance | 10 (base) | 12 | 14 | 17 | 22 (max) |
|---|---|---|---|---|---|
| Lowest point seen, u below the floor | 0.4 | 1.7 | 3.0 | 4.9 | 8.1 |

So the strip is the beam and its posts, and **its bottom is one flat dark colour.** The Builder
carries that colour on down as far as the camera can see. A drawing tall enough for distance 22
would waste most of its pixels on darkness.

**Attach, in this order:** (1) tavern frame C, `ArtSource/reference/castle-tavern-frame/AI/castle-tavern-frame__ai_v1.png`;
(2) the floor, `ArtSource/environments/castle-tavern/AI/castle-tavern-floor__ai_v1.png`

```
The front edge of the wooden floor in the first attached image, as one wide strip for a
side-scrolling game that repeats left to right, seen from the front and a little above, like the
bottom edge of that image. Across the top runs the floor's thick front beam: chunky wooden boards
joined end to end, each join a small notch, with a lighter rounded top edge. It is the same
honey-orange wood as the floor planks in the second attached image, the beam's face a step darker
and warmer because it faces the viewer. The beam fills the top sixth of the image, and its top edge
is the image's top edge. Below the beam is the dark space under the floor, one flat, even, very dark
purple, with square wooden posts holding the beam up: two posts, each a quarter of the way in from
a side. The posts get darker going down in two or three clean flat steps until they match the dark
purple, so the bottom quarter of the image is that single flat dark purple from edge to edge, with
nothing in it. The strip must repeat seamlessly left to right: its left edge continues exactly into
its right edge. No floor surface, no characters, no symbols or writing.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.

Output: a single image, landscape 1536x1024, no text, no watermark, no border.
```

### The prep

**Result:** W 4.98 u, H 3.49 u (1460 × 1024 px), flat #240F3F from 1.51 u down. The ends join
invisibly (0.1 levels).

`python ArtSource/environments/castle-tavern/prepare.py floor-lip`. It:
1. **joins the strip's ends** with `imgprep.loop_cut`, as for the wall extension, and prints how
   much they differ along the join (under about 6 levels of 255 is invisible);
2. trims anything drawn above the beam, so the image's top row is the beam's top;
3. **sets the scale by the beam.** It finds where the dark space starts under the beam and calls
   the beam 0.45 u tall, its height in frame C. So the drawing's own proportions decide its width
   W and height H in u; nobody has to guess a scale;
4. **makes the bottom exactly one colour.** It finds the band at the bottom that is already the
   dark purple, and sets all of it to that one colour, so a plain quad of the same colour continues
   it with no seam. It prints the colour as a hex code. If the bottom isn't flat, it says so: ask
   for an edit in the same chat;
5. saves `AI/castle-tavern-floor-lip__ai_v1.png` and prints W, H and the layout numbers below.

## 11. Dressing sheet (landscape 1536×1024)

**Why:** the room has its furniture, but nothing yet says people live and work in it.
- The plain wall extension past the left door frame (x −6.5 outward) is in view from the start:
  at the base camera distance the camera sees about 5 u of it beside the frame.
- Six small things fix both. None of them is touchable, so none carries an outline (D16).
- The walkable band (z −3..3) stays clear except for the rug, which lies flat.

**The rug is drawn from straight above, not at the camera's angle.**
- It lies on the floor as a flat quad, like the floor texture. The 3D camera foreshortens it
  exactly as it does the floor planks.
- Drawn at the camera's angle, it would be foreshortened twice.
- It is kept calm and low in contrast:
  - a player's dark shadow on it must still be the darkest thing in view (bible §4, as the floor);
  - and it must never read as a glowing circle or a danger zone on the floor.

**Attach:** tavern frame C, `ArtSource/reference/castle-tavern-frame/AI/castle-tavern-frame__ai_v1.png`

```
Six separate pieces of dressing for the storybook castle tavern in the attached image, laid out
in a 3x2 grid of equal cells, one piece per cell, each centred in its cell with clear empty space
around it, no piece touching another, on a transparent background. Each is drawn straight-on from
the front as the game's side view sees it, except the rug.
Top row, left to right:
(1) a stack of three chunky wooden crates, two side by side with one on top, with a fat cloth sack
of grain slumped against them and a second sack on the floor beside them;
(2) a hanging iron lantern with small panes of warm amber glass, lit from inside, the light painted
as flat shapes on the glass only, hanging from a plain iron chain that runs straight up and off the
top edge of the image, with no hook or ring at the chain's top;
(3) a short wooden wall rack with iron hooks, holding hanging copper pots, a frying pan and a
ladle.
Bottom row, left to right:
(4) a rug seen from straight above, lying flat with no perspective: an oblong with rounded
corners, in muted warm earthy colours (faded brick red, cream and brown) with a simple striped
border, calm, low in contrast and not glowing, with no symbols or pictures in it;
(5) a neat pile of split firewood logs;
(6) a wooden bucket with a straw broom leaning in it.
No floor, no wall, no people, no painted shadows under them, no symbols or writing.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a
clear margin except the lantern's chain, which runs off the top edge, nothing cropped, no text, no
watermark, no border.
```

### The cut

1. `python ArtSource/_tools/imgprep.py snap-alpha ArtSource/environments/castle-tavern/AI/_raw/dressing.png`,
   after a backup. Every ChatGPT sheet so far has had lossy alpha.
2. `python ArtSource/cut_sheets.py tavern/dressing` saves the six pieces as
   `AI/castle-tavern-<piece>__ai_v1.png`: `crates`, `lantern`, `pot-rack`, `rug`, `firewood`,
   `broom`. Like the furniture, each is trimmed to its solid edge, and the bottom of each picture
   is where it stands.
3. `python ArtSource/environments/castle-tavern/prepare.py lantern` **lengthens the chain up to
   the ceiling beam.**
   - The beam's underside is 7.57 u up, measured on the back wall. A drawn chain is far too short
     to reach it, and from camera distance 12 the space above the lantern is in view.
   - The prep finds how often the chain's links repeat and stacks more links on top. It reads the
     lantern's `_bottom` and `_width` from `layout.json` (4.0 and 0.8 until a lantern card exists),
     and rerunning it after a change refits the chain.
4. `python ArtSource/environments/castle-tavern/prepare.py rug` **fades the rug.** ChatGPT drew its
   red at 32% brightness, and players walk on it: nothing there but outlines and shadows may be
   darker than 45% (bible §4). The prep fades it toward its own cream stripe until it passes.

## 12. Entrance arch (portrait 1024×1536)

**Why:** T2 (29a1c7b) carried the castle across all of stage 1. The stage starts at kit-local
x −43 (world −8), and that spot is marked by the tavern's two door-frame cards standing side by
side. On the brick they read as an "M" of two brackets, not a way in.
- The arch is the way the players came in: an opening in the wall, dark inside.
- It is not touchable, so it carries no outline (D16) and is drawn in block C, like the room.

**It is its own step, not a seventh piece on the dressing sheet.**
- On that sheet it would get at most about 94 px per unit. That is less than the wall it stands on
  (118) and the door frames (223). It is the first thing a player sees, so it gets its own
  portrait canvas: about 220 px per unit, like the door frames.
- It needs the wall extension attached so its stones match. And if it misses, one image is
  redone, not seven pieces.

**Its size:** 5.08 u tall, as tall as the door frames, and about 4.2 u wide, a little narrower
than the two cards it replaces (4.4 u). The opening is about three fifths of the width and four
fifths of the height.

**The opening is solid, not see-through.**
- Its colour is the surround's dark, #2E2242 (`layout.json`, `_surround._shadow`), so the passage
  looks like the dark the whole castle sits in.
- Asked for an opening on a transparent background, ChatGPT may leave it see-through. The brick
  would show through it, which is the problem this piece fixes. The prompt asks for it solid, and
  the prep (below) makes sure.

**Attach, in this order:** (1) tavern frame C, `ArtSource/reference/castle-tavern-frame/AI/castle-tavern-frame__ai_v1.png`;
(2) the wall extension, `ArtSource/environments/castle-tavern/AI/castle-tavern-wall-extension__ai_v1.png`

```
One separate piece for the storybook castle tavern in the first attached image: an open stone
archway, the way into the castle, set into the plain purple stone wall in the second attached
image. It is drawn straight-on from the front as the game's side view sees it, standing on the
ground, on a transparent background.
The archway: a round-topped arch of big, chunky, soft-cornered dressed stones, the same purple
stone as the attached wall but a shade lighter and in larger blocks, with a slightly bigger
keystone at the top. It stands on two straight, sturdy stone sides whose flat bottoms sit on one
line. The whole archway is about 1.2 times as tall as it is wide. The opening is about three
fifths of the archway's width and rises to about four fifths of its height.
The opening is not see-through. It is the dark passage beyond, painted as one solid, flat, deep
purple (#2E2242) that fills the whole opening right down to the ground: completely opaque, with
no detail, no light, no gradient, no floor, no door and no steps.
The outer edge of the stones is clean and simple, so the archway sits on the attached wall as
part of it. No black outline on any part of it. No torches, banners, vines, signs, symbols or
writing; no floor, no wall around it, no shadow on the ground.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.

Output: a single image, portrait 1024x1536, the archway centred and filling most of the width,
whole with a clear margin, nothing cropped, on a transparent background, no text, no watermark,
no border.
```

### The cut

**Result:** ChatGPT painted the opening with a torn, see-through patch in it. The prep found the
whole opening (63% of the width, 81% of the height) and made it solid.

1. `python ArtSource/_tools/imgprep.py snap-alpha ArtSource/environments/castle-tavern/AI/_raw/entrance.png`,
   after a backup.
2. `python ArtSource/cut_sheets.py tavern/entrance` saves `AI/castle-tavern-entrance-arch__ai_v1.png`,
   trimmed to its solid edge. The bottom of the picture is where it stands.
3. `python ArtSource/environments/castle-tavern/prepare.py entrance` **makes the opening one
   solid #2E2242.**
   - A see-through opening is filled, and a drawn one is flattened. The stone is left alone,
     including dark mortar lines beside the opening.
   - It prints the opening's share of the width and height, and the card's `_width` for a 5.08 u
     height. It warns if the opening looks small. A second run changes nothing.
