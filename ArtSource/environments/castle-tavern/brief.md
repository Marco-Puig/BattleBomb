# Brief: the castle tavern (`environment/castle-tavern`), the art pilot

**What:** the home castle's tavern, dressed as a checkpoint room (D42): the room where players open
the chest and trade with the barkeep. It is the pilot that takes one room all the way from ChatGPT
to the game (spec: `docs/superpowers/specs/2026-12-03-castle-tavern-pilot-design.md`). Michael,
2026-12-03: the castle's shopkeeper is a barkeep; other areas get their own shopkeepers.

**The space** (from the game):
- The room is **10 u wide** (5 hero heights) and its walkable band is **6 u deep** (z −3 to +3).
- A hero is **2 u tall**.
- The camera looks from the side and slightly above.
- The barkeep stands behind the bar on the right, and the chest sits on the left by the hearth.

**How it is drawn:**
- First a **style frame**: a mock screenshot of the whole room. It comes in two versions so the
  outline question can be seen, not argued.
- Then each piece is drawn **with the approved frame attached**.

**Pipeline:**
1. Save each result into `ArtSource/_raw/` (see GPT_PROMPTS.md).
2. `make_gpt_prompts.py --sort` files it.
3. `cut_sheets.py tavern` cuts the prop sheets, and `prepare.py` here makes the floor and the wall.
4. `prepare.py --unity` copies the drafts into the game.

**Before you start:** attach **SF1** (`ArtSource/_style/AI/_raw/sf1.png`, the character style) and
**SF3b** (`ArtSource/_style/AI/_raw/sf3b.png`, the storybook world) to both frame prompts.

---

## The interior style block (A: no outlines on the room)

```
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges, rich saturated colour and a soft
magical glow. Warm hearth and candle light in golds and ambers, with cooler deep blues and purples
in the shadowed corners and through the windows. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
hazy washed-out colours. Softer than the game's bold-outlined characters and with no black
outlines, so the characters and their shadows stand out.
```

