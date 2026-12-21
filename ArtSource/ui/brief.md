# Brief: the interface (`ui/frames`, `ui/symbols`, `ui/emblems`, `ui/title-background`, `ui/chapter-1`)

**What:** every picture the menus and the HUD still need. The look is the one Michael approved, `design/hud-menus/`
("I really like the general style… we may change some colors slightly"), with the chest and the shop as the game draws
them. Nothing here is a new style or a new screen: the same calm, dark, rounded panels, drawn in the game's own line.

**Rules**
- **No writing in any picture.** Every word and number is live text.
- **Plain white and greys wherever the game adds the colour,** as with the slimes: one frame is brass on a menu, the
  item's quality colour on a loot card and red on WIPED OUT. White comes out as exactly the colour the game adds.
- Quality and element colours are ART_BIBLE §5's. The title logo and the game icon are Michael's own: leave them.

**Files:** `ui/<kit>/AI/<kit>-<piece>__ai_v1.png`, and `ui/title-background/AI/title-background__ai_v1.png`,
`ui/chapter-1/AI/chapter-1__ai_v1.png`. The `mockup-*.png` references are the approved screens, rendered by a headless
browser and cropped into `ui/AI/_raw/`.

---

## Part 0: every screen, and where its pictures come from

**New** is in the prompts below. Everything else is already there.

| Screen | New | Already drawn | The game draws it itself |
|---|---|---|---|
| **HUD**, one and two players | `panel`, `ring`, `bar`, `bar-fill` | the knight's head in the ring; the potions | Lv and P1 tags, button badges, the cooldown sweep |
| **Revive** | `ring`, filled part of the way round | the heart and its beat (`effects/feedback`) | the DOWN tag |
| **WIPED OUT** | `panel`, in red | | the words |
| **Damage numbers** | | | all of it |
| **Loot card** | `panel` in the item's quality colour, `pointer`, `cross` for a full sack | the item icons | the icon's quality frame, ▲▼ |
| **Chest: the sack** | `panel`, `button` (tabs, filters, sort), `sack`, `sword`, `chestplate`, `paw`, `charm`, `potion`, `padlock` | the item icons, the coin (`effects/coins`) | cells, quality frames, the cursor, the sack meter, the scroll bar |
| **Chest: the hero** | the empty slots: `helmet`, `chestplate`, `boots`, `sword`, `paw`, `charm`, `potion` | the hero, live | level bar, stats, plus buttons |
| **Compare, and the list of actions** | `panel`, `button` | the item icons | rows, capacity pips |
| **Shop** | as the sack | the coin in place of today's gold disc; the shopkeeper, live in the room | price, what an item would change, the junk bar |
| **Title** | `title-background`, `button` | Michael's logo | |
| **Character select** | `panel`, `ring`, the four emblems, `controller`, `keyboard` | the knight in the ring | arrows, the dashed "press to join" panel |
| **Chapter select** | `chapter-1`, `panel`, `button`, `padlock` | | difficulty text |
| **Results** | `panel`, `ring`, `button` | the knights' heads | the words |
| **Pause, settings** | `panel`, `button` | | switches, sliders |

- **No portraits to draw.** The knights' own heads (steps 109–116) fill the HUD's ring at its real size, 84 px, and read
  well there; tried on the four approved looks on 2026-12-18. A portrait can also flinch when its knight is hit and
  slump when it is down, because those heads are drawn anyway.
- **Nothing new for WIPED OUT or the results:** the approved screens are a panel, a ring and live words.
- **One background for the whole front end:** the title's, darkened behind character select, chapters and results.

**No prompt, because no approved look exists yet:** the online lobby and its "waiting for the host" lines, the controls
view behind Settings, a boss's health bar, the loading screen, and the shopkeeper's speech bubble.

---

## The frames, buttons and bars (landscape 1536×1024)

**Attach, in this order:** (1) the approved panels, `ArtSource/ui/AI/_raw/mockup-frames.png`; (2) the chest, for the
line, `ArtSource/props/chest/AI/chest-closed__ai_v1.png`. New chat.
**Judge:** are they the same calm panels, only drawn by the hand that drew the chest? Is every straight edge even from
one corner to the next?

