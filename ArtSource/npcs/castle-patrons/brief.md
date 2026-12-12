# Brief: two tavern patrons (`npc/castle-patron-1`, `npc/castle-patron-2`)

**What they are:** two ordinary townsfolk with mugs behind the tavern's table, so the room isn't
empty. They are background life, and nothing more.
- **No lore (D56).** They have no names, no story, no lines, no factions and no symbols, just two
  looks that sit in frame C beside the barkeep: an old fellow and a stout woman.
- **The folders are numbered,** `castle-patron-1` and `castle-patron-2`, so that nothing about them
  reads as a name.
- **They are skins on the heroes' body,** like the barkeep (`docs/art/HERO_TEMPLATE.md` §10): the
  same canvases, pivots and layers, cut by the same tool.
- **They carry the bold outline, like every character.** Frame C's style counts characters among
  the outlined things. Drawn without it, they would look like part of the room beside an outlined
  barkeep.
  - They sit behind the table and never get the interact prompt, so they read as people, not as
    things to use.

## As lean as the job allows: 7 drawings each, one sheet each

They only ever sit behind the table, raise a mug and cheer, so each patron needs:

| Part | Labels | Why |
|---|---|---|
| `head` | `neutral` · `cheer` | sitting and drinking; the cheer is a toast |
| `torso` | `default` | |
| `arm-front`, `arm-back` | `default` | |
| `hand-front` | `grip` | holds the mug |
| `hand-back` | `open` | resting |

- **No legs:** the table and the bench in front of it hide everything below the tabletop.
- **No blink:** a patron is small on screen at the back of the room.
- **No mug of their own:** each holds the barkeep's mug, `castle-barkeep-mug__ai_v1.png`, in the
  front hand's grip at layer 9, as the barkeep does (HERO_TEMPLATE §10).
- **Two sheets in all, one per patron.** Fourteen drawings would fit on one sheet only at half the
  size, and with two people on one sheet a part can end up on the wrong one.
- Each sheet follows the seated layout guide,
  `ArtSource/rig/hero-template/guides/parts-sheet-seated.png`: two heads, then the torso, then the
  arms and hands.

## The cut

- Save the sheets as `castle-patron-1/AI/_raw/patron-1.png` and `castle-patron-2/AI/_raw/patron-2.png`.
- Snap their alpha (`python ArtSource/_tools/imgprep.py snap-alpha <sheet>`, after a backup).
  Patron 2's sheet came with a haze of alpha 3–41 over its whole background, so it was cleaned with
  `imgprep.snap_alpha(sheet, clear=48, solid=245)`.
- Then run `python ArtSource/rig/hero-template/cut_parts.py castle-patron-1`, and the same for
  `castle-patron-2`.
- **Files:** `castle-patron-<n>/AI/castle-patron-<n>-<part>-<label>__ai_v1.png`.
- **The hands are sized from the open back hand.** A skin without an open front hand (these two)
  is sized that way: the back hand is the same size, one shade darker. The knight's and the
  barkeep's cuts are unchanged; their tests still pass.
- The cut sends back an assembled preview of each patron for approval
  (`castle-patron-<n>/AI/_raw/assembled-preview.png`). It shows them without legs or a mug.

## For the Builder: where they sit

Positions are suggestions, checked by drawing the room through the game's camera angles. Confirm them
in a screenshot.
- **Behind the table, at z ≈ 3.42.** That is behind the table (3.35) and in front of the barrels
  (3.45 and 3.5), so they never fight the barrels for the same depth.
- **At x ≈ −0.45 and x ≈ 1.45, one on each of the table's outer legs.**
  - The table's legs stand at x −0.62..−0.22, 0.29..0.71 and 1.23..1.62. Between them you can see
    through to the wall.
  - Centring each patron on a leg puts the solid leg where their missing legs would be. Patron 1
    also has the bench (x −1.07..0.87) in front.
  - The jug and candle on the table stand between the two of them.
- **On a hidden seat, hips about 1.15 u up**, like the barkeep's hidden step behind the bar. Any
  lower, and the jug and mugs on the table hide everything but their heads.
- **Patron 2 flipped to face left,** so they face each other across the table. Mirroring a puppet
  costs no drawing.
