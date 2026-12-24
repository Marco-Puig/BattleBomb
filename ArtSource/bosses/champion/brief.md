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

**Drawn and cut** (`python ArtSource/cut_sheets.py champion`), all but the body. Use the original
`AI/_raw/champion-body.png` as the temporary body; the next design will be picked from new directions.
- **Scale:** the body is 174 px to the unit. The arms and hands go at 85% of that, so they reach the ground at 4 u. The faces
  go at the body's scale.
- **Joints,** as fractions from the bottom left of each card, the same way as a hero's:

| Card | Hangs from | Carries the next one at |
|---|---|---|
| body, 920 × 875 px | | near shoulder (0.21, 0.55) · far shoulder (0.76, 0.55) · the face's middle (0.58, 0.73) |
| `arm-upper`, 330 × 477 px | shoulder (0.60, 0.72); it is drawn leaning 11° back | elbow (0.48, 0.31) |
| `arm-fore`, 276 × 476 px | elbow (0.50, 0.71) | wrist (0.50, 0.16) |
| `hand-fist`, 467 × 447 px | wrist (0.50, 0.73) | |
| `hand-open`, 561 × 469 px | wrist (0.22, 0.49) | |

- **Back to front:** the far arm, the body, its face, the near arm. The far arm's tint is 0.62 of the near one's light.
- **The body's outline came out at 16 px,** against 9 on the arms. Its cut thins it, if it stays as drawn.
- **The camera, for step 8** (worked out, not seen in the game): at about 6 u tall, his head is cut off at the usual distance
  of 10; he fits from about 14. The nearest lane ends 910 px down of 1080, so a health bar below 980 hides no one.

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

## Fix the champion's body: one head, one body (landscape 1536×1024)

An earlier revision to the silhouette. The original remains the stand-in while the new directions are explored.

**Attach:** `ArtSource/bosses/champion/AI/_raw/champion-body.png`. In the champion's chat, or a new one.
**Judge:** put your thumbs over its sides, where the arms go. Is it one huge creature, and not a stack?

```
Edit the attached picture. Keep the same creature: the same light grey and darker grey, the two white
highlights, the large, round, paler patch in the middle of the belly, the flat base, and the same size and
place in the picture, about 920 pixels wide and 875 tall. Change only its outer shape and its outline. Now
it is three tiers stacked on each other, with a notch on each side between them; it must become one round
head on one huge body:
- the head is the same big dome at the top, in the same place;
- below it, one long, smooth, unbroken curve on each side runs from the head down over massive, sloping
  shoulders and on around the great round belly to the base, like a pear. There is one soft dip on each
  side, where the head meets the shoulders, and no other dip, notch, step or ring anywhere;
- the shoulders are as wide as they are now, or a little wider.

The outline is thinner than now: smooth, even and warm near-black (#1A1917), about 9 pixels thick around the
whole body. The front of the head stays completely plain, ready for a face. Draw no arms, no hands, no eyes
and no mouth.

Colours: one flat light grey (#C4C4C4), exactly one darker grey (#8A8A8A) along the underside, meeting it in
a clean, hard edge, the paler patch (#DEDEDE), and pure white for the two highlights. Style: clean 2D vector
cartoon art, light from directly above. No gradients, no texture, no glow, no ground shadow.

Output: a single image, landscape 1536x1024, transparent background, the body whole with a clear margin,
nothing cropped, no text, no watermark, no border.
```

## The champion's new directions

**Attach:** `ArtSource/_style/AI/_raw/ch1-champion.png`; then `ArtSource/_style/AI/_raw/ch1-pit.png`.
**Judge:** do the three silhouettes offer genuinely different directions while keeping the same fight?

```
One wide concept sheet with three distinct side-by-side silhouettes of the same giant slime boss, with clean gutters and no text. Each towers above two rows of little slime spectators and walks on two huge arms, with fists as its ground contact and no legs. Set a small closed-helmet knight in each belly for scale; the knight is visibly behind the translucent front and in front of the denser rear jelly. Work only in neutral greys with bold clean near-black lines on the boss and flat cel shading; no element. Left: low heavy torso, wide planted arms and a broad smug face; firm jelly. Middle: tallest with high sloping shoulders, long arms, a small stern face and a soft sagging waist. Right: asymmetrical rounded shoulders, one fist planted more forward, a wild expressive face and softer drooping jelly. Use three-quarter side views at a common ground line, equal scale, the crowd smaller and visually secondary. No writing, weapons, robe, effects, bloom, glow, haze, fog or vignette.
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
