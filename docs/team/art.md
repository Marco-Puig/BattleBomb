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

**Idle.** Every drawing the five looks need is cut (EFFECTS "Evolutions"), and the Builder has the list.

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
- **Tests:** `python -m pytest <repo>/ArtSource/_tools -p no:cacheprovider`, run from the scratchpad (35
  green). Delete any `__pycache__`.
- **ChatGPT's sheets keep lossy alpha:** run `python ArtSource/_tools/imgprep.py snap-alpha <png>` on
  every RGBA sheet before cutting (from Python, `snap_alpha(a, clear=40)` also takes off a
  faint haze). It rewrites the file, so back up the raw in the scratchpad first.
- **Judge a tilt, a fit or a colour by measuring, not by eye.**
- **MANIFEST.csv:** a note with a comma needs quotes; check with `csv.reader` (12 columns, 51 rows).
- **A new folder missing from `git status`:** run `git check-ignore -v`.

## Next steps

1. **Pets, when Michael is ready:** bring a few concrete options, each with a style reference, then a new
   pet brief. The terrier gets `__ai_v2`.
