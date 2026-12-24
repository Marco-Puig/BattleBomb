# Brief: Chapter 1's slimes (`enemy/slime-grunt`, `-ranged`, `-brute`; `prop/big-slime`)

**What:** the slimes the game draws, from the looks in `ArtSource/_style/chapter-1.md`. What each has to do is
in `docs/world/ENEMY_ART_BRIEF.md`. They only get bigger, with no muscles, and show their element by colour
alone (Michael, 2026-12-18).

**The pieces,** all of one slime's on one 512 px square canvas, standing on its bottom centre
and facing right, like the stand-ins they replace:

| File `slime-<grunt, ranged or brute><piece>__ai_v1.png` | What it is |
|---|---|
| *(no piece)* | The whole slime at rest. It takes the stand-in's place as it is |
| `-back` | The outline, solid, filled with the body's three greys at 92%: the whole body when there is no item, the far side when there is |
| `-front` | The body's three greys without the outline, so the line stays solid when the game makes this layer see-through |
| `-face-rest`, `-face-windup`, `-face-hurt` | The face alone, never tinted, so the eyes' white stays white |
| `-back-windup`, `-front-windup` | Medium and large only: their body changes shape to wind up (cheeks, rearing up) |

- **Cut by** `python ArtSource/cut_sheets.py enemies`, which sets the greys exactly: body `#C4C4C4`, shadow
  `#8A8A8A`, highlight white. A wind-up body keeps no face, so any face can go on it.
- **Draw them in this order:** back, item, front, face. The back, the front and the whole take the tint. The item
  and the face never do, and the face is never see-through. The front is only drawn over an item, 45% solid.
- **Very slightly see-through** (Michael): the 92% is in the drawing (`SOLID` in `cut_sheets.py`), so the game leaves the
  back's own alpha alone. A front drawn fully solid would hide it.
- **The item needs one position for all three sizes,** in shares of the card's height: 0.38 tall, its middle 0.12
  behind the card's middle and 0.23 above the ground. It stays inside the body, and no face covers more than 8% of it.
- **The tint has to be brightened.** A tint multiplies, so a highlight only shows if the body is darker than white.
  The body is 0.55 in linear light: in C#, `(color.linear / 0.552f).gamma` lands on the element's colour exactly.
  Without it Fire comes out `#C4571B` instead of `#FF7326`, and Earth `#54341E`, nearly as dark as its outline.
- **They are wider than tall,** so on a square canvas they don't fill its height. The line comes out at 0.05 to
  0.07 u on all three, against a hero's 0.05:

| | Share of the canvas, tall | Card height, to stand 1, 2 and 3 u tall | Then this wide |
|---|---|---|---|
| Small | 0.703 | 1.42 | 1.4 u |
| Medium | 0.656 | 3.05 | 2.6 u |
| Large | 0.702 | 4.27 | 4.2 u |

**The tints, for slimes only** (measured as CIEDE2000; under about 10, two colours are easy to mix up). With no
shape to help, Fire and Earth have to differ in lightness, light against dark:

| | Fire | Earth | Apart, normal sight | Red-blind | Green-blind | Blue-blind |
|---|---|---|---|---|---|---|
| In Michael's picture | `#FD5621` | `#9D7444` | 23 | **7** | 14 | 17 |
| The game's element colours today | `#FF7326` | `#8C6B40` | 25 | 15 | 22 | 20 |
| **Proposed** | `#FF7326` | `#70462B` | 34 | 27 | 36 | 29 |

- **Only Earth changes,** and only on slimes. Fire stays as light as it is: if the bible's redder Fire (`#FF4A1C`) is
  approved, slimes keep `#FF7326`.
- Dark Earth is still 18 from the outline in its shadow tone, and at least 15 from every other slime in every view.
- Ice, Air and gray keep their colours.

---

## The small slime (landscape 1536×1024)

**Attach, in this order:** (1) the sizes picture, `ArtSource/_style/AI/_raw/ch1-slime-family.png`; (2) the
village picture, `ArtSource/_style/AI/_raw/ch1-village.png` (its hurt slime). New chat; keep it for the bigger slimes.
**Judge:** hold it at arm's length. Is the bottom left one plainly about to do something?

