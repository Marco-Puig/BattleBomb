# The hero template: one skeleton every hero fits

One skeleton and one set of animations; each hero is a set of drawings that fit it (D15). The guide pictures in
`ArtSource/rig/hero-template/guides/` come from `make_guides.py`: change the numbers there, never by hand.

## 1. How it works

Each body part is one rigid picture on one bone, as in Michael's Templar Knight. There are no elbows or knees: with a
head this big they would barely show. Expression and grip change by swapping the head's and hands' drawings. In the
game the parts are lit cards on joints (`HeroPuppet`), built by the **BattleBomb > Art** menu.

## 2. The parts

The character faces **right**, turned three-quarters to the camera. *Front* is the limb nearer the camera. *Back* is the
farther one, drawn one step darker. Facing left is a mirror.

| Part (category) | Labels, the drawings it swaps between | Required |
|---|---|---|
| `head` | `neutral` · `attack` · `hurt` · `ko` | yes |
| `torso` | `default` | yes |
| `arm-front`, `arm-back` | `default` | yes |
| `hand-front`, `hand-back` | `open` · `fist` · `grip` | yes |
| `leg-front`, `leg-back` | `default`: a short stub **including its boot** | yes |
| `back-piece` | `default`: a cape, scarf tail, or quiver that trails behind | optional |
| `waist-piece` | `default`: a tabard or belt flap in front of the hips | optional |

Fifteen drawings a hero, plus up to two optional ones. The weapon is an item, held in `hand-front` (§9).

| State | Head | Hands |
|---|---|---|
| idle, run, jump, fall, revived | `neutral` | weapon hand `grip`; other hand `open` or `fist` |
| the three Lights, Heavy, charge | `attack` | weapon hand `grip`; other hand `fist` |
| the three casts | `attack` | weapon hand `grip`; other hand `open` (casting) |
| grab (taking loot) | `neutral` | other hand `open` |
| hurt | `hurt` | as the pose needs |
| downed | `ko` | `open` |

## 3. Proportions and joints (at H = 1600 px)

| Point | Height above ground |
|---|---|
| top of head | 1.00 H |
| chin and neck joint | 0.34 H, so **the head is 0.66 H**, sitting straight on the body with no visible neck |
| shoulders | about 0.29 H, tucked under the head's edge |
| wrists | about 0.17 H: short arms; big round hands at hip level |
| **root: hips centre** | **0.11 H** |
| soles | 0: legs are stubs, boot included |

Offsets from the parent's pivot, in px, x forward and y up:

| Parent → child joint | Offset |
|---|---|
| torso → neck (head) | (0, 368) |
| torso → front shoulder / back shoulder | (150, 290) / (−165, 300) |
| torso → front hip / back hip | (70, −10) / (−75, −10) |
| torso → back-piece / waist-piece | (−60, 330) / (20, 20) |
| arm → wrist (hand) | (0, −190) |

The `__ai_v2` heads have no neck ball and sit 75 px lower: their neck joint is (0, 293), at 85% of the drawn size.

## 4. Canvases and pivots

Every part sits on a fixed canvas with its joint at a fixed point, so a new skin needs no adjusting. All drawings of a
part share its canvas and pivot; so do front and back.

| Part | Canvas (px at H = 1600) | Pivot, as a fraction from bottom-left | The pivot is |
|---|---|---|---|
| `torso` | 544 × 576 | (0.500, 0.214) | the hips centre (the root) |
| `head` | 1440 × 1280 | (0.534, 0.142) | the base of the head, where it sits on the body |
| `arm-*` | 352 × 448 | (0.504, 0.667) | the shoulder |
| `hand-*` | 320 × 320 | (0.522, 0.778) | the wrist |
| `leg-*` | 320 × 384 | (0.394, 0.573) | the hip joint |
| `back-piece` | 512 × 512 | (0.588, 0.871) | where it hangs from the shoulders |
| `waist-piece` | 448 × 224 | (0.455, 0.701) | where it hangs from the belt |

A `ko` head has no drawn stars: the game circles them. `ArtSource/rig/hero-template/cut_parts.py <skin>` cuts a parts
sheet onto these canvases and scales each part to the template's size, because ChatGPT draws bodies too big: the head to
1056 px above its pivot, the torso's neck 368 px above the root, arms 254, hands 176 and legs 166 px below their pivots,
`back-piece` 420, `waist-piece` 130. A skin is one entry in its `SKINS` table. A hand drawn holding something is sized by
its wrist, not its area.

