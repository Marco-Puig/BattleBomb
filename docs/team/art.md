# Lane: Art

**Mission:** the **art and audio track (D55)**: the art bible, the provenance system, and a brief plus
a ChatGPT prompt for every asset, so Michael can generate drafts now and redraw them by hand over time.

**Owns:** `docs/art/` · `ArtSource/` · new mockups under `design/` · this file.
**No writes under `Assets/`:** Unity imports anything there, which needs the sim.

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file ·
`docs/DECISIONS.md` D15, D16, D46, D47, D55, D56, D63. The lane's own authorities: `ART_BIBLE.md`,
`PROVENANCE.md`, `HERO_TEMPLATE.md`, `EFFECTS.md` and `AUDIO.md` in `docs/art/`, and each asset's brief.

---

## RESUME POINT (2026-12-11)

**Idle until Michael's sheets arrive** (GPT steps 44–50, or the barkeep's sheet A edit). Each has its
recipe in Next steps.
- **D63, spells that evolve:** EFFECTS "Evolutions (D63)" proposes looks II and III for all four
  elements, and the ranks that unlock them. Both wait on Michael's approval.
- **Fire's two sheets** are GPT steps 49 and 50, and `cut_sheets.py` is ready for them.
- **Ice, Earth and Air get no prompts** until Michael has seen Fire's looks in the game.

## The rules of this lane

- **Michael generates the images with ChatGPT; you write the prompts:** long, exact about layout,
  transparent background, and an edit against a reference image rather than a re-roll. Never name a
  game or an artist in a prompt.
- **Anything that needs a drawing goes on the prompt list** (Michael). `GPT_PROMPTS.md` is generated:
  change the brief, then rerun `make_gpt_prompts.py`.
- **Every asset has provenance** (D55): its folder (`AI/` or `Hand/`), its filename (`__ai_v1`), and a
  manifest row. The game references slots, never files. Old versions and stand-ins stay (PROVENANCE §4).
- **No story content until the World lane's bible exists** (D56): no heroes, regions, enemies or
  bosses, and nobody gets a name.
- **Never delete untracked `_raw/` files:** git can't bring them back. Never commit `docs/art/pilot/`.

## Waiting on

- **Michael:** GPT steps 44–48 (the tavern dressing; 47–48, the patrons, only if he wants them), steps
  49–50 (Fire's looks), and the barkeep's sheet A edit. Each has its recipe in Next steps.
- **Michael, not to be pressed** (BOARD's queue): the bible review with Fire's colour, the HUD
  additions, a pet art direction, the sound library, and a real sword item.
- **On hold until the story is finished:** the music (steps 51–57), and every hero, region, enemy and
  boss.
- **Reaching the orchestrator:** send to the name `Battlebomb`. If a send fails, run ListAgents.

## Tools and traps (run from the repo root)

- `python -B ArtSource/make_gpt_prompts.py [--sort]` rebuilds the prompt list; `--sort` first files what
  Michael saved in `ArtSource/_raw/`.
- `python ArtSource/cut_sheets.py <job prefix>` cuts grid sheets; `ArtSource/rig/hero-template/cut_parts.py
  <skin>` cuts characters; a kit's own `prepare.py` does the rest.
- **Tests:** `python -m pytest <repo>/ArtSource/_tools -p no:cacheprovider`, run from the scratchpad (32
  green). Delete any `__pycache__`.
- **ChatGPT's sheets keep lossy alpha:** run `python ArtSource/_tools/imgprep.py snap-alpha <png>` on
  every RGBA sheet before cutting. It rewrites the file, so back up the raw in the scratchpad first.
- **Judge a tilt, a fit or a colour by measuring, not by eye.**
- **MANIFEST.csv:** a note with a comma needs quotes; check with `csv.reader` (12 columns, 52 rows).
- **A new folder missing from `git status`:** run `git check-ignore -v`.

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
2. **On the orchestrator's CONTINUE: the barkeep's sheet A edit.** Run everything from the
   repo root:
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
3. **When Fire's looks arrive (GPT steps 49–50):** sort and snap the alpha as in step 1, then:
   - `python ArtSource/cut_sheets.py effects/fire-2`, then `effects/fire-3`. Plain `effects/fire` recuts all three kits.
   - **Measure each tongue:** pale core 30–40%, deep red 20% or more (effects brief), then look at it
     at gameplay size on the tavern's orange floor.
   - **Records:** the two manifest rows to `ai-draft` with their `ai_path`. **For the Builder:** the
     pieces and their canvases.
4. **Pets, when Michael is ready:** bring a few concrete options, each with a style reference, then a new
   pet brief. The terrier gets `__ai_v2`.