```
A character sheet for a 2D side-scrolling game: four drawings of the same creature, the small slime
in the first attached image (the little one next to the knight). A 2x2 grid with clear empty space
around each. Keep its design exactly: a smooth, low dome a little wider than it is tall, a flat base,
and a small round nub of a tail at its back, on the left. It faces three-quarters to the right.

All four have exactly the same body: the same size, about 400 pixels tall, the same outline, the same
shading and the same highlight. Only the face changes:
(1) top left: no face at all, just the body;
(2) top right, at rest: the two tall black oval eyes of the first attached image, and no mouth;
(3) bottom left, about to jump at somebody: eyes twice as big, round and white with small black pupils
fixed on something to the right, short thick eyebrows slanting down between them, and a tight, wobbly,
determined mouth. Silly, not scary, and so clear that it reads when the slime is the size of a thumb;
(4) bottom right, hurt: both eyes squeezed shut into a > and a <, like the hit slime in the second
attached image, and a small, wavy open mouth.
Every part of a face sits inside the body, clear of the outline, the highlight and the shadow.

Colours: greys only, because the game adds the colour. The body is one flat light grey (#C4C4C4) with
exactly one darker grey (#8A8A8A) along its underside, meeting it in one clean, hard edge, and one
small pure white highlight near the top. The eyes are near-black, and white where they are wide open.
The slime is solid, not see-through, with nothing inside it.

Style: clean 2D vector cartoon art. A bold, smooth, even outline in warm near-black (#1A1917), about
20 pixels thick around the whole body. Light from directly above. No gradients, no texture, no glow, no
drips, no motion marks, no ground shadow.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## The medium slime (landscape 1536×1024)

**Attach:** the sizes picture again. Same chat as the small slime.
**Judge:** cover everything but the bottom left one. Is it plainly about to spit?

```
The same kind of character sheet for the medium slime: the third figure in the top row of the attached
image, the one with round cheeks. Four drawings in a 2x2 grid with clear empty space around each.
Keep its design exactly: a smooth dome a little wider than it is tall, a flat base, a round nub of a
tail at its back, on the left, and two soft, fat cheeks. No shoulders, no muscles, no arms. It faces
three-quarters to the right.

(1) top left: no face at all, just the body with its cheeks;
(2) top right, at rest: exactly the same body, with the two tall black oval eyes and the small pursed
mouth of the attached image;
(3) bottom left, about to spit: the same slime holding a huge mouthful. Both cheeks are blown up like
balloons, more than twice as big, bulging out past the sides of its body; the eyes are round, white and
bulging with small black pupils fixed on something to the right; the lips are squeezed into a tiny
knot. Silly, not scary, and the clearest drawing of the four;
(4) bottom right, hurt: the same body as the first, both eyes squeezed shut into a > and a <, and a
small, wavy open mouth.
Draw all four at the same scale, the first about 400 pixels tall. Every eye and mouth sits inside the
body, clear of the outline, the highlights and the shadow.

