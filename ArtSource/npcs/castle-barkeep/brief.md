# Brief: the castle tavern's barkeep (`npc/castle-barkeep`)

**What:** the castle's shopkeeper, a barkeep (Michael, 2026-12-03). Each area gets its own
shopkeeper, each a skin on the same body. His skin uses **the heroes' body**: the same parts,
canvases, pivots and layers as the knight (`docs/art/HERO_TEMPLATE.md` §2–6), so his parts drop
onto the same skeleton. He is touchable, so he carries the bold outline (D16).

**His look**, from tavern frame C (spec §3):
- a bushy beard and curly hair;
- a cream shirt with the sleeves rolled up;
- a brown apron;
- a white towel over one shoulder;
- a pewter mug in hand.

He has no name, backstory or lines: those wait for the story (D56).

**Today:** `AI/castle-barkeep-framecut__ai_v0.png` is a stand-in cut out of frame C: his upper body
only, all one piece.

## What his skin needs (Art lane, 2026-12-03)

His animations come from the spec (§4): **idle** (polishing a mug), **greet** (a player comes into
the shop's reach) and **"sold!"** (a sale goes through).

- **Heads: `neutral`, `blink`, `greet`, `cheer`** in place of a hero's `attack`, `hurt` and `ko`.
  - He never attacks, and nothing hits him, so a hero's fighting faces would never show.
  - `greet` is a big open grin, and `cheer` the delighted laugh of a sale.
  - `blink` keeps him alive. A puppet that never blinks looks dead, and swapping closed eyes in
    for a tenth of a second every few seconds is the cheapest life a character can have.
  - Four heads, the same count as a hero's.
- **Hands: the knight's `open`, `fist` and `grip`, plus one more, `cloth`** (his back hand
  clutching a polishing rag).
  - `greet` waves an open hand, and "sold!" pumps a fist.
- **The mug is a held prop, like a weapon** (HERO_TEMPLATE §9 and §10).
  - It is drawn alone, with its pivot on the handle. The front hand's `grip` holds it at layer 9,
    under the fingers.
  - Being separate, it can be raised in a toast, set down on the bar or swapped for another
    shop's tool, and no hand has to be redrawn.
- **The towel and the apron skirt are the template's two optional parts.** The towel is
  `back-piece`, hanging down his back from one shoulder. The apron skirt is `waist-piece`, over
  his hips.
  - Being loose, they trail a beat behind his moves (the bible's follow-through, §8).
- **The idle:** his front hand holds the mug, and his back hand rubs it with the cloth. In the
  template the back arm sits behind the torso (layers 1–2), so while he polishes, the back arm
  and hand draw in front of the torso. That is the Builder's call when he is animated.

**19 drawings** across three sheets (8 + 7 + 4), run in one chat:
- the 15 template drawings;
- the 2 optional parts;
- `hand-back-cloth` (the cloth only ever goes in the back hand, so there is no front one);
- the mug.

### For the Builder: he needs a step behind the bar

On the heroes' body his hands hang at hip level, about 0.34 u off the floor (0.17 H). Even with an
arm raised straight up, a hand stays below about 1.0 u.

The bar counter is about **1.1 u tall** (`castle-tavern-bar-counter__ai_v1.png` is 723 × 251 px,
laid out 3.2 u wide). Standing on the floor behind it, he would show only the top of his head: no
mug, no wave, no fist pump.

He needs to stand on a **hidden step behind the bar, about 0.5 u high**. Frame C shows the same
thing: the barkeep's shoulders and hands are above the counter.

## The cut (Art lane)

`ArtSource/rig/hero-template/cut_parts.py`, reused, fits every part to the knight's template
sizes and places it on the template's canvas, with its joint on the pivot (HERO_TEMPLATE §4).
- Save the three sheets as `AI/_raw/barkeep-a.png`, `barkeep-b.png` and `barkeep-c.png`, then run
  `python ArtSource/rig/hero-template/cut_parts.py castle-barkeep`.
- Files: `AI/castle-barkeep-<part>-<label>__ai_v1.png`. Single-drawing parts use `default`, and the
  mug is `castle-barkeep-mug__ai_v1.png`.
- **How sheet C is fitted** (ready 2026-12-03, tested on made-up sheets):
  - The towel and the apron skirt are scaled to the template's optional parts (§4): the towel 420 px
    tall, the skirt 130 px. Each hangs from a pivot at its top centre, just below its top edge.
  - The cloth hand is sized to match the open back hand by the width of its wrist, not by its area,
    because the cloth would make it look too big and shrink the hand.
  - The mug is scaled to 200 px tall, about the size of his fist. Its pivot is the middle of the
    handle's bar, level with the centre of the hole in the handle.
- The cut prints how much of each part falls off its canvas.
  - The cloth hand shares the hands' 320 × 320 canvas, so a big cloth would be cut off. If it is,
    edit it in the chat: "Keep everything; make the cloth smaller, bunched up inside his fist."
- The cut also sends back an assembled preview of him, for approval (`AI/_raw/assembled-preview.png`).

**Fixing a wrong part:** edit it in the same chat, for example "Keep everything; redraw only the
back leg so it is the same length as the front leg."

## Barkeep sheet A: the 8 base parts (portrait 1024×1536)

**Attach, in this order:** (1) his stand-in,
`ArtSource/npcs/castle-barkeep/AI/castle-barkeep-framecut__ai_v0.png` (his look, cut from frame C);
(2) the knight's parts sheet, `ArtSource/rig/hero-template/AI/_raw/sheet-a.png` (how the parts come
apart, and their sizes); (3) the layout guide, `ArtSource/rig/hero-template/guides/parts-sheet-a.png`

