# ArtSource: making the art

Where the game's pictures and sounds are made and kept, outside Unity. Each asset has a folder with its `brief.md`, an
`AI/` folder and a `Hand/` folder. The look: `docs/art/ART_BIBLE.md`. Folders, names and the manifest: `docs/art/PROVENANCE.md`.

## The flow

1. **Write the prompt in the asset's brief,** with what it should show, what to attach and a line on how to judge it. A new
   drawing goes on the list in `make_gpt_prompts.py`; run it to rebuild `GPT_PROMPTS.md`, which is never edited by hand.
2. **Generate it** in OpenCode, or Michael does in ChatGPT and saves it to `_raw/`. `make_gpt_prompts.py --sort` files
   what is in `ArtSource/_raw/`.
   In the signed-in ChatGPT browser, reuse one tab and close extra tabs opened for the batch. Once the PNG is saved in
   ArtSource, delete the finished image chat (Michael asked for this), with ChatGPT's separate file-deletion option
   unchecked. Keep unfinished chats, uploaded references and what is in the Library.
3. **Cut it:** `cut_sheets.py <job>` for sheets, `rig/hero-template/cut_parts.py <skin>` for characters, a kit's own
   `prepare.py` for the rest. First clean the transparency on a copy: `_tools/imgprep.py snap-alpha <png>`.
4. **Add the manifest row,** then copy the PNG to the same path in Unity (`docs/SYSTEMS.md`).

## Rules

- **Never delete or overwrite a picture Michael saved.** `_raw/` is not in git, so it cannot come back. In a clear-out
  Michael asks for, old ones go to the Recycle Bin.
- Draw what the story has decided (`docs/world/`). Names and looks are Michael's and Marco's.
- Knights always wear closed helmets. No glow, bloom or fog. No game or artist named in a prompt.
- Slimes and the champion are drawn in greys and coloured by the game, in two layers, a back and a see-through front, so an
  item or a swallowed knight fits between. Purple belongs to the crown's shot and to a slime while it grows.

## Good to know

- ChatGPT's sheets have lossy transparency and a faint haze. `snap_alpha(a, clear=40)` in `imgprep.py` takes off both.
- It draws a one-shot burst well and a steady loop badly, and drifts between rows: `place_frames` stands each frame on its
  lowest pixel. An edit keeps the unchanged parts within about 2 px, so one changed part can be moved across.
- `imgprep.loop_cut` joins a wall along its mortar; `seamless()` crossfades, which doubles crisp stones.
- Flat colours recolour cleanly by script, so a new colour rarely needs a new drawing.
- Measure a tilt, a fit or a colour; do not judge it by eye.
- Tests: `python -m pytest <repo>/ArtSource/_tools -p no:cacheprovider`, from outside the repo.
