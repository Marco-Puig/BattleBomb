# Lane: Art

**Mission:** the **art and audio track (D55)**: the art bible, provenance, asset briefs, and generated
drafts that Michael can redraw by hand over time. OpenCode runs the Art lane.

**Owns:** `docs/art/` · `ArtSource/` · new mockups under `design/` · this file. Never `Assets/` (the sim's).

**Read first (in order):** `CLAUDE.md` · `docs/team/PROTOCOL.md` · `docs/team/BOARD.md` · this file ·
`docs/DECISIONS.md` D15, D16, D22, D46, D47, D55, D56, D63 · `docs/world/CHAPTER_1.md` and
`ENEMY_ART_BRIEF.md` · `docs/HANDOFF-M10.md`, "The art, in two rounds" · `docs/art/` · each asset's brief.

---

## Resume point

**Now:** Quake, Frost and Gust have both sheets cut (111–116). The five UI drafts (119–123) and
the big slime's six faces are cut and in the manifest. The two revised bodies (124–125) are filed as
raw pictures pending Michael's pick. The next new step is 126; wait for Michael's board handoff.

## The rules of this lane

- **Generate the assigned images directly in OpenCode.** Keep the exact prompts in the brief:
  specify layout and transparency, and edit against a reference image rather than re-rolling.
  Never name a game or an artist in a prompt.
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

- **Michael:** the Art board handoff; the big slime's and champion's bodies (as drawn, or 124, 125); who steals the crown; the five
  proposed screens (`design/hud-menus/README.md`); whether the knights' heads sit lower. Not pressed: Fire's colour, pets, the sounds.
- **On hold until the story is finished:** the music (steps 51–57).
- **Reaching the orchestrator:** OpenCode uses `.opencode/inbox.md` and `.opencode/outbox.md` for numbered jobs (PROTOCOL §6).

## Tools and traps (run from the repo root)

- `python -B ArtSource/make_gpt_prompts.py [--sort]` rebuilds the prompt list; `--sort` first files Michael's
  pictures from `ArtSource/_raw/`. A redone one, or one he saved elsewhere in `ArtSource/`, is filed by hand.
- `python ArtSource/cut_sheets.py <job prefix>` cuts grid sheets; `ArtSource/rig/hero-template/cut_parts.py
  <skin>` cuts characters; a kit's own `prepare.py` does the rest.
- **Tests:** `python -m pytest <repo>/ArtSource/_tools -p no:cacheprovider`, run from the scratchpad (37
  green). Delete any `__pycache__`.
- **ChatGPT's sheets keep lossy alpha:** run `python ArtSource/_tools/imgprep.py snap-alpha <png>`
  on a working copy of every RGBA sheet before cutting. From Python, `snap_alpha(a, clear=40)`
  also takes off a faint haze. Keep the filed raw unchanged.
- **MANIFEST.csv:** a note with a comma needs quotes; check with `csv.reader` (12 columns).
- **Judge a tilt, a fit or a colour by measuring, not by eye.** A folder missing from `git status`: run `git check-ignore -v`.

## Next steps

1. **When pictures arrive:** `--sort`, review each against the bible and its Judge line, cut as its brief says, then
   the manifest rows. One DONE per batch. The big slime and the champion's body are cut once he picks.
2. **Still to write:** the alien's sheets once he picks, and the crown's shot (HANDOFF-M10, step 3).
3. **Pets, when Michael is ready:** a few options, each with a style reference (the terrier as `__ai_v2`).
