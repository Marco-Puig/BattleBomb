# Brief: the champion (`boss/champion`), and its goo (`effect/goo`)

**What:** Chapter 1's boss, in parts: the gorilla, the left one of `ArtSource/_style/AI/_raw/ch1-champion.png`
(Michael's pick). What it has to do is in `docs/world/ENEMY_ART_BRIEF.md` §3. It is never named.

- **It stands about 6 u tall, three knights,** on its fists. The body is 5 u of that and hangs clear of the ground. From
  the shoulder to the bottom of the fist is 4 u, longer than in the picture: there its arms were too short to walk
  on, and its outline was nearly the large slime's (`_style/chapter-1.md`).
- **Four parts make every pose:** the body, an upper arm, a forearm and a hand. The far arm is the near arm again, one
  step darker. To grab, it sits down on its base and reaches along its lane with the open hand.
- **The body is cut into a back and a front like the slimes',** with room for a whole knight, and never an item
  (Michael). Its belly patch is what the knight is seen through.
- **In greys.** Its purple and its having no element are *Proposed*, and grey keeps that open. Its robe is *Proposed*
  too, so it isn't drawn.

| File | Pieces |
|---|---|
| `bosses/champion/AI/champion-<piece>__ai_v1.png` | `body` · `arm-upper` · `arm-fore` · `hand-fist` · `hand-open` |
| `bosses/champion/AI/champion-face-<face>__ai_v1.png` | `rest` · `windup` · `swallow` · `full` · `hurt` · `dizzy` |
| `effects/goo/AI/goo-<piece>__ai_v1.png` | `puddle` · `slump` · `splat-a` · `splat-b` · `drop` · `drops` |

- **The goo** is what it collapses into, and Balon's Sword is left standing in it. It must not hide the ground shadows,
  so its middle is the light grey.

---

## The champion's body (landscape 1536×1024)

**Attach, in this order:** (1) your pick, `ArtSource/_style/AI/_raw/ch1-champion.png`; (2) the large slime's sheet,
`ArtSource/enemies/AI/_raw/slime-brute.png`. New chat; keep it for every sheet of the champion.
**Judge:** could you fit a whole knight in that belly?

```
One single drawing, for a puppet in a 2D side-scrolling game: only the body of the creature on the left
of the first attached image, the great heavy one sitting between its arms. Leave out its arms and
hands, its eyes, eyebrows and mouth, the sword, and everything else in that picture.

What is left is one huge, heavy, rounded lump, a little taller than it is wide: a thick domed head that
runs straight into massive sloping shoulders with no neck, and below them a great round belly. The base
is rounded, with one flatter stretch to sit on. Where the arms were there is only smooth, complete
body: no stumps, no holes and no cut edges. The front of the head is completely plain, ready for a
face. It is turned three-quarters to the right.

It fills the picture: about 900 pixels tall.

Colours: greys only, because the game adds the colour. The body is one flat light grey (#C4C4C4) with
exactly one darker grey (#8A8A8A) along its underside and under the shoulders, meeting it in clean,
hard edges, and two pure white highlights, on the head and on the near shoulder. The middle of the
belly is one large, round, paler patch (#DEDEDE) with nothing in it. No light rim around the edge.
Match the greys and the finish of the second attached image.

Style: clean 2D vector cartoon art. A bold, smooth, even outline in warm near-black (#1A1917), about
9 pixels thick around the whole body. Light from directly above. No gradients, no texture, no glow, no
motion marks, no ground shadow.

Output: a single image, landscape 1536x1024, transparent background, the body whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## The champion's arms (landscape 1536×1024)

**Attach:** your pick again, `ArtSource/_style/AI/_raw/ch1-champion.png`. Same chat.
**Judge:** could it walk on those?

```
Now the arm of that creature, taken apart like a paper puppet: four separate pieces in a 2x2 grid with
clear empty space around each, at exactly the same scale as the body you just drew, so that they fit
it. They are the gigantic arms of the creature on the left of the attached image, strong enough to
carry its whole weight.

(1) top left: the upper arm, hanging straight down, from the shoulder to the elbow: one great bulging
muscle, about 400 pixels long and 290 wide;
(2) top right: the forearm, hanging straight down, from the elbow to the wrist: just as long, a little
slimmer at the wrist;
(3) bottom left: its fist, planted on the ground on its knuckles, as in the attached image: four fat
fingers in front, a flat bottom, about 350 pixels wide;
(4) bottom right: the same hand open and reaching out to the right to grab somebody, four fat fingers
and a thumb spread wide, about 420 pixels wide.

Draw each piece whole: both ends of each arm piece, and the wrist end of each hand, finish in a full
round cap, like a ball joint, so that they can overlap and turn.

Colours: greys only, exactly the body's: light grey (#C4C4C4), one darker grey (#8A8A8A) along the
underside and between the fingers, and one white highlight on the upper arm. No light rim around the
edges.

Style: clean 2D vector cartoon art. A bold, smooth, even outline in warm near-black (#1A1917), about
9 pixels thick around every piece. Light from directly above. No gradients, no texture, no glow, no
motion marks, no ground shadow.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## The champion's faces (landscape 1536×1024)

**Attach:** your pick again, `ArtSource/_style/AI/_raw/ch1-champion.png`. Same chat.
**Judge:** is it having the best day of its life? And do the second and third plainly warn you?

```
Now six faces for that same creature, on their own: only eyes, eyebrows and mouths, floating on a
transparent background with no head and no outline of a head around them. A 3x2 grid with clear empty
space between the faces. Every face looks three-quarters to the right, and all six are at the same
scale, the size they would be on the body you drew, each about 400 pixels wide.

(1) top left, at rest: the face of the creature on the left of the attached image: two tall black oval
eyes under one heavy, cocky eyebrow line, and a huge, wide, confident grin;
(2) top middle, about to hit somebody: the eyes round and white with small black pupils glaring to the
right, the eyebrows slammed down, and a wide mouth of big, blunt, clenched teeth;
(3) top right, about to swallow somebody: the eyes wide and delighted, above an enormous open mouth,
wider and taller than everything else on the face: one plain black opening, with no teeth and no
tongue;
(4) bottom left, with its mouth full: the eyes closed in two happy curves, the cheeks puffed out, shown
by one short curved line at each side, and the lips pressed shut in a very pleased smile;
(5) bottom middle, hurt: the eyes squeezed into a > and a <, and a small, wavy open mouth;
(6) bottom right, dizzy: each eye a loose black spiral, one bigger than the other, and a crooked,
wobbling line of a mouth.
It is a show-off who loves a fight: funny and likeable, never frightening.

Colours: only warm near-black (#1A1917) and pure white. Every white part has an even black line around
it, about 9 pixels thick. No grey, no pink, no purple, no tongue, no sweat drops, no motion marks, no
stars.
Style: clean 2D vector cartoon art, flat, no gradients, no texture, no glow.

Output: a single image, landscape 1536x1024, transparent background, every face whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```

## The champion's goo (landscape 1536×1024)

**Attach:** nothing. Same chat.
**Judge:** is it a happy, harmless mess? Somebody is going to slip on it.

```
Now what is left when that creature is beaten: it collapses into a puddle of goo. Six separate pieces
in a 3x2 grid with clear empty space around each:
(1) top left: the puddle, lying on the ground and seen from slightly above: one wide, flat, rounded
pool, about 460 pixels wide and 170 tall, with a few smooth lobes around its edge;
(2) top middle: the creature half melted: a low, sagging, lopsided heap with no arms, sinking into its
own puddle, with two sleepy closed eyes and a small, dazed smile;
(3) top right: one round splat on the ground, seen from slightly above, with three small drops around it;
(4) bottom left: a second, smaller splat with a different shape;
(5) bottom middle: one single fat drop, flying, round at the front with a short tail;
(6) bottom right: three small round drops of different sizes, close together.

Colours: greys only, because the game adds the colour. Every piece is one flat light grey (#C4C4C4)
with exactly one darker grey (#8A8A8A) along its lower edge, meeting it in one clean, hard edge, and
one or two small pure white highlights. The middle of the puddle is plain light grey.

Style: clean 2D vector cartoon art. A bold, smooth, even outline in warm near-black (#1A1917), about
8 pixels thick around every piece. Light from directly above. No gradients, no texture, no glow, no
strings, no dripping threads, no bubbles, no ground shadow.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```
