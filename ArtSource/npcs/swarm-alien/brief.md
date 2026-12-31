# Brief: swarm alien stand-in (`npc/swarm-alien`)

The black-and-green foot soldier stands in for the crown thief until Michael picks the alien.
The standing pose is cut from the crown-bearing figure in `ArtSource/_style/AI/_raw/ch1-aliens-bugs.png`.
Both poses face right and hold the same crown; mirror for the other direction.

| Card | Canvas | Ground pivot, from bottom left | Height |
|---|---|---|---|
| `swarm-alien-stand__ai_v1.png` | 640 × 512 px | (0.500, 0.0625), between the feet | 354 px at 160 px/u = 2.2125 u |
| `swarm-alien-run__ai_v1.png` | 640 × 512 px | (0.500, 0.0625), between the feet | 354 px at 160 px/u = 2.2125 u |

The reference's standing knight is 269 px tall and sets 2 u. Both cards use the same canvas and
pixel scale, with the lowest foot on the same ground line.

**The run in pieces, which is what the game uses** (cut from the running card, until the soldier is drawn in pieces): `swarm-alien-run-body`, `-leg-back` and
`-leg-front`, on the same canvas and pivot as the card, so all three lie on one spot and make the card again. Both legs go behind the body.

| Leg | Turns round, from the card's pivot | From the drawing to the other end of the stride |
|---|---|---|
| `leg-back` | (-0.069, 0.769) u | 64 degrees, the foot forward |
| `leg-front` | (0.513, 0.538) u | 64 degrees, the foot backward |

## Swarm alien running

**Attach:** `ArtSource/_style/AI/_raw/ch1-aliens-bugs.png`.
**Judge:** is this unmistakably the same small soldier running off with the same crown?

```
Draw a single 2D game sprite, full body, of the third figure from the left in the reference: the small black and acid-green beetle soldier gripping the gold crown sideways. Keep its exact charcoal shell plates, lime segmented underside, lime slit eyes, pale mandibles, claws and feet. Keep the exact gold crown and its single green gem, clenched in both hands in front of it; it never wears it. Change only the pose: the soldier is sprinting away to the right, head and shell leaning forward, one leg thrown far back and the other bent forward. Match the near-black outlines, flat cel tones and three-quarter side view. No knight, no other alien, no ground shadow, no effects or speed lines, no text. Whole figure with clear margins, isolated on true transparent alpha.
```
