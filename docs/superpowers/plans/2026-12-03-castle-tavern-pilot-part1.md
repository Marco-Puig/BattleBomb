# Castle tavern pilot, part 1: the style frame and the room — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Take the castle tavern from a ChatGPT style frame to a room kit standing in the fixture chapter's shopkeeper room, with Michael looking at it at two checkpoints.

**Architecture:**
- **Art side.** Prompts are written into a brief that `make_gpt_prompts.py` turns into steps. Michael runs them and saves the images. Python scripts (`cut_sheets.py` plus a new `_tools/imgprep.py`) turn the raw images into named drafts, which are copied into the Unity art root.
- **Unity side.** An Editor tool, `RoomKitBuilder`, reads a layout JSON. It builds a prefab of lit, alpha-clipped quads (a stage scene may only look or sound) and can be re-run whenever the art or the layout changes. The prefab is placed in FixtureStage1's Room B, which is widened from 6 u to 10 u.

**Tech Stack:**
- Unity 6.5 with URP: the Lit and Unlit shaders, `PrefabUtility`, `TextureImporter`, `JsonUtility`.
- NUnit EditMode tests.
- Python 3: numpy, Pillow, scipy, pytest.
- ChatGPT images, run by Michael.

**Spec:** `docs/superpowers/specs/2026-12-03-castle-tavern-pilot-design.md`.
- **This plan is part 1 of 3.** Part 2 (the chest and the barkeep) and part 3 (the room's life) are planned after checkpoint 2, from what Michael says when he sees the room.
- **One correction to the spec.** It says "the manifest test covers every new piece", but that test (PROVENANCE §8, R1–R6) has not been written yet: it is M9's. Here the manifest rows are added by hand, and the test stays M9's.

**Who does what:**

| Tasks | Who | Notes |
|---|---|---|
| 1–3, 5, 7–8 | The orchestrator | Docs, prompts, Python. It commits directly. |
| 4 and 6 | Michael | ChatGPT. |
| 9–12 | The Builder | Unity, after 104's DONE. It sends DONE with exact paths; the orchestrator commits. |

**Checkpoints:**
- **Checkpoint 1** (Task 4): Michael picks a style frame. The pick also settles board item 4, whether the 3D world gets outlines.
- **Checkpoint 2** (Task 11): Michael sees the room in the game.

---

## File structure

| File | Status | Responsibility |
|---|---|---|
| `docs/art/PIPELINE_LOG.md` | new | Every pipeline step: who did it, how long it took, how many tries, what went wrong. Input to the streamlining retrospective. |
| `ArtSource/environments/castle-tavern/brief.md` | new | The kit's brief and every tavern prompt (the only place a prompt is written). |
| `ArtSource/make_gpt_prompts.py` | modify | A new phase, "Castle tavern pilot", ahead of the music, which is on hold. |
| `ArtSource/GPT_PROMPTS.md` | regenerated | Never edited by hand. |
| `ArtSource/_tools/imgprep.py` | new | Shared image helpers: brightness, seamless tiling, floor levelling. |
| `ArtSource/_tools/test_imgprep.py` | new | pytest for the helpers. |
| `ArtSource/environments/castle-tavern/prepare.py` | new | Floor and back wall into drafts; `--unity` copies drafts into the Unity art root. |
| `ArtSource/cut_sheets.py` | modify | Three tavern jobs; a job whose canvas is `None` saves its pieces tightly trimmed. |
| `ArtSource/environments/castle-tavern/layout.json` | new | Where each piece stands in the room: the builder's input. |
| `docs/art/MANIFEST.csv` | modify | Rows `environment/castle-tavern` and `reference/castle-tavern-frame`. |
| `Assets/_BattleBomb/Editor/Art/RoomKitLayout.cs` | new | The layout's data plus the pure maths (card size, centre, floor tiling). |
| `Assets/_BattleBomb/Editor/Art/RoomKitBuilder.cs` | new | Imports textures, makes materials, builds and saves the prefab. Has a menu item. |
| `Assets/_BattleBomb/Tests/EditMode/RoomKitLayoutTests.cs` | new | Tests for RoomKitLayout. |
| `Assets/_BattleBomb/Tests/EditMode/BattleBomb.Tests.EditMode.asmdef` | modify | Adds the `BattleBomb.Editor` reference. |
| `Assets/_BattleBomb/Scenes/Stages/FixtureStage1.unity` | modify | Widens Room B, moves Exit and Ground, places the kit. |
| `Assets/_BattleBomb/Art/environments/castle-tavern/AI/*.png` | new | The drafts in the Unity root, copied by `prepare.py --unity`, never with `.meta` files. |
| `Assets/_BattleBomb/Prefabs/RoomKits/CastleTavernKit.prefab` | generated | Built by RoomKitBuilder. |
| `Assets/_BattleBomb/Data/Materials/RoomKits/castle-tavern/*.mat` | generated | Built by RoomKitBuilder. |

---

### Task 1: The pipeline log

**Files:**
- Create: `docs/art/PIPELINE_LOG.md`

- [ ] **Step 1: Create the log.**

```markdown
# Art pipeline log

One line per step of the castle tavern pilot (spec: `docs/superpowers/specs/2026-12-03-castle-tavern-pilot-design.md`).
After the pilot, Michael and the orchestrator read it back to cut steps, script the repetitive
parts, and settle what is reusable.

| Date | Step | Who | Time | ChatGPT tries | What went wrong / what to change |
|---|---|---|---|---|---|
| 2026-12-03 | Design and plan written | Orchestrator | — | — | — |
```

- [ ] **Step 2: Commit.**

```bash
git add docs/art/PIPELINE_LOG.md
git commit -F <message file>   # subject: "Art pipeline log for the tavern pilot"
```

---

### Task 2: The tavern brief with the two style-frame prompts

**Files:**
- Create: `ArtSource/environments/castle-tavern/brief.md`

The frame comes in two versions so Michael can see the outline question rather than answer it
blind:
- **A** keeps the bible's rule: the room has no outlines.
- **B** outlines the room like the characters.

The interior style block is new. The bible's environment block describes an outdoor world (trees,
hills, distant layers). If frame A or B is approved, the block joins the bible §9 in Task 5.

- [ ] **Step 1: Write the brief.**

````markdown
# Brief: the castle tavern (`environment/castle-tavern`), the art pilot

**What:** the home castle's tavern, dressed as a checkpoint room (D42): the room where players open
the chest and trade with the barkeep. It is the pilot that takes one room all the way from ChatGPT
to the game (spec: `docs/superpowers/specs/2026-12-03-castle-tavern-pilot-design.md`). Michael,
2026-12-03: the castle's shopkeeper is a barkeep; other areas get their own shopkeepers.

**The space** (from the game):
- The room is **10 u wide** (5 hero heights) and its walkable band is **6 u deep** (z −3 to +3).
- A hero is **2 u tall**.
- The camera looks from the side and slightly above.
- The barkeep stands behind the bar on the right, and the chest sits on the left by the hearth.

