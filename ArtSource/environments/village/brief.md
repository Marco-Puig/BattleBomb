# Brief: the village (`environment/village`)

**What:** the pieces of the tutorial village and Stage 1 (`docs/world/CHAPTER_1.md`), taken apart from
the village picture, `ArtSource/_style/AI/_raw/ch1-village.png`. That picture is the look: every sheet
attaches it and copies it. The big slime takes the buildings one by one, so each is its own piece.

| Piece | File `village-<piece>__ai_v1.png` | Outlined? | Height to start from (a hero is 2 u) |
|---|---|---|---|
| Road, and the grass edge behind it | `road`, `verge`, both cut from one picture | no | the 6 u walkable band is all road |
| Hills | `hills` | no | a card behind the houses |
| Four cottages | `cottage-a` to `cottage-d` | no | 4 u |
| Shed, stall, a length of fence | `shed`, `stall`, `fence` | no | 2.5 u, 2.5 u, 1 u |
| The bare patch a taken building leaves | `patch` | no | flat, as wide as a cottage |
| Hay cart, well | `cart`, `well` | **yes** | 1.2 u, 2.2 u |

- **Reused from the fixture kit, not drawn again:** `fixture-backdrop-far__ai_v2` (the same sky and
  mountains, from the same style frame), `fixture-backdrop-near__ai_v2` (a hedge behind the houses) and
  `fixture-frame-a` / `-b` (the screen's edges).
- **The cart and the well are outlined** because the story uses them: the slime takes one, and the alien
  stands on the other. The houses are scenery (ART_BIBLE §4).
- **Four cottages look like eight:** the light comes from above, so any of them can be mirrored.
- **The cut:** the sheets go through `cut_sheets.py`, trimmed like the tavern's furniture. The road and the hills
  are made to repeat with the fixture kit's `prepare.py`, and the road is measured (55 to 85% brightness).

---

## The village road (landscape 1536×1024)

**Attach:** the village picture, `ArtSource/_style/AI/_raw/ch1-village.png`. New chat; every village sheet
stays in it.
**Judge:** is it almost boring? It should be: the shadows on it are how players judge a jump.

```
A ground texture seen from directly above, for the floor of a side-scrolling game: the village road
in the attached image. The lower three quarters of the image is the road: light golden packed dirt
from the left edge to the right edge, painted in a few large, soft-edged patches of nearly the same
colour, evenly lit, very LOW contrast. The top quarter is short, bright green grass. Where they meet,
the grass ends in a gently wavy edge with a few small rounded tufts.

Nothing on the road at all: no stones, holes, cracks, wheel tracks, puddles, flowers, dark patches or
shadows, so that a character's dark shadow is always the darkest thing on it. The left edge must
continue seamlessly into the right edge, with the grass edge at the same height on both sides.
Match the colours of the road and the grass in the attached image, but calmer.

Environment style: a whimsical storybook world painted for a 2D side-scrolling game. Simplified,
exaggerated, rounded shapes with clean painted edges and rich, saturated, clear colour. Crisp and
clear like the attached image: no fog, haze, mist, bloom, glow halos or soft light overlay anywhere.
Hand-painted but clearly stylised, never realistic: no photographic detail, no fine textures, no
realistic leaves, grass blades, straw or wood grain. No black outlines.

Output: a single image, landscape 1536x1024, painted right up to all four edges, no text, no
watermark, no border.
```

## The village hills (landscape 1536×1024)

**Attach:** the village picture again. Same chat.
**Judge:** would a row of cottages still stand out in front of it?

```
One background layer for the same village: the green hills behind the cottages in the attached image,
on their own. Rolling bright green hills with round, chunky storybook trees, a few simple flowers and
one or two pale boulders, fading at the top into smaller, cooler blue-green hills. They fill the lower
two thirds of the image. Everything above them is fully transparent: no sky, no clouds, no mountains.

The bottom quarter is plain grass, calm and nearly empty, because houses will stand in front of it.
No buildings, fences, paths, people or animals, and no dark leaves or rocks along the bottom edge.
The left edge must continue seamlessly into the right edge, with the hills at the same height on both
sides and no tree crossing either edge.

Environment style: a whimsical storybook world painted for a 2D side-scrolling game. Simplified,
exaggerated, rounded shapes with clean painted edges and rich, saturated, clear colour. Crisp and
clear like the attached image: no fog, haze, mist, bloom, glow halos or soft light overlay anywhere.
Hand-painted but clearly stylised, never realistic: no photographic detail, no fine textures, no
realistic leaves, grass blades, straw or wood grain. No black outlines.

Output: a single image, landscape 1536x1024, transparent background above the hills, no text, no
watermark, no border.
```

## The village cottages (landscape 1536×1024)

**Attach:** the village picture again. Same chat.
**Judge:** would you feel bad if a slime ate one?

```
The four cottages from the attached image, taken out of the scene as separate pieces: a 2x2 grid with
clear empty space around each, every one drawn straight-on from the front, as large as its quarter
allows, with nothing in front of it. Keep each design as it is in the attached image:
(1) top left, the first cottage from the left: low and round, with a thick layered straw roof, a stone
chimney on its left, a flower box and a round-topped door;
(2) top right, the second: taller, with a pointed straw roof, dark timber beams, a window with flowers
up in the gable and a chimney on its right;
(3) bottom left, the third: the smallest and roundest, with its chimney in the middle of the roof;
(4) bottom right, the fourth: tall and pointed like the second, but its own house, with a small round
window in the gable.

They are crooked, well loved and a little silly. Each stands on a straight, level base. No ground, no
grass, no fence, no people, no smoke, and no shadow underneath.

Environment style: a whimsical storybook world painted for a 2D side-scrolling game. Simplified,
exaggerated, rounded shapes with clean painted edges and rich, saturated, clear colour. Crisp and
clear like the attached image: no fog, haze, mist, bloom, glow halos or soft light overlay anywhere.
Hand-painted but clearly stylised, never realistic: no photographic detail, no fine textures, no
realistic leaves, grass blades, straw or wood grain. No black outlines.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## The village shed, stall and fence (landscape 1536×1024)

**Attach:** the village picture again. Same chat.
**Judge:** put the bare patch where a cottage was. Does it say "there was a house here"?

```
Four more separate pieces of the same village, in a 2x2 grid with clear empty space around each:
(1) top left: the open wooden hay shed from the attached image, with its straw bales, drawn straight-on
from the front;
(2) top right: the market stall from the attached image, with its red and white striped awning and its
fruit, drawn straight-on from the front;
(3) bottom left: one length of the low wooden fence, three posts and two rails, drawn straight-on from
the front, its rails ending cleanly at both ends so that copies can stand end to end;
(4) bottom right: the bare patch left behind where a cottage used to stand: a wide, flat oval of pale
trampled earth in the grass, seen from slightly above, with a few loose straws and one lonely stone
doorstep. Light and even, with no hole and nothing dark.

The first three stand on a straight, level base. No people, no animals, no slime, and no shadow
underneath anything.

Environment style: a whimsical storybook world painted for a 2D side-scrolling game. Simplified,
exaggerated, rounded shapes with clean painted edges and rich, saturated, clear colour. Crisp and
clear like the attached image: no fog, haze, mist, bloom, glow halos or soft light overlay anywhere.
Hand-painted but clearly stylised, never realistic: no photographic detail, no fine textures, no
realistic leaves, grass blades, straw or wood grain. No black outlines.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## The village cart and well (landscape 1536×1024)

**Attach:** the village picture again. Same chat.
**Judge:** beside a knight, do they look drawn by the same hand? Could somebody small stand on the well's roof?

```
Two separate objects from the attached image, side by side with clear empty space between them, drawn
at the same scale and standing on the same level line, seen straight-on from the front:
(1) on the left, the wooden hay cart, piled high with golden hay, about half as tall as the well;
(2) on the right, the round stone well with its little red tiled roof, its rope and its bucket, about
850 pixels tall. The top of its roof is a broad, level ridge, sturdy enough for somebody small to
stand on.

Both carry the bold outline they have in the attached image, about 20 pixels thick around the whole
object and half that inside, the same on both.

Style: a touchable object in a 2D side-scrolling action game, drawn exactly like the game's
characters. Bold, smooth, clean outlines in warm near-black (#1A1917). Flat, saturated fill colours,
each with exactly one hard-edged shadow tone about 25% darker and slightly cooler, and at most one
small highlight. Light comes from directly above, so the shading is symmetrical left to right. Chunky,
rounded, slightly exaggerated storybook shapes. No gradients, no fine texture or realistic wood grain,
no noise, no painted ground shadow, and no symbols, emblems or writing anywhere.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```
