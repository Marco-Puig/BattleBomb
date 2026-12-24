# Brief: the four knights, in parts (`hero/ash`, `hero/quake`, `hero/frost`, `hero/gust`)

**What:** the four heroes' skins on the test knight's skeleton (`docs/art/HERO_TEMPLATE.md`), as take A draws them:
`ArtSource/_style/AI/_raw/ch1-knights-a.png`. Their look is settled, always with a closed helmet (Michael).

- **The same two prompts make all four.** Only the first picture changes: the knight alone, cut out of take A into
  `ArtSource/heroes/<name>/AI/_raw/<name>-look.png`. **A new chat for each knight,** or they borrow each other's armour.
- **15 drawings each,** plus the loose part two of them have: Ash's cape and Gust's scarf tails (`back-piece`). Frost's
  fur collar belongs to the torso.
- **Their line is drawn thicker than in take A,** where it was 1/51 of their height. The test knight's is 1/40, and so
  is everything they fight: 20 px on these sheets.
- **The cut:** `ArtSource/rig/hero-template/cut_parts.py`, one row each in its `SKINS`, as for the barkeep. The loose
  part is a fourth row of sheet A. Files: `heroes/<name>/AI/<name>-<part>-<label>__ai_v1.png`.

Both sheets are cut for all four knights (`python ArtSource/rig/hero-template/cut_parts.py <name>`).
All parts land on the template's canvases. For whoever puts them in the game:
- **The hero puppet has no `back-piece`.** Ash's cape needs one: behind everything, at (−60, 330) from the hips. It hangs a
  little further back than the template says, so it shows behind the far arm.
- **Gust's scarf tails hang straight down, hidden behind the body.** They have to be swung back to be seen.
- **Lower the neck joint by 75 template px = 0.09375 world units** (2 u / 1600 px), from y = 368 px to y = 293 px
  relative to the hips. Keep the 85% head scale and existing 1440 × 1280 canvas and (0.534, 0.142) sprite pivot.
  Use `head-<label>__ai_v2.png` for all four expressions on each knight, including `rig/hero-template/AI/`.
  These edits remove only the protruding neck ball; keep the v1 files as sources.
- **Ash's closed hands wear an orange cuff and his open hand doesn't,** so it pops in when he makes a fist.
- **Ash's eyes glow in the slit when he attacks and when he is hurt.** Nobody asked for them, but they make the two easy
  to tell apart, so sheet B now asks for them on the other three.

---

## Sheet A: the parts (portrait 1024×1536)

**Attach, in this order:** (1) the knight, `ArtSource/heroes/{slot}/AI/_raw/{slot}-look.png`; (2) the test knight's
sheet, `ArtSource/rig/hero-template/AI/_raw/sheet-a.png` (how the parts come apart, and the line); (3) the layout guide,
`ArtSource/rig/hero-template/guides/parts-sheet-a.png`. New chat for this knight.
**Judge:** put the parts back together in your head. Is it the knight in the first picture?

```
Make a body-parts sheet for a 2D cut-out animation rig of the knight in the first attached image. This
knight has to fit exactly the same puppet skeleton as the knight in the second attached image, so draw
each part the same size and shape as the matching part there, and lay the parts out exactly like the
third attached image: each grey shape shows the position and rough size of one part. Replace each grey
shape with this knight's matching part, as if the knight had been taken apart like a paper puppet.

Copy the design exactly from the first image: the same closed helmet with the same eye slit, band,
rivets, holes and dents, the same armour, gloves and brown boots, the same colours. In that picture the
knight is posing. Here every part is straight and relaxed, and the helmet is level.

Top row: the huge helmeted head (left); the short, round torso without head, arms or legs, with its
belt and the cloth flaps that hang from it, and the fur collar if there is one (right).
Middle row: the front arm hanging straight down from the shoulder to the wrist; the back arm, the
same; the big round front hand, relaxed and open; the back hand, the same.
Bottom row: the short front leg with its boot, hanging straight down from the hip, the boot pointing
right; the back leg with its boot, the same.
If the knight wears a cape, or a scarf with loose tails, leave it off the torso and draw it once on its
own, below everything else in the middle: hanging straight down from its top edge, about 300 pixels
tall. If not, leave that space empty.

Rules for every part:
- Draw each part whole, including the end that would be hidden under the next part: every arm and leg
  top, and the bottom of the head, finishes in a full round cap, like a ball joint.
- Arms and legs hang straight down; boots point to the right; the head faces three-quarters to the
  right.
- The back arm, back hand and back leg are one shade darker than the front ones.
- No part overlaps or touches another; leave clear empty space between all parts.
- No weapon and no shield: those are drawn separately.

Style: a bold, smooth, even outline in warm near-black (#1A1917), about 20 pixels thick around every
part and half that inside, as heavy as in the second attached image and heavier than in the first. Flat
colours, each with exactly one hard-edged shadow tone, light from directly above. No gradients, no
texture, no glow, no ground shadow.

Output: a single image, portrait 1024x1536, transparent background, no grey guide shapes left visible,
no text, no labels, no watermark, no border.
```

## Sheet B: heads and hands (portrait 1024×1536)

**Attach, in this order:** (1) Ash's second sheet, `ArtSource/heroes/ash/AI/_raw/ash-b.png`; (2) the layout guide,
`ArtSource/rig/hero-template/guides/parts-sheet-b.png`. Same chat as this knight's sheet A.
**Judge:** the face is hidden, so can you still tell angry from hurt?

```
Now a second body-parts sheet for the knight whose parts you just drew: other drawings of the head and
the hands. Lay them out exactly like the second attached image, where each grey shape shows the
position and rough size of one part. The first attached image shows the same sheet for another knight:
use its poses, never its armour.

Row 1: the head, attacking, leaning forward, fierce and determined (left); the head flinching back in
pain (right). The helmet is closed and hides the face, so show the feeling through the shape of the
eye slit, the tilt of the helmet and two simple glowing eyes inside the dark slit, like the ones in the
first attached image but in the colour of this knight's own band: two angry slants when attacking, a >
and a < when flinching.
Row 2 (centre): the head asleep on its feet, slumped to one side, the eye slit drooping, with no eyes in
it. No stars.
Row 3: the front hand as a clenched fist; the front hand gripping a handle (an empty grip, no weapon);
the back hand as a fist; the back hand gripping, the same.

Rules for every part:
- Each head is exactly the head you just drew: the same size, shape, colours, band, rivets and dents.
  Only the eye slit and the tilt change.
- Each hand is exactly the round hand you just drew, closed: the same size, with the same cuff if it had
  one and no cuff if it had none. Nothing sits above it: no ball, no band, no piece of arm.
- The back hands are one shade darker than the front ones.
- No part overlaps or touches another; leave clear empty space between all parts.

Style: exactly the same as the sheet you just drew: the same outline, about 20 pixels thick, the same
flat colours, each with one hard-edged shadow tone, light from directly above. No motion marks, no
gradients, no texture, no glow, no ground shadow.

Output: a single image, portrait 1024x1536, transparent background, no grey guide shapes left visible,
no text, no labels, no watermark, no border.
```
