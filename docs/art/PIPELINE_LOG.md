# Art pipeline log

One line per step of the castle tavern pilot (spec: `docs/superpowers/specs/2026-12-03-castle-tavern-pilot-design.md`).
After the pilot, Michael and the orchestrator read it back to cut steps, script the repetitive
parts, and settle what is reusable.

| Date | Step | Who | Time | ChatGPT tries | What went wrong / what to change |
|---|---|---|---|---|---|
| 2026-12-03 | Design and plan written | Orchestrator | — | — | — |
| 2026-12-03 | Style-frame prompts A and B written (brief; GPT_PROMPTS steps 26–27) | Orchestrator | — | — | Interior style block is new: the bible's environment block describes outdoors |
| 2026-12-03 | Frames A and B run (Michael) | Michael | — | ? | Michael pasted them into chat; the copies were full size (1536×1024 WebP), so they were filed from there, a possible shortcut. Pick: a mix, A without haze plus outlines on touchable things, so frame C (an edit of A). A's haze came from the style block's "soft magical glow" |
| 2026-12-03 | Frame C run and approved | Michael | — | 1 edit | Saved with ChatGPT's own filename; renamed by hand. Piece prompts and layout re-measured off C (the frame had more detail than the guesses) |
| 2026-12-03 | Five room pieces run | Michael | — | ? | Saved straight into `_raw/` with names close to the plan's (one dash off). Sheets came back truly transparent; ChatGPT hides an orange glow in the colour of fully see-through pixels (invisible with alpha clip and Unity's alpha-is-transparency) |
| 2026-12-03 | Prep: imgprep helpers (5 tests), prepare.py, three cut jobs, 12 drafts into Unity | Orchestrator | ~20 min | — | Pieces trimmed to their solid edge (the bottom is where they stand). Floor p5 54% vs the bible's 55%, which can't be seen; left for checkpoint 2. The furniture came out shinier than frame C. `fixture/prepare.py` still has its own seamless()/brightness() (now duplicated in imgprep) |
| 2026-12-03 | Morning batch written: the chest, the dummy, barkeep sheets A–C, tavern effects and coins, the sword trail, the ice spikes (GPT steps 34–41) | Art lane | ~1 h | — | The frame-C stand-ins are attached as close-ups, which are bigger than the frame's own copies. New touchable-prop style block (bible §9). On the hero body the barkeep's hands can't rise above the 1.1 u bar, so he needs a step behind it (Builder). The trail is drawn on black and the prep turns brightness into transparency, because ChatGPT's soft transparency is unreliable |
| 2026-12-03 | Cut tools readied for the morning batch: cut_parts skins (barkeep), cut_sheets jobs (tavern, coins, ice spikes) plus chest and dummy placement, the trail prep; 9 tests on made-up sheets | Art lane | ~1.5 h | — | The knight and all 72 existing cuts come out byte-identical. The cloth hand is sized by its wrist, not its area. A test showed a big cloth would be cut off by the shared hand canvas, so the sheet C prompt now asks for it bunched inside the fist. The guides script now finds its font from any folder |
