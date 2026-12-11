# Lane: Art

**Mission:** the **art and audio track (D55)**: the art bible, the provenance system, the asset
list in draft order, and a brief plus an AI prompt for every asset — so Michael can generate drafts
now and redraw them by hand over time. Audio: the sound list and a licensed-library shortlist.

**Owns:** `docs/art/` · `ArtSource/` (drafts, outside Unity — see below) · this file.
**No writes under `Assets/`** — Unity imports anything there, which needs the sim.

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file
· `docs/DECISIONS.md` D14, D15, D16, D33, D47, D55 · `docs/ROADMAP.md` §5.2 · `docs/GAME_DESIGN.md`
§1, §2.3, §4 · the project memory notes on the art library (two import mistakes that each took the
project down) and the quality ladder (Clean added, Godly held back).

---

## The rules of this lane

- **Michael generates the images; you write the prompts.** You cannot generate images here. Ask him
  which AI tool he is using first — prompt style differs by tool.
- **Every asset has provenance** (D55): a folder (`AI/` or `Hand/`), a filename (`__ai_v1`), and a
  row in the manifest. The game will reference **stable slots**, never files, so a hand-drawn
  replacement is one re-pointed entry.
- **D16 binds the drafts:** layered, cleanly separated body parts at high resolution, fitted to one
  shared rig (D15) — or a draft cannot be rigged.
- **No story content until the World lane's bible exists.** Heroes, regions, enemy families, and
  bosses wait for it. Do not invent characters or places to prompt for.
- **Binaries:** drafts live under `ArtSource/`, outside Unity. Git policy is O2 (no LFS; nothing near
  50 MB; iterate outside git, commit keepers). Propose which files get committed in your first
  report; the orchestrator decides.

## The work, in order (story-independent first)

1. **Provenance spec** → `docs/art/PROVENANCE.md`: folder layout under `ArtSource/`, filename
   convention, the manifest's format and columns (asset, slot, category, AI draft path, hand path,
   status, tool, date), the statuses, and how slots map into Unity (sprite library categories and
   labels for rig parts; item icons by definition id — see `ItemIcons` and `SimulationDriver.ItemIcons`).
   Write the requirements for the enforcement test M9 will build; do not build it.
2. **Art bible v0** → `docs/art/ART_BIBLE.md`: D16's direction made concrete — outline weight,
   palette per element, character lighting, how backgrounds stay out of the shadows' way (§2.3).
   Ask Michael for references and taste; write the prompts for a first set of style frames.
3. **The hero template** → the part list for one shared 2D skeleton: inspect the Templar Knight rig
   under `Assets/_BattleBomb/Art/Templar Knight/` and its source under
   `Assets/_BattleBomb/Art/Sprites/Characters/Templar Knight/`; propose parts, sizes, pivots, and
   layering; brief and prompt.
4. **Story-independent briefs:** item icons (from the definitions in `Data/Items` and the slots),
   effects (the four signature casts, aura, leap, statuses, hits — D39, D46), the drop glow.
