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

## What "game-ready" still needs after tonight

Tonight puts your art in and closes the room in. Four things a refined tavern needs are still
missing; none can be done well tonight.

1. **Sound: there isn't a single clip in the game.** This is the biggest gap in how the game
   feels: hits, the chest, coins, footsteps, the fire crackling, a room murmur. The roadmap's plan
   is effects from licensed libraries and music drafted with AI.
   - **Needs you:** pick a source, since downloading files is your call. A free, no-strings library
     is enough to start, and the game will point at named slots, so swapping later is one line per
     sound.
   - Once you've picked, the sound system goes in with real clips, all triggered by game events, so
     the online guest hears them too.
2. **The HUD** is still the plain placeholder boxes. Its redesign is the Claude Design stage plan
   (M9), with a review from you.
3. **Animation past the puppet.** N4 gives the knights a cut-out puppet that bobs, leans and swings.
   Proper walk, jump and hurt poses come with the M9 rig work.
4. **Enemies** are still shapes; the four types' art is the next big batch of prompts after the
   tavern.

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
- 1969103: **N3, your drawn chest, dummy and wall extension.** EditMode 860, PlayMode 137.
  - The chest lid flips open on its hinge with a little bounce. It stays up until the *last* player
    closes it; tested with two players.
  - The dummy's body rocks on its post and throws your straw away from the hit.
  - **Bug fixed:** both dummies were being pushed to x 8, in the doorway, because they were kept
    inside the wrong room's walls. Each now stands where its room puts it. A new test catches it.
  - **Bug fixed:** the drawn props showed at half brightness, because the player capsules' shadows
    fell on them. They now show at their drawn colour.
  - Screenshots: `docs/art/pilot/n3-*.png`.

## Other updates

- **Unity's command-line tool** updated 1.0.1 → 1.3.0, as you approved. The editor connection was
  unaffected. The new version is used the next time Claude reconnects to Unity.

## Your play checklist (fast motion, your eyes)

**N3: chest and dummy**
1. Open the Room A chest. The lid flips up with a small bounce and settles in about a third of a
   second; the chest squash-pops. Close it: the lid shuts and it pops again.
2. Both players at one chest, both open, P1 closes. The lid should stay up until P2 closes too.
3. Hit a dummy. The body rocks away from the hit while the base stays put, a few straw bits fly the
   way the hit went, and the body flashes.
4. The dummies stand inside the rooms (near the chest in Room A, mid-room in Room B), not in the
   doorway.
5. Walk from Room A toward Room B. The purple back wall runs on with no gap or visible seam.
6. Online, as the guest, open a chest. The lid flips on the guest's screen too.
