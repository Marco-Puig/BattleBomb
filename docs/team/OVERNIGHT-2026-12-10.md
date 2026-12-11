# Overnight, 2026-12-10 → 12-11: what changed and what was decided

Michael, going to bed:
- "Go ahead and work on the game all night."
- "Clean up the local repo of anything old or duplicated."
- "If you need art just put it in prompts for gpt and ill get to them."
- "It seems like the functionality is in place but it feels a long way from a game ready tavern to
  start refining."

Every decision below can be undone; say the word and it goes back.

## The plan for the night

Why the tavern feels far off: what you played was the room with capsules in it. Your drawn chest,
dummy, knights, barkeep and sword were cut but not yet in Unity. The night puts them in, then
closes the room in.

| Step | What you'll see |
|---|---|
| N3 | Your chest (the lid flips open on its hinge), your dummy (rocks, sheds straw), the wall extension on the left |
| N4 | The heroes become cut-out knights holding your sword |
| N4b | The barkeep on the same rig: breathing, polishing, a greet hop, a bounce on a sale, behind the bar on a hidden step |
| N5 | Hits with weight: spark, straw, a pop; heavy hits and crits jolt the camera |
| N6 | Sword trails, from your trail strip |
| T1 | The room closed in: no grey around it, the drawn candle flames and dust, the exit overhang fixed |
| C1 | Cleanup inside `Assets/` (below) |
| N7, N8 | Fire's cast with weight; Ice's spike wave (its art is ready) |

## Decisions made tonight

1. **No bloom, vignette or colour grade.** The approved style (frame C, ART_BIBLE §9) says "no fog,
   haze, mist, bloom, glow halos or soft light overlay", which is your own call. So "game-ready"
   tonight means real art, a closed room and life, not screen effects.

## Cleanup

Done (outside the game's assets, so safe while Unity was busy):
- **An old copy of the whole project, 1.8 GB,** from an August worktree with no work of its own,
  removed.
- **The local `Redo` branch** deleted. It was fully merged into `main`, which is where the work
  happens now. `origin/Redo` is still on GitHub; deleting it there is your call (it's public, on
  Marco's account).
- **Old brainstorm scratch files** (`.superpowers/`) deleted.
- **Superseded screenshots** in `docs/art/pilot/` deleted. Kept: the first look
  (`checkpoint2-wide-lit.png`) and the four camera shots, since the camera choice is still yours.
- **CLAUDE.md's branch section** corrected: it still said `Redo` was current and `main` was the 2019
  project.

Queued for the Builder (inside `Assets/`, which needs Unity to recompile and re-test). A reference
sweep found **nothing** pointing at any of them:
- `Art/AI/maincharactertemp.ai`: a byte-identical duplicate of the Templar .ai master.
- `Art/World/Props`: the unidentified third-party pack (door, alt door, asteroid), unused.
- `Art/Low_Swordman/Demo`: 814 files of the old pack's demo, including the 4 stray scripts that once
  crashed the editor. The swordman art itself stays.
- The stand-ins once your art replaces them: the frame C cut-outs, the script-made flame, dust and
  trail, and test-run leftovers.

## Changes, in commit order

- 56e2d72: the camera's base distance 14 → 10 (N2b). EditMode 855, PlayMode 136.
