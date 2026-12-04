# Overnight, 2026-12-03 → 12-04: what changed and what was decided

Michael, going to bed:
- "I'm fine with you experimenting with many different things tonight, directions, options, how
  things interact, the more animated fireball and sword impacts".
- "If you have questions try to implement the best two options and decide".
- "a lot of progress … so the game looks and feels more polished for at least the tavern".
- "anything you decide needs a gpt rendered asset just add it to the gpt prompt list".

Every decision below can be undone; say the word and it goes back.

## First thing this morning

1. **In Unity, click Don't Save** on the "Scene(s) Have Been Modified" dialog.
   - The Builder's test run has been waiting behind it since the night, and you declined screen
     control of Unity, so no session can click it.
   - The camera change it was testing is already saved. Whatever touched the scene afterwards
     isn't wanted, so Don't Save is correct.
   - The Builder then finishes the tests and carries on.

## Who is doing what

| Lane | Tonight |
|---|---|
| Builder (holds Unity) | Tavern Tasks 10–12, then the queue N2–N8: the room's life, the chest, barkeep and dummy, the hero puppet, impact weight, sword trails, Fire's cast, and Ice's spike wave if time allows |
| Art | The morning ChatGPT batch: the chest, the barkeep's parts, the dummy, the candle flame and dust, the sword-trail strip and mask, and the ice spikes |
| Orchestrator | The stand-in art, the specs, the commits, and this log |

## Decisions made tonight

1. **The chest, the barkeep and the dummy have stand-ins cut out of frame C.**
   - Why: they're outlined in the frame already, so the tavern can look like the frame tonight
     instead of showing capsules.
   - The barkeep is upper body only, which is all that shows behind the bar.
   - The morning batch replaces them with proper drawings: the chest's lid can then open, and the
     barkeep gets a full body on the hero rig.
2. **Script-made stand-in textures** for the sword-trail strip, its mask, and a dust mote. ChatGPT
   versions are in the morning batch.
3. **The simulation says how heavy each hit is.**
   - The hit event, and the copy sent to the online guest, now carry the hit's freeze time
     (hitstop).
   - Why: the effects rules give the biggest show (the flash and the camera shake) only to the
     heaviest hits. Guessing weight on the visual side would make the host and the guest disagree.
   - Cost: the online protocol goes to version 10.
4. **The heroes become a cut-out puppet built from the knight parts,** animated by code from what
   the simulation is doing: run, jump, swing, hurt, downed. It replaces the capsules.
   - The full 2D Animation rig stays M9's job.
   - Why: the parts already exist, and a puppet is the Castle Crashers look. It also gives the
     sword a real tip to trace for the trails.
5. **The tavern's furniture stands just behind the walkable floor,** so no one walks through the
   bar.
6. **The room is lit, not unlit.**
   - The Builder photographed both.
   - Unlit looks flatter and closer to the frame, but it loses the shadows under the players, which
     the art bible relies on to show where a character stands.

7. **Your morning ChatGPT batch is GPT steps 34–41** (8 prompts, ahead of the music). The Art lane's
   calls, each explained in its brief:
   - The chest is drawn in four pieces (the closed chest, the open box, and the lid closed and
     open), so the lid can pop and bounce instead of swapping pictures.
   - The dummy has no "hit" pose. It is a stand plus a body that rocks on its post, harder for
     heavier hits, and sheds straw.
   - The barkeep uses the knight's body parts, so the same rig animates him. His faces are
     neutral, blink, greet and cheer, since he never fights. He holds a mug the way a hero holds
     a weapon.
   - A coin joins the tavern sheet, for the shop's sale moment.
   - The sword trail is drawn white on black, and a script turns it see-through, because
     ChatGPT's own soft transparency is unreliable.
   - Ice's spike wave gets a full spike cluster for its peak, plus a pale crack on the floor.

8. **The game camera moves closer: distance 14 → 10.** This is the biggest change you'll feel.
   - Why: at 14, a hero fills about 14% of the screen's height. In frame C a hero fills about 26%,
     and the Builder found the camera distance was the biggest gap between the game and the frame.
   - 10 is a middle ground, with a hero at about 20%. Going all the way to 9 matches frame C but
     leaves little warning of enemies coming from the sides.
   - Players spreading apart still pull the camera out, as before.
   - It's one number. Screenshots at 14, 10 and 9 are in `docs/art/pilot/`; say which you like.
   - The floor's colour was also checked against frame C. It matches within about 4%, so it is
     unchanged. The "too orange" look was the big bare floor and the grey around it, which the
     closer camera mostly crops away.
9. **The room gets a wall extension.** Past the back wall's ends the camera shows grey sky, so a
   repeating stretch of the same stone wall joins the ChatGPT list.

## Written, waiting on your Don't Save click

The Builder wrote the next three steps outside Unity while it waited, and checked that each one
applies cleanly. They go in, one commit each, once you've clicked and the tests have run.

- **N3: the chest, the barkeep and the dummy look like frame C.**
  - The chest pops when it opens: it squashes, kicks up and settles.
  - The barkeep breathes, hops when a player walks up, and bounces when you buy something.
  - The dummy rocks when hit.
  - It also fixes the missing Room B dummy. Both dummies were being held at Room A's edge,
    because each dummy was kept inside whichever room was active. Each now stays in its own room,
    with a test that catches it if it comes back.
- **N4: the heroes become cut-out knights** in place of the capsules. They breathe, run, stretch
  on a jump and squash on landing, lean back before a swing and snap through it, recoil when
  hurt, and lie flat when downed. Their faces change with what they're doing.
  - The Builder tried an overhead chop and a forward slash for the basic swing. The chop dragged
    the sword across the knight's big head, so it chose the slash.
  - There's no drawn sword in the hero kit yet, so it borrows the old Templar sword for now. A
    proper sword is going on your ChatGPT list.
- **N5: hits have weight.**
  - On every hit: a spark, a few bits of debris, and a quick pop.
  - Heavy hits and crits also give the camera a small jolt.
  - The dummy rocks harder the heavier the hit.
  - This is decision 3 above: the game itself says how heavy each hit is, so you and an online
    friend see the same thing.

## Changes, in commit order

- 966eca9: the tavern's 12 room drafts in Unity.
- c35ba5f: RoomKitBuilder, the tool that builds the room from a layout file, and the tavern kit.
- bb6ec61: the tavern kit standing in Room B, which widens from 6 to 10 units; the chest and the
  shopkeeper move into it. Tests: EditMode 852, PlayMode 136, both green.
- 861f49e: the morning ChatGPT batch, GPT steps 34–41, with a brief for each.
- fbf097e: the scripts that cut your morning images into pieces, ready and tested before the
  images exist, so they reach Unity the same morning.
- 8977a20: the room comes alive: a flickering hearth fire with rising embers, three candles,
  dust drifting under the windows, and a warm glow on the walls. The furniture is about a third
  bigger (the table at a hero's waist, the bar at his chest), the door frames stand at the wall's
  ends, and the floor no longer runs into the next stage. Tests: EditMode 855, PlayMode 136.
- ac485d5: GPT step 42, the wall extension, with a script that lines it up with the back wall and
  hides the join in the mortar. Step 39's candle flame is reworded so it still reads at candle size.
  Your morning ChatGPT list is now steps 34–42.
- 4d11d7b: GPT step 43, a proper sword for the heroes to hold, drawn like frame C's. Your morning
  ChatGPT list is steps 34–43.
- 2134fe1: the borrowed Templar sword, refitted to the same size and grip point as your coming
  sword drawing, so swapping in the drawing later needs no refitting.
