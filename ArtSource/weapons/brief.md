# Brief: held weapons (`weapon/<definition id>`)

**What:** the weapon sprites the rig holds in `hand-front`, separate from the sack icons: the
Hunting Knife (id 7), the Hunting Bow (id 8) with its arrow, and a sword (the last section,
2026-12-04). Canvas, pivot and orientation:
`docs/art/HERO_TEMPLATE.md` §9. The template's test knight fights with the Hunting Knife, the
only sword-class item.

**Before you start:** SF1 and SF6 must be approved. This sheet comes **before** the item icons:
M9 needs the knight holding his knife, while nothing in M9 waits on icons. Icon Batch B is then
drawn from this sheet, so each icon matches the weapon in hand.

**Pipeline:** save the sheet into the inbox as `ArtSource/_raw/sheet.png`. The Art lane cuts each
piece onto its canvas with the grip on the pivot, as `weapons/hunting-knife/AI/hunting-knife__ai_v1.png`,
`weapons/hunting-bow/AI/hunting-bow__ai_v1.png` and `weapons/hunting-bow/AI/hunting-bow-arrow__ai_v1.png`.

---

## The weapon sheet

**Attach, in this order:** (1) your approved SF1, (2) your approved SF6.

```
Three separate weapon sprites for a 2D side-scrolling game, seen flat from the side, matching
the style of the first attached image exactly; the bow matches the hunting bow in the second
attached image. Arrange them in a row of three equal cells, each centred with clear empty space,
not touching:
(1) a hunting knife standing straight up, point at the top, handle at the bottom, sharp edge
facing right: a short, broad steel blade with a single sharp edge, a wooden handle wrapped in
brown leather, and a small brass guard;
(2) a hunting bow standing straight up, its string on the left side and the curve of the bow
bulging to the right: a simple curved wooden bow wrapped with leather at the grip, a taut
string, no arrow;
(3) a single arrow lying horizontally, pointing right, with a steel tip and pale feather
fletching.
All three are new and plain: no glow, no gems.
Style: clean vector cartoon: bold smooth near-black (#1A1917) outline (thick outer silhouette,
thinner inner lines), flat colours with one hard-edged shadow tone, one small highlight, light
from directly above, no gradients, no texture.

Output: a single image, landscape 1536x1024, transparent background, no hand holding them, no
text, no labels, no watermark, no border.
```

---

## The sword (portrait 1024×1536)

**What (the orchestrator, 2026-12-04):** the sword in the hero puppet's hand. It is the one the blue
knight holds in tavern frame C, drawn to the template.
- **No sword item exists yet.** The Hunting Knife (id 7) is the only sword-class item, so the
  slot is `weapon/sword` for now. When a sword item is defined, the slot takes its id: one
  re-pointed entry (PROVENANCE §6).
- **Canvas and pivot** (HERO_TEMPLATE §9): 512 × 1152 px, pointing straight up, with the centre of
  the grip on the pivot (0.500, 0.200). It is about 0.60 H long (960 px), twice the knife.
  - Pointing straight down from the hand, a 0.60 H sword would go through the floor, so the
    puppet's rest pose holds it up or angled, as frame C does.
- **The grip has to fit the fist.** The grip hand (`hero-template-hand-front-grip`) closes around
  the knife's handle, which is 93 px wide. The prompt asks for a grip about a tenth as wide as the
  sword is long (96 px at 960), and the cut prints the real width.
- **The blade keeps frame C's two tones,** a pale side and a shaded side either side of its ridge.
  The style block asks for shading symmetrical left to right, so the prompt names the blade as
  the exception.

**Files:** `weapons/sword/AI/sword__ai_v1.png`. The first attachment is a close-up of frame C's
sword (the box 468, 668 to 612, 822 of frame C, enlarged 4×).

**The stand-in (2026-12-04):** `weapons/sword/Hand/sword__hand_v0.png`.
- It is the Templar sword turned to point up and put through this same cut, so it has the same
  canvas and pivot. Swapping in `__ai_v1` is a straight file swap.