```
Make a body-parts sheet for a 2D cut-out animation rig of the friendly tavern barkeep in the
first attached image. He must fit exactly the same puppet skeleton as the knight in the second
attached image, so draw each of his parts the same size and shape as the knight's matching part,
and lay them out exactly like the third attached image: each grey shape there shows the position
and rough size of one part. Replace each grey shape with the barkeep's matching part, as if he
had been taken apart like a paper puppet.

His look, from the first image: curly brown hair, a big bushy brown beard and moustache, rosy
cheeks and a round nose; a cream shirt with its sleeves rolled up, showing bare forearms; a brown
apron over the shirt; brown trousers and sturdy brown boots. He faces three-quarters to the right,
like the knight.

Top row: his huge head (left), the same size as the knight's head, with a warm, friendly
closed-mouth smile and open eyes; his beard belongs to the head and may hang below the chin. His
short, round torso without head, arms or legs, wearing the shirt and the bib of the apron (right).
Middle row: his front arm hanging straight down from the shoulder to the wrist, with its rolled-up
sleeve and bare forearm; his back arm, the same; his big round front hand, relaxed and open; his
back hand, the same.
Bottom row: his short front leg with its boot, hanging straight down from the hip, the boot
pointing right; his back leg with its boot, the same.

Rules for every part:
- Draw each part whole, including the end that would be hidden under the next part: every arm
  and leg top, and the bottom of the head, finishes in a full round cap, like a ball joint.
- Arms and legs hang straight down; boots point to the right; the head faces three-quarters to the
  right.
- The back arm, back hand and back leg are one shade darker than the front ones.
- No part overlaps or touches another; leave clear empty space between all parts.
- He holds nothing: the mug, the polishing cloth, the towel and the apron's skirt are drawn
  separately.

Style: clean 2D vector cartoon art for a side-scrolling action game. Bold, smooth, clean outlines
in warm near-black (#1A1917): the outer silhouette line is thick, about 1/36 of the character's
height; inner detail lines are half that. Flat, saturated fill colours, each with exactly one
hard-edged shadow tone about 25% darker and slightly cooler, and at most one small highlight.
Light comes from directly above, so the shading is symmetrical left to right. No gradients, no
texture, no noise, no painted ground shadow. Big-head proportions: the head is about two-thirds
of the total height and sits straight on a short, round body with no visible neck; short arms
with big round hands; short stubby legs with small boots. Friendly, expressive, bouncy.

Output: a single image, portrait 1024x1536, transparent background, no grey guide shapes left
visible, every part whole with a clear margin, nothing cropped, no text, no labels, no watermark,
no border.
```

## Barkeep fix: open eyes, and no sleeve on the torso

**Attach:** nothing, if you send it in the chat that drew barkeep sheet A. In a new chat, attach
`ArtSource/npcs/castle-barkeep/AI/_raw/barkeep-a.png`

```
Keep everything exactly the same, same parts, sizes and places; change only two things: give the
head open eyes with the same warm closed-mouth smile, and remove the cream sleeve drawn on the left
side of the torso, so the torso has no arm on it.
```

