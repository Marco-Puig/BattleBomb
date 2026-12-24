# BattleBomb: roadmap to Early Access

What is left, in order of dependency. There is no launch date: a milestone finishes when it is right (D54).
Done work is in git, not here.

## The target

| | Steam Early Access |
|---|---|
| Platform | PC, aiming for Steam Deck. Consoles and mobile later |
| Players | Two, on a couch or online |
| Heroes | Four |
| Chapters | Two, each with its region, enemy family and boss, on three tiers |
| Endless | Yes |
| Art and sound | AI art and music, disclosed; licensed sound effects |

## Where it stands

**In:** movement, combat, elements, enemies, gear, the chest and shop, elites, the stage machine, saves, tiers, the
menus, online play over our own layer and over Steam's test app, and Chapter 1 from its prelude to the
champion's fight, with stand-in art. **Missing:** all sound, the real HUD, Endless, Chapter 2.

## 1. Finish Chapter 1 (M10): the core game

The heart of the project: the first thing a stranger can play and enjoy from title to boss. Build it in grey
shapes first and dress it after, and build each step for two networked players from the start.

| Step | What it gives | State |
|---|---|---|
| 1–9 | Four knights to choose from; slimes that grow, split and merge; the alien and the crown; the big slime, its inside and the launch; the pit; the champion, his ring of crowd and the alien's escape | in, not yet played by Michael |
| 10 | The prelude: village tutorial, castle, the king's reveal, out into Chapter 1 | in, in grey shapes; its crawl needs words and pictures |
| 11 | Balance and a demo build: `BALANCE.md` has the numbers, `Builds/Demo` the build | in, not yet played by Michael |

Notes for what is left:
- **The champion** is an enemy with a lot of health that swallows. No phases yet; each boss gets a twist later.
- **The prelude** needs Michael's words in `Data/Chapters/Chapter1/chapter-1-crawl.txt`, a picture for each passage, and drawings for
  every `StandIn` prefab it uses. The alien without a crown is a cut copy of the thief.
- **Also in this milestone:** the reaction pairs (D41), boss signature items and more weapons, the ticket booth's drawing
  (`TicketBooth.prefab` is grey shapes).
- **If something has to shrink,** the swimming inside the big slime goes first.
- **Being swallowed must never bore a solo player.** Judge it alone, then with a partner.

**Done when** someone who has never seen the game plays Chapter 1 alone, on a couch and online, to the boss kill,
without help.

## 2. Finish online play (M8)

What is left is in `NETCODE.md`: prediction, a feel pass, Steam Cloud, and a session between two homes. Prediction
is worth doing before the demo. The rest closes out with Michael and Marco.

## 3. Look and sound (M9)

Partly done along the way: the puppet rig, the slimes, the casts, the tavern. Left:

- **Sound,** all of it: a mixer (music, effects, UI), sounds triggered by simulation events, a volume each in the settings (one for all is there), music per place.
  `docs/art/AUDIO.md` has the list. The music waits for the finished story. Unity's own Audio Random Container does the ×N
  variations without code.
- **The HUD** from an approved HTML mockup, replacing the placeholder: health, mana, revive, loot card, the prestige
  badge. Its text is Unity's own `Text`, as in the menus: sharp at every size, nothing to import.
- **The chest and shop on a phone** (D5): a new layout, from mockups Michael picks. Steam Deck asks for letters of 9 pixels at
  1280 × 800, about 13 in our sizes; theirs start at 10.
- **The manifest test** (D55): shipping art missing from `MANIFEST.csv` fails.
- **A combat feel pass** with real art on screen.

Screens and wiring that systems still wait on:
- **Prestige:** `PlayerInventory.TryPrestige` is tested and nothing calls it. A guest also needs the partner's
  level and prestige count sent to draw the badge.
- **A worn piece's active** (D37): `RequestQuickEquipment` works and no screen calls it. It needs a row on the
  worn item's menu and a request for guests.
- **The compare panel** hides magic range, weapon infusion and elemental resistance.
- **The chest** has no approved mockup: where the ✕ goes in couch co-op, the strip colliding with LEVEL.
- **Keyboard players** need key art as good as the pad badges: Kenney's Input Prompts (CC0) has it, for every pad and touch too.

## 4. Endless (M11)

Starts with a design session: how a run starts and ends, how often a checkpoint comes, what a wipe costs, how
stages are assembled from the chapters' pieces, how difficulty and loot climb forever, whether there are
leaderboards. **Done when** two runs never look the same and drops keep up. Watch: past 256 living enemies a guest
would delete live ones; give enemies an explicit removal event if a run can pass that.

## 5. Chapter 2 (M12)

A second region with a different climate, its enemy family, its boss, its stages and items, on Chapter 1's
machinery. It waits for its story. Pets beyond stat pets are decided here.

## 6. Early Access readiness (M13)

- **Settings:** volume, resolution, window mode, vsync, frame cap, rebinding (applied to every seat's copy of the
  controls), screen shake, damage number size, text size, quality readable without colour.
- **Steam Deck** at 1280×800, performance on the weakest machine we mean to support, achievements, cloud saves.
- **Builds:** versions, a beta branch, save migration across versions, the tests on every push (GameCI). One key, and a crash, write a
  log, the save and a screenshot together, for Marco to send.
- **Store:** capsule, screenshots, trailer, Steam's Early Access questions, the AI disclosure, the price.
- **Small things to fix here:**
  - Steam Input can show a PlayStation pad twice.
  - One stuck button blocks everyone's A on the results screen.
  - Only the pause menu's owner can close it.
  - A game started by mouse gives Player 1 no device, so the first press at character select becomes theirs.
  - Two identical pads asleep together can wake swapped.
  - The loot card names only the first player's button when both stand on one drop.
  - Chest scrolling by wheel or drag.
  - Ultrawide couch play draws the doll over the stats.
  - `TargetRegistry.Ordered` hands out its live list: collect first if anything can despawn mid-walk.

## Business

- **Steamworks account and app ID** ($100, returned once the game earns $1,000) at M8's close-out. Valve's
  paperwork takes days. Until then the game uses Valve's test app 480.
- **The store page** goes up once the art is presentable. Wishlists only build while it is live.
- **Steam Next Fest** (February, June, October) with Chapter 1's demo, when its end is in sight.

## Risks

1. **Michael's time to play and judge** is the real bottleneck. Ask for it in one sitting, with a short list.
2. **Chapter 1 is the largest build so far.** Finish it before opening anything new.
3. **The story could stall Chapter 2.** Endless needs no story and can go first.

## After Early Access

Chapter 3 and on · the stage map · Godly, with many weapons and whole armor sets · attacker and unique pets · more
heroes · redraws by hand or by an artist · PvP · missions · consoles and mobile · other languages.
