# The castle tavern: the art pilot

**Design, approved by Michael 2026-12-03.** The first room taken all the way from ChatGPT images to
an animated, playable space. It proves the art workflow end to end, so the workflow can then be
streamlined. Rules it lives under:
- D55 as amended 2026-12-03: AI art ships, disclosed.
- D16 and EFFECTS "Weight comes first".
- D47: billboards.
- D48: stage scenes look and sound only.
- Rule 2: Gameplay owns state.

## 1. What Michael decided

| Question | Answer |
|---|---|
| What the tavern is | **A checkpoint room** (D42) dressed as the home castle's tavern. It has the usual chest, shopkeeper, and training dummy, and no new game systems. |
| What the pilot covers | **The room, the shopkeeper, the chest, and the room's life** (fire, embers, candles, dust). The patrons wait for the story's villagers. |
| The shopkeeper | **A barkeep, on the heroes' body** (HERO_TEMPLATE's skeleton and parts). Each area will have its own shopkeeper with its own look and backstory, each a skin on the same body. |
| How the art is made | **Picture first, then pieces:** one mock screenshot locks the look, and every piece is then drawn with it attached. This is the test meadow's method (GPT_PROMPTS steps 9–14). |
| Alongside | The Builder finishes Task 104 while Michael makes the images. **Music is on hold** until the story is finished, so it can fit each level's theme. |

## 2. Where it lives

- **A reusable room kit.** One prefab holds the tavern's dressing:
  - painted panels as textured quads;
  - the hearth's particle systems;
  - lights.

  It is placed in the fixture chapter's first checkpoint room, so it plays today, with two players,
  through the real loop. M10's castle stage drops in the same prefab.
- **The stage-scene rule holds** (StageSceneAcceptanceTests: a stage scene may only look or sound).
  - The kit uses only allowed components: MeshRenderer, ParticleSystem, Light, AudioSource.
  - There is no SpriteRenderer and no script in the scene.
  - Candle flicker comes from a particle system's Lights module, not a script.
- **The room is widened.** The marker's `_halfWidth` goes from 3 to 5 (10 u), adjusted if the style frame needs more, so the bar,
  hearth, and tables fit. The chest, shopkeeper, and dummy offsets move to match the layout below.
- **The barkeep and the chest are spawned by the game** (WorldInteractable, D42/D43). Their art is
  a Presentation visual on those prefabs, never part of the stage scene.

**Layout, side-on** (the sketch Michael saw):
- Door frames at both edges; players enter on the left and leave on the right.
- The back wall carries the hearth (left) and the barkeep behind the bar (right).
- In the middle: the chest (left), tables and barrels (centre), the bar counter (right).
- The light, even floor in front is the play band, where the dummy stands.

## 3. The pieces

Claude writes each brief and prompt (`ArtSource/<kit>/brief.md`, plus a step in `GPT_PROMPTS.md`).
Michael runs it in ChatGPT and saves the output to `_raw/`. Claude cleans, cuts, names, and logs it
in the manifest, then imports it.

| # | Piece | Manifest slot | Notes |
|---|---|---|---|
| 1 | **Style frame**: the whole tavern, two knights, the barkeep, and the chest | `reference/castle-tavern-frame` | Locks the look; attached to every later prompt. Never ships. |
| 2 | Back wall (stone, shelves, banners, windows) | `environment/castle-tavern` | One kit slot (PROVENANCE §5: a kit is redrawn together). |
| 3 | Floor strip | same | Bible §4: 55–85% brightness, ±10% detail, nothing dark. |
| 4 | Hearth (the stonework; the fire is an effect) | same | |
| 5 | Bar counter, with the shelf of mugs and bottles behind it | same | |
| 6 | Tables, benches, barrels | same | Separate pieces, for reuse in other rooms. |
| 7 | Door frames, left and right | same | Foreground framing; never covers the play band. |
| 8 | Chest, closed and open | `prop/chest` | Every checkpoint room uses it, so it is drawn once. |
| 9 | Barkeep, cut into parts | `npc/castle-barkeep` | One whole skin (D55 amendment). Same canvases, pivots, and layers as the knight; `cut_parts.py` is reused. Apron, rolled sleeves, a towel on one shoulder, a bushy beard, a mug. |
| 10 | Effect pieces: candle flame, dust mote | `effect/tavern` | The hearth reuses `effect/fire`'s flame tongues and ember. Only these two pieces are new. |

## 4. How it moves

Every animation is driven by state the game already holds. A second player, on the couch or online,
sees the same thing.

- **Barkeep** (2D Animation rig on the hero skeleton). This is M9's rig session (HERO_TEMPLATE §7),
  pulled forward for one character:
  - **idle:** polishing a mug;
  - **greet:** when a player comes within the shop's reach (positions, already in the game);
  - **"sold!":** when a sale goes through.
- **Chest.** While a player has it open, the lid pops open with a squash and a little bounce (the
  weight rules), and it closes the same way.
- **Room life** (particle systems in the kit):
  - the hearth's flame tongues;
  - embers that spark and **fall** under gravity (weight rule 3);
  - candle flicker through the Lights module;
  - dust drifting in the window light.
- **If the game lacks a signal** (for example, "a sale just happened" or "this chest is open"), the
  plan adds a read-only one on the Gameplay side and sends it to the guest online. Presentation never
  decides anything.

## 5. Dialing in the workflow, and a clean repo

- **A running log**, `docs/art/PIPELINE_LOG.md`, records every step:
  - what was done, and who did it;
  - how long it took, and how many ChatGPT tries it needed;
  - what went wrong.

  After the pilot, a retrospective with Michael uses it to cut steps, script the repetitive parts,
  and settle what is reusable (prompt blocks, cut scripts, the room-kit pattern, the shopkeeper
  skin).
- **Repo hygiene** (D55, the O2 policy):
  - raw ChatGPT images stay in `_raw/`, which git ignores;
  - only finished pieces are committed, one file each, and nothing near 50 MB;
  - no `.cs` file inside `Art/`, and nothing is imported with its `.meta` files;
  - every committed piece has a manifest row.

## 6. How it is checked

- **EditMode and PlayMode are green.**
  - The stage-scene test covers the kit.
  - The manifest test covers every new piece.
  - Any new Gameplay signal gets an EditMode test.
  - The wiring gets a PlayMode check, with two players in the room.
- **Michael's checklist**, run by Michael in real time (the motion is fast):
  - the room reads as the style frame;
  - every shadow is easy to find on the floor;
  - the barkeep idles, greets, and reacts to a sale;
  - the chest pops open and shut with weight;
  - the fire's embers fall, and the candles flicker;
  - the same is seen with two players.
- **Out of scope:**
  - the patrons;
  - music;
  - the rest of the castle stage;
  - the heroes' own skins (they wait on the story);
  - Ice's new spike pieces (EFFECTS §6, a separate task).