**How it is drawn:**
- First a **style frame**: a mock screenshot of the whole room. It comes in two versions so the
  outline question can be seen, not argued.
- Then each piece is drawn **with the approved frame attached**.

**Pipeline:**
1. Save each result into `ArtSource/_raw/` (see GPT_PROMPTS.md).
2. `make_gpt_prompts.py --sort` files it.
3. `cut_sheets.py tavern` cuts the prop sheets, and `prepare.py` here makes the floor and the wall.
4. `prepare.py --unity` copies the drafts into the game.

**Before you start:** attach **SF1** (`ArtSource/_style/AI/_raw/sf1.png`, the character style) and
**SF3b** (`ArtSource/_style/AI/_raw/sf3b.png`, the storybook world) to both frame prompts.

---

## The interior style block (A: no outlines on the room)

```
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges, rich saturated colour and a soft
magical glow. Warm hearth and candle light in golds and ambers, with cooler deep blues and purples
in the shadowed corners and through the windows. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
hazy washed-out colours. Softer than the game's bold-outlined characters and with no black
outlines, so the characters and their shadows stand out.
```

**Version B** replaces the last sentence with:
> Every object in the room has the same bold, clean, warm near-black (#1A1917) outlines as the
> characters, slightly thinner, with flat painted fills, so the room and the characters read as one
> cel-shaded world. The floor stays light and even so the characters' shadows still stand out.

## 1. Tavern frame A: the room without outlines (landscape 1536×1024)

**Attach:** SF1 and SF3b

```
A mock gameplay screenshot from a side-on 2.5D co-op action game. The camera looks at the scene
from the side and slightly above.

The place: the cosy tavern inside a storybook castle, seen as a cutaway room. A broad, flat,
walkable wooden floor runs across the lower third of the image: light, warm, even planks with no
dark patches and no shadows painted on it. Behind it, a warm stone back wall with round-topped
windows showing a deep-blue night sky, a few plain hanging banners with no symbols or writing, and
candles in wall sconces. On the left, a big rounded stone fireplace with a roaring fire. On the
right, a long wooden bar counter, with shelves of mugs and bottles on the wall behind it. In the
middle, a round wooden table with a bench, and a few chunky barrels against the wall. At the far
left and right edges, the timber frames of two wide doorways frame the shot without covering the
floor.

The people: behind the bar, a friendly barkeep with a bushy beard, an apron, rolled-up sleeves and
a towel over one shoulder, polishing a mug. On the left, near the fireplace, a sturdy wooden
treasure chest. On the floor, two chunky cartoon knights in the style of the first attached image,
one in blue and silver and one in red and gold, walking in, and between them a simple straw
training dummy. Every character casts a crisp, hard-edged, dark shadow directly beneath them on the
floor; those shadows are the darkest shapes on the floor.

Characters: match the first attached image exactly (same outline weight and colour, same flat
colours and single shadow tone, the same big-head proportions). The barkeep has the same big-head
proportions as the knights.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges, rich saturated colour and a soft
magical glow. Warm hearth and candle light in golds and ambers, with cooler deep blues and purples
in the shadowed corners and through the windows. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
hazy washed-out colours. Softer than the game's bold-outlined characters and with no black
outlines, so the characters and their shadows stand out.

Output: a single image, landscape 1536x1024, no UI, no text, no watermark, no border.
```

## 2. Tavern frame B: the room outlined like the characters (landscape 1536×1024)

**Attach:** SF1 and SF3b

```
A mock gameplay screenshot from a side-on 2.5D co-op action game. The camera looks at the scene
from the side and slightly above.

The place: the cosy tavern inside a storybook castle, seen as a cutaway room. A broad, flat,
walkable wooden floor runs across the lower third of the image: light, warm, even planks with no
dark patches and no shadows painted on it. Behind it, a warm stone back wall with round-topped
windows showing a deep-blue night sky, a few plain hanging banners with no symbols or writing, and
candles in wall sconces. On the left, a big rounded stone fireplace with a roaring fire. On the
right, a long wooden bar counter, with shelves of mugs and bottles on the wall behind it. In the
middle, a round wooden table with a bench, and a few chunky barrels against the wall. At the far
left and right edges, the timber frames of two wide doorways frame the shot without covering the
floor.

The people: behind the bar, a friendly barkeep with a bushy beard, an apron, rolled-up sleeves and
a towel over one shoulder, polishing a mug. On the left, near the fireplace, a sturdy wooden
treasure chest. On the floor, two chunky cartoon knights in the style of the first attached image,
one in blue and silver and one in red and gold, walking in, and between them a simple straw
training dummy. Every character casts a crisp, hard-edged, dark shadow directly beneath them on the
floor; those shadows are the darkest shapes on the floor.

Characters: match the first attached image exactly (same outline weight and colour, same flat
colours and single shadow tone, the same big-head proportions). The barkeep has the same big-head
proportions as the knights.
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges, rich saturated colour and a soft
magical glow. Warm hearth and candle light in golds and ambers, with cooler deep blues and purples
in the shadowed corners and through the windows. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
hazy washed-out colours. Every object in the room has the same bold, clean, warm near-black
(#1A1917) outlines as the characters, slightly thinner, with flat painted fills, so the room and
the characters read as one cel-shaded world. The floor stays light and even so the characters'
shadows still stand out.

Output: a single image, landscape 1536x1024, no UI, no text, no watermark, no border.
```
````

- [ ] **Step 2: Check that the prompts are word-for-word identical** except the style block's last
  sentence:

```bash
python - <<'EOF'
import re
t = open('ArtSource/environments/castle-tavern/brief.md', encoding='utf-8').read()
a, b = re.findall(r'^## [12]\..*?```\n(.*?)\n```', t, re.S | re.M)
da = a.split('hazy washed-out colours. ')[0]; db = b.split('hazy washed-out colours. ')[0]
assert da == db, 'the frames differ before the style sentence'
print('ok: frames differ only in the outline sentence')
EOF
```

Expected: `ok: frames differ only in the outline sentence`.

---

### Task 3: Put the frames into GPT_PROMPTS.md, ahead of the on-hold music

**Files:**
- Modify: `ArtSource/make_gpt_prompts.py` (the `PHASES` list)
- Regenerate: `ArtSource/GPT_PROMPTS.md`

- [ ] **Step 1: Add the phase before `('Temporary music', …)` and rename the music phase.**

```python
    ('Castle tavern pilot', 'The first room taken all the way into the game. Run both frames; '
     'Michael picks one, and it is attached to every tavern piece after it.', [
        ('environments/castle-tavern/brief.md', '1. Tavern frame A', None,
         RAW.format('reference/castle-tavern-frame', 'tavern-frame-a.png')),
        ('environments/castle-tavern/brief.md', '2. Tavern frame B', None,
         RAW.format('reference/castle-tavern-frame', 'tavern-frame-b.png')),
    ]),
```

Change the music phase's title from `'Temporary music'` to `'Temporary music (on hold until the
story is finished)'`.

- [ ] **Step 2: Regenerate and check.**

```bash
python ArtSource/make_gpt_prompts.py
grep -n "Next:" ArtSource/GPT_PROMPTS.md
```

Expected: `GPT_PROMPTS.md: 34 prompts, 25 done`, and the "Next" line names **step 26, Tavern
frame A: the room without outlines (Castle tavern pilot)**.

- [ ] **Step 3: Commit** the brief, the generator and GPT_PROMPTS.md (subject: "Tavern pilot: the
  style-frame prompts"). Add a line to `PIPELINE_LOG.md`.

---

### Task 4: CHECKPOINT 1 — Michael runs both frames and picks one

**Owner:** Michael (ChatGPT), then the orchestrator.

- [ ] **Step 1 (Michael):** open GPT_PROMPTS.md steps 26 and 27. Attach SF1 and SF3b to each, paste
  the prompt, and generate. Save the results as `tavern-frame-a.png` and `tavern-frame-b.png` in
  `ArtSource/_raw/`. Edit rather than re-roll ("Keep everything the same; change only …"). Tell
  the orchestrator.
- [ ] **Step 2 (orchestrator):** file the images and review them:

```bash
python ArtSource/make_gpt_prompts.py --sort
python ArtSource/make_gpt_prompts.py
```

Expected: both lines say `filed ArtSource/_raw/tavern-frame-… -> ArtSource/reference/castle-tavern-frame/AI/_raw/…`.

Then view both images and check them against bible §10:
- the floor is light and even;
- the characters' shadows are the darkest shapes on the floor;
- nothing dark sits in the play band;
- the barkeep has the hero proportions.

- [ ] **Step 3: Show Michael both, side by side,** in the Browser pane (a local HTML page in the
  session folder, opened with `preview_start {url}`).
- [ ] **Step 4: Record the outcome.**
  - Copy the chosen frame to `ArtSource/reference/castle-tavern-frame/AI/castle-tavern-frame__ai_v1.png`.
  - Add the manifest row (Task 8's format, slot `reference/castle-tavern-frame`, status `ai-draft`, note "never ships").
  - Record Michael's outline choice in ART_BIBLE (the *Open:* line under the 2026-12-03 confirmation) and the board (queue item 4).
  - Add a PIPELINE_LOG line with the tries per frame.
  - Commit.

**Approved (Michael, 2026-12-03): frame C,** "the correct direction, obviously not final."
Task 5's prompts were written from it, and differ from the text below. The brief has the final text.

**Outcome (Michael, 2026-12-03): a mix, so a third frame.**
- He wants A's unoutlined room without its fog and haze, and the outline on everything a player can
  touch (the knights, the barkeep, the chest, the dummy). D16 is amended.
- **Frame C** (GPT step 28) is an edit of A that does exactly that. The brief now holds the approved
  interior style block (C), which drops A's "soft magical glow".
- **When Michael approves C,** it is the frame copied to `castle-tavern-frame__ai_v1.png` and
  attached to every piece.
- **The frame has bar stools and no crate,** so sheet B draws a stool. The layout uses it twice.

---

### Task 5: The room-piece prompts

**Files:**
- Modify: `ArtSource/environments/castle-tavern/brief.md` (sections 3–7)
- Modify: `ArtSource/make_gpt_prompts.py`
- Modify: `docs/art/ART_BIBLE.md` §9 (the interior style block)

**Which style block to use** (`[STYLE]` in the prompts below):
- It is the brief's **"The interior style block (approved, C)"**: A's block without the glow and haze,
  with the room unoutlined and only the touchable things outlined.

Write out the full block in each prompt; never leave `[STYLE]` in the brief.

- [ ] **Step 1: Append the five sections to the brief.**

````markdown
## 4. Back wall (landscape 1536×1024)

**Attach:** your chosen tavern frame

```
The back wall of the storybook castle tavern in the attached image, painted flat-on as one wide
wall section for a side-scrolling game, with nothing in front of it: warm stone, two round-topped
windows showing a deep-blue night sky, two plain hanging banners with no symbols or writing, and
candles in wall sconces. No fireplace, no furniture, no shelves, no floor, no people. The wall
fills the whole image from edge to edge.
[STYLE]

Output: a single image, landscape 1536x1024, no text, no watermark, no border.
```

## 5. Floor (square 1024×1024)

**Attach:** your chosen tavern frame

```
A seamless, tileable wooden floor texture seen from directly above, for the walkable floor of a
side-scrolling game: wide, light, honey-coloured planks running left to right, painted in a few
large, clean shapes of flat colour with gentle painted edges, evenly lit, LOW contrast. No dark
gaps, knots, nails, stains, rugs or shadows, so a character's dark shadow on it is always the
darkest thing in view. The left edge must continue seamlessly into the right edge, and the top
into the bottom.
Match the floor colour of the attached image, but lighter and calmer.
[STYLE]

Output: a single image, square 1024x1024, no text, no watermark, no border.
```

## 6. Furniture sheet A (landscape 1536×1024)

**Attach:** your chosen tavern frame

```
Four separate pieces of tavern furniture from the attached image, each alone in its own quarter of
the image with clear empty space around it, on a transparent background, each drawn straight-on
from the front as the game's side view sees it: (1) top left: the long wooden bar counter; (2) top
right: the wall shelf of mugs and bottles that hangs behind the bar; (3) bottom left: the big
rounded stone fireplace, with an empty warm dark-orange firebox and no fire; (4) bottom right: a
stack of two chunky barrels. No floor, no wall, no people, no painted shadows under them.
[STYLE]

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no watermark, no border.
```

## 7. Furniture sheet B (landscape 1536×1024)

**Attach:** your chosen tavern frame

```
Four separate pieces of tavern furniture from the attached image, each alone in its own quarter of
the image with clear empty space around it, on a transparent background, each drawn straight-on
from the front as the game's side view sees it: (1) top left: a round wooden table with two mugs
on it; (2) top right: a long wooden bench; (3) bottom left: a single chunky barrel; (4) bottom
right: a round wooden bar stool. No floor, no wall, no people, no painted shadows under them.
[STYLE]

Output: a single image, landscape 1536x1024, transparent background, every piece whole with a clear
margin, nothing cropped, no text, no watermark, no border.
```

## 8. Door frames (square 1024×1024)

**Attach:** your chosen tavern frame

```
Two separate doorway frames for the left and right edges of the tavern room in the attached image,
side by side with clear space between them, on a transparent background: (1) on the left, the
frame of the room's left doorway, tall chunky timber posts and a rounded stone arch, open, with no
door; (2) on the right, the matching frame of the right doorway. They are close to the camera, so
they are a little darker, larger and simpler than the rest of the room, drawn as a few bold
shapes.
[STYLE]

Output: a single image, square 1024x1024, transparent background, both frames whole, no text, no
watermark, no border.
```
````

- [ ] **Step 2: Add the five steps to the phase in `make_gpt_prompts.py`.**

```python
        ('environments/castle-tavern/brief.md', '4. Back wall', None,
         RAW.format('environments/castle-tavern', 'back-wall.png')),
        ('environments/castle-tavern/brief.md', '5. Floor', None,
         RAW.format('environments/castle-tavern', 'floor.png')),
        ('environments/castle-tavern/brief.md', '6. Furniture sheet A', None,
         RAW.format('environments/castle-tavern', 'props-a.png')),
        ('environments/castle-tavern/brief.md', '7. Furniture sheet B', None,
         RAW.format('environments/castle-tavern', 'props-b.png')),
        ('environments/castle-tavern/brief.md', '8. Door frames', None,
         RAW.format('environments/castle-tavern', 'door-frames.png')),
```

- [ ] **Step 3: Check that no `[STYLE]` is left, then regenerate.**

```bash
grep -c "\[STYLE\]" ArtSource/environments/castle-tavern/brief.md || true
python ArtSource/make_gpt_prompts.py
```

Expected: `0`, then `GPT_PROMPTS.md: 40 prompts, 28 done`.

- [ ] **Step 4: Copy the chosen interior style block** into ART_BIBLE §9 as "### The interior
  style block (paste verbatim into every interior prompt)".
- [ ] **Step 5: Commit** (subject: "Tavern pilot: the room-piece prompts") and add a log line.

---

### Task 6: Michael runs the five room prompts

- [ ] **Step 1 (Michael):** run GPT_PROMPTS steps 29–33 in one chat with the chosen frame attached.
  Save them as `back-wall.png`, `floor.png`, `props-a.png`, `props-b.png` and `door-frames.png` in
  `ArtSource/_raw/`. Tell the orchestrator.
- [ ] **Step 2 (orchestrator):** run `python ArtSource/make_gpt_prompts.py --sort` and then
  `python ArtSource/make_gpt_prompts.py`.
  - Expected: five `filed …` lines and `33 done`.
  - Look at the furniture sheets. If one came back on a flat white or checkerboard background
    instead of a transparent one, ask Michael for one edit ("the background must be truly
    transparent, with an alpha channel") before going on.

---

### Task 7: Image prep — the shared helpers, the floor, the wall, and the sheets

**Files:**
- Create: `ArtSource/_tools/imgprep.py`
- Create: `ArtSource/_tools/test_imgprep.py`
- Create: `ArtSource/environments/castle-tavern/prepare.py`
- Modify: `ArtSource/cut_sheets.py` (the jobs and the save loop)

`fixture/prepare.py` is left as it is. Its `seamless` and `brightness` are now duplicated in
`imgprep.py`: log that for the retrospective.

- [ ] **Step 1: Write the failing tests.**

```python
# ArtSource/_tools/test_imgprep.py
import numpy as np

import imgprep


def test_seamless_joins_the_last_column_to_the_first():
    a = np.tile(np.arange(100, dtype=float), (10, 1))[..., None].repeat(3, axis=2)
    out = imgprep.seamless(a, 1)
    assert abs(out[0, 0, 0] - out[0, -1, 0]) <= 1.0


def test_seamless_both_joins_both_axes():
    a = (np.arange(64)[:, None] + np.arange(64)[None, :]).astype(float)[..., None].repeat(3, axis=2)
    out = imgprep.seamless_both(a)
    assert np.abs(out[:, 0] - out[:, -1]).max() <= 1.001
    assert np.abs(out[0] - out[-1]).max() <= 1.001


def test_level_floor_brings_a_too_bright_floor_under_the_cap():
    a = np.full((32, 32, 3), 250.0)
    out = imgprep.level_floor(a, max_p95=84.0)
    assert np.percentile(imgprep.brightness(out), 95) <= 84.01


def test_level_floor_leaves_a_floor_already_in_range_alone():
    a = np.full((32, 32, 3), 180.0)
    assert np.array_equal(imgprep.level_floor(a, max_p95=84.0), a)


def test_floor_report_gives_mean_p5_p95_and_min():
    a = np.full((8, 8, 3), 255.0)
    mean, p5, p95, low = imgprep.floor_report(a)
    assert round(mean) == 100 and round(p5) == 100 and round(p95) == 100 and round(low) == 100
```

- [ ] **Step 2: Run them; they fail.**

Run `python -m pytest ArtSource/_tools -q`. Expected: `ModuleNotFoundError: No module named 'imgprep'`.

- [ ] **Step 3: Write `imgprep.py`.**

```python
# Shared image helpers for the art pipeline. The tavern pilot started this; the fixture's
# prepare.py still has its own copies of seamless() and brightness() (see PIPELINE_LOG).
import numpy as np

BAND = 0.08


def brightness(rgb):
    a = rgb[..., :3].astype(float) / 255
    return (0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]) * 100


def seamless(a, axis, b=None):
    n = a.shape[axis]
    b = b or int(n * BAND)
    a = a.astype(float)
    head = np.take(a, range(b), axis=axis)
    tail = np.take(a, range(n - b, n), axis=axis)
    shape = [1] * a.ndim
    shape[axis] = b
    t = (np.arange(b) / b).reshape(shape)
    blended = tail * (1 - t) + head * t
    rest = np.take(a, range(b, n - b), axis=axis)
    return np.concatenate([blended, rest], axis=axis)


def seamless_both(a):
    return seamless(seamless(a, 1), 0)


def level_floor(a, max_p95=84.0):
    p95 = np.percentile(brightness(a), 95)
    return a * (max_p95 / p95) if p95 > max_p95 else a


def floor_report(a):
    l = brightness(a)
    return l.mean(), np.percentile(l, 5), np.percentile(l, 95), l.min()
```

- [ ] **Step 4: Run the tests; they pass.**

Run `python -m pytest ArtSource/_tools -q`. Expected: `5 passed`.

- [ ] **Step 5: Write the tavern's `prepare.py`.**

```python
# Turns the tavern's raw floor and back wall into drafts, and copies every draft into the game.
# Run from the repository root:
#   python ArtSource/environments/castle-tavern/prepare.py           make the floor and the wall
#   python ArtSource/environments/castle-tavern/prepare.py --unity   also copy all drafts into Unity
import glob
import os
import shutil
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', '..', '_tools'))
import imgprep  # noqa: E402

RAW = os.path.join(HERE, 'AI', '_raw')
OUT = os.path.join(HERE, 'AI')
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
UNITY = os.path.join(REPO, 'Assets', '_BattleBomb', 'Art', 'environments', 'castle-tavern', 'AI')


def draft(piece):
    return os.path.join(OUT, 'castle-tavern-%s__ai_v1.png' % piece)


def floor():
    a = np.array(Image.open(os.path.join(RAW, 'floor.png')).convert('RGB')).astype(float)
    a = imgprep.seamless_both(a)
    a = np.array(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS)).astype(float)
    a = imgprep.level_floor(a)
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(draft('floor'))
    mean, p5, p95, low = imgprep.floor_report(a)
    ok = 55 <= p5 and p95 <= 85
    print('floor: brightness %.0f%%, 5th-95th percentile %.0f-%.0f%%, darkest %.0f%% %s'
          % (mean, p5, p95, low, 'OK' if ok else 'OUTSIDE bible §4 (55-85%): ask for a lighter, calmer floor'))


def back_wall():
    Image.open(os.path.join(RAW, 'back-wall.png')).convert('RGB').save(draft('back-wall'))
    print('back-wall: saved')


def to_unity():
    os.makedirs(UNITY, exist_ok=True)
    copied = 0
    for path in glob.glob(os.path.join(OUT, 'castle-tavern-*__ai_v*.png')):
        shutil.copyfile(path, os.path.join(UNITY, os.path.basename(path)))
        copied += 1
    print('copied %d drafts to %s (PNG only, never .meta)' % (copied, os.path.relpath(UNITY, REPO)))


if __name__ == '__main__':
    floor()
    back_wall()
    if '--unity' in sys.argv:
        to_unity()
```

- [ ] **Step 6: Add the tavern jobs to `cut_sheets.py`** after the icon jobs:

```python
# The tavern's furniture is placed in the world by size (layout.json), so its pieces are saved
# tightly trimmed: a canvas of None means "no canvas".
TAVERN = 'environments/castle-tavern/AI/castle-tavern-{}__ai_v1.png'
JOBS += [
    ('tavern/props-a', 'environments/castle-tavern/AI/_raw/props-a.png', 2, 2,
     ['bar-counter', 'back-shelf', 'hearth', 'barrel-pair'], TAVERN, lambda piece: None),
    ('tavern/props-b', 'environments/castle-tavern/AI/_raw/props-b.png', 2, 2,
     ['table', 'bench', 'barrel', 'stool'], TAVERN, lambda piece: None),
    ('tavern/door-frames', 'environments/castle-tavern/AI/_raw/door-frames.png', 2, 1,
     ['door-frame-left', 'door-frame-right'], TAVERN, lambda piece: None),
]
```

In the `__main__` loop, replace the save line

```python
            on_canvas(piece, canvas_for(name), FILLS.get(job.split('/')[0], FILL)).save(out)
```

with

```python
            size = canvas_for(name)
            (piece if size is None else on_canvas(piece, size, FILLS.get(job.split('/')[0], FILL))).save(out)
```

- [ ] **Step 7: Run it all** and check the counts.

```bash
python ArtSource/cut_sheets.py tavern
python ArtSource/environments/castle-tavern/prepare.py --unity
ls ArtSource/environments/castle-tavern/AI/*.png | wc -l
ls Assets/_BattleBomb/Art/environments/castle-tavern/AI/*.png | wc -l
ls Assets/_BattleBomb/Art/environments/castle-tavern/AI/*.meta 2>/dev/null | wc -l
```

Expected:
- `tavern/props-a 4 pieces`, `tavern/props-b 4 pieces`, and `tavern/door-frames 2 pieces`, each with no `!` warnings;
- the floor line ends in `OK`;
- `copied 12 drafts`;
- counts of `12`, `12`, and `0` (Unity has not made `.meta` files yet).

If the floor is not `OK`, go back to Michael with one edit ("lighter and calmer, less contrast")
before going on. If the sanity counts are off, fix them before committing.

- [ ] **Step 8: Look at every draft.** A cut that picked up a neighbour's corner is fixed with a
  `RECTS` entry, the way loot is handled. Log the result.
- [ ] **Step 9: Commit.** The three scripts, the test, the 12 `ArtSource` drafts and the 12 Unity
  PNGs, never `_raw/` (subject: "Tavern pilot: image prep and the room's drafts").

---

### Task 8: The manifest rows

**Files:**
- Modify: `docs/art/MANIFEST.csv`

- [ ] **Step 1: Append the two rows.** Use the frame's row from Task 4 if it was already added.

```csv
environment/castle-tavern,Castle tavern room kit (the art pilot),environment,ai-draft,environments/castle-tavern/AI,,,,ChatGPT images,2026-12-03,environments/castle-tavern/brief.md,"The pilot room (spec 2026-12-03). 12 pieces: back-wall, floor, bar-counter, back-shelf, hearth, barrel-pair, table, bench, barrel, stool, door-frame-left, door-frame-right. Ships, disclosed (D55 2026-12-03)."
reference/castle-tavern-frame,Castle tavern style frame,reference,ai-draft,reference/castle-tavern-frame/AI,,,,ChatGPT images,2026-12-03,environments/castle-tavern/brief.md,"Never ships. The approved frame every tavern piece was drawn against; frame C (an edit of A), Michael's checkpoint-1 pick."
```

- [ ] **Step 2: Check that the CSV still parses with 12 columns everywhere.**

```bash
python -c "import csv; r=list(csv.reader(open('docs/art/MANIFEST.csv',encoding='utf-8'))); assert all(len(x)==12 for x in r), [i for i,x in enumerate(r) if len(x)!=12]; print(len(r)-1,'rows')"
```

Expected: `44 rows` (42 + 2).

- [ ] **Step 3: Commit** with Task 7 or separately, and log it.

---

### Task 9: RoomKitLayout — the data and its maths (Builder, TDD)

**Files:**
- Create: `Assets/_BattleBomb/Editor/Art/RoomKitLayout.cs`
- Create: `Assets/_BattleBomb/Tests/EditMode/RoomKitLayoutTests.cs`
- Modify: `Assets/_BattleBomb/Tests/EditMode/BattleBomb.Tests.EditMode.asmdef` (add `"BattleBomb.Editor"` to `references`)

The fields follow the save DTOs' convention, `[SerializeField] private _camelCase`, read by
`JsonUtility` (rule 7). So the JSON keys start with `_`.

- [ ] **Step 1: Add the asmdef reference** (`"BattleBomb.Editor",` after `"BattleBomb.UI",`).
- [ ] **Step 2: Write the failing tests.**

```csharp
using System;
using BattleBomb.Editor.Art;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    public sealed class RoomKitLayoutTests
    {
        private const string Json =
            "{\"_kit\":\"TestRoom\",\"_artFolder\":\"Assets/Art/test\",\"_materialFolder\":\"Assets/M/test\"," +
            "\"_prefabPath\":\"Assets/P/TestRoom.prefab\",\"_unlit\":true," +
            "\"_floor\":{\"_file\":\"floor.png\",\"_width\":10,\"_depth\":6,\"_z\":0,\"_tile\":2.5}," +
            "\"_cards\":[{\"_piece\":\"wall\",\"_file\":\"wall.png\",\"_x\":1.5,\"_bottom\":0.25,\"_z\":3.6,\"_width\":12}]}";

        [Test]
        public void Parse_reads_the_kit_its_cards_and_its_floor()
        {
            RoomKitLayout layout = RoomKitLayout.Parse(Json);

            Assert.That(layout.Kit, Is.EqualTo("TestRoom"));
            Assert.That(layout.ArtFolder, Is.EqualTo("Assets/Art/test"));
            Assert.That(layout.MaterialFolder, Is.EqualTo("Assets/M/test"));
            Assert.That(layout.PrefabPath, Is.EqualTo("Assets/P/TestRoom.prefab"));
            Assert.That(layout.Unlit, Is.True);
            Assert.That(layout.Cards.Length, Is.EqualTo(1));
            Assert.That(layout.Cards[0].Piece, Is.EqualTo("wall"));
            Assert.That(layout.Cards[0].File, Is.EqualTo("wall.png"));
            Assert.That(layout.Cards[0].Z, Is.EqualTo(3.6f));
            Assert.That(layout.Floor.File, Is.EqualTo("floor.png"));
            Assert.That(layout.Floor.Depth, Is.EqualTo(6f));
        }

        [Test]
        public void Parse_refuses_a_layout_without_a_kit_name()
        {
            Assert.Throws<ArgumentException>(() => RoomKitLayout.Parse("{}"));
        }

        [Test]
        public void A_card_keeps_its_drawings_shape()
        {
            Vector3 scale = RoomKitLayout.CardScale(12f, 1536, 1024);

            Assert.That(scale, Is.EqualTo(new Vector3(12f, 8f, 1f)));
        }

        [Test]
        public void A_card_stands_on_its_bottom_edge()
        {
            RoomKitCard card = RoomKitLayout.Parse(Json).Cards[0];

            Vector3 centre = RoomKitLayout.CardCentre(card, new Vector3(12f, 8f, 1f));

            Assert.That(centre, Is.EqualTo(new Vector3(1.5f, 4.25f, 3.6f)));
        }

        [Test]
        public void The_floor_repeats_once_per_tile()
        {
            RoomKitFloor floor = RoomKitLayout.Parse(Json).Floor;

            Assert.That(RoomKitLayout.FloorTiling(floor), Is.EqualTo(new Vector2(4f, 2.4f)));
        }
    }
}
```

- [ ] **Step 3: Recompile and run them; they fail to compile.**

Run `recompile`, then `run_tests` in EditMode with filter `RoomKitLayoutTests`. Expected:
`CS0246 … RoomKitLayout could not be found`.

- [ ] **Step 4: Write `RoomKitLayout.cs`.**

```csharp
using System;
using UnityEngine;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// A room kit's layout (the tavern pilot, spec 2026-12-03): which drawing stands where. Read
    /// from JSON by <see cref="RoomKitBuilder"/>. Positions are relative to the kit's root, which
    /// sits at the checkpoint room's centre; +z is away from the camera.
    /// </summary>
    [Serializable]
    public sealed class RoomKitLayout
    {
        [SerializeField] private string _kit;
        [SerializeField] private string _artFolder;
        [SerializeField] private string _materialFolder;
        [SerializeField] private string _prefabPath;
        [SerializeField] private bool _unlit;
        [SerializeField] private RoomKitFloor _floor;
        [SerializeField] private RoomKitCard[] _cards = new RoomKitCard[0];

        public string Kit => _kit;
        public string ArtFolder => _artFolder;
        public string MaterialFolder => _materialFolder;
        public string PrefabPath => _prefabPath;
        public bool Unlit => _unlit;
        public RoomKitFloor Floor => _floor;
        public RoomKitCard[] Cards => _cards ?? new RoomKitCard[0];

        public static RoomKitLayout Parse(string json)
        {
            RoomKitLayout layout = JsonUtility.FromJson<RoomKitLayout>(json);
            if (layout == null || string.IsNullOrEmpty(layout._kit))
            {
                throw new ArgumentException("A room kit layout needs a \"_kit\" name.");
            }

            return layout;
        }

        /// <summary>A card is as wide as the layout says and as tall as its drawing's shape makes it.</summary>
        public static Vector3 CardScale(float width, int textureWidth, int textureHeight) =>
            new Vector3(width, width * textureHeight / (float)textureWidth, 1f);

        /// <summary>A card stands on its bottom edge, so a barrel at bottom 0 sits on the floor.</summary>
        public static Vector3 CardCentre(RoomKitCard card, Vector3 scale) =>
            new Vector3(card.X, card.Bottom + scale.y * 0.5f, card.Z);

        /// <summary>The floor texture repeats once every <c>_tile</c> world units each way.</summary>
        public static Vector2 FloorTiling(RoomKitFloor floor) =>
            new Vector2(floor.Width / floor.Tile, floor.Depth / floor.Tile);
    }

    [Serializable]
    public sealed class RoomKitCard
    {
        [SerializeField] private string _piece;
        [SerializeField] private string _file;
        [SerializeField] private float _x;
        [SerializeField] private float _bottom;
        [SerializeField] private float _z;
        [SerializeField] private float _width = 1f;

        public string Piece => _piece;
        public string File => _file;
        public float X => _x;
        public float Bottom => _bottom;
        public float Z => _z;
        public float Width => _width;
    }

    [Serializable]
    public sealed class RoomKitFloor
    {
        [SerializeField] private string _file;
        [SerializeField] private float _width = 10f;
        [SerializeField] private float _depth = 6f;
        [SerializeField] private float _z;
        [SerializeField] private float _tile = 2.5f;

        public string File => _file;
        public float Width => _width;
        public float Depth => _depth;
        public float Z => _z;
        public float Tile => _tile;
    }
}
```

- [ ] **Step 5: Recompile and run the tests; they pass.** Expected: `RoomKitLayoutTests 5/5`.
- [ ] **Step 6: Full EditMode run,** to prove the new asmdef reference broke nothing. Expected:
  104's EditMode count + 5, all green, ArchitectureFitnessTests included.
- [ ] **Step 7: DONE to the orchestrator** with the three paths (subject: "Tavern pilot:
  RoomKitLayout").

---

### Task 10: RoomKitBuilder and the tavern's layout (Builder)

**Files:**
- Create: `Assets/_BattleBomb/Editor/Art/RoomKitBuilder.cs`
- Create: `ArtSource/environments/castle-tavern/layout.json`
- Generated: `Assets/_BattleBomb/Prefabs/RoomKits/CastleTavernKit.prefab`, `Assets/_BattleBomb/Data/Materials/RoomKits/castle-tavern/*.mat`, the 12 textures' `.meta` files

The builder writes assets, so it has no unit test. It is checked by reading back what it built
(Step 4) and by the stage-scene test once the kit is placed (Task 11).
- **The cards' shadows are off** (bible §4 rule 3: a character's shadow is the only hard shadow on
  the floor).
- **The cards are built in a preview scene,** so no open scene is dirtied (the orchestrator.md
  trap).
- **No card is flipped with a negative scale.** That would turn a quad's back face to the camera,
  and Lit culls back faces.

- [ ] **Step 1: Write `RoomKitBuilder.cs`.**

```csharp
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BattleBomb.Editor.Art
{
    /// <summary>
    /// Builds a room kit prefab from its layout JSON (the tavern pilot, spec 2026-12-03): one
    /// lit, alpha-clipped quad per drawing, plus a tiled floor. Re-run it whenever a drawing or
    /// the layout changes; the prefab keeps its GUID, so a placed kit updates in place.
    /// </summary>
    public static class RoomKitBuilder
    {
        public const string TavernLayout = "ArtSource/environments/castle-tavern/layout.json";

        [MenuItem("BattleBomb/Art/Rebuild castle tavern kit")]
        private static void RebuildTavern() => Debug.Log(Build(TavernLayout));

        /// <summary>Builds the kit described at <paramref name="layoutPath"/> (relative to the project folder).</summary>
        public static string Build(string layoutPath)
        {
            string project = Path.GetDirectoryName(Application.dataPath);
            RoomKitLayout layout = RoomKitLayout.Parse(File.ReadAllText(Path.Combine(project, layoutPath)));
            AssetDatabase.Refresh();
            EnsureFolder(layout.MaterialFolder);
            EnsureFolder(Path.GetDirectoryName(layout.PrefabPath).Replace('\\', '/'));

            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(layout.Kit);
                SceneManager.MoveGameObjectToScene(root, stage);

                foreach (RoomKitCard card in layout.Cards)
                {
                    Texture2D texture = ImportTexture(layout.ArtFolder + "/" + card.File, TextureWrapMode.Clamp);
                    Vector3 scale = RoomKitLayout.CardScale(card.Width, texture.width, texture.height);
                    GameObject quad = Quad(root.transform, card.Piece,
                        MaterialFor(layout, card.Piece, texture, true, Vector2.one));
                    quad.transform.localPosition = RoomKitLayout.CardCentre(card, scale);
                    quad.transform.localScale = scale;
                }

                string floorNote = string.Empty;
                if (layout.Floor != null && !string.IsNullOrEmpty(layout.Floor.File))
                {
                    Texture2D texture = ImportTexture(layout.ArtFolder + "/" + layout.Floor.File, TextureWrapMode.Repeat);
                    GameObject floor = Quad(root.transform, "floor",
                        MaterialFor(layout, "floor", texture, false, RoomKitLayout.FloorTiling(layout.Floor)));
                    floor.transform.localPosition = new Vector3(0f, 0.002f, layout.Floor.Z);
                    floor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    floor.transform.localScale = new Vector3(layout.Floor.Width, layout.Floor.Depth, 1f);
                    floorNote = " and a floor";
                }

                PrefabUtility.SaveAsPrefabAsset(root, layout.PrefabPath, out bool saved);
                AssetDatabase.SaveAssets();
                return saved
                    ? $"{layout.Kit}: {layout.Cards.Length} cards{floorNote} -> {layout.PrefabPath}"
                    : $"{layout.Kit}: FAILED to save {layout.PrefabPath}";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }

        private static Texture2D ImportTexture(string assetPath, TextureWrapMode wrap)
        {
            if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
            {
                throw new FileNotFoundException(
                    $"No texture at {assetPath}. Run prepare.py --unity first.", assetPath);
            }

            if (importer.textureType != TextureImporterType.Default || !importer.alphaIsTransparency ||
                importer.wrapMode != wrap || importer.maxTextureSize != 2048 || !importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = wrap;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Material MaterialFor(RoomKitLayout layout, string name, Texture2D texture, bool cutout, Vector2 tiling)
        {
            string path = $"{layout.MaterialFolder}/{name}.mat";
            Shader shader = Shader.Find(layout.Unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            material.SetFloat("_Cutoff", 0.5f);
            if (cutout)
            {
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else
            {
                material.DisableKeyword("_ALPHATEST_ON");
                material.renderQueue = -1;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject Quad(Transform parent, string name, Material material)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return quad;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
```

- [ ] **Step 2: Write the tavern's first layout.** It is measured off frame C (about 135 px per
  unit, the room's centre at x 765 px); checkpoint 2 tunes it.
  - **All the furniture stands just behind the walkable band** (z > 3, the band is z −3 to +3), so a
    player is always in front of it and never walks through the bar.
  - **The floor runs to the wall** (z −3.2 to 3.8).

```json
{
  "_kit": "CastleTavernKit",
  "_artFolder": "Assets/_BattleBomb/Art/environments/castle-tavern/AI",
  "_materialFolder": "Assets/_BattleBomb/Data/Materials/RoomKits/castle-tavern",
  "_prefabPath": "Assets/_BattleBomb/Prefabs/RoomKits/CastleTavernKit.prefab",
  "_unlit": false,
  "_floor": { "_file": "castle-tavern-floor__ai_v1.png", "_width": 10, "_depth": 7, "_z": 0.3, "_tile": 2.5 },
  "_cards": [
    { "_piece": "back-wall", "_file": "castle-tavern-back-wall__ai_v1.png", "_x": 0, "_bottom": 0, "_z": 3.85, "_width": 13 },
    { "_piece": "back-shelf", "_file": "castle-tavern-back-shelf__ai_v1.png", "_x": 4.4, "_bottom": 1.0, "_z": 3.7, "_width": 2.0 },
    { "_piece": "hearth", "_file": "castle-tavern-hearth__ai_v1.png", "_x": -3.8, "_bottom": 0, "_z": 3.6, "_width": 2.6 },
    { "_piece": "barrel-pair", "_file": "castle-tavern-barrel-pair__ai_v1.png", "_x": -1.8, "_bottom": 0, "_z": 3.45, "_width": 1.5 },
    { "_piece": "table", "_file": "castle-tavern-table__ai_v1.png", "_x": 0.0, "_bottom": 0, "_z": 3.35, "_width": 2.0 },
    { "_piece": "bench", "_file": "castle-tavern-bench__ai_v1.png", "_x": -0.8, "_bottom": 0, "_z": 3.15, "_width": 1.6 },
    { "_piece": "barrel", "_file": "castle-tavern-barrel__ai_v1.png", "_x": 1.4, "_bottom": 0, "_z": 3.45, "_width": 0.9 },
    { "_piece": "stool-left", "_file": "castle-tavern-stool__ai_v1.png", "_x": 3.0, "_bottom": 0, "_z": 3.1, "_width": 0.7 },
    { "_piece": "stool-right", "_file": "castle-tavern-stool__ai_v1.png", "_x": 4.2, "_bottom": 0, "_z": 3.1, "_width": 0.7 },
    { "_piece": "bar-counter", "_file": "castle-tavern-bar-counter__ai_v1.png", "_x": 3.4, "_bottom": 0, "_z": 3.25, "_width": 3.2 },
    { "_piece": "door-frame-left", "_file": "castle-tavern-door-frame-left__ai_v1.png", "_x": -5.4, "_bottom": 0, "_z": -3.3, "_width": 1.8 },
    { "_piece": "door-frame-right", "_file": "castle-tavern-door-frame-right__ai_v1.png", "_x": 5.4, "_bottom": 0, "_z": -3.3, "_width": 1.8 }
  ]
}
```

- [ ] **Step 3: Recompile, then build** with an `eval`:
  `BattleBomb.Editor.Art.RoomKitBuilder.Build(BattleBomb.Editor.Art.RoomKitBuilder.TavernLayout)`.

Expected: `CastleTavernKit: 12 cards and a floor -> Assets/_BattleBomb/Prefabs/RoomKits/CastleTavernKit.prefab`.

- [ ] **Step 4: Read the prefab back** (CLAUDE.md: never trust a write's return value).
  - Load it with `AssetDatabase.LoadAssetAtPath<GameObject>`.
  - Assert 13 children.
  - Each child has only `Transform`, `MeshFilter` and `MeshRenderer`, and its renderer has
    `shadowCastingMode == Off`.
  - The floor's rotation is `(90, 0, 0)`.
  - The back wall's scale is `(13, 8.67, 1)` ± 0.01.
  - The floor's position is `(0, 0.002, 0.3)` and its scale `(10, 7, 1)`.
- [ ] **Step 5: Check that no scene was dirtied:** `SceneManager.GetActiveScene().isDirty` is false.
- [ ] **Step 6: Run EditMode;** it is unchanged and green.
- [ ] **Step 7: DONE** with these paths:
  - the builder and `layout.json`;
  - the prefab and its `.meta`;
  - the materials folder;
  - the 12 texture `.meta` files;
  - the folder `.meta` files.

  Subject: "Tavern pilot: RoomKitBuilder and the tavern kit".

---

### Task 11: Place the kit in Room B, widened (Builder)

**Files:**
- Modify: `Assets/_BattleBomb/Scenes/Stages/FixtureStage1.unity`

FixtureStage1 today:
- `Arena 1` spans x 14–30.
- `Room B` (after arena 1, **the shopkeeper's room**) sits at x 33, ½-width 3.
- `Exit` is at x 36.
- `Ground` is at x 14, scale (44, 1, 8), spanning x −8 to 36.

Room B widens to the right, so no arena moves.

| Object | Field | Today | Change to |
|---|---|---|---|
| Room B | position x | 33 | **35** (spans 30–40) |
| Room B | `_halfWidth` | 3 | **5** |
| Room B | `_chestOffset` | (−2.5, 0, 1.5) | **(−4.0, 0, 1.6)**, front left by the hearth, as in frame C |
| Room B | `_shopkeeperOffset` | (2.5, 0, 1.5) | **(3.4, 0, 3.45)**, behind the bar (the counter is at z 3.25); his reach (1.6) still covers a player at the band's back edge |
| Room B | `_dummyOffset`, `_respawnOffset` | unchanged | unchanged |
| Exit | position x | 36 | **40** |
| Ground | position x / scale x | 14 / 44 | **16 / 48** (spans −8 to 40) |
| CastleTavernKit | new prefab instance, child of Room B | — | local position (0, 0, 0) |

- [ ] **Step 1: Make the changes by `eval`.** Save in its own eval, never in the same eval as a
  property edit (the orchestrator.md trap).

```csharp
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
    "Assets/_BattleBomb/Scenes/Stages/FixtureStage1.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEngine.GameObject Find(string name) { foreach (var go in scene.GetRootGameObjects()) foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == name) return t.gameObject; return null; }
var room = Find("Room B"); var exit = Find("Exit"); var ground = Find("Ground");
room.transform.position = new UnityEngine.Vector3(35f, 0f, 0f);
var so = new UnityEditor.SerializedObject(room.GetComponent<BattleBomb.Gameplay.World.Markers.CheckpointRoomMarker>());
so.FindProperty("_halfWidth").floatValue = 5f;
so.FindProperty("_chestOffset").vector3Value = new UnityEngine.Vector3(-4.0f, 0f, 1.6f);
so.FindProperty("_shopkeeperOffset").vector3Value = new UnityEngine.Vector3(3.4f, 0f, 3.45f);
so.ApplyModifiedPropertiesWithoutUndo();
exit.transform.position = new UnityEngine.Vector3(40f, 0f, 0f);
ground.transform.position = new UnityEngine.Vector3(16f, -0.5f, 0f);
ground.transform.localScale = new UnityEngine.Vector3(48f, 1f, 8f);
var kit = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(
    UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_BattleBomb/Prefabs/RoomKits/CastleTavernKit.prefab"), scene);
kit.transform.SetParent(room.transform, false);
kit.transform.localPosition = UnityEngine.Vector3.zero;
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
return "edited";
```

Then, in a separate eval, save the scene and close it with
`EditorSceneManager.SaveScene(scene)` / `CloseScene(scene, true)`.

- [ ] **Step 2: Read it back from disk.**

```bash
grep -nE "_halfWidth|_chestOffset|_shopkeeperOffset|m_LocalScale: \{x: 48|x: 35, y: 0|x: 40, y: 0|CastleTavernKit" Assets/_BattleBomb/Scenes/Stages/FixtureStage1.unity
```

Expected: Room B shows `_halfWidth: 5` and the new offsets, and Room A still shows 3; the Ground
scale shows 48; Exit is at 40; the kit's prefab instance is present. Any value missing means the
write silently failed: redo it, and never trust the return value.

- [ ] **Step 3: Run the gates.**
  - **EditMode:** full suite, green. StageSceneAcceptanceTests covers the kit's components.
  - **PlayMode:** full suite, green, run async. ChapterLoopSmokeTests and the online smoke tests
    walk this stage with two players.
  - **The shop opens from the floor:** by eval, put a player at (38.4, 0, 2.9), in front of the bar,
    and check the shopkeeper is in its reach. If it isn't, move the shopkeeper forward, never the bar.
  - **If a test assumed Room B's old bounds or the exit at 36,** fix the test's assumption, not
    the room. Name each one in the DONE.
- [ ] **Step 4: DONE** with `FixtureStage1.unity`, plus any test it had to fix (subject: "Tavern
  pilot: the kit in Room B").

---

### Task 12: CHECKPOINT 2 — Michael sees the room

- [ ] **Step 1 (Builder): Take the screenshots.**
  - Play Gameplay with two players and bring both into Room B by eval. Reuse the arena-clearing
    approach ChapterLoopSmokeTests uses.
  - Take one `capture_game_view` with both players standing in the room.
  - Take one with them at the bar.
  - Save both to the session folder (`docs/art/pilot/checkpoint2-*.png`, not committed until
    Michael approves).
  - Stop Play.
- [ ] **Step 2 (orchestrator): Show Michael** the two shots beside the approved frame, in the
  Browser pane.
  - Ask what to change: positions, sizes, lighting, outline choice.
  - Lit vs unlit is one layout flag (`_unlit`) and a rebuild, so offer both if the room looks dull.
- [ ] **Step 3: Iterate.** For each change, run this loop until Michael is happy:
  1. Edit `layout.json`, or ask Michael for one ChatGPT edit of a piece.
  2. If a piece changed, run `prepare.py --unity` (or `cut_sheets.py tavern`).
  3. Rebuild with the menu item.
  4. Take a new screenshot.
  5. Show it to Michael.

  Log every loop.
- [ ] **Step 4: Close part 1.**
  - Commit the final layout and the approved screenshots.
  - Add a PIPELINE_LOG summary line.
  - Update the board: part 1 is done.
  - Write part 2's plan (the chest and the barkeep) from what Michael said.
