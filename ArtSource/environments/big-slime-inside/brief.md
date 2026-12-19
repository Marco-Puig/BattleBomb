# Brief: inside the big slime (`environment/big-slime-inside`)

**What:** the checkpoint room between Stages 1 and 2 (`docs/world/CHAPTER_1.md`): quiet and purple, with the chest, the
weapons and the shop floating, and the knights swimming between them. At its far end the slime clenches and fires
them out. The look is `ArtSource/_style/AI/_raw/ch1-inside-slime.png`.

| Piece `big-slime-inside-<piece>__ai_v1.png` | What it is | Outlined? |
|---|---|---|
| `room` | The whole room, empty: one card behind everything, about 16 × 10.7 u | no |
| `clenched` | The tunnel's end of the same picture, squeezed shut, laid over `room` before the launch | no |
| `stall` | The shop, floating | **yes**, it is used |
| `lump` | A lump of dark jelly for the bottom of the screen, in front of the players; mirrored for the other side | no |
| `bubble`, `bubbles` | One big bubble, and a small group | no |

- **Reused, not drawn again:** the chest (`prop/chest`), and as the floating gear the item icons and the held weapons.
  The gear in here is ordinary gear at the players' level (Michael), so nothing the slime took is shown.
- **The shopkeeper in here is *Proposed*,** so the stall is drawn without one.
- **Measured on the look:** the open middle is 73 to 74% bright, inside the play band, and the walls go down to 15%.
- **The cut:** `clenched` is cropped from its picture where the two rooms differ, so it lines up by itself.

---

## Inside, the empty room (landscape 1536×1024)

**Attach:** the look, `ArtSource/_style/AI/_raw/ch1-inside-slime.png`. New chat; every sheet of the room stays in it.
**Judge:** is it calm? It is the one quiet place in the chapter.

```
Keep this picture exactly as it is: the same size, the same purple room, the same soft wavy walls, the
same two big highlights at the top, the same pale floor and the same round tunnel at the right. Only
empty it: remove both knights, the chest, the sword, the stall, the shield, the boots, the potion, the
bucket and every bubble. Where they were there is only the smooth, pale purple of the room, with no
marks, shadows or outlines left behind.

The pale middle of the room is one calm, even colour with at most one very soft, slightly lighter
shape in it, so that small characters stand out against it anywhere. No objects, no characters, no
black outlines, no text, no watermark, no border.

Output: a single image, landscape 1536x1024, painted right up to all four edges.
```

## Inside, the tunnel clenched (landscape 1536×1024)

**Attach:** nothing. Same chat, straight after the empty room.
**Judge:** flip between the two pictures. Does only the tunnel move?

```
Keep the empty room exactly as you just drew it, every wall, colour and highlight in the same place.
Change only the round tunnel at the right: it has clenched tightly shut. The ring closes to a small,
puckered knot of thick, soft folds, like the neck of a balloon pinched between two fingers, and the
wall around it bulges inward a little with the effort. The same purples, the same clean, smooth,
painted finish. Funny, not disgusting: no slime strings, no drips, no veins, nothing wet.

Output: a single image, landscape 1536x1024, painted right up to all four edges, no text, no
watermark, no border.
```

## Inside, the loose pieces (landscape 1536×1024)

**Attach:** the look again, `ArtSource/_style/AI/_raw/ch1-inside-slime.png`. Same chat.
**Judge:** put the stall beside a knight. Do they look drawn by the same hand?

```
Four separate pieces for the same room, in a 2x2 grid with clear empty space around each:
(1) top left: the market stall from the attached image, with its red and cream striped awning, its two
gold balls, and the bottles and the jug on its counter, but standing perfectly upright, seen
straight-on from the front, about 420 pixels tall. Nobody is in it;
(2) top right: one large bubble, as in the attached image: a pale, see-through lilac ball with a
slightly lighter rim and one small white highlight;
(3) bottom left: a low, wide mound of the room's darkest purple jelly, about 600 pixels wide, with a
smooth wavy top and a flat bottom edge, one softer, lighter band along its top, and nothing in it;
(4) bottom right: a small group of three bubbles of different sizes, close together, not touching,
drawn like the large one.

Only the stall has an outline: bold, smooth and even, in warm near-black (#1A1917), about 10 pixels
thick around the whole stall and half that inside, with flat, saturated colours, each with exactly one
hard-edged darker shadow tone. The other three have no outline at all. Light comes from directly
above. No gradients on the stall, no texture, no wood grain, no glow, no ground shadow, no emblems and
no writing anywhere.

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no labels, no watermark, no border.
```