- **Animation, the Builder's call:**
  - an idle sway, with now and then a sip (the front arm brings the mug up);
  - `cheer` with the mug raised high when the barkeep's "sold!" plays.
  - These are suggestions; when they cheer is a design call, not lore.
  - **Keep the back arm down, even in the cheer.** Both torsos have the far sleeve drawn on. With the
    arm down it reads as that arm's top; with the arm raised it is left behind as a stump, and the
    head hides the raised hand anyway.

## Patron 1 sheet (portrait 1024×1536)

**Attach, in this order:** (1) the barkeep's sheet A, `ArtSource/npcs/castle-barkeep/AI/_raw/barkeep-a.png`
(the style and the sizes to match); (2) the seated layout guide,
`ArtSource/rig/hero-template/guides/parts-sheet-seated.png`. Start a new chat.

```
Make a body-parts sheet for a 2D cut-out animation rig of a tavern patron. He must fit exactly
the same puppet skeleton as the barkeep in the first attached image, so draw each of his parts the
same size and shape as the barkeep's matching part, and lay them out exactly like the second
attached image: each grey shape there shows the position and rough size of one part. Replace each
grey shape with the patron's matching part, as if he had been taken apart like a paper puppet. He
sits behind a table, so he has no legs: draw none.

His look: an old fellow, bald on top with a fringe of fluffy white hair, bushy white eyebrows, a
big white moustache and no beard, a long round nose and rosy cheeks; a moss-green tunic with a
darker green collar and a brown patch on one elbow, its sleeves down to the wrists. He faces
three-quarters to the right, like the barkeep. He is an ordinary townsman: no armour, no weapons,
no badges, symbols or jewellery.

Top row: his huge head (left), the same size as the barkeep's head, with a contented closed-mouth
smile and open eyes; the same head again (right), exactly the same size and shape, hair and
moustache included, cheering: eyes squeezed shut in happy curves and mouth wide open in a laugh,
as when raising a mug in a toast.
Middle row: his short, round torso without head or arms, in the tunic.
Bottom row: his front arm hanging straight down from the shoulder to the wrist, in its sleeve; his
back arm, the same; his big round front hand gripping a handle (an empty grip, holding nothing);
his back hand, relaxed and open.

Rules for every part:
- Draw each part whole, including the end that would be hidden under the next part: every arm
  top, and the bottom of each head, finishes in a full round cap, like a ball joint.
- Arms hang straight down; both heads face three-quarters to the right.
- The back arm and back hand are one shade darker than the front ones.
- No part overlaps or touches another; leave clear empty space between all parts.
- He holds nothing: his mug is drawn separately.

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

## Patron 2 sheet (portrait 1024×1536)

**Attach, in this order:** (1) your approved patron 1 sheet; (2) the seated layout guide,
`ArtSource/rig/hero-template/guides/parts-sheet-seated.png`. Use the same chat as patron 1.

```
Make a second body-parts sheet, for another tavern patron, at exactly the same scale and in the
same style as the patron in the first attached image, and laid out exactly like the second attached
image: each grey shape there shows the position and rough size of one part. Replace each grey shape
with this patron's matching part, as if she had been taken apart like a paper puppet. She sits
behind a table, so she has no legs: draw none.

Her look: a stout, cheerful townswoman with auburn hair pulled up in a big round bun and a few
loose curls, rosy round cheeks and a wide smile; a mustard-yellow dress with a cream blouse showing
at the neck, its sleeves pushed up to the elbows showing bare forearms. She faces three-quarters to
the right, like the first patron. She is an ordinary townswoman: no armour, no weapons, no badges,
symbols or jewellery.

Top row: her huge head (left), the same size as the first patron's head, with a warm closed-mouth
smile and open eyes; the same head again (right), exactly the same size and shape, hair included,
cheering: eyes squeezed shut in happy curves and mouth wide open in a laugh, as when raising a mug
in a toast.
Middle row: her short, round torso without head or arms, in the dress and blouse.
Bottom row: her front arm hanging straight down from the shoulder to the wrist, with its pushed-up
sleeve and bare forearm; her back arm, the same; her big round front hand gripping a handle (an
empty grip, holding nothing); her back hand, relaxed and open.

Rules for every part:
- Draw each part whole, including the end that would be hidden under the next part: every arm
  top, and the bottom of each head, finishes in a full round cap, like a ball joint.
- Arms hang straight down; both heads face three-quarters to the right.
- The back arm and back hand are one shade darker than the front ones.
- No part overlaps or touches another; leave clear empty space between all parts.
- She holds nothing: her mug is drawn separately.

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
