# Board

The live state: who is doing what, and what waits on Michael. Done work leaves this page.

## Lanes

| Lane | Runs in | Now | Next |
|---|---|---|---|
| Orchestrator | Claude | Holds git; reviews and commits; builds what needs judgement | |
| Builder | Claude, holds Unity | Jobs 3 to 10: the rest of Chapter 1. First job 3, which DeepSeek left half done: olive Earth slimes, the champion's health bar and end | The lower heads and the standing alien; the road with the crowd ring and the escape; the ticket booth; the other approved screens; four knights; the prelude; balance and a demo |
| Art | OpenCode (GPT) | Job 2: the alien running, the ticket booth, the big slime as scenery, the champion's directions (steps 126–129) | The look of the prelude, as sheets to pick from |

Jobs are posted in `.opencode/<lane>/inbox.md` and answered in `outbox.md`. The Builder also messages the orchestrator; Michael says
when Art has answered. How Art's lane works: `opencode.md`. What is left overall: `../ROADMAP.md`.

## Waiting on Michael

1. **Art's image tool,** if OpenRouter stops it again: which paid connection, or do you make the pictures yourself?
2. **Chapter 1:** what should change about the champion's body; which aliens are in the game. Unknown and so not
   built: whether touching the big slime throws you back, whether the gear floating inside it is loot, the crown
   shown on the crashed ship, a chapter picture before starting.
3. **A play session:** `../PLAYTEST.md` part 1. **One with Marco:** part 2.
4. **Sound:** pick a sound-effect library. Most licences forbid sharing the raw files, so the repo should go
   private first (recommended), or the files stay out of git.
5. **The repo** is public, on Marco's account. Ask for the transfer, then choose public or private. The old
   `origin/Redo` branch is merged: delete it there too?
6. **Small:** two couch players on the same hero share one character save, and the second overwrites the first.
   Stop equal picks, or save per seat?
7. **The HUD additions, yes or no to each:** separate pause and settings menus; volume, damage-number and
   controls settings; "sack full" on the loot card; white-hot crit numbers; Settings and Quit on the title.
8. **Later:** the art bible review (Fire's colour is close to Legendary's: `#FF7326` → `#FF4A1C`; whether effects
   may glow); a look for pets; the Steamworks account when online play closes out.
9. **Olive Earth slimes** look like Fire's to a red-green colour-blind player. The Builder is preparing fixes to pick from.