```
Six empty interface pieces for a 2D action game, redrawn from the approved screens in the first attached
image: its dark rounded panels with a thin brass edge and a hard shadow underneath, its round portrait
frame, its bars and its raised buttons. Keep their calm, simple, rounded shapes. Only the line changes:
they are now drawn with the clean, confident near-black outline of the treasure chest in the second
attached image. The game adds every colour and every word later, so the pieces are white and grey only,
and completely empty.

Arrange them in a 3x2 grid with clear empty space between them. Each is seen flat from the front,
perfectly level, and the same on its left and its right:
(1) top left, the panel: a square frame about 400 pixels wide with evenly rounded corners. It is one white
band, about 18 pixels thick, with a thin near-black line along both of its sides. Along the bottom the
outer line is much thicker, about 28 pixels, like a hard shadow under the panel. The middle of the frame
is an empty hole: transparent;
(2) top middle, the button: a solid, raised slab about 440 pixels wide and 190 tall with the same rounded
corners: a plain white face, under it a grey lip about 28 pixels tall, and one near-black line around the
whole of it;
(3) top right, the round frame: a perfect ring about 380 pixels wide, one white band about 18 pixels thick
with a thin near-black line along both of its sides. The middle is an empty hole: transparent;
(4) bottom left, the bar: a long, hollow frame with fully round ends, about 460 pixels wide and 110 tall,
one white band about 12 pixels thick with a thin near-black line along both of its sides. The middle is an
empty hole: transparent;
(5) bottom middle, what fills that bar: a solid shape with fully round ends, about 420 pixels wide and 70
tall, with no outline at all. Its upper third is white and the rest is one even light grey, and the two
meet in a straight, hard, level edge;
(6) bottom right, the pointer: the little triangle that hangs from the bottom edge of the orange panel in
the first image and points down at an item. About 150 pixels wide and 90 tall, the same white band and the
same lines along its two slanted sides, open along the top, empty inside.

The game cuts the panel, the button and the bar into corners and edges, and stretches the edges to any
size. So between its corners every edge is perfectly straight and exactly the same all the way along: no
rivets, no scratches, no ornaments, no highlights, no breaks in the line.

Colours: only pure white (#FFFFFF), one light grey (#C4C4C4) and warm near-black (#1A1917). Style: clean 2D
vector cartoon art, flat. No gradients, no texture, no glow, no soft shadow.

Output: a single image, landscape 1536x1024, transparent background, all six pieces whole with a clear
margin, nothing cropped, no text, no letters, no numbers, no icons, no watermark, no border.
```

## The symbols (landscape 1536×1024)

**What:** the small marks for tabs, filters, empty slots and locks. The mockup shows a padlock 20 px high and the hero's
empty slots about 68 px, and the game draws a plain square for the padlock today. They come in near-black and the cut
turns them white, so the game can give them any colour.

**Attach, in this order:** (1) the armour icons, `ArtSource/icons/items/AI/_raw/batch-a.png`; (2) the charm,
`ArtSource/icons/items/AI/_raw/batch-c.png`. New chat.
**Judge:** shrink the sheet until each one is as small as a word on this line. Can you still name all twelve?

