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

**What (the orchestrator, 2026-12-04):** the Builder's hero puppet (N4) needs a sword in hand.
§9 had only the knife and the bow, so for now he holds the Templar Knight's old `Sword.png`, a
hand-made stand-in that goes once this sword is cut (PROVENANCE §4). This is the sword the blue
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
- Remake it with `python ArtSource/cut_sheets.py --sword-standin`. A test checks it still comes
  out the same.
- Its grip is 87 px wide at the pivot.

**The drawn sword (2026-12-10, GPT step 43):** `sword__ai_v1`, 100% inside its canvas, 950 px
long, grip 106 px wide at the pivot. Short, broad and chunky as asked: the guard is 0.36 of its
length, the blade 0.63, with a round gold pommel. The pivot sits mid-grip. Its PNG had lossy alpha
like a WebP's, so it went through `imgprep.py snap-alpha` before the cut.

**The cut (Art lane, ready 2026-12-04, tested on made-up swords and on the Templar sword):**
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
