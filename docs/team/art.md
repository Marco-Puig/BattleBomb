# Lane: Art

**Mission:** the **art and audio track (D55)**: the art bible, the provenance system, and a brief plus
a ChatGPT prompt for every asset, so Michael can generate drafts now and redraw them by hand over time.

**Owns:** `docs/art/` · `ArtSource/` · new mockups under `design/` · this file.
**No writes under `Assets/`:** Unity imports anything there, which needs the sim.

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file ·
`docs/DECISIONS.md` D15, D16, D46, D47, D55, D56, D63. The lane's own authorities: `ART_BIBLE.md`,
`PROVENANCE.md`, `HERO_TEMPLATE.md`, `EFFECTS.md` and `AUDIO.md` in `docs/art/`, and each asset's brief.

---

## RESUME POINT (2026-12-12)

**Idle.** Next is whichever comes first:
- **Michael's yes on Fire's looks II and III** (in the game since eba43f5): write Ice, Earth and Air's prompts
  from EFFECTS "Evolutions". No prompts before that yes. Follow the effects brief's two Fire sections: attach
  the look before it, and judge at gameplay size.
  - **Give the Builder each crown's height as well as its width.** An effect layer's height is in world units
    and doesn't follow its size (`CastFxBuilder`), so Fire's crown first came out squashed.
- **Michael's barkeep sheet A edit** (Next steps 1).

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

- **Michael:** a word on Fire's looks, and the barkeep's sheet A edit.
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
- **MANIFEST.csv:** a note with a comma needs quotes; check with `csv.reader` (12 columns, 50 rows).
- **A new folder missing from `git status`:** run `git check-ignore -v`.

## Next steps

1. **When it arrives: the barkeep's sheet A edit.** Run everything from the
   repo root:
   1. **File it by hand:** it arrives as `ArtSource/_raw/barkeep-a.png`, and `--sort` skips a sheet that is
      already filed. Back up `npcs/castle-barkeep/AI/_raw/barkeep-a.png` in the scratchpad, then replace it. If it arrives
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
2. **Pets, when Michael is ready:** bring a few concrete options, each with a style reference, then a new
   pet brief. The terrier gets `__ai_v2`.