- Its grip is 87 px wide at the pivot.

**The drawn sword (2026-12-10, GPT step 43):** `sword__ai_v1`, 100% inside its canvas, 950 px
long, grip 106 px wide at the pivot. Short, broad and chunky as asked: the guard is 0.36 of its
length, the blade 0.63, with a round gold pommel. The pivot sits mid-grip. Its PNG had lossy alpha
like a WebP's, so it went through `imgprep.py snap-alpha` before the cut.

**The cut (Art lane, ready 2026-12-04, tested on made-up swords):**
`python ArtSource/cut_sheets.py weapons/sword`. (`weapons` alone also cuts the knife sheet again;
its three pieces come out byte-identical.) It:
1. scales the sword to 960 px long and stands it on its canvas with the grip's centre on the pivot;
2. finds the grip as the longest stretch of even width below the guard, the widest part, so it
   works with or without a pommel;
3. prints how much of the sword is inside the canvas (100% is right) and the grip's width at the
   pivot (about 93 fits the hand). It warns if the widest part is in the top half, which means
   the sword is upside down.

If ChatGPT draws the sword at a slant, or with a hand on it, edit in the same chat: "Keep
everything the same; stand it straight up" or "remove the hand".

**Attach, in this order:** (1) the close-up of frame C's sword,
`ArtSource/reference/castle-tavern-frame/AI/castle-tavern-frame-sword__ai_v1.png`; (2) the
knight's grip hand, `ArtSource/rig/hero-template/AI/hero-template-hand-front-grip__ai_v1.png`

```
A single sword, drawn on its own as a separate sprite for a 2D side-scrolling action game: the
sword the blue knight holds in the first attached image, drawn again whole. Keep its look: a
plain, broad, straight double-edged steel blade with a pointed tip and a ridge down its middle;
a straight gold crossguard with rounded ends; a plain brown grip; and a small round gold pommel
at the end. Short, broad and chunky, a storybook knight's sword: the blade is a little over two
thirds of the whole length, and the guard about a third as wide as the sword is long.
Stand it straight up, point at the top and pommel at the bottom, perfectly vertical, its outline
symmetrical left to right, seen flat from the side. The grip is straight and even, about a tenth
as wide as the sword is long, sized for the closed fist in the second attached image, and nothing
covers it: no hand, no strap, no wrapping that hides its shape. It is new and plain: no glow, no
gems, no engraving.
Colours: the blade is pale steel (#DCDEF2), and the half to the right of its ridge is in its
shade tone (#A6A9C6), like the blade in the first attached image; this is the one exception to
symmetrical shading. The guard and the pommel are gold (#F8BE2A) with a deeper gold shade
(#C98A14); the grip is brown (#94503A) with a darker brown shade (#6E3626).
Match the style of the attached images exactly: same outline weight and colour, same flat colours
and single shadow tone.
Style: a touchable object in a 2D side-scrolling action game, drawn exactly like the game's
characters. Bold, smooth, clean outlines in warm near-black (#1A1917): the outer silhouette line is
thick, inner detail lines are half that. Flat, saturated fill colours, each with exactly one
hard-edged shadow tone about 25% darker and slightly cooler, and at most one small highlight. Light
comes from directly above, so the shading is symmetrical left to right. Chunky, rounded, slightly
exaggerated storybook shapes. No gradients, no fine texture or realistic wood grain, no noise, no
painted ground shadow, and no symbols, emblems or writing anywhere.

Output: a single image, portrait 1024x1536, transparent background, the whole subject inside the
frame with a clear margin, nothing cropped, no text, no watermark, no border.
```

## Balon's Sword (portrait 1024×1536)

**What:** the first boss's signature drop (`docs/world/CHAPTER_1.md`), redrawn from Michael's own
2019 drawing. Nothing about the design changes, only the line and the finish. It needs no pick, so it
can be run at any time.
- **Canvas and pivot:** the sword's (512 × 1152, pivot 0.500, 0.200, 960 px long). The blade leans and
  curves, so the cut needs its own line in `cut_sheets.py`'s `WEAPONS`, with the grip found by eye once.
