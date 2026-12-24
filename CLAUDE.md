# BattleBomb

A side-on co-op action-RPG brawler: **Castle Crashers' couch combat with Dungeon Defenders' loot and
builds**, plus an endless loot chase. Two players, on one couch or online. Four knights, one per element.
Unity 6.7 LTS (`6000.7.1f1`), URP. It ships to Steam Early Access on PC and stays viable on mobile.

**The aim now is to finish the core game:** Chapter 1 from its opening to its boss, with four heroes, the
loot loop, sound and a real HUD, fun solo, on the couch and online. `docs/ROADMAP.md` has what is left.

Michael is the founder and is not technical. Say why before a big change, in plain words, and push back on
weak ideas with reasons. Marco is the collaborator, and they test together.

## How much freedom you have

Decide and do. You may design, build, refactor, merge, delete, test, restart the editor, use subagents, and
commit and push to `main`. Pick sensible defaults, say what you picked, and keep going. If a decision in
`docs/DECISIONS.md` no longer serves the game, propose the change and why; Michael settles it.

Ask Michael only for these:
- **The story and the product:** what happens, who is in it, what a feature is for, how something should look
  or feel once there are options to choose from. Invent no lore (D56); placeholders are fine if they are named as such.
- **Money, accounts, licences, downloads, terms.**
- **Anything that cannot be undone** outside git. Never delete or overwrite a picture Michael saved, or their real save file.
- **Unity's dialogs.** Michael clicks those.

The repo is public. Keep private notes about people, networks and accounts out of it.

## Where things are

| | |
|---|---|
| `docs/DECISIONS.md` | What is decided and why (D numbers). It wins any disagreement |
| `docs/GAME_DESIGN.md` | How the game works |
| `docs/ARCHITECTURE.md` | Layers, the rules that protect them, tests, traps |
| `docs/SYSTEMS.md` | How the pieces work: enemies, stages, spells, art in the game, builds |
| `docs/ROADMAP.md` | What is left until Early Access |
| `docs/NETCODE.md` | Online play |
| `docs/PLAYTEST.md` | What Michael should judge by playing |
| `docs/world/` | The story, and Chapter 1 |
| `docs/art/`, `ArtSource/` | The look, and every picture's source and brief |
| `docs/team/` | The live board, and how the lanes that build and draw work |

Code is in `Assets/_BattleBomb/`: `Core` (pure rules) ← `Platform` ← `Gameplay` (owns all state) ← `Presentation`
and `UI` (watch it). `Data` holds assets, `Editor` the tools, `Tests` both suites.

## Rules that protect the game

Each one is cheap to keep now and very expensive to restore later.

1. **Core is pure:** no scenes, no `MonoBehaviour`, no `Time`, no Unity `Random`. That is what makes loot and
   combat testable.
2. **Gameplay owns state; Presentation and UI only watch.** If a hitbox exists because an animation played,
   online play breaks.
3. **Input arrives as `PlayerCommand`,** and players come from `PlayerRegistry`. A remote player is then just
   another source of commands. Never find a player by tag, never assume there is one player.
4. **Content is data.** A new hero, enemy, weapon or spell is assets and numbers, not a class.
5. **Anything that happens in a fight is told to the guest.** Think of the second player and the second PC
   while building, not after.
6. **Steam sits behind `IPlatformServices`.** The game builds and runs without it.

## Keep it small: optimize as you go

Michael's rule for every session and lane, on every job. Duplicated code worries Michael most, so never just generate
what you need and move on. This wins over any general advice to leave surrounding code alone.

- **A new function or class:** search first. If something already does it, or nearly, use it or extend it.
- **A new test:** first try to add the check to an existing test. A new one must catch something no other does.
- **A file you visit:** if it can be improved or trimmed, do it in the same change. Look for dead code, repeats, stale
  comments and longer ways of doing a simple thing. The game behaves the same afterwards, and the tests show it.
- **Anything replaced, unneeded or temporary:** delete it in the same change, with its tests and settings: old versions, scratch
  scripts, captures already judged. Git has the history, and the rest can be made again. The exceptions are the pictures
  and save files named above.
- **Docs:** one file per topic, only what is true now. A plan is deleted when it is done.

The pre-commit hook runs `scripts/line_budget.py` and `scripts/find_duplicates.py --staged`. When a folder has to
grow, `--raise <folder>` with a line of why in the commit message; when it shrinks, `--tighten`.

## Before calling it done

- EditMode and PlayMode are green (`docs/ARCHITECTURE.md` §4), and it works with two players.
- You looked at the result: a capture for anything visible, the value read back for anything written to a scene or asset.
- Fast motion and feel are Michael's to judge. Add what to look at to `docs/PLAYTEST.md`.
- Report what you did, what you checked and what you could not check.
