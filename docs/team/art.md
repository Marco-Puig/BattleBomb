# Lane: Art

**Mission:** the **art and audio track (D55)**: the art bible, the provenance system, and a brief plus
a ChatGPT prompt for every asset, so Michael can generate drafts now and redraw them by hand over time.

**Owns:** `docs/art/` · `ArtSource/` · new mockups under `design/` · this file. Never `Assets/` (the sim's).

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file ·
`docs/DECISIONS.md` D15, D16, D22, D46, D47, D55, D56, D63 · `docs/world/CHAPTER_1.md` and
`ENEMY_ART_BRIEF.md` · `docs/HANDOFF-M10.md`, "The art, in two rounds" · `docs/art/` · each asset's brief.

---

## RESUME POINT (2026-12-18)

**Idle** until Michael saves a picture (GPT steps 73, 79, 81, 83–92): `--sort`, review, cut, one DONE per batch.

## The rules of this lane

- **Michael generates the images with ChatGPT; you write the prompts:** long, exact about layout,
  transparent background, and an edit against a reference image rather than a re-roll. Never name a
  game or an artist in a prompt.
- **Anything that needs a drawing goes on the prompt list** (Michael). `GPT_PROMPTS.md` is generated:
  change the brief, then rerun `make_gpt_prompts.py`.
- **Every asset has provenance** (D55): its folder (`AI/` or `Hand/`), its filename (`__ai_v1`), and a
  manifest row. The game references slots, never files. Old versions and stand-ins stay (PROVENANCE §4).
- **Draw only what the story has decided** (D56): in `CHAPTER_1.md`, what is marked *Yours*. *Proposed*
  waits for Michael's yes. Invent no lore, name or look; from Chapter 2 on there is no story yet.
- **Slimes are drawn in greys, tinted in the game,** in two layers: a back and a see-through front. Purple is
  only the crown's shot and a slime while it grows; the champion's purple is *Proposed*.
- **Never delete or overwrite a picture Michael saved:** git can't bring it back. Never commit `docs/art/pilot/`.

## Waiting on

- **Michael:** the pictures, then his picks of the alien and the knights. Not to be pressed (BOARD's queue):
  the bible review with Fire's colour, the HUD additions, a pet art direction, the sounds.
- **On hold until the story is finished:** the music (steps 51–57).
- **Reaching the orchestrator:** send to the name `Battlebomb`. If a send fails, run ListAgents.

## Tools and traps (run from the repo root)

- `python -B ArtSource/make_gpt_prompts.py [--sort]` rebuilds the prompt list; `--sort` first files Michael's
  pictures from `ArtSource/_raw/`. A redone one, or one he saved elsewhere in `ArtSource/`, is filed by hand.
- `python ArtSource/cut_sheets.py <job prefix>` cuts grid sheets; `ArtSource/rig/hero-template/cut_parts.py
  <skin>` cuts characters; a kit's own `prepare.py` does the rest.
- **Tests:** `python -m pytest <repo>/ArtSource/_tools -p no:cacheprovider`, run from the scratchpad (35
  green). Delete any `__pycache__`.
- **ChatGPT's sheets keep lossy alpha:** run `python ArtSource/_tools/imgprep.py snap-alpha <png>` on
  every RGBA sheet before cutting (from Python, `snap_alpha(a, clear=40)` also takes off a
  faint haze). It rewrites the file, so back up the raw in the scratchpad first.
- **Judge a tilt, a fit or a colour by measuring, not by eye.**
- **MANIFEST.csv:** a note with a comma needs quotes; check with `csv.reader` (12 columns).
- **A new folder missing from `git status`:** run `git check-ignore -v`.

## Next steps

1. **Round 1's last pictures** (73, 79, 81, 83, 84): review against the bible and the "Judge" line (a weak one
   goes back as an edit), and write Michael's pick in `ArtSource/_style/chapter-1.md`: git ignores the pictures.
2. **Round 2, real art** (85–92), when a sheet arrives: write its cut as its brief describes (`ArtSource/enemies/`,
   `ArtSource/environments/village/`), then manifest rows. Re-cut Balon's Sword from step 84's drawing.
3. **Round 2, the next sheets:** HANDOFF-M10's order, from step 93 (the crown's shot, the alien once picked; measure the pit first).
4. **Pets, when Michael is ready:** a few options, each with a style reference (the terrier as `__ai_v2`).
