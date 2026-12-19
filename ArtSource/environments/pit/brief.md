# Brief: the slimes' fighting pit (`environment/pit`)

**What:** Stage 2 (`docs/world/CHAPTER_1.md`): a fenced-in wooden arena, a crowd of slimes that boos the knights and
cheers the slimes, and a stick gate that the last large slime falls on and flattens. The look is
`ArtSource/_style/AI/_raw/ch1-pit.png`.

| Piece `pit-<piece>__ai_v1.png` | What it is | Size to start from (a hero is 2 u) |
|---|---|---|
| `fence` | A length of the stick fence, standing side by side with copies of itself | 1.5 u tall |
| `gate-posts` | The two big posts and the bar over them, with nothing between | 2.6 u tall |
| `gate` | The stick gate that hangs in them, on its own | 1.8 u tall |
| `gate-flat` | The same gate after a large slime has fallen on it | flat |
| `stand` | A length of the wooden benches, empty | 2.2 u tall |
| `flag` | A little flag on a stick | 1 u tall |
| `crowd-<small, medium, large>-<cheer, boo>` | The crowd, in greys, tinted like the other slimes | 0.5, 0.8 and 1.2 u tall |

- **Reused, not drawn again:** the ground is `village-road`, and behind the stands are `village-hills` and the
  fixture kit's sky.
- **Nothing here is outlined** (ART_BIBLE §4, and the look): the outline is for what a player can touch. So a spectator
  is never mistaken for a fighter.
- **Measured on the look** (average brightness): the ground 73% with the fighters on it, the stands 62%, the fence 55%.
- **Cut 2026-12-18** (`python ArtSource/cut_sheets.py pit`). Each piece is trimmed, so its bottom edge is where it
  stands. At the sizes above, the gate fits between its posts, and copies of `fence` and `stand` join side by side.
- **The crowd's greys are the fighters' greys,** so they take the same tints and the same brightening. Their faces are dark
  grey, not ink, and go darker with the tint.
- **Left out, because they are *Proposed*:** the village's own doors in the fence, slimes thrown into the fight, the
  crowd changing sides, and the ticket booth.

---

## The pit's fence, gate and stands (landscape 1536×1024)

**Attach:** the look, `ArtSource/_style/AI/_raw/ch1-pit.png`. New chat; keep it for the crowd.
**Judge:** does it look built by somebody with no hands?

```
Six separate pieces of the arena in the attached image, taken out of the scene, in a 3x2 grid with
clear empty space around each. Keep the design of the attached image: crooked sticks and rough logs,
tied together with thick pale rope, put up badly by somebody very proud of it.
(1) top left: one length of the stick fence, seen straight-on, about nine sticks wide, its rails
ending level at both ends so that copies can stand side by side;
(2) top middle: the gateway on its own: the two thick leaning posts, the crooked bar and the rope
bindings, with nothing at all between the posts;
(3) top right: the stick gate that hangs in that gateway, on its own, seen straight-on and closed;
(4) bottom left: the same gate lying flat on the ground after something very heavy has fallen on it,
seen from slightly above: squashed flat, its sticks splayed out and a few of them snapped, the rope
come loose;
(5) bottom middle: one length of the wooden stand, seen straight-on: three long, rough benches, one
above the other like steps, on log legs, completely empty;
(6) bottom right: one small, plain, triangular red flag on a thin crooked stick.
All but the fourth stand upright on a straight, level base. No slimes, no people, no grass, no ground,
and no shadow underneath anything.

Environment style: a whimsical storybook world painted for a 2D side-scrolling game. Simplified,
exaggerated, rounded shapes with clean painted edges and rich, saturated, clear colour. Crisp and
clear like the attached image: no fog, haze, mist, bloom, glow halos or soft light overlay anywhere.
Hand-painted but clearly stylised, never realistic: no photographic detail, no fine textures, no
realistic wood grain. No black outlines.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## The pit's crowd (landscape 1536×1024)

**Attach, in this order:** (1) the look, `ArtSource/_style/AI/_raw/ch1-pit.png`; (2) the small slime's sheet,
`ArtSource/enemies/AI/_raw/slime-grunt.png`. Same chat.
**Judge:** can you tell the top row from the bottom row from across the room?

```
Six separate spectators for the stands of that arena, in a 3x2 grid with clear empty space around each.
They are the slimes in the second attached image, drawn the way the crowd is drawn in the first one: a
simple, soft, round dome with a flat base and a round nub of a tail on the left, with no black outline.
The left column is a small slime, the middle column a medium one with two fat cheeks, and the right
column a large, wide one. All six are at the same scale, the large one about 400 pixels wide.

The top row is cheering: stretched up tall with joy, the eyes squeezed into two happy upward curves,
the mouth wide open in a big laugh.
The bottom row is booing: squashed down and leaning forward to the right, the eyebrows slanted down
over two dots for eyes, the mouth a big round, downturned "boo". Grumpy and funny, never scary.

Colours: greys only, because the game adds the colour. Each body is one flat light grey (#C4C4C4)
with exactly one darker grey (#8A8A8A) along its underside, meeting it in one clean, hard edge, and one
small white highlight near the top. Eyes, eyebrows and mouths are a soft dark grey (#4A4A4A), never
black.
Style: clean, flat, simple cartoon shapes with no outline around them, no gradients, no texture, no
glow, no arms, no flags, no motion marks, no sweat drops and no shadow on the ground.

Output: a single image, landscape 1536x1024, transparent background, every slime whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```
