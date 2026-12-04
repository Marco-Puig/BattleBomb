# Brief: the straw training dummy (`prop/training-dummy`)

**What:** the dummy every checkpoint room holds, for players to try their moves on. It takes more
hits than anything else in the room, so it is where the hits' weight shows most. It is touchable,
so it carries the bold outline (D16, amended 2026-12-03). The look is the dummy in tavern frame C.

**Today:** `AI/training-dummy-framecut__ai_v0.png` is a stand-in cut out of frame C, all one piece.

## How it takes a hit: motion, not a second pose (Art lane, 2026-12-03)

- **No struck pose.**
  - A second drawing (tilted, or bent by the blow) could only be swapped in, so the dummy would
    jump between two poses on every hit, many times a minute. That reads as a pop, not as weight.
  - Motion does it better, and costs no drawing:
    1. the body tips away from the hit, pivoting at the foot of its post;
    2. it squashes;
    3. it springs back past upright and wobbles to rest, each swing smaller than the last
       (EFFECTS rules 2, 4 and 6).
  - The heavier the hit, the bigger the tip. The hit event carries the hit's hitstop (the
    overnight change of 2026-12-03), so the visual never has to guess how heavy a hit was.
- **Two pieces, the stand and the body.**
  - The stand has to stay flat on the floor while the body tips.
  - If the whole picture rotated, its round base would lift off the floor on one side.
- **Loose straw.** Three loose bits of straw fly off and fall on each hit (rule 3: debris falls).
  More fly off on heavy hits.

The sheet also draws **the whole dummy**: the cut lines the stand and the body up against it.

**The cut (Art lane):** the whole dummy, the stand and the body go on the same 768 × 1024 canvas,
lined up so that the stand plus the body, placed at the same spot, make the whole dummy.
- The dummy stands on the bottom centre of the canvas.
- The body has a second pivot at the foot of its post, where it slots into the stand. The cut
  reports it as a fraction of the canvas.
- The straw bits go on 256 × 256 canvases, centred.
- Files: `AI/training-dummy-<piece>__ai_v1.png`, where the piece is `whole`, `stand`, `body`,
  `straw-a`, `straw-b` or `straw-c`.
- **How it is cut** (ready 2026-12-03, tested on made-up sheets): save the sheet as
  `AI/_raw/dummy.png`, then run `python ArtSource/cut_sheets.py props/training-dummy`.
  - The whole dummy fills about 85% of the canvas height.
  - The stand is scaled to the width of the whole dummy's base, and the body to the whole dummy's
    width above the stand. Both are then slid over the whole dummy until their shapes match best.
    The cut prints how well they match (1.00 is exact); below 0.85 it says to check the preview.
  - The post-foot pivot is the middle of the bottom of the body's post.
  - **Sort order:** the body goes behind the stand, so the stand hides the foot of the post.
  - Preview: `AI/_raw/dummy-preview.png` shows the whole dummy, the two pieces at rest, and the
    body tipped 12° on its pivot.

## Training dummy sheet (landscape 1536×1024)

**Attach, in this order:** (1) the dummy's stand-in,
`ArtSource/props/training-dummy/AI/training-dummy-framecut__ai_v0.png` (a close-up cut from frame C);
(2) tavern frame C, `ArtSource/reference/castle-tavern-frame/AI/castle-tavern-frame__ai_v1.png`

```
The straw training dummy from the attached images (the first is a close-up of it, the second
shows it in its room), drawn again as separate pieces for a 2D cut-out animation, so that its body
can wobble on its post when it is hit while its stand stays flat on the floor. Draw it straight
from the front, perfectly symmetrical left to right. Keep its look exactly: golden-yellow straw
bundles tied with red cords, a round straw head with a tuft on top, two stubby straw arms sticking
out sideways, on a wooden post set in a round wooden stand. It has no face.

Lay the pieces out in a 3x2 grid of equal cells, one piece per cell, each centred with clear empty
space around it, no piece touching another. The first three are at exactly the same scale:
Top row: (1) the whole dummy, standing; (2) the round wooden stand alone, with only the short stump
of the post that sits in it; (3) the dummy without its stand: the straw body, head and arms on the
full length of its wooden post, the post ending in a flat cut where it slots into the stand.
Bottom row: three loose bits of straw that fly off when it is hit, each much smaller than the
dummy: (4) a small tuft of a few straw stalks; (5) a single bent straw stalk; (6) a short loose
clump of straw with a scrap of red cord around it.

Style: a touchable object in a 2D side-scrolling action game, drawn exactly like the game's
characters. Bold, smooth, clean outlines in warm near-black (#1A1917): the outer silhouette line is
thick, inner detail lines are half that. Flat, saturated fill colours, each with exactly one
hard-edged shadow tone about 25% darker and slightly cooler, and at most one small highlight. Light
comes from directly above, so the shading is symmetrical left to right. Chunky, rounded, slightly
exaggerated storybook shapes. No gradients, no fine texture or realistic wood grain, no noise, no
painted ground shadow, and no symbols, emblems or writing anywhere.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a
clear margin, nothing cropped, no text, no labels, no watermark, no border.
```