- **Colours are measured from the original:** lime `#CCDB44`, green `#00B77C`, grip `#A87D00`.
- **Slot:** `weapon/<id>` once the item exists.
- **Drawn 2026-12-18:** `weapons/balons-sword/AI/balons-sword__ai_v2.png`. It is the original's design exactly, 950 px
  long on a canvas of its own, 640 × 1152, because the tip reaches past 512. The same pivot, and a grip 77 px wide
  that the fist covers. `__ai_v1` is the same sword before the next section shaded it.

**Attach, in this order:** (1) your original, `Assets/_BattleBomb/Art/UI/Items/Weapons/green_sword.png`;
(2) the approved sword, `ArtSource/weapons/sword/AI/sword__ai_v1.png` (line and finish). New chat; keep
it for the next step.

```
Redraw the curved sword in the first attached image as new game art, in the style of the sword in the
second attached image. Keep its design exactly: the long blade that sweeps up and curls over to the
right at the tip, lime green along one side and a deeper green stripe along the other, the stripe
ending in a small notch near the tip; the short green crossguard that hooks round into a curl on the
left; the brown grip with darker bands; the fin-shaped pommel in both greens. Only the drawing changes:
the wobbly marker line becomes a smooth, confident one, and the shapes become a little chunkier.

Turn it so that the grip stands perfectly vertical at the bottom and the blade rises from it. The grip
is straight and even, about a tenth as wide as the whole sword is long, and nothing covers it. It is
the special reward for beating a boss, so it should look like a treasure by its shape alone: no glow,
no sparkles, no gems, no engraving.

Colours: lime (#CCDB44) with one darker lime shade (#A3B02C); green (#00B77C) with one darker green
shade (#008A5E); grip brown (#A87D00) with one darker shade (#7A5A00).
Style: bold, smooth, clean outlines in warm near-black (#1A1917), thick on the silhouette and half that
inside, the same weight as the second attached image; flat, saturated fills, each with exactly one
hard-edged shadow tone and at most one small highlight. No gradients, no texture, no ground shadow, no
writing.

Output: a single image, portrait 1024x1536, transparent background, the whole sword inside the frame
with a clear margin, nothing cropped, no text, no watermark, no border.
```

## Fix Balon's Sword: shade it (portrait 1024×1536)

**Attach:** nothing. Paste it in the sword's chat.
**Judge:** beside the plain steel sword, does this one now look like the reward?

```
Keep everything exactly the same: the sword's shape, size, position, outline and colours. Change only
the finish: now every area is one flat colour. Give each area exactly one hard-edged shadow tone. The
lime blade gets a band of darker lime (#A3B02C) all along the side that touches the green stripe; the
green stripe gets a band of darker green (#008A5E) along its outer edge; the crossguard and both
halves of the pommel get their darker tone along the underside. Add one small, crisp, pale highlight
on the blade near its curve and one on the curl of the guard. No gradients, no texture, and no glow or
haze around the sword: the background is fully transparent right up to the outline.
```

## The gear you can't have (landscape 1536×1024)

**What:** the end-game gear the big slime takes from under the knights' noses in Stage 1. Michael:
"I had cool weapon designs and names we can probably borrow from there." So the suggestion is three of
his own swords. They are real weapons later, whichever tier they turn out to be. The gear has no item card
or label (Michael), so its look alone must say how good it is: his designs stay, pushed to be grander.

**Attach, in this order:** (1) to (3) your originals, `Assets/_BattleBomb/Art/UI/Items/Weapons/Onyx_Ghoul.png`,
`Assets/_BattleBomb/Art/UI/Items/Weapons/crystal_sword.png` and `Assets/_BattleBomb/Art/UI/Items/Weapons/red_sword.png`;
(4) your new Balon's Sword, `ArtSource/weapons/AI/_raw/balons-sword-2.png`. New chat.
**Judge:** shrink the picture until each sword is as tall as your thumbnail, and set it beside the ordinary
sword, `ArtSource/weapons/sword/AI/sword__ai_v1.png`. Would you drop everything and run for each one? Are they
still your swords?

