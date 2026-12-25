# Board

The live state: who is doing what, and what waits on Michael. Done work leaves this page.

## Lanes

| Lane | Runs in | Now | Next |
|---|---|---|---|
| Orchestrator | Claude | Holds git; reviews and commits | |
| Builder | Claude, holds Unity | Job 28: show the loot, then a new demo | 35: second hero · 33, 34: two players · 36: harder difficulties · 24: text size, old saves · 29: experiments, off |
| Art | OpenCode (GPT) | Paused until about 26 December (GPT's weekly limit). Then job 2: the alien running, the ticket booth, the big slime as scenery, the champion's directions (steps 126–129) | The look of the prelude, as sheets to pick from |

Jobs are posted in `.opencode/<lane>/inbox.md` and answered in `outbox.md`. The Builder also messages the orchestrator; Michael says
when Art has answered. How Art's lane works: `opencode.md`. What is left overall: `../ROADMAP.md`.

## Waiting on Michael

1. **Art's image tool,** if OpenRouter stops it again: which paid connection, or do you make the pictures yourself?
2. **Chapter 1:** what should change about the champion's body; which aliens are in the game. Unknown and so not
   built: whether touching the big slime throws you back, whether the gear floating inside it is loot, the crown
   shown on the crashed ship, a chapter picture before starting.
3. **A play session:** `../PLAYTEST.md` part 1. Start with stage 1 alone: is its last fight a wall, and is
   being sent back two rooms after losing it too far? **One with Marco:** part 2.
4. **From the reviews of 24 December:** prestige costs more than we said when you left its price alone (the first badge about 7 Nightmare runs, not 5.9; the tenth 274, not 226): still fine? And should gear come back as fast after every prestige, for the same total price? After a wipe, do rooms already won stay won (D49)? Built and off; it cut a bot's wipes by two thirds. With Marco: which element beats which (D41)? Do elites and the boss pay each player (D23)? Does a far weaker partner get a lift? Steps after Nightmare (D50)?
5. **Sound:** the first sounds are Kenney's free ones, for you to judge; there is no music yet. Pick a bigger library if they fall short. Most licences forbid sharing the raw files, so the repo should go private first (recommended), or the files stay out of git.
6. **The repo** is public, on Marco's account. Ask for the transfer, then choose public or private. The old
   `origin/Redo` branch is merged: delete it there too?
7. **Later:** the art bible review (Fire's colour is close to Legendary's: `#FF7326` → `#FF4A1C`; whether effects
   may glow); a look for pets; tests on GitHub (needs a Unity login stored there; free only while the repo is public); the Steamworks account when online play closes out.