**Version B** replaces the last sentence with:
> Every object in the room has the same bold, clean, warm near-black (#1A1917) outlines as the
> characters, slightly thinner, with flat painted fills, so the room and the characters read as one
> cel-shaded world. The floor stays light and even so the characters' shadows still stand out.

## 1. Tavern frame A: the room without outlines (landscape 1536×1024)

**Attach:** SF1 and SF3b

```
A mock gameplay screenshot from a side-on 2.5D co-op action game. The camera looks at the scene
from the side and slightly above.

The place: the cosy tavern inside a storybook castle, seen as a cutaway room. A broad, flat,
walkable wooden floor runs across the lower third of the image: light, warm, even planks with no
dark patches and no shadows painted on it. Behind it, a warm stone back wall with round-topped
windows showing a deep-blue night sky, a few plain hanging banners with no symbols or writing, and
candles in wall sconces. On the left, a big rounded stone fireplace with a roaring fire. On the
right, a long wooden bar counter, with shelves of mugs and bottles on the wall behind it. In the
middle, a round wooden table with a bench, and a few chunky barrels against the wall. At the far
left and right edges, the timber frames of two wide doorways frame the shot without covering the
floor.

The people: behind the bar, a friendly barkeep with a bushy beard, an apron, rolled-up sleeves and
a towel over one shoulder, polishing a mug. On the left, near the fireplace, a sturdy wooden
treasure chest. On the floor, two chunky cartoon knights in the style of the first attached image,
one in blue and silver and one in red and gold, walking in, and between them a simple straw
training dummy. Every character casts a crisp, hard-edged, dark shadow directly beneath them on the
floor; those shadows are the darkest shapes on the floor.

Characters: match the first attached image exactly (same outline weight and colour, same flat
colours and single shadow tone, the same big-head proportions). The barkeep has the same big-head
proportions as the knights.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges, rich saturated colour and a soft
magical glow. Warm hearth and candle light in golds and ambers, with cooler deep blues and purples
in the shadowed corners and through the windows. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
hazy washed-out colours. Softer than the game's bold-outlined characters and with no black
outlines, so the characters and their shadows stand out.

Output: a single image, landscape 1536x1024, no UI, no text, no watermark, no border.
```

## 2. Tavern frame B: the room outlined like the characters (landscape 1536×1024)

**Attach:** SF1 and SF3b

```
A mock gameplay screenshot from a side-on 2.5D co-op action game. The camera looks at the scene
from the side and slightly above.

The place: the cosy tavern inside a storybook castle, seen as a cutaway room. A broad, flat,
walkable wooden floor runs across the lower third of the image: light, warm, even planks with no
dark patches and no shadows painted on it. Behind it, a warm stone back wall with round-topped
windows showing a deep-blue night sky, a few plain hanging banners with no symbols or writing, and
candles in wall sconces. On the left, a big rounded stone fireplace with a roaring fire. On the
right, a long wooden bar counter, with shelves of mugs and bottles on the wall behind it. In the
middle, a round wooden table with a bench, and a few chunky barrels against the wall. At the far
left and right edges, the timber frames of two wide doorways frame the shot without covering the
floor.

The people: behind the bar, a friendly barkeep with a bushy beard, an apron, rolled-up sleeves and
a towel over one shoulder, polishing a mug. On the left, near the fireplace, a sturdy wooden
treasure chest. On the floor, two chunky cartoon knights in the style of the first attached image,
one in blue and silver and one in red and gold, walking in, and between them a simple straw
training dummy. Every character casts a crisp, hard-edged, dark shadow directly beneath them on the
floor; those shadows are the darkest shapes on the floor.

Characters: match the first attached image exactly (same outline weight and colour, same flat
colours and single shadow tone, the same big-head proportions). The barkeep has the same big-head
proportions as the knights.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges, rich saturated colour and a soft
magical glow. Warm hearth and candle light in golds and ambers, with cooler deep blues and purples
in the shadowed corners and through the windows. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
hazy washed-out colours. Every object in the room has the same bold, clean, warm near-black
(#1A1917) outlines as the characters, slightly thinner, with flat painted fills, so the room and
the characters read as one cel-shaded world. The floor stays light and even so the characters'
shadows still stand out.

Output: a single image, landscape 1536x1024, no UI, no text, no watermark, no border.
```

## Michael's pick (2026-12-03): a mix

He wants frame A's unoutlined room, but with **no fog or haze**. He also wants **an outline on
everything a player can touch** (the knights, the barkeep, the chest, the dummy): D16 amended.
- The haze most likely came from A's "soft magical glow", so the approved block drops it and asks
  for crisp, clear colour.
- Frame C edits A to show the mix. Once Michael approves C, it is the frame attached to every
  tavern piece.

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

## The morning batch: what is touched and what moves (2026-12-03)

The room's furniture is done. The things in it that move have their own briefs:
- the chest, `ArtSource/props/chest/brief.md`;
- the training dummy, `ArtSource/props/training-dummy/brief.md`;
- the barkeep, `ArtSource/npcs/castle-barkeep/brief.md`;
- the candle flame, the dust and the sale coins, `ArtSource/effects/brief.md` ("Tavern life and
  coins").

GPT_PROMPTS phase "Tavern polish (morning batch)" runs them.

## 9. Wall extension (landscape 1536×1024)

**Why (the Builder, N2, 2026-12-03):** the back wall is one 13 u card. Past its ends the camera
shows grey sky (`docs/art/pilot/n2-room-life.png`), and players spreading apart pull the camera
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

### One piece, not two (Art lane)

A second stretch with a sconce on it would break up the repeat, but in this room the repeat never
shows:
- **What the camera sees.** It has a 50° view, looks down about 24°, and frames 16:9. At the
  wall's foot it sees about 0.83 × (camera distance + 4.1) u either side of where it is aimed.
- **In this room.** Room B is 10 u wide, so two players can't spread far enough to pull the
  camera past about distance 11.6. There it sees about 13 u from the room's centre. A lone player
  at the room's edge, at distance 10, sees at most about 17 u out.
- **The repeat.** A second copy, and with it the repeat, only shows once the view reaches past the
  first stretch's far end, about 17 u from the centre. That needs about distance 17.
- If this wall later lines a long corridor, a separate sconce piece placed over it is the cheap
  way to break the repeat.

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

### For the Builder: where it goes in `layout.json`

- **The cards.** Use the same piece file on every card, each `_width` W (the width the prep
  prints), with the back wall's `_z` 3.85 and `_bottom` 0:
  - one each side at x = −(6.5 + W/2) and +(6.5 + W/2);
  - a second each side at x = ±(6.5 + 3W/2).
  - **The drawn stretch (2026-12-10): W = 9.01, so x = ±11.00 and ±20.01** (1064 × 1024 px; its
    beam already met the back wall's, so it moved 0 px). If it is ever cut again, use the printed
    numbers.
- **How many.** One per side covers everything the camera can see in this room. Two per side cover
  distance 22 with the camera aimed anywhere within about 6 u of the room's centre (16:9 and
  21:9).
- **The joins at x ±6.5** sit behind the door frames (x ±6.3, 2.2 u wide). Above the frames, the
  beam lines up because the prep matched it. If a hairline shows at a join, set the extension
  0.01 u behind the wall and overlap it slightly under the wall's end.
- **Not fixed by the extension:**
  - the floor stops at x −7.5 and +5.0, so the same zoomed-out view shows grey ground past it;
  - past about distance 17 the wall's top edge comes into view, with sky above it;
  - on the exit side, a stretch past the room's end runs into the next stage's space, which the
    stage gate checks (it caught the floor). Whether backdrop cards may cross it is the Builder's
    call.