## Barkeep sheet B: the 7 variants (portrait 1024×1536)

**Attach, in this order:** (1) your approved barkeep sheet A; (2) the knight's variants sheet,
`ArtSource/rig/hero-template/AI/_raw/sheet-b.png`; (3) the layout guide,
`ArtSource/rig/hero-template/guides/parts-sheet-b.png`. Use the same chat as sheet A.

```
Using the barkeep's body parts from the first attached image, make a second body-parts sheet with
alternate drawings of his head and hands, laid out exactly like the third attached image: each
grey shape there shows the position and rough size of one part. The second attached image shows
the same kind of sheet made for a knight. Every part must be the same scale and the same style as
in the first image.

Row 1: his head greeting a customer, with a big open-mouthed grin, eyebrows raised and eyes wide
open (left); his head laughing with delight, eyes squeezed shut in happy curves and mouth wide
open, as when he makes a sale (right).
Row 2 (centre): his head exactly as in the first image, with the same smile, but with his eyes
closed, mid-blink.
Row 3: his front hand as a clenched fist; his front hand gripping a handle (an empty grip, holding
nothing); his back hand as a fist; his back hand gripping, the same.

Rules for every part:
- Each head is exactly the same size and shape as the head in the first image, hair and beard
  included; only the face changes.
- The back hands are one shade darker than the front ones.
- No part overlaps or touches another; leave clear empty space between all parts.

Style: clean 2D vector cartoon art for a side-scrolling action game. Bold, smooth, clean outlines
in warm near-black (#1A1917): the outer silhouette line is thick, about 1/36 of the character's
height; inner detail lines are half that. Flat, saturated fill colours, each with exactly one
hard-edged shadow tone about 25% darker and slightly cooler, and at most one small highlight.
Light comes from directly above, so the shading is symmetrical left to right. No gradients, no
texture, no noise, no painted ground shadow. Big-head proportions: the head is about two-thirds
of the total height and sits straight on a short, round body with no visible neck; short arms
with big round hands; short stubby legs with small boots. Friendly, expressive, bouncy.
Match the first attached image exactly: same outline weight and colour, same flat colours and
single shadow tone.

Output: a single image, portrait 1024x1536, transparent background, no grey guide shapes left
visible, every part whole with a clear margin, nothing cropped, no text, no labels, no watermark,
no border.
```

## Barkeep sheet C: the towel, the apron skirt, the mug and the cloth (landscape 1536×1024)

**Attach:** your approved barkeep sheet A. Use the same chat.

```
Four more separate pieces for the barkeep in the attached image, at exactly the same scale and in
the same style as his body parts there. Lay them out in a 2x2 grid of equal cells, one piece per
cell, each centred with clear empty space around it, no piece touching another:
(1) top left: his white towel with a blue stripe, as it hangs down his back from one shoulder:
drawn hanging straight down, with its top end folded over a rounded cap where it hangs from the
shoulder.
(2) top right: the skirt of his brown apron, the short part that hangs from his belt over the tops
of his legs: drawn flat and hanging straight down, its top edge straight where it hangs from the
belt.
(3) bottom left: a chunky pewter-grey tankard mug with a big round handle, seen three-quarters to
the right with the handle on its left side and room inside the handle for fingers, about as big
as his fist.
(4) bottom right: his back hand, one shade darker than his front hand, clutching a small crumpled
white polishing cloth bunched up inside his fist, only a little of it showing around his fingers,
with no loose end hanging down; the hand and cloth together are no bigger than his open hand.

Style: clean 2D vector cartoon art for a side-scrolling action game. Bold, smooth, clean outlines
in warm near-black (#1A1917): the outer silhouette line is thick, about 1/36 of the character's
height; inner detail lines are half that. Flat, saturated fill colours, each with exactly one
hard-edged shadow tone about 25% darker and slightly cooler, and at most one small highlight.
Light comes from directly above, so the shading is symmetrical left to right. No gradients, no
texture, no noise, no painted ground shadow. Big-head proportions: the head is about two-thirds
of the total height and sits straight on a short, round body with no visible neck; short arms
with big round hands; short stubby legs with small boots. Friendly, expressive, bouncy.
Match the attached image exactly: same outline weight and colour, same flat colours and single
shadow tone.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a
clear margin, nothing cropped, no text, no labels, no watermark, no border.
```