## 5. Drawing rules

1. Draw each part whole, including what is hidden. An upper piece ends in a round cap under the next one, so no gap opens
   when it turns; the joint is the middle of the cap.
2. Arms and legs hang straight down, boots point right, the head faces three-quarters right.
3. No part carries another's detail: a cuff belongs to the arm, a glove to the hand, the boot to the leg.
4. Everything in `ART_BIBLE.md` §2 applies.

## 6. Layers, back to front

| # | Part | Why here |
|---|---|---|
| 0 | `back-piece` | the cape trails behind everything |
| 1 | `arm-back` | the far arm, behind the body |
| 2 | `hand-back` | covers the far wrist |
| 3 | `leg-back` | |
| 4 | `leg-front` | |
| 5 | `torso` | covers the tops of both legs (hides the hip joints) |
| 6 | `waist-piece` | the flap over the hips |
| 7 | `head` | sits over the top of the torso and the shoulders |
| 8 | `arm-front` | in front of the body, so swings can cross it |
| 9 | weapon | the handle sits under the fingers |
| 10 | `hand-front` | grips over the weapon |

Characters sort against each other by depth, never by hand. The shadow comes from the invisible capsule.

## 8. The first skin

A test knight redrawn from Michael's Templar (`ArtSource/rig/hero-template/`), no longer in the game. The four heroes are in `ArtSource/heroes/`.

## 9. Weapons

Drawn pointing straight up, edge or string to the right, with the pivot at the centre of the grip. Plain: one drawing
serves every quality rank.

| Weapon | Canvas (px at H = 1600) | Pivot (fraction from bottom-left) | Size |
|---|---|---|---|
| Hunting Knife (id 7) | 256 × 640 | (0.500, 0.125) | about 0.30 H long |
| Hunting Bow (id 8) | 384 × 768 | (0.400, 0.500) | about 0.40 H tall; string on the back (left) side |
| its arrow (the shot) | 512 × 128 | (0.500, 0.500) | about 0.25 H long, flying right |
| Sword (`weapon/sword`: in the hand of whoever wears a weapon with no drawing, or none) | 512 × 1152 | (0.500, 0.200) | about 0.60 H long; double-edged |
| Balon's Sword (id 14) | 640 × 1152 | (0.500, 0.200) | as long as the sword; its tip curls forward |
| Red Sword (id 15) | 512 × 1152 | (0.500, 0.200) | the short one, 0.48 H long |
| Crystal Sword (id 16) | 512 × 1152 | (0.500, 0.200) | as long as the sword |

A bow taller than 0.40 H would touch the ground at rest. The sword is held up or angled, never straight down. Every grip is
about 0.06 H wide, so the same `grip` hand closes round all of them.

## 10. NPCs on the same body

Parts, canvases, joints, rules and layers are a hero's, and the same script cuts them. An NPC may add drawings its own
animations need, never renames one, and leaves out what it never uses. A held prop follows §9 and belongs to the skin.
An NPC may bring the back arm in front of the body for a two-handed gesture.

**The barkeep** (`ArtSource/npcs/castle-barkeep/brief.md`):

| Part | Labels | Note |
|---|---|---|
| `head` | `neutral` · `blink` · `greet` · `cheer` | no `attack`, `hurt` or `ko`: he never fights |
| `hand-front` | `open` · `fist` · `grip` | as a hero |
| `hand-back` | `open` · `fist` · `grip` · `cloth` | `cloth`: clutching a polishing rag |
| `back-piece` | `default` | the towel, hanging down his back from one shoulder |
| `waist-piece` | `default` | the apron's skirt |
| the mug (held prop) | — | canvas 384 × 320, pivot (0.30, 0.50) on the handle, the cup to its right |

**The two patrons** sit behind a table (`ArtSource/npcs/castle-patrons/brief.md`, guide `parts-sheet-seated.png`):

| Part | Labels | Note |
|---|---|---|
| `head` | `neutral` · `cheer` | `cheer` as the barkeep's |
| `hand-front` | `grip` | holds the barkeep's mug; no `open` |
| `hand-back` | `open` | |
| `leg-front`, `leg-back` | none | the table hides them |