```
Twelve small symbols for the menus of a 2D fantasy action game, in a 4x3 grid, each centred in its own
equal cell with clear empty space around it, and each about 230 pixels across at its longest.

The game shows them as small as 20 pixels high and gives them their colour itself. So each is a flat, solid
silhouette in one single colour, warm near-black (#1A1917), with no outline around it. The only detail is
the few gaps a symbol needs to be understood, cut right through the shape so the transparent background
shows, every gap at least 16 pixels wide. They are chunky, rounded and simple, and all twelve look equally
heavy.

Top row: (1) a full, bulging cloth sack, tied at the neck; (2) a short, broad sword on a diagonal, its
point at the upper right; (3) the steel helmet with the nose guard from the bottom row of the first
attached image; (4) the steel chestplate from the same row.
Middle row: (5) the pair of steel boots from the same row; (6) a dog's paw print; (7) the round charm with
the four-leaf clover from the second attached image, with a short loop of cord; (8) a round potion bottle
with a cork.
Bottom row: (9) a closed padlock with a keyhole; (10) a game controller seen from the front; (11) a
computer keyboard: a wide rounded rectangle with two rows of square keys above one long key; (12) a thick
diagonal cross with round ends.

No grey, no white, no second colour, no shading, no gradients, no texture, no glow, no shadow.

Output: a single image, landscape 1536x1024, transparent background, every symbol whole with a clear
margin, nothing cropped, no text, no letters, no numbers, no watermark, no border.
```

## The four element emblems (square 1024×1024)

**What:** the mark of each element, 30 px high in character select's row and beside an infusion's line. The effects' own
flames and swirls are too busy at that size. Fire uses `#FF4A1C`, the colour in the approved screens; whether the game's
fire changes to it is still Michael's call, and a tint settles it without a new drawing.

**Attach, in this order:** (1) the four emblems of the approved screen, `ArtSource/ui/AI/_raw/mockup-emblems.png`;
(2) the revive heart, for the line and the finish, `ArtSource/effects/feedback/AI/feedback-heart__ai_v1.png`. New chat.
**Judge:** would you know each element from across the room, and do the four look like one set?

```
Four emblems for a 2D fantasy action game, the signs of fire, ice, earth and air, in a 2x2 grid in the same
order as the rough ones in the first attached image. Keep the idea of each and draw it properly: the same
bold near-black outline, flat colours, one hard-edged shadow tone and small highlight as the heart in the
second attached image.

(1) top left, fire: one fat flame with two tips, the taller one curling over, and one small pale flame
inside its base. Orange-red (#FF4A1C), shadow (#9E1B0F), inner flame (#FFF1B0);
(2) top right, ice: one tall crystal, pointed at both ends, cut into three or four large flat faces. Sky
blue (#59BFFF), shadow (#1F6FA8), palest face (#E8FBFF);
(3) bottom left, earth: one chunky, flat-bottomed rock with big angular faces and a single crack. Brown
(#8C6B40), shadow (#4A3320), lightest face (#E3C99A);
(4) bottom right, air: one thick gust of wind that sweeps to the right and curls into a spiral, with a
second, shorter sweep under it. Pale blue (#D9F2FF), shadow and lower sweep (#5FA3A0), highlight white.

They are shown as small as 30 pixels, so each is one compact, solid piece with a silhouette of its own: no
loose sparks, flakes, pebbles or leaves, and no circle or frame around it. All four are about 380 pixels
tall or wide, whichever is larger, and look equally heavy. Keep clear empty space between them.

Style: clean 2D vector cartoon art. A bold, smooth outline in warm near-black (#1A1917), about 16 pixels
thick around each emblem and half that inside. Light from directly above. No gradients, no texture, no
glow, no shadow on the ground.

Output: a single image, square 1024x1024, transparent background, every emblem whole with a clear margin,
nothing cropped, no text, no watermark, no border.
```

## The title screen's background (landscape 1536×1024)

**What:** the two dark hills of the approved title screen, painted: the tutorial village, asleep. The game cuts it to a
wide screen, so the top and bottom 80 px are spare. Darkened, it also sits behind character select, chapters and results.

**Attach, in this order:** (1) the approved title screen, `ArtSource/ui/AI/_raw/mockup-title.png`; (2) the village,
`ArtSource/_style/AI/_raw/ch1-village.png`. New chat.
**Judge:** hold your hand over the village. Is what is left calm enough to read a white logo and four buttons on?