5. **Audio v0** → `docs/art/AUDIO.md`: a sound list from the design docs (M9 will generate the exact
   list from the game's own events) and a shortlist of licensed sound-effect libraries, with their
   licence terms.

The asset manifest itself (`docs/art/MANIFEST.csv`, or the format your spec chooses) starts with
step 1 and grows with every brief.

---

## Waiting on

- **The morning batch is all in and cut** (steps 34–43, 2026-12-10).
- **The tavern dressing, GPT steps 44–48, is queued for Michael's morning** (2026-12-11): the
  floor lip, the dressing sheet, the entrance arch, and two patron sheets, which are his DECISION
  to keep or drop. The music is now 49–55. When results arrive, follow Next steps 1.
- **The barkeep's sheet A edit** (the orchestrator passed it to Michael word for word): open eyes
  on the neutral head, and no sleeve on the torso. **Do nothing until the orchestrator sends
  CONTINUE**, then follow Next steps 2.
- **The World lane's story bible:** for heroes, regions, enemies and bosses. Michael is asking
  Marco whether D56's no-lore rule still stands.
- **Michael's queue, not to be pressed:**
  - **Music is on hold until the story is finished** (Michael, 2026-12-03), so it fits each
    level. AI music ships, disclosed (D55).
  - **A new pet art direction:** he'll say when.
  - The bible sign-off; the Fire colour change; the HUD additions.
  - Licensed audio vs the public repo (the repo is being moved from Marco to Michael).
- **Orchestrator address** (changed; as of 2026-12-10): send to the name `Battlebomb`
  (`uds:\\.\pipe\LOCAL\cc-msg-773e378a2edaabcff934c80716d360e8`). It restarts and the pipe
  changes; if a send fails, run ListAgents and message the non-lane BattleBomb session.

## Current state

**2026-12-03, the castle tavern art pilot.** While the Art lane was idle, the orchestrator did
the pilot's art steps itself:
- the spec, `docs/superpowers/specs/2026-12-03-castle-tavern-pilot-design.md`, and the part 1 plan;
- frames A, B and C; **C was approved**, at `ArtSource/reference/castle-tavern-frame/AI/`;
- 12 room pieces, cut by `cut_sheets.py tavern` and `castle-tavern/prepare.py`;
- `_tools/imgprep.py`;
- `docs/art/PIPELINE_LOG.md`;
- **the stand-ins**: the chest, the dummy and the barkeep cut out of frame C (`__ai_v0`), plus
  script-made trail, mask and dust textures (`__proc_v0`).

Overnight (`docs/team/OVERNIGHT-2026-12-03.md`) the Builder puts the room in Room B, then:
- the room's life;
- the chest, barkeep and dummy stand-ins;
- a hero puppet built from the knight's parts;
- impact weight (the hit event carries its hitstop);
- sword trails;
- Fire's cast;
- Ice's spike wave, if time allows.

**Then the cut tools (2026-12-03, COMMITTED fbf097e):** every cutter the morning batch needs is
ready and tested on made-up sheets; Next steps 1 has the commands. The files:
- `ArtSource/rig/hero-template/cut_parts.py`: skins; the knight is unchanged;
- `ArtSource/cut_sheets.py`: the new jobs, `place_chest`, `place_dummy` and `run(root)`;
- `ArtSource/effects/melee/prepare.py`: the trail prep;
- `ArtSource/_tools/test_cutters.py`: the tests.

**Tonight, the Art lane (orchestrator's CONTINUE):** the morning batch, GPT steps 34–41, all in
briefs and the generator. **COMMITTED 861f49e.**
- **Step 34, the chest** (`ArtSource/props/chest/brief.md`): the whole closed chest, the open box,
  the closed lid and the open lid, on one hinge.
- **Step 35, the dummy** (`props/training-dummy/brief.md`): the whole dummy, the stand, the body on
  its post, and 3 straw bits.
- **Steps 36–38, the barkeep sheets A, B and C** (`npcs/castle-barkeep/brief.md`): 19 drawings on
  the hero body.
- **Step 39, tavern life and coins**: two candle flames, a dust mote, a coin and the coin edge-on.
- **Step 40, the sword trail**: the strip and the mask, on black.
- **Step 41, the ice spike wave**: spikes a, b and c, the spike cluster, an ice chunk and the
  floor crack.
- Docs: EFFECTS §6 (arcs and bolt retired; new slots and canvases), the bible §9's
  touchable-prop style block, HERO_TEMPLATE §10 (NPC skins), and PROVENANCE §4 and §6 (`_v0` and
  `__proc` stand-ins; NPC labels).
- Manifest: 49 rows, adding `effect/tavern` and `effect/coins`.
- The pipeline log has a line for the batch.

**Then two jobs from the Builder's N2 (orchestrator's CONTINUE, 2026-12-03; COMMITTED ac485d5):**
- **Step 42, the wall extension** (`environments/castle-tavern/brief.md` §9): a plain stretch of
  the back wall that repeats left to right, for either side of it. Past the wall's ends the camera
  showed grey sky. The brief carries a `layout.json` note for the Builder.
  - Its prep, `prepare.py wall-extension`, matches the stretch to the back wall's height, lines its
    beam up with the wall's, joins its ends with the new `imgprep.loop_cut`, and prints its width
    and the cards' x positions.
  - Tests: two for `loop_cut` in `test_imgprep.py`, one for the prep in `test_cutters.py`; 17 green.
- **Step 39's candle flame was revised.** Every drawn flame turned into a red speck at the
  candle's ~20 px, so the prompt asks for the Builder's script-made shape: one plump teardrop,
  three flat nested colours, no tongues. It attaches that stand-in, copied to
  `ArtSource/effects/tavern/AI/tavern-candle-flame__proc_v0.png`.
- GPT_PROMPTS: 49 prompts. Steps 1–41 are unchanged apart from 39; the music moved to 43–49
  unchanged.

**Then the held sword (orchestrator's CONTINUE, 2026-12-04; COMMITTED 4d11d7b):**
- **Step 43, the sword** (`ArtSource/weapons/brief.md`, last section). It is the blue knight's
  sword from frame C, for the Builder's hero puppet (N4), which holds the Templar Knight's old
  `Sword.png` until then.
- **Slot `weapon/sword`**, because no sword item exists yet. Canvas 512 × 1152, pivot
  (0.500, 0.200), about 0.60 H long (HERO_TEMPLATE §9's table).
- **The cut:** `cut_sheets.py weapons/sword`, using the `hilt` grip rule. The weapon sheets moved
  into `WEAPON_SHEETS`; the knife, bow and arrow cut again byte-identical.
- **Tests:** `test_sword_grip_lands_on_the_pivot`, with and without a pommel; 19 green.
- **Attachments:** a 4× close-up of frame C's sword
  (`reference/castle-tavern-frame/AI/castle-tavern-frame-sword__ai_v1.png`) and the knight's grip
  hand.
- **Records:** PROVENANCE §4 has a note on hand-made stand-ins (the Templar sword); the manifest
  has 50 rows; GPT_PROMPTS has 50 prompts, with the music at 44–50.

**Then the sword stand-in (orchestrator's go-ahead, 2026-12-04; COMMITTED 2134fe1):**
- **The file:** `ArtSource/weapons/sword/Hand/sword__hand_v0.png`, 512 × 1152, pivot
  (0.500, 0.200). It is the Templar `Sword.png` turned to point up and run through the sword's own
  cut (`cut_sheets.py --sword-standin`), so N4's later swap to `__ai_v1` is a straight file swap.
- **Its Unity target:** `Assets/_BattleBomb/Art/weapons/sword/Hand/sword__hand_v0.png`. The
  Builder copies it there when N4 lands; the Art lane writes nothing in `Assets/`.
- **The manifest:** weapon/sword's `hand_path` is `weapons/sword/Hand` (that keeps R1 covered),
  dated 2026-12-04; its status stays `briefed`.
- **Tests:** `test_sword_standin_still_matches_the_committed_file`; 20 green.

**Then the morning batch, steps 34–41 (orchestrator's CONTINUE, 2026-12-10; COMMITTED
5441b1a):** the orchestrator saved Michael's eight sheets as PNG in the inbox (converted from
WebP). 43 pieces were cut, all `__ai_v1`:
- **Chest:** `props/chest/AI/chest-{closed,base,lid-closed,lid-open,lock}`, 768², hinge pivot
  (0.500, 0.523), the closed chest 525 × 498 px; fits 0.99 and 1.00. The `lock` piece is new: the
  plate reaches over the closed lid, so `place_chest` now saves the part of the box the lid would
  hide (`chest_lock`), drawn in front.
- **Dummy:** `props/training-dummy/AI/training-dummy-{whole,stand,body,straw-a,straw-b,straw-c}`,
  768 × 1024 (straws 256²), post-foot pivot (0.505, 0.079), the whole dummy 627 × 870 px; fits
  stand 0.96, body 0.89. ChatGPT drew the stand low, so `place_dummy` splits rows at the empty
  bands (`gap_bounds`, `cut(..., gaps=True)`); other sheets keep the equal split.
- **Barkeep:** 19 parts on the template canvases (`npcs/castle-barkeep/AI/`), 0% clipped. Usable
  as v1, with two faults for a sheet A edit: the neutral head has closed eyes, and the torso has a
  sleeve drawn on its far side. The blink head is **not** tilted (measured 0°, 97% overlap).
- **Effects:** `effects/tavern/AI/tavern-{candle-flame-a,candle-flame-b,dust-mote}` (256²);
  `effects/coins/AI/coins-{coin,coin-edge}` (256²); `effects/ice/AI/ice-{spike-a (512 × 1024),
  spike-b, spike-c (512²), spike-cluster (1024 × 512), ice-chunk (256²), floor-crack (1024 × 512)}`;
  `effects/melee/AI/melee-slash-{strip,mask}` (512 × 128; the mask is greyscale).
- **Tools:** `imgprep.snap_alpha` and its `imgprep.py snap-alpha` command; `cut_sheets.py`'s gap
  split and chest lock; tests for all three, 22 green.
- **Records:** 7 manifest rows (effect/tavern and effect/coins are now `ai-draft` with their
  `ai_path`, which covers the tavern's `__proc_v0` stand-ins for R1); the chest brief has the lock;
  a pipeline-log row; GPT_PROMPTS shows 41 of 50.

**Then steps 42 and 43 (orchestrator's CONTINUE, 2026-12-10; COMMITTED d4be285):**
- **The wall extension:** `environments/castle-tavern/AI/castle-tavern-wall-extension__ai_v1.png`,
  1064 × 1024 px, **W = 9.01 u, cards at x ±11.00 and ±20.01** (z 3.85, bottom 0). Its beam
  already met the back wall's (rows 104–135 in both), and the stone matches.
  - **`imgprep.loop_cut` changed.** The overlap with the best cut line (384 px) ran through the
    one point where two arch braces crossed, which left a small wedge of bracing under the beam in
    every copy. Overlaps are now judged by how the ends compare within 8 px of the line, over its
    worst 16 rows, up to a third of the width. It picked 472 px, braces lined up, and the ends
    differ by 2.7 levels along the cut. The new test, `test_loop_cut_keeps_every_brace_whole`, fails
    on the old code.
  - **The short stub under the beam** is the back wall's own motif (it hangs in the back wall's
    middle), so it carries the wall on, not a fault.
  - Preview (git-ignored): `environments/castle-tavern/AI/_raw/wall-extension-preview.png`, three
    copies, then the extension either side of the back wall.
- **The sword:** `weapons/sword/AI/sword__ai_v1.png`, 512 × 1152, pivot (0.500, 0.200) like the
  stand-in, 100% inside, 950 px long, grip 106 px (knife 93, stand-in 87). The pivot sits mid-grip.
  Its PNG had lossy alpha too.
- **Records:** manifest weapon/sword (`ai-draft`, `ai_path` `weapons/sword/AI`; `hand_path` stays
  while the stand-in is in Unity) and environment/castle-tavern (13 pieces); both briefs; a
  pipeline-log row; GPT_PROMPTS shows 43 of 50. 24 tests green.

**Then the tavern dressing (orchestrator's overnight CONTINUE, 2026-12-10/11, JOB 1; COMMITTED
b7a9ac6):**
Michael said the tavern "feels a long way from a game ready tavern". There is a new GPT phase,
"Tavern dressing", steps 44–47, with the music moved to 48–54.
- **Step 44, the floor lip** (castle-tavern brief §10): the floor's front edge as a repeating
  strip. Its bottom is one flat colour that the Builder carries on down; the camera sees 0.4 u under
  the floor at distance 10 and 8.1 u at 22.
  - `prepare.py floor-lip` joins the ends, sets the scale from the beam (0.45 u, as in frame C),
    flattens the bottom and prints W, H, the colour and the layout numbers.
- **Step 45, the dressing sheet** (§11), six pieces: crates, lantern, pot-rack, rug (drawn from
  straight above and laid flat), firewood, broom.
  - They form a storage corner past the left door frame, plus the lantern over the table, the
    firewood by the hearth and the rug in front of it.
  - `cut_sheets.py tavern/dressing` cuts them; `prepare.py lantern` stacks chain links up to the
    beam at 7.57 u.
- **Steps 46–47, the patrons** (now 47–48; `ArtSource/npcs/castle-patrons/brief.md`), a DECISION for Michael:
  one sheet each, 7 drawings (two heads, torso, two arms, a grip hand and an open hand, no legs).
  - The new guide is `guides/parts-sheet-seated.png`.
  - `cut_parts.py castle-patron-1` / `-2` cut them; with no open front hand, the hands are sized
    from the open back hand.
  - They sit at x −0.45 and 1.45, z 3.42, centred on the table's own legs.
- **Records:** HERO_TEMPLATE §10 has the patrons; the manifest has 52 rows (npc/castle-patron-1
  and -2 `briefed`; the kit row's notes name the lip and dressing); a pipeline-log row.
- **Tests:** 6 new, 30 green. The knight, the barkeep and the six existing guides came out
  byte-identical. Steps 1–43 of GPT_PROMPTS are byte-identical, and the music has the same text,
  renumbered.

**Then the entrance arch (orchestrator, overnight, after T2; COMMITTED 55b2c42):** GPT step 46, its own
portrait sheet; the patrons are now 47–48 and the music 49–55.
- **Why:** T2 (29a1c7b) marks the stage's start (kit-local x −43) with the tavern's two door-frame
  cards, which read as an "M" on the brick. The arch is an opening in the wall, dark inside.
- **Its own step, not a 7th dressing piece:** on the sheet it would get ≤ 94 px/u, under the wall
  (118) and the door frames (223); its own sheet gives about 220. It also attaches the wall
  extension, and a miss costs one image.
- **Tools:** `cut_sheets.py tavern/entrance`; `prepare.py entrance` fills a see-through opening or
  flattens a drawn one to the surround's #2E2242 (read from layout.json) and prints `_width` for
  5.08 u tall. 2 tests (32 green).
- **For the Builder:** one card replaces entrance-frame-left/right: x −43.0, z 3.75, bottom 0,
  width from the prep (about 4.2).

**Then the cleanup of ArtSource and docs/art (overnight JOB 2; COMMITTED 88edc77):** nothing was deleted.
- **All 8 replaced stand-ins stay.**
  - PROVENANCE §4 keeps old versions in ArtSource. §4 now says so for stand-ins too, and records
    the check.
  - 7 of them have a second reason:
    - attached to a prompt: the chest, dummy and barkeep frame cuts, and the candle flame;
    - then still in Unity: the barkeep frame cut, the candle flame and the dust mote (since
      removed: the frame cut by N4b, e3fa0f2; the two `__proc_v0` files by C1, e03a184);
    - held by a test, the `--sword-standin` CLI and N4: `sword__hand_v0`.
  - Only the melee strip and mask rest on §4 alone. All 8 together are 288 KB.
- **Removed: duplicated code and text.**
  - The fixture prep's own copies of `seamless()` and `brightness()`: it imports imgprep's now, and
    its six v2 drafts rebuild byte-identical.
  - The tavern brief's standalone copy of style block A, now a pointer: frames A and B carry it
    word for word.
- **Left alone:** the `_raw/` folders (git-ignored, so a deletion can't be undone, and they hold
  the untouched originals) and `docs/art/pilot/` (the Builder's evidence for Michael).
- **Found:** no untracked or stray files, no `__pycache__`; the one empty folder is the inbox
  `ArtSource/_raw`.
- **Records:** PROVENANCE §4 (the sword stand-in made current, stand-ins stay); manifest
  effect/melee's note (its `__proc_v0` pair was never committed into Unity); a pipeline-log row.

**Earlier (2026-09-24):**

**All image steps are done (round 1 + round 2).** GPT_PROMPTS shows 25 of 32, and the next step
is 26, the music (which waits on his tool choice).
**Round 2 (Michael, 2026-09-24):** the storybook redo landed: SF3b plus the 5 fixture pieces.
He likes them more than v1. I reviewed them (SF3b is on target; ground mean 80%, p95 84%) and
prepared them as `fixture-*__ai_v2` (6 files). `prepare.py` now **cuts each backdrop's repeat
where its two edges already match**; the old edge-to-edge blend left half-transparent ghost trees
at the join of see-through layers. The mid backdrop keeps 70% of its width, the far and near
backdrops about 95%. The preview (a scratch file, not committed) stacks the layers with two SF1
knights; greyscale shadows read.
**The terrier redo is parked** (Michael): no attempt beat v1, so v1 stays, and he wants to change
the pet art direction later. The step is removed from GPT_PROMPTS, the cut_sheets job is gone, and
the brief section is marked parked.
**COMMITTED 2813733.** The lane is idle until Michael picks a music tool or a pet direction, or
the World bible lands (orchestrator, 2026-09-24).

**GPT progress (2026-09-25):** steps 1–25 done (SF1–SF6, Sheets A and B, SF3b, the 5 fixture
v2 pieces, 7 effect kits, the weapon sheet, icon Batches A–C). Steps 26–32 (7 music tracks) are
blocked on the music tool. The terrier redo is out of the queue (parked).

**Tools and workflow (run everything from the repo root):**
- `PYTHONIOENCODING=utf-8 python ArtSource/make_gpt_prompts.py [--sort]` rebuilds
  `ArtSource/GPT_PROMPTS.md` from the briefs, ticking steps whose file exists; `--sort` first moves
  results from the inbox to their `AI/_raw/` folders. **Never hand-edit the output**; the phase
  and step order, save paths and attach overrides live in its `PHASES` list.
- **The inbox is `ArtSource/_raw/`** (git-ignored, like every `_raw/`). Michael sometimes saves into
  `ArtSource/_style/AI/_raw/` instead; `--sort` checks both. Music saves are
  `<track>.mp3` or `.wav`, filed into `ArtSource/audio/music/<track>/AI/_raw/`.
- `python ArtSource/cut_sheets.py [effects|icons|weapons]` cuts grid sheets. The effect `KITS`,
  loot `RECTS`, icon `JOBS` (a `'skip'` cell is cut, then thrown away) and `WEAPONS` (grip on
  the HERO_TEMPLATE section 9 pivot) all live there.
- `python ArtSource/environments/fixture/prepare.py` prepares the fixture kit. It prefers `-v2`
  raws and writes `__ai_v2`, levels the ground to p95 84%, cuts backdrop repeats at matching
  edges (`best_join`), and splits the frames into a and b.
- `python ArtSource/rig/hero-template/cut_parts.py [--measure]` fits the knight's parts to the
  section 4 canvases. `guides/make_guides.py` draws the guides.
- To preview a stage, stack far, then mid, then near backdrops over the tiled ground, with the
  frames at the corners and SF1 knights with ellipse shadows, then check it in greyscale. The
  scratch script was not kept; rebuild it with PIL in the scratchpad if needed.
- **Traps:** non-ASCII text (§, …, ✓) passed through a bash heredoc gets mangled, so use
  Edit/Write for those and set `PYTHONIOENCODING=utf-8` to print them. Importing the tools creates
  `__pycache__`; delete it. MANIFEST.csv notes that contain commas need quotes; check with
  `csv.reader` (12 columns, 50 rows as of 2026-12-11, after C1). If a new folder is missing from `git status`, run
  `git check-ignore -v`.
- **ChatGPT's sheets keep lossy alpha**, WebP or PNG (the sword's PNG had no fully opaque pixel):
  solid paint at 250–254 and specks of 1–3 over the empty background. Run
  `python ArtSource/_tools/imgprep.py snap-alpha <png>...` on every RGBA sheet before cutting (it
  fixes them in place and prints the count; an RGB sheet like the trail is left alone). Back up
  the raw first.
- **Judge a tilt or a fit by measuring, not by eye:** on 2026-12-10 the barkeep's blink head looked
  tilted at review and measured 0°.
HUD canvas: https://claude.ai/artifact/Uk3zqg3FFVMfyH9JPDiaRj (approved direction; exported
2026-09-24). To revise, `read` from the artifact first.

**Provenance findings, 2026-09-24 (raised with Michael and the orchestrator):**
- Michael answered: Low_Swordman, Templar Knight, the item icons, and the front-end art are
  "made by you or collaborator"; the world props (Door, Door_Alt, Asteroid) are a bought or free pack.
- **Evidence against the packs being hand-made:** `Art/AI/maincharactertemp.ai` is
  **byte-identical** to `Sprites/Characters/Templar Knight/AI/Templar Knight.ai` (same size
  1173275, same MD5 412de5b76d, same XMP DocumentID). Both were created 2017-10-20 at UTC+07:00
  in Illustrator CS5.1. The Swordman PSD was created 2017-10-31 at UTC+09:00 in Photoshop CS5. The
  2019 project postdates both, and the folder layouts match commercial asset packs.
- **The repo is PUBLIC**: github.com/Marco-Puig/BattleBomb. If the packs are third-party, their
  source files are publicly downloadable from it. The PROVENANCE §9 git policy would also make
  Michael's hand masters and all AI drafts public.
- **Michael's decision (after seeing the evidence): the packs are their own work, keep as is;
  the public repo is fine for art.** Recorded that way, with the 2017 dates noted in the manifest.
- World props: third-party, licence unknown, **referenced by nothing**, so delete at M9.
- The memory note `battlebomb-art-library` calls maincharactertemp.ai "Michael's own character
  source". That is wrong (it is a copy of the Templar file); tell the orchestrator, who owns memory.

**HUD survey facts (2026-09-24, Explore agent):**
- The HUD is all IMGUI placeholders. `UI/Combat/PlayerHealthBars.cs`: top-centre, one 240×22 bar per
  player **stacked**, reading `P1 Lv3  87/100` (with `★2` for prestige, `DOWN`), plus 4px XP
  `#F2CC40` and mana `#4D8CFF` strips, a splash-cost tick, `loot {n}` and `potion x{n} (cd)`.
  No wallet on the HUD.
- `ReviveHud.cs`: `P1 DOWN — Light on the beat`, a 90×10 progress bar and a pulsing square
  heartbeat; `WIPED OUT` banner.
- `LootHud.cs`: floats over the drop; name in its quality colour, one core-stats line joined with
  ` · `, affix lines, `Upgrades 0/n`, `Requires level n`, `Light to grab`. **No compare-vs-worn,
  no rank name, no price.** Sack full: a red ✕ `#EB3D38` over the player, with `used/cap`.
- `DamageNumbers.cs`: normal `#FFED59`, crit `#FF7326` ×1.4 (**same orange as Fire and
  Legendary**), DoT `#FF9E4D` ×0.7. Size 30, not wired to settings.
- `FrontendFlow.cs`: title (`Continue`/`Start`); character select for 2 slots with only a name
  (the roster is one character, `Default`); chapter select (`Fixture Chapter`, 2 stages, tier
  row Normal/Hard/Nightmare). `ResultsScreen.cs`: `CHAPTER COMPLETE`, per player
  `grabbed n  level n`. Pause **is** Settings (`SettingsMenu.cs`): auto-equip, auto-sell,
  debug rows, return to chapter select. **No volume, damage-number or controls settings.**
- **UI Pass 01 palette (the chest only):** Bed `#1c1424`, Bone `#f6efe2`, Brass `#c9ab6a`,
  BrassDim `#7d6636`, OnBrass `#231a2b`, Board `#2e2239`, BoardDeep `#1e1628`, Well `#120d18`,
  Gold `#edc65a`, Up `#63c96e`, Down `#e0574f`, Muted = Bone 62%, Faint = Bone 40%. Fonts:
  Passion One = display, Archivo = UI, Space Mono = small caps and labels. Legendary cell =
  octagon, Mythical = hexagon. The older graybox palette is in `UiBuild.cs`.

**Facts gathered (so they survive a reset):**
- Michael's own character source `Art/AI/maincharactertemp.ai` is an Illustrator file (PDF-based,
  layered) — he draws in vector. The Templar Knight source is `.ai` + 10 `.eps` parts + a Spriter
  `Animations.scml` under `Sprites/Characters/Templar Knight/PNG/Vector Parts/`.
- Templar Knight rig parts (`Art/Templar Knight/Graphics/`): Head 480², Body 320², four limbs and
  two hands 128² each, Sword 400×128, SlashFX 496². Ten parts: Head, Body, L/R Arm, L/R Hand,
  L/R Leg, Sword, SlashFX. Package: `com.unity.2d.animation` 15.1.0.
- Item icons are joined by **definition id**: `ItemDefinition.Icon` (Sprite, presentation-only)
  → `ItemIconLibrary.For(id)`, reached via `SimulationDriver.ItemIcons`; a missing icon is normal
  and draws a placeholder plate. 13 item definitions in `Data/Items/` (ids 1–13); only 3 have
  icons (1 Leather Helmet, 9 Health, 12 Mana). 12 weapon PNGs in `Art/UI/Items/Weapons/` are
  unassigned. Existing icons are 375–670 px square RGBA.
- Enums: ItemSlot Helmet0 Chest1 Boots2 Weapon3 Pet4 Equipment5 Consumable6; WeaponClass
  Sword1 Bow2; PetClass Attacker1 StatBoost2 Unique3.

## Next steps

1. **When the tavern dressing results arrive (GPT steps 44–48):** `python ArtSource/make_gpt_prompts.py
   --sort` files them, then, from the repo root:
   - **Before cutting:** back up each raw in the scratchpad, then run
     `python ArtSource/_tools/imgprep.py snap-alpha` on the RGBA sheets (dressing, entrance,
     patron-1, patron-2; the lip is opaque).
   - **44, the lip:** `python ArtSource/environments/castle-tavern/prepare.py floor-lip`.
     - Look at a three-copy preview of the join; it should differ by under ~6.
     - Check its bottom is flat (the prep says if not).
     - Give the Builder W, H, the colour and the layout line it prints.
   - **45, the dressing:** `python ArtSource/cut_sheets.py tavern/dressing`, then
     `python ArtSource/environments/castle-tavern/prepare.py lantern`.
     - Review the rug: it must be top-down, not foreshortened, and calm. Measure its brightness
       against the floor's (bible §4, 55–85%).
     - Check the lantern's chain runs straight up, so the repeat works.
   - **46, the entrance arch:** `python ArtSource/cut_sheets.py tavern/entrance`, then
     `python ArtSource/environments/castle-tavern/prepare.py entrance`.
     - Look at the cut: the stones must sit on the wall extension's purple, with no outline.
     - The prep fills or flattens the opening to #2E2242; check it found the opening (it warns
       if the opening looks small), and give the Builder the `_width` it prints.
   - **47–48, the patrons** (only if Michael keeps them):
     `python ArtSource/rig/hero-template/cut_parts.py castle-patron-1`, and the same for `-2`.
     - Check each `assembled-preview.png`, 0% clipped.
     - Check the cheer head is the same size and shape as the neutral one.
     - Then set the manifest rows to `ai-draft` with their `ai_path`.
   - **Records:** the manifest's kit row (add each piece that came in: up to 21, the 13, the lip,
     six dressing pieces and the arch); a pipeline-log row; this file.
   - **DONE:** with the paths, the Builder numbers and the gates (32 tests).
2. **On the orchestrator's CONTINUE: the barkeep's sheet A edit.** Steps 34–43 are
   all cut (Current state). Run everything from the repo root:
   1. **File it.** The edit is saved by hand, over `npcs/castle-barkeep/AI/_raw/barkeep-a.png` (or
      the orchestrator saves it there). Back up the old one in the scratchpad first. If it arrives
      as `.webp` or `.jpg`, convert it to a `.png` of the same name with PIL. Then run
      `python ArtSource/_tools/imgprep.py snap-alpha
      ArtSource/npcs/castle-barkeep/AI/_raw/barkeep-a.png` (Traps).
      - The edit line Michael has, for sheet A's own chat: "Keep everything exactly the same, same
        parts, sizes and places; change only two things: give the head open eyes with the same warm
        closed-mouth smile, and remove the cream sleeve drawn on the left side of the torso, so the
        torso has no arm on it."
   2. **Review** it against the prompt (brief, sheet A): open eyes, a closed-mouth smile, a torso
      with no arm or sleeve on it, and every other part unchanged. If it fails, an edit line for
      the same chat goes back to Michael; don't cut it.
   3. **Cut:** `python ArtSource/rig/hero-template/cut_parts.py castle-barkeep`. It recuts all 19
      parts; only the sheet A ones should change (compare MD5s before and after for sheets B and C).
   4. **Check:**
      - `npcs/castle-barkeep/AI/_raw/assembled-preview.png`, with 0% clipped.
      - Measure the new neutral head against the blink head: the IoU of their outlines and any
        tilt (`Image.rotate` over ±16°). The old pair measured 0.969 at 0°. If they no longer
        match, redo sheet B's blink in its own chat: "Keep everything; make only the blink head
        match the new neutral head exactly, with the eyes closed."
      - Put the back arm in front of the torso (the idle) and check no second sleeve shows.
   5. **Report for the Builder (via the orchestrator):** which files changed. Names, canvases and
      pivots stay the same (HERO_TEMPLATE §4), so it is a straight file swap.
   6. **Records:** npc/castle-barkeep's manifest notes (the two faults fixed, the date); a
      pipeline-log row (time taken, ChatGPT tries, what went wrong); this file.
   7. **Gates:** `python -m pytest ArtSource/_tools -p no:cacheprovider`, run from the scratchpad
      (32 green); delete any `__pycache__`; `git status` shows only lane paths (not
      `docs/art/pilot/`, which is never committed).
   8. **DONE** with the exact paths, a commit subject and body, and the gates. Include this file.
   - **Copying into Unity writes under `Assets/`, which is not this lane's.** Hand the paths to the
     orchestrator; the Builder copies them in.
3. Music, pets and the World bible, as in Waiting on. For pets, bring Michael a few concrete
   options, each with a style reference, then a new pet brief; the terrier gets `__ai_v2`.

## Answers and decisions

- 2026-12-11 (Art lane, the cleanup):
  - **No stand-in is deleted** (PROVENANCE §4). Changing the rule would free 288 KB and today
    only 2 files would qualify (the melee strip and mask), so the Art lane recommends keeping it.
  - **Untracked `_raw/` files are never deleted in a cleanup.** Git can't bring them back.
- 2026-12-11 (Art lane, the tavern dressing; the reasons are in the briefs):
  - **The rug is drawn from straight above, not at the camera's angle** (the orchestrator's
    wording). It lies flat on the floor like the floor texture, so the 3D view foreshortens it;
    drawn foreshortened, it would be squashed twice.
  - **The lip's bottom is one flat colour, carried on by the Builder,** because the camera sees
    up to 8.1 u under the floor; its scale comes from its beam (frame C's 0.45 u).
  - **The lantern hangs from the painted ceiling beam** (7.57 u), and the prep stacks chain links
    to reach it; no drawn chain is that long.
  - **The dressing goes past the left door frame,** because the back row from hearth to bar is
    full and that plain wall is what the camera sees most.
  - **The patrons are outlined,** like every character in frame C's style, and **numbered, not
    described** (`castle-patron-1`, `-2`), so nothing reads as a name (D56). They are 7 drawings
    each on one sheet each: two people on one sheet would halve the size and risk mixed-up parts.
  - **The lip and dressing are pieces of the room kit** (slot environment/castle-tavern, one
    folder, one `layout.json`), so its row's notes changed rather than new slots being added.
- 2026-12-10 (Art lane, the wall extension and the sword):
  - **The cut was fixed rather than the drawing edited.** The wedge under the beam came from
    `loop_cut`, not from ChatGPT, so `loop_cut` now judges overlaps by their worst stretch near
    the line. The wall extension is the only thing it cuts, so nothing committed changes.
  - **The stub under the beam stays:** the back wall has the same one in its middle.
  - **The sword passes as drawn.** It is chunkier than the stand-in, as the prompt asked
    ("short, broad and chunky"), and its 106 px grip is close to the knife's 93.
- 2026-12-10 (Art lane, the morning batch cut):
  - **All eight sheets were cut, the barkeep included.** His two faults (closed eyes on the
    neutral head, a sleeve on the torso) don't stop him working standing still, so the Builder gets
    a full barkeep now. One sheet A edit fixes both, and only the sheet A parts change when it is
    recut.
  - **The torso's sleeve matters because of the idle:** while he polishes, the back arm draws in
    front of the torso (brief), and then the drawn-on sleeve shows as a second arm. Standing still
    it just reads as his far shoulder.
  - **The chest gets a fifth piece, `lock`,** rather than a re-prompt: the drawing is right, only
    the layering hid half the plate. It sits in front of both lids; with the lid open the box shows
    the plate itself.
  - **Only the dummy uses the gap split.** The other sheets keep the equal split, so their
    committed cuts can't change.
  - **The blink head stays.** It looked tilted in review; measured, it is not.
- 2026-12-04 (Art lane, the held sword; details in `ArtSource/weapons/brief.md`):
  - **Slot `weapon/sword`:** no sword item exists yet. It takes the item's id once one is defined.
  - **512 × 1152, pivot (0.500, 0.200), 0.60 H.** The pivot leaves room for a grip anywhere from
    5% to 25% of the length. At 0.60 H the sword is held up or angled at rest.
  - **The grip is found below the guard,** as the longest stretch of even width, so a pommel is
    optional. Tried on the Templar sword, the pivot landed mid-grip.
  - **The blade keeps frame C's two tones,** named in the prompt as the one exception to the
    style block's symmetrical shading.
  - **The Builder's stand-in name breaks PROVENANCE.** `templar-sword__standin_v0` sits in an
    `AI/` folder, yet it is hand-made, and `__standin` fails the §8 pattern. The compliant name
    is `weapons/sword/Hand/sword__hand_v0.png`. The orchestrator agreed, and the Art lane made it
    on the sword's own canvas and pivot. A sword item is on Michael's queue as a low-priority
    design question; `weapon/sword` stays the slot until he answers.
- 2026-12-03 (Art lane, the wall extension and the candle; details in castle-tavern brief §9 and
  the effects brief's step 39):
  - **A repeating stone wall is joined with a cut, not `seamless()`.** A crossfade over crisp stone
    left half-see-through doubled stones when tried on the back wall. `imgprep.loop_cut` switches
    between the two ends along the line where they match best, which on stone is the mortar.
    - The join it makes is two columns that were already neighbours.
    - What it prints is how much the ends differed along the cut: about 1.5 on a good image, about
      28 on deliberately mismatched ends.
  - **One wall stretch, not a second with a sconce.** In the 10 u room the camera can't see past
    the first copy (that needs distance ~17). If the wall later lines a long corridor, a separate
    sconce piece placed over it breaks the repeat more cheaply.
  - **The candle flame prompt now asks for the script-made shape and attaches it.** Every drawn
    flame turned into a red speck at the candle's ~20 px. The stand-in's generator is in the
    Builder's scratchpad, not the repo.
- 2026-12-03 (Art lane, the cut tools; the details are in each brief's cut notes):
  - **The cloth hand is matched to the open hand by its wrist width, not its area.** On the
    knight's hands, wrist width varied up to 7% between poses and area up to 16%. A cloth would
    inflate the area and shrink the hand.
  - **The mug is cut 200 px tall, about fist size.** Its pivot is the middle of the handle's bar,
    level with the centre of the hole.
  - **The towel and skirt hang from their top centre**, scaled to the template's 420 and 130 px.
  - **Barkeep sheet C now asks for the cloth bunched inside the fist.** In a test, a big cloth was
    cut off by the hands' shared 320 × 320 canvas.
  - **Sort orders:** the chest's open lid goes behind the box and its closed lid in front; the
    dummy's body goes behind the stand.
  - **`make_guides.py` finds its font from its own location**, so the cutters run from any folder.
- 2026-12-03 (Art lane, the morning batch; the reasons are in each brief):
  - **The chest = a box plus a lid drawn closed and open, on one hinge.** A closed/open pair can
    only swap. A rotated lid swings sideways when the chest faces the camera.
  - **The dummy = a stand plus a body that wobbles on its post, plus straw bits; no struck pose.**
    A pose swap pops on every hit.
  - **The barkeep's heads = neutral, blink, greet and cheer.** He never fights.
  - **The barkeep's hands = the knight's set plus `hand-back-cloth`.**
  - **The mug is a held prop** (HERO_TEMPLATE §10).
  - **The towel is `back-piece` and the apron skirt `waist-piece`.**
  - **He needs a ~0.5 u step behind the 1.1 u bar** (flagged to the Builder through the
    orchestrator).
  - **Coins get their own slot, `effect/coins`**, for every shop's sale.
  - **The ice spike cluster is also drawn whole.**
  - **The trail is drawn on black.**
  - **Stand-ins are named `_v0` and `__proc`** (PROVENANCE §4).
- 2026-12-03 (Michael, through the orchestrator):
  - "anything you decide needs a gpt rendered asset just add it to the gpt prompt list. I'm fine
    with adding more now while we polish the tavern and minimizing/optimizing when we are ready to
    move onto the rest of the world and levels".
  - "Castle crashers style gameplay with dungeon defenders loot and art that is a mix of both."
- 2026-12-03 (Michael, recorded by the orchestrator in DECISIONS):
  - **D55 amended: full force on AI.** AI art and music ship, disclosed on Steam, and redraws
    wait until an Early Access build.
  - **D16 amended: cel-shaded with black outlines, and every effect has weight** (EFFECTS
    "Weight comes first"). Also in D16, **outlines mark what a player can touch**: the world is
    unoutlined and painted crisp, with no haze.
  - **D46 amended: Ice's cast is a spike wave** along the ground, mechanically the bolt.
  - **Tip-traced weapon trails replace the drawn arcs.**
  - **Frame C approved** ("the correct direction, obviously not final").

- 2026-09-24 (Art lane, HERO_TEMPLATE.md): **rigid cut-out parts, bends by label swap**, 21
  drawings per hero (head x4, torso, arm x2x2, hand x2x3, leg x2x2, foot x2) plus optional
  back-piece and waist-piece; weapon is an item, not in the skin. Fixed canvas and pivot per part
  (section 4). Head 0.39 H, root at hips 0.30 H. First skin = the SF1 knight (a stand-in, not a hero).
  Filenames `<asset>-<part>-<label>__ai_vN.png`.
- 2026-09-24 (Michael): **round 2 accepted**: he likes the storybook backgrounds more than v1.
  **The terrier stays at v1**: "the dog never came out better than the v1. lets leave it for now
  but I will want to change the pet art direction". So the "simple, chunky pets" line below is
  provisional until he sets the new direction.
- 2026-09-24 (Michael): **environments = "Rayman storybook"**: painted and glowing, but with
  simplified storybook shapes and rich, bright colour, never semi-realistic or hazy (round-1
  review). **Pets = simple, like Castle Crashers / Dungeon Defenders pets**: few chunky shapes,
  flat colour, no fur texture.
- 2026-09-24 (Michael): **hero proportions = the Templar Knight's** ("castle-crashers sized
  proportions from templar knight... didn't want to change that"). **Supersedes** the earlier
  "head 1/3–2/5" answer, which came from a misworded question (I had described 1/3 as "like
  your Templar rig"; the Templar's head is actually about 0.66 H). Measured on the Templar idle
  frame: chin 0.35 H, body to 0.08 H, stub legs. The hero template is now v1: rigid parts as in
  the Templar rig, **no elbows, knees or separate feet**, legs include the boot; 15 drawings
  (head x4, torso, arm x2, hand x2x3, leg x2) plus optional back and waist pieces. Root 0.11 H,
  neck 0.34 H. Bow resized to 0.40 H, arrow to 0.25 H.
- 2026-09-24 (Michael): **approved the HUD and menus canvas direction**: "you chose the right
  directions... I really like the general style... we may change some colors slightly" once
  everything is in place. Exported to `design/hud-menus/` for the Builder.
- 2026-09-24 (Michael): **temporary music via "GPT"**, and a single GPT prompt file to feed.
  Finding (web, 2026-09-24): **ChatGPT cannot generate audio**; OpenAI's music tool is
  reported but unreleased. So the music prompts are tool-neutral (description + tags +
  settings). Temporary options told to Michael: AIVA free (non-commercial, with credit, a few
  downloads a month) or Suno Pro; ChatGPT if its music feature arrives.
- 2026-09-24 (Michael): **HUD taste calls.** Player panels **along the top** (P1 top-left, P2
  next to them; the ground and its shadows fill the lower half). The **loot card gets ▲▼ vs worn
  plus the rank name.** Panel contents are the **Castle Crashers set**: portrait (an element
  emblem until hero art exists), level, health, mana with the splash-cost tick, a thin XP strip,
  and the quick-use slot with a cooldown dial; the `loot n` counter is dropped. Also in the
  plan: crit numbers become white-hot (the current `#FF7326` clashes with Fire and Legendary);
  a real pause menu separate from settings; settings gains volume and damage-number options.
- 2026-09-24 (Michael): **HUD and menu mockups go on a Claude Design canvas** (the Artifact tool's
  "Design" type, `type_url` https://claude.ai/artifact/QKN21svewxgyPb6SYRqWnd; no design system is
  attached, so carry over UI Pass 01's fonts, colours and frames from the game). Every screen is an
  artboard; Michael and the collaborator comment there. Once approved, save the HTML into
  `design/` for the Builder. Note: DesignSync is only for the user-started `/design-sync` skill;
  don't use it.
- 2026-09-24 (Orchestrator): **fixture environment kit approved, minimal**: ground strip, backdrop,
  foreground framing, labelled fixture-only with no region identity. **Then the HUD and menu
  mockups**; the Art lane may now write **new files under `design/`** (PROTOCOL). Ask Michael the
  format first. Browser-pane previews pause during QUIET.
- 2026-09-24 (Art lane, AUDIO.md, web-checked): **Udio has no downloads** (UMG deal);
  **ElevenLabs Music self-serve excludes commercial games**; **Suno paid = licence, not ownership**;
  **AIVA Pro = ownership + MIDI**. SFX shortlist: Sonniss GDC (free, no credit, no AI training),
  Kenney (CC0), ZapSplat (credit unless Premium), Freesound (per-file; no NC), BOOM (paid,
  single user). **Only CC0 is safe in the public repo.**
- 2026-09-24 (Art lane, EFFECTS.md): **effects are sprite kits animated by Unity particles**, not
  AI flipbooks; 7 kits = 7 slots (fire, ice, earth, air, melee, loot, feedback). Loot glow is
  greyscale, tinted by QualityColors. No dark ground marks from effects (bible section 4). Weapons:
  drawn pointing up, pivot = grip centre (HERO_TEMPLATE section 9).
- 2026-09-24 (Orchestrator): **git trap**: `.gitignore`'s `Icon?` rule was hiding
  `ArtSource/icons/` (fixed in 05919b0). If a new folder doesn't show in
  `git status --untracked-files=all`, run `git check-ignore -v <path>` and tell the orchestrator.
- 2026-09-24 (Orchestrator): the bible review is item 5 in Michael's queue; don't press. The Fire
  colour change and unlit-painted-cel recommendation are parked on the M9 backlog until he decides.
- 2026-09-24 (Michael): **art direction = Castle Crashers + Rayman Legends; clean vector
  outlines; big-head heroes** (proportions later corrected to the Templar's; see above). Bible line: "Castle Crashers-style
  characters living in a Rayman Legends world". Differentiation is carried by the lit, lush 3D world,
  elemental climate, cel tone and rim light, and character design (bible §2).
- 2026-09-24 (Art lane, measured): Templar ink `#1A1917`, silhouette line about 1/36 of the character's height.
  Element colours clash with quality colours; rule = separate by form (loot owns ring-and-beam);
  proposal: Fire `#FF7326` → `#FF4A1C` (Michael to confirm; Builder data change at M9).
- 2026-09-24 (Michael): **ArtSource layout is side by side** — one folder per asset holding
  `brief.md`, `AI/` (with `_raw/`), and `Hand/`. Not two mirrored trees.
- 2026-09-24 (Art lane, in PROVENANCE.md): a **slot is the unit swapped whole** — a whole
  character skin, not one body part (refines D55's "Fire hero — torso" example; flagged to the
  orchestrator). **Traced/edited AI stays AI**; Hand = drawn fresh over a locked reference layer.
  Correction to what Michael was told in the tool question: Image Trace does NOT make a draft Hand.
- 2026-09-24 (Michael): **the AI image tool is ChatGPT images.** Prompts are written for it: long,
  exact, layout-precise; transparent backgrounds; follow-up edits against a reference image for
  consistency. Drafts are raster; Michael redraws over them in Illustrator (never traces).
- 2026-09-24 (Orchestrator): **reach the orchestrator at the `from=` address of its last message**,
  not by name — Michael renames sessions (PROTOCOL rule 6, 853ad08). Last known:
  `uds:\\.\pipe\LOCAL\cc-msg-e4fdbd589a82ce7d4a7fdf41546e0095` (session "Battlebomb"; the address
  changes when that session restarts, so run ListAgents if a send fails). Hero, region, enemy and boss
  prompts stay parked until the World bible lands; the orchestrator will say when.
- 2026-09-24 (Michael): AI drafts first for all art, organised so he can tell AI from his own work
  and redraw each (D55). Audio: AI-drafted music plus licensed sound-effect libraries.

## Log

- 2026-12-03 — CONTINUE (tavern polish): morning batch GPT steps 34–41 written (chest, dummy, barkeep A–C, tavern effects + coins, sword trail, ice spikes); EFFECTS, bible, HERO_TEMPLATE, PROVENANCE, manifest (49 rows) updated; DONE sent.
- 2026-12-03 — Morning batch COMMITTED 861f49e. Cut tools readied: cut_parts skins (barkeep), cut_sheets tavern/coins/ice-spikes jobs plus chest and dummy placement, the trail prep, 9 tests in `_tools/test_cutters.py` (14 with imgprep's, all green). The knight and all 72 existing cuts are byte-identical. Barkeep sheet C's cloth wording tightened (GPT step 38). Separate DONE sent; COMMITTED fbf097e.
- 2026-12-03 — PREPARE TO COMPACT: resume steps written into Next steps 1 (uncommitted; the orchestrator commits them with the next DONE). Idle until CONTINUE.
- 2026-12-03 — CONTINUE (Builder's N2): wall extension briefed as GPT step 42 (music now 43–49), its prep and `imgprep.loop_cut` with 3 tests (17 green); step 39's candle flame revised and its stand-in copied into ArtSource; manifest, pipeline log and resume steps updated; DONE sent.
- 2026-12-03 — COMMITTED ac485d5 (wall extension, candle flame). READY TO COMPACT acknowledged; idle until CONTINUE once steps 34–42 are saved.
- 2026-12-04 — CONTINUE (held sword): GPT step 43 (music now 44–50), its cut (`weapons/sword`, `hilt` grip rule) with 2 tests (19 green), a frame C sword close-up, HERO_TEMPLATE §9 row, PROVENANCE §4 stand-in note, manifest row; DONE sent.
- 2026-12-04 — COMMITTED 4d11d7b (held sword). Sword stand-in `weapons/sword/Hand/sword__hand_v0.png` made from the Templar sword through the sword cut (`--sword-standin`), with a regression test (20 green); manifest hand_path, PROVENANCE §4, brief and log updated; DONE sent.
- 2026-12-04 — COMMITTED 2134fe1 (sword stand-in). The effect/tavern R1 gap is to be fixed with the morning batch (`ai_path` covers the `__proc` stand-ins); added to Next steps 1.6. READY TO COMPACT stands; idle until CONTINUE.
- 2026-12-10 — CONTINUE (morning batch 34–41 delivered): 8 sheets sorted, alpha-snapped (new `imgprep.py snap-alpha`), reviewed and cut into 43 `__ai_v1` pieces; chest `lock` piece and dummy gap split added (22 green); manifest (7 rows, effect/tavern R1 covered), pipeline log, chest brief; barkeep sheet A edit recommended. DONE sent; 42 and 43 still to come.
- 2026-12-10 — COMMITTED 5441b1a (morning batch cut). The sheet A edit goes to Michael word for word; the Builder report waits in builder.md. READY TO COMPACT acknowledged; idle until CONTINUE (step 42, 43 or the sheet A edit).
- 2026-12-10 — CONTINUE (steps 42, 43): wall extension prepared (W 9.01 u, x ±11.00/±20.01) after fixing loop_cut's overlap choice (a wedge of bracing under the beam; new test, 24 green); sword cut (grip 106 px, same canvas and pivot as the stand-in); manifest, both briefs, pipeline log. DONE sent; next is the barkeep sheet A edit.
- 2026-12-10 — COMMITTED d4be285 (wall extension, held sword). Builder numbers in builder.md's inbox. READY TO COMPACT acknowledged; idle until the barkeep sheet A edit arrives.
- 2026-12-11 — Overnight CONTINUE, JOB 1: GPT phase "Tavern dressing", steps 44–47 (floor lip, dressing sheet of six, two patron sheets as Michael's DECISION; music now 48–54), with the lip and lantern prep, the dressing cut job, the seated guide and patron skins, 6 tests (30 green); HERO_TEMPLATE §10, manifest (52 rows), pipeline log. DONE sent; JOB 2 (cleanup) next.
- 2026-12-11 — COMMITTED b7a9ac6 (tavern dressing). JOB 2, the cleanup: nothing deleted (PROVENANCE §4; all 8 stand-ins stay, 7 with a second reason); the fixture prep imports imgprep’s seamless()/brightness() (six drafts byte-identical); the tavern brief’s duplicate style block A is a pointer; PROVENANCE §4, manifest effect/melee note, pipeline log. DONE sent. PREPARE TO COMPACT: lane file current; READY TO COMPACT sent. Idle until the dressing results (Next steps 1) or the sheet A edit (Next steps 2).
- 2026-12-11 — COMMITTED 88edc77 (cleanup). The orchestrator agrees: PROVENANCE §4 stays as it is, no amendment. Compacting; idle until the dressing results or the sheet A edit.
- 2026-12-11 — Records after the Builder’s C1 (e03a184): manifest rows pack/world-props and reference/main-character-temp removed, slot ids retired (50 rows, no unclassified row left); low-swordman and effect/tavern notes made current; PROVENANCE §10 marks the three deletions done; effects brief: the tavern stand-ins left Unity (T1/C1), the trail stand-ins never reached it (N6 uses __ai_v1). DONE sent.
- 2026-12-11 — COMMITTED 4c81681 (records after C1). PREPARE TO COMPACT: lane file current; READY TO COMPACT sent. Next: Michael’s steps 44–47 (Next steps 1) and the barkeep sheet A edit (Next steps 2) when they arrive.
- 2026-12-11 — Entrance arch (orchestrator, after T2): GPT step 46 on its own portrait sheet (patrons 47–48, music 49–55); cut job tavern/entrance; prepare.py entrance makes the opening one solid #2E2242; 2 tests (32 green); brief §12 with the Builder's card; manifest kit and patron notes; pipeline log. DONE sent.
- 2026-12-11 — COMMITTED 55b2c42 (entrance arch). PREPARE TO COMPACT: lane file current; READY TO COMPACT sent. Next: Michael’s steps 44–48 (Next steps 1) and the barkeep sheet A edit (Next steps 2) when they arrive.
- 2026-09-25 — PREPARE TO COMPACT: lane file brought up to date (GPT progress, tools, traps, address); READY TO COMPACT sent.
- 2026-09-24 — COMMITTED 2813733 (fixture v2, terrier parked); D16 marks pets provisional (2832ea3). Idle.
- 2026-09-24 — Round 2 in: storybook fixture v2 prepared (clean repeat joins); terrier redo parked, pet direction to be redone; DONE sent.
- 2026-09-24 — Round 1 art finished; icons and weapons cut; review → storybook environments + simple pets; round 2 prompts queued; DONE sent.
- 2026-09-24 — GPT steps 9–20 processed (step 11 missing): single inbox, sort, fixture prepare, 49 effect pieces; DONE sent.
- 2026-09-24 — Reviewed GPT steps 1–8; the prompt file tracks progress; knight cut into 15 parts + preview; fixture backdrops made building-free; DONE sent.
- 2026-09-24 — Proportions switched to the Templar's (Michael); hero template v1 (15 parts); bible, SF1, parts sheets, guides, and queue rebuilt; DONE sent.
- 2026-09-24 — GPT_PROMPTS run order aligned to ROADMAP section 5.2 (env before effects; weapons before icons); DONE sent.
- 2026-09-24 — COMMITTED: HUD export, GPT_PROMPTS, music brief. The orchestrator restarted, so its address changed.
- 2026-09-24 — Canvas approved and exported to design/hud-menus/; GPT_PROMPTS.md (31 prompts) + generator; temporary music brief; DONE sent.
- 2026-09-24 — HUD and menus canvas v1 published (11 artboards); waiting on Michael's review.
- 2026-09-24 — Michael chose a Claude Design canvas for the HUD and menus; requirements survey started.
- 2026-09-24 — COMMITTED 80b5030 (fixture kit).
- 2026-09-24 — Fixture environment kit brief (6 pieces, measured ground acceptance); DONE sent.
- 2026-09-24 — COMMITTED b144d79 (audio v0).
- 2026-09-24 — Audio v0 (sound list, SFX shortlist, music tool research); DONE + public-repo QUESTION sent.
- 2026-09-24 — COMMITTED 8f16b69 (effects, weapons).
- 2026-09-24 — Effects spec + 7 kit prompts + weapons brief + manifest (34 rows); DONE sent.
- 2026-09-24 — COMMITTED 3ce0274 (item icons).
- 2026-09-24 — Item icon brief (3 batches, 10 icons) + manifest rows; DONE sent.
- 2026-09-24 — COMMITTED f9b6611 (hero template).
- 2026-09-24 — Hero template spec + parts-sheet prompts + generated guides written; DONE sent.
- 2026-09-24 — COMMITTED 75fcc3b (art bible v0, style-frame brief).
- 2026-09-24 — Art bible v0 + six style-frame prompts written; DONE sent.
- 2026-09-24 — COMMITTED 4435833 (classification). Orchestrator corrected memory; M9 backlog 85d567d.
- 2026-09-24 — Existing art classified with Michael; maincharactertemp.ai found to be a copy of the Templar .ai; DONE sent.
- 2026-09-24 — COMMITTED dc58c91 (provenance spec, manifest, README). Orchestrator added the `_raw/` ignore and amended D55 (0a1406d).
- 2026-09-24 — Provenance spec v0 + seeded manifest written; DONE sent.
- 2026-09-24 — ONLINE; required reading done; facts on rig, icons, and source art recorded.
- 2026-09-24 — Lane seeded by the orchestrator.