```
Redraw the first three attached swords as new game art, in exactly the style of the fourth attached
image, side by side in one row, each standing straight up with its point at the top, the same length,
with clear empty space between them. From left to right:
1. the long purple and navy sword with the pale blue core, the stepped blade, the horned guard and the
   gold details;
2. the jagged teal crystal sword with the spiky crystal guard;
3. the crimson sword with the pinched neck above a curved gold guard and a red-and-gold banded grip.
Keep each design: every part and every colour, so that each is plainly the same sword. Two things
change. First, the wobbly marker line becomes a smooth, confident one. Second, the proportions are pushed
until each looks like the best weapon in the whole game: a broader, heavier blade, a bigger and bolder
guard, and its most special parts made larger. A beginner who sees one small, lying in the road for a
moment, must know at once that it is far better than anything they own. That comes from shape and colour
alone: no glow, no sparkles.

Style: bold, smooth, clean outlines in warm near-black (#1A1917), thick on the silhouette and half that
inside; flat, saturated fills, each with exactly one hard-edged shadow tone and at most one small
highlight. No gradients, no texture, no ground shadow, no writing.

Output: a single image, landscape 1536x1024, transparent background, all three whole with a clear
margin, nothing cropped, no text, no watermark, no border.
```

## The three swords: each its own length (landscape 1536×1024)

Michael: "I am not much of a fan that they are all the same length now." Only the first three of many: Godly will
have "much more", and whole armor sets.

**Drawn and cut 2026-12-18** (`python ArtSource/cut_sheets.py weapons/three`), named after his own files:

| `weapons/<name>/AI/<name>__ai_v1.png` | Long | Canvas, and the grip's centre | Outline | Grip |
|---|---|---|---|---|
| `onyx-ghoul` | 1242 px, 0.78 H | 512 × 1408, (0.5, 0.25), the middle of its two-handed handle | 12.7 px | 70 px |
| `crystal-sword` | 960 px, 0.60 H, as the plain sword | 512 × 1152, (0.5, 0.2) | 12.7 px | 89 px |
| `red-sword` | 768 px, 0.48 H | 512 × 1152, (0.5, 0.2) | 10.1 px | 76 px |

The sheet drew the red one as long as the crystal, so the cut makes it 80% of it. Its line still holds: the knife's
is 11.5 px and Balon's Sword's 12.

**Attach:** `ArtSource/weapons/AI/_raw/swords-onyx-crystal-red.png`. In the swords' chat, or a new one.
**Judge:** as black shapes, are they three different weapons, or one weapon three times?

```
Keep the three swords in the attached image exactly as they are: the same designs, every part, every colour, the
same thick outlines and shading. Change only their lengths and proportions, so that no two are alike:
1. left, the purple and navy sword: the giant of the three, a two-handed greatsword, about 940 pixels tall. A very
   long, slimmer blade, and a long handle with room for two hands;
2. middle, the teal crystal sword: a normal long sword, about 740 pixels tall, its blade a little slimmer than now;
3. right, the crimson sword: the short one, about 540 pixels tall. Stout and broad, with a much shorter blade, its
   gold guard nearly as wide as the blade is long.
Don't make a sword shorter by shrinking all of it. Redraw its blade and its handle, and keep the guards, the gold
parts and the thickness of the outline the same size on all three.

They stand straight up in one row, points at the top, the ends of their handles on the same level line, with clear
empty space between them.

Style: bold, smooth, clean outlines in warm near-black (#1A1917), thick on the silhouette and half that inside;
flat, saturated fills, each with exactly one hard-edged shadow tone and at most one small highlight. No glow, no
gradients, no texture, no ground shadow, no writing.

Output: a single image, landscape 1536x1024, transparent background, all three whole with a clear margin, nothing
cropped, no text, no watermark, no border.
```
