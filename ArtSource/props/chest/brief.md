# Brief: the treasure chest (`prop/chest`)

**What:** the chest every checkpoint room holds (D42), so it is drawn once and used everywhere.
Players open it to reach their sack. It is touchable, so it carries the bold outline (D16, amended
2026-12-03). The look is the chest in tavern frame C.

**Today:** `AI/chest-closed__ai_v0.png` is a stand-in cut out of frame C. It is closed only, so
the game can only squash the whole chest. This sheet replaces it.

## How it opens: a box plus a lid on a hinge (Art lane, 2026-12-03)

The spec asks for a lid that pops open with a squash and a bounce (EFFECTS "Weight comes first",
rules 1, 2 and 6). Three ways to draw that were weighed:

- **Two whole drawings, closed and open.** The game can only swap them, so the lid jumps from shut
  to open in one frame. The squash and the bounce would have to come from scaling the whole
  chest, and the lid itself would never move.
- **One lid, rotated.** This works seen from the side, but the chest faces the camera. A real lid
  tips back away from the viewer, and a flat 2D rotation can't show that: it would swing the lid
  sideways.
- **Chosen: the box, plus the lid drawn twice, closed and open, both hinged at the box's back
  edge.**
  - The lid is its own piece, so it moves on its own. To open:
    1. the chest squashes down for two or three frames (anticipation);
    2. the lid stretches upward, swapping from closed to open at the top of the stretch;
    3. it overshoots and settles with a small bounce (follow-through).
  - Closing runs the same steps backwards, lands with a squash, and puffs dust (`effect/melee`
    dust-a).
  - Both lid drawings share one hinge, so the swap never jumps.

The sheet also draws **the whole closed chest**. The cut lines the box and lid up against it,
and it is the fallback if the pieces don't fit.

**The cut (Art lane):** every piece goes on the same 768 × 768 canvas, lined up so that the box
plus either lid, placed at the same spot, make the whole chest.
- The chest stands on the bottom centre of the canvas, which is its pivot.
- The two lids share a second pivot at the hinge: the middle of the box's top back edge. The cut
  reports it as a fraction of the canvas.
- Files: `AI/chest-<piece>__ai_v1.png`, where the piece is `closed`, `base`, `lid-closed`,
  `lid-open` or `lock`.
- **The lock** (added 2026-12-10, when the sheet came in): the drawn lock plate sits on the box
  but reaches up over the closed lid's lower band, so a lid drawn in front of the box hid the
  plate's top half. The cut finds the part of the box that matches the whole chest where the
  closed lid doesn't, near the middle, and saves it as `lock`, on the same canvas and spot. It is
  drawn in front of the closed lid. With the lid open the box shows the whole plate itself, so
  the lock can stay on or be hidden.
- **How it is cut** (ready 2026-12-03, tested on made-up sheets): save the sheet as
  `AI/_raw/chest.png`, then run `python ArtSource/cut_sheets.py props/chest`.
  - All four pieces are scaled to the closed chest's width. The closed chest fills about 70% of the
    canvas width, or less if the open lid would not fit.
  - The box and the closed lid are slid over the closed chest until their shapes match best. The
    cut prints how well they match (1.00 is exact); below 0.85 it says to check the preview.
  - The hinge is the box's back top edge, measured near its sides, where the coins can't reach.
    The open lid stands on it, overlapping it by a hair so no gap shows.
  - **Sort order:** the open lid goes behind the box, the closed lid in front of it, and the
    lock in front of both.
  - Preview: `AI/_raw/chest-preview.png` shows the closed chest, the box with the closed lid, and
    the box with the open lid, with the hinge marked.

## Chest sheet (landscape 1536×1024)

**Attach, in this order:** (1) the chest's stand-in, `ArtSource/props/chest/AI/chest-closed__ai_v0.png`
(a close-up cut from frame C); (2) tavern frame C,
`ArtSource/reference/castle-tavern-frame/AI/castle-tavern-frame__ai_v1.png`

```
The sturdy wooden treasure chest from the attached images (the first is a close-up of it, the
second shows it in its room), drawn again as four separate pieces for a 2D cut-out animation, so
that its lid can pop open. Draw it straight from the front, with the camera slightly above so a
thin sliver of its top shows, perfectly symmetrical left to right. Keep its look exactly: warm
reddish-brown wooden planks, thick gold bands and corner caps, and a gold lock plate with a plain
keyhole on the front of the box, just below the lid.

Lay the four pieces out in a 2x2 grid of equal cells, one piece per cell, each centred with clear
empty space around it, no piece touching another. All four are at exactly the same scale and
exactly the same width:
(1) top left: the whole chest, closed.
(2) top right: the box alone, without its lid, open at the top, so we can see into it over its
front rim: warm brown wood inside, with a heap of gold coins just peeking over the rim. Its back
top edge, where the lid is hinged, is a straight horizontal line.
(3) bottom left: the lid alone, closed, exactly as it sits on the closed chest in (1): its curved,
gold-banded dome.
(4) bottom right: the lid alone, swung fully open: tipped back on its hinge until it stands
upright, so we see its inside face, plain brown wood framed by the gold bands.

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

**If a piece comes back wrong, edit it rather than re-rolling:** "Keep everything the same;
redraw only the open lid (4) so it is exactly as wide as the closed lid (3)."