Colours: greys only, because the game adds the colour. The body is one flat light grey (#C4C4C4) with
exactly one darker grey (#8A8A8A) along its underside, meeting it in one clean, hard edge, and pure
white highlights. The eyes are near-black, and white where they are wide open. The slime is solid, not
see-through, with nothing inside it.

Style: clean 2D vector cartoon art. A bold, smooth, even outline in warm near-black (#1A1917), about
10 pixels thick around the whole body. Light from directly above. No gradients, no texture, no glow, no
drips, no motion marks, no ground shadow.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## The large slime (landscape 1536×1024)

**Attach:** the sizes picture again. Same chat.
**Judge:** beside the gorilla champion, is it still plainly only a slime?

```
The same kind of character sheet for the large slime: the last figure in the top row of the attached
image, the one with the heavy brow. Four drawings in a 2x2 grid with clear empty space around each.
Keep its design exactly: a great wide dome with a flat base, a round nub of a tail at its back, on the
left, and one heavy, drooping brow that sticks out over its face. No shoulders, no muscles, no arms. It
faces three-quarters to the right.

(1) top left: no eyes and no mouth, just the body with its brow;
(2) top right, at rest: exactly the same body, with two tall black oval eyes just under the brow, not
touching it, and no mouth;
(3) bottom left, about to slam down on somebody: the same slime reared up, its whole body stretched a
third taller and narrower and leaning back to the left, its base still flat on the ground; the brow
lifted high; the eyes round and white with small black pupils glaring down to the right; a wide, flat,
straining mouth with two blunt teeth. Silly, not scary, and the clearest drawing of the four;
(4) bottom right, hurt: the same body as the first, both eyes squeezed shut into a > and a < just under
the brow, and a small, wavy open mouth.
Draw all four at the same scale, the first about 340 pixels tall. Every eye and mouth sits inside the
body, clear of the outline, the brow, the highlight and the shadow.

Colours: greys only, because the game adds the colour. The body is one flat light grey (#C4C4C4) with
exactly one darker grey (#8A8A8A) along its underside, meeting it in one clean, hard edge, and pure
white highlights. The eyes are near-black, and white where they are wide open. The slime is solid, not
see-through, with nothing inside it.

Style: clean 2D vector cartoon art. A bold, smooth, even outline in warm near-black (#1A1917), about
6 pixels thick around the whole body. Light from directly above. No gradients, no texture, no glow, no
drips, no motion marks, no ground shadow.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

---

## For step 5: the big slime (`prop/big-slime`)

The body is being redesigned as village scenery. The body cuts described below are earlier drafts;
the six separate expressions stay available for scenes that need them.

It takes things all through Stage 1, then blocks the road. It is the same creature, with no arms and no brow, in the
same greys: its purple is still *Proposed*, and grey keeps that open.
- **Solid,** so it is one body with no front layer. Nothing it takes is ever seen inside it.
- **One body, as large as the sheet allows,** because it grows to about 7 u tall and 10 u wide, with its faces on their own
  sheet. Gulping and straining are squash and stretch, plus a face.
- **Its line must not grow with it.** It is drawn for the biggest size, 6 px for 0.05 u. The cut thickens it for the
  smaller ones.
- Files: `props/big-slime/AI/big-slime-body__ai_v1.png`, and `-face-rest`, `-eyeing`, `-gulp`, `-full`, `-strain`, `-relief`.

## The big slime's body (landscape 1536×1024)

**Attach:** the small slime's sheet, `ArtSource/enemies/AI/_raw/slime-grunt.png`. New chat; keep it for its faces.
**Judge:** would a knight rather not walk into that?

```
One single drawing of one creature, for a 2D side-scrolling game: the slime in the attached image,
grown as big as a barn. It is the same creature, with the same smooth dome, the same flat base, the
same round nub of a tail at its back on the left, the same three greys and the same clean finish. But
now it is enormously fat and heavy: its lower half sags and spreads out into two thick, soft rolls,
wider than the dome above them, as if it has eaten far too much and means to eat more. It faces
three-quarters to the right.

Draw only the body: no eyes, no mouth, no face at all, no arms, no brow, no muscles. The upper right
part of the dome, where a face will go, is left completely plain. It is solid, not see-through, with
nothing inside it and nothing stuck to it.

It fills the picture: about 1300 pixels wide and 850 pixels tall.

Colours: greys only, because the game adds the colour. The body is one flat light grey (#C4C4C4) with
exactly one darker grey (#8A8A8A) along the underside of the dome and of each roll, meeting it in
clean, hard edges, and one pure white highlight near the top.

Style: clean 2D vector cartoon art. A bold, smooth, even outline in warm near-black (#1A1917), about
6 pixels thick around the whole body, and the edges of the rolls inside it drawn with the same line,
tapering to a point. Light from directly above. No gradients, no texture, no glow, no motion marks, no
ground shadow.

Output: a single image, landscape 1536x1024, transparent background, the creature whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## Fix the big slime's body: one roll, one dome (landscape 1536×1024)

Drawn on 2026-12-18, the body above came out as three neat tiers, which read as a swirl of poop. **This one replaces it.**

**Attach:** `ArtSource/props/big-slime/AI/_raw/big-slime-body.png`. In its chat, or a new one.
**Judge:** squint at it until it is only a shape. Is it a huge, slumped slime, and nothing else?

```
Edit the attached picture. Keep the same creature: the same two greys, the white highlight near the top, the
same clean outline, the round nub of a tail at the lower left, the flat base, and the same size in the
picture, about 1300 pixels wide and 850 tall. Change only its shape. Now it is three neat tiers stacked on
each other; it must become one huge dome sitting on one thick roll.

Take the middle tier away completely, and let the dome grow down and outwards to fill its place:
- the dome is nearly the whole creature: three quarters of its height, and almost as wide as the roll
  under it. It is lopsided, like a huge beanbag that has slumped: its highest point is right of the
  middle, its right side bulges forward, round and heavy, and its left side slopes away long and low
  towards the tail. From the roll on one side, over the top, to the roll on the other, its outline is one
  single, smooth, unbroken curve;
- the roll is one low, thick, soft cushion along the bottom, pressed flat by the dome on top of it:
  thicker at the front, on the right, and thinner towards the tail;
- one line, and only one, crosses the body: where the dome sags over the roll. It droops unevenly, lowest
  under the heavy right side, and tapers to a point at both ends.
There are no tiers, no steps, no rings, no coil and no swirl, and the top is broad and round, never a tip.

Draw only the body: no eyes, no mouth, no face, no arms. The upper right part of the dome, where its face will
go, stays completely plain. It is solid, with nothing inside it and nothing stuck to it.

Colours: one flat light grey (#C4C4C4), exactly one darker grey (#8A8A8A) along the underside of the dome and
of the roll, meeting it in a clean, hard edge, and one pure white highlight. Style: clean 2D vector cartoon
art, a bold, smooth, even outline in warm near-black (#1A1917), about 6 pixels thick. No gradients, no texture,
no glow, no ground shadow.

Output: a single image, landscape 1536x1024, transparent background, the creature whole with a clear margin,
nothing cropped, no text, no watermark, no border.
```

## The big slime's faces (landscape 1536×1024)

**Attach:** nothing. Same chat as its body.
**Judge:** is it annoying in a way that makes you laugh? It is a thief, not a monster.

```
Now six faces for that same slime, on their own: only eyes and mouths, floating on a transparent
background with no body, no head and no outline of a head around them. A 3x2 grid with clear empty
space between the faces. Every face looks three-quarters to the right, and all six are at the same
scale, the size they would be on the body you just drew, each about 400 pixels wide.

(1) top left, at rest: the two tall black oval eyes of the small slime, and a small, smug, closed smile;
(2) top middle, it has spotted something it wants: eyes twice as big, round and white, their black
pupils slid all the way to the right, over a wide, greedy, crooked grin;
(3) top right, gulping: the eyes squeezed shut into two happy upward curves above an enormous open
mouth, wider and taller than everything else on the face: one plain black opening, with no teeth and
no tongue;
(4) bottom left, full: the eyes closed in two contented downward curves, and the lips pressed shut in
a fat, satisfied smile;
(5) bottom middle, straining with all its might: the eyes squeezed into a > and a <, short thick
eyebrows pressed down on them, and a tight, wobbling mouth of clenched teeth;
(6) bottom right, pure relief: the eyes half closed and dreamy, and a small round open mouth.
It is greedy and pleased with itself, silly, and never scary.

Colours: only warm near-black (#1A1917) and pure white. Every white part has an even black line around
it, about 8 pixels thick. No grey, no pink, no tongue, no blush, no sweat drops, no motion marks.
Style: clean 2D vector cartoon art, flat, no gradients, no texture, no glow.

Output: a single image, landscape 1536x1024, transparent background, every face whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## The big slime as scenery

**Attach:** `ArtSource/_style/AI/_raw/ch1-village.png`; then `ArtSource/props/big-slime/AI/_raw/big-slime-body-2.png` as the old silhouette to move away from.
**Judge:** does each version read as part of the village landscape until you notice it is a slime?

```
Make one wide comparison sheet with three equal side-by-side village scenes and narrow clean gutters, no text. Match the reference village's painted, rounded storybook roofs, trees and roadside. In every panel, show exactly one cottage and one tiny big-headed knight in a fully closed helmet on the road for scale. A massive slime lies beyond the road behind the roofs and trees, the size of a small hill. Give it soft painted edges and the same low contrast as the hills; no character outline. Left: no face, broad low mound half-hidden behind a row of trees. Middle: a single partly hidden eye above the roofs, higher asymmetrical mound with its bulk spreading sideways. Right: a long sleepy hill with two subtle closed eyes between tree crowns, its weight sagging toward one end. Every silhouette can be staged later lying across the road as the way inside: keep the base broad and one lower side clear enough for entry, with no painted doorway. Keep the road clear in these views. These are three visibly different silhouettes of the same creature; no powers, no glow, no bloom, fog, vignette or colour grade.
```