```
The background of a 2D fantasy action game's title screen: the village in the second attached image, fast
asleep at night, seen from far away. The first attached image shows the screen it goes behind. The game lays
the white logo and the column of buttons over it later, so leave them out, and leave the middle calm.

Composition, as in the first image: a huge, quiet night sky over two broad, round, overlapping hills. The
left hill is nearer and a little higher; the right one is lower and further off. Small, on the lower slope
of the left hill, close to the left edge of the picture, huddle five or six of the village's thatched
cottages and its well, with tiny warm golden windows. They are the only bright, warm thing in the picture.
Far behind the hills stand the rounded mountains. There are a few small, faint stars near the two upper
corners. Along the bottom runs one even, empty strip of dark grass.

The middle half of the picture, from a quarter of its width to three quarters, is dark, even and empty all
the way from the top down to the hills: no stars, no clouds, no trees, no lights. Keep everything important
at least 100 pixels away from the top and bottom edges, which the game may crop.

Colours: deep plum and night purple, as in the first image: about #1C1424 in the sky, #2E2239 on the left
hill, #261D30 on the right one, and a little dark blue in the mountains. The windows are gold (#EDC65A).

Style: a whimsical storybook world painted for a 2D side-scrolling game. Simplified, exaggerated, rounded
shapes with clean painted edges and no black outlines. Crisp and clear: no fog, no haze, no glow halos, no
photographic detail, no fine textures. No people, no creatures.

Output: a single image, landscape 1536x1024, the painting filling the whole frame to every edge, no text, no
letters, no logo, no buttons, no watermark, no border.
```

## Chapter 1's picture (landscape 1536×1024)

**What:** the picture of the chapter on chapter select. The approved screen has an empty space for it, about 1030 × 350,
between the difficulty and the Launch button, so the game shows the middle of this one as a strip. It shows only what the
player meets in the first minutes: no crown, no alien, no king, no big slime. Earth's slime is left out until its colour
is picked. Chapter 2 gets its own once its story exists.

**Crop for the Builder:** keep the full painting as the source. For the 1030 × 350 strip, use the full width and
center the crop at source y = 600 px from the top (about 59% down). A centered crop cuts off Frost's boots and swing.

**Attach, in this order:** (1) the village, `ArtSource/_style/AI/_raw/ch1-village.png`; (2) the four knights,
`ArtSource/_style/AI/_raw/ch1-knights-a.png`; (3) the slimes, `ArtSource/_style/AI/_raw/ch1-slime-elements.png`. New chat.
**Judge:** cover the top and bottom quarters with your hands. Does the strip that is left make you want to press Launch?

```
A picture for the chapter menu of a 2D side-scrolling action game: four small knights defending their
village against slimes, in the middle of a wild, cheerful scuffle.

The place is the village in the first attached image, seen from the same side: the row of thatched cottages,
the well, the green hills and the purple mountains behind them, and the wide sandy road in front. Leave out
the knight and the slimes of that picture.

On the left half of the road are the four knights of the second attached image, and nobody else. Copy each
one exactly: the same closed helmet with no face showing, the same armour, the same colours, the same
big-headed proportions. Each holds a plain steel sword like the one in the first image. From left to right:
the light teal one with the scarf sprinting in, low and fast; the brown one with the square helmet planted
firmly, sword raised high; the pale one with the fur collar in mid-swing; and in front the dark one with the
orange cross and the cape, leaping at them.
On the right half, seven slimes come bouncing at them: the slimes in the top row of the third attached
image, only the grey ones, the red one and the blue one, some small and some twice as big. One of them has
just been bounced high into the air and tumbles there, round-eyed and dizzy.

Everything that matters is inside the middle half of the picture's height, because the game crops it to a
wide strip: above it only hills and sky, below it only empty road. The knights are about 260 pixels tall.
It is funny and full of energy, like a game in a playground.

Style: the same as the first attached image. The knights and the slimes are clean vector cartoons with bold,
smooth outlines in warm near-black (#1A1917), flat saturated colours and one hard-edged shadow tone each; the
village behind them is softer, painted, rounded and without black outlines, so the characters stand out.
Crisp and clear: no fog, no haze, no glow, no gradients on the characters.

Output: a single image, landscape 1536x1024, the painting filling the whole frame to every edge, no text, no
letters, no watermark, no border.
```
