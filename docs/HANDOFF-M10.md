# M10: building Chapter 1 and the prelude

The order of work for `docs/world/CHAPTER_1.md` and `docs/world/PRELUDE_NOTES.md`; what the enemies
need drawn is in `docs/world/ENEMY_ART_BRIEF.md`. Deleted when M10 closes. **In:** steps 1 to 7, with Stage 1 in the village's own art. Chapter 1 is first at the front door.

**What may be built:** what Chapter 1 marks *Yours*. Anything it marks *Proposed* waits for a yes (the
table under "What Michael decides").

Chapter 1 is finished before Steam's online play (Michael). Every step below is built
for two networked players from its first day.

---

## How it runs

1. **Grey shapes first, art second.** Each step is playable with plain shapes, so the fun is judged
   before anyone draws for it. Art drops in later without touching the rules.
2. **Michael judges feel** from a short checklist, at the points marked ★.

---

## The Builder's steps

| # | Step | What you can do at the end | Size |
|---|---|---|---|
| 1 | **Jumping dodges** ★ *(built, not yet played)* | Jump over a small enemy's bump or a large one's slam. How high a blow reaches is authored on each attack | S |
| 2 | **One slime** *(built, not yet played)* | Fight small, medium and large slimes of any element or none, from two pieces of data: size sets health, reach, spacing and job; element sets the matchup and the colour | M |
| 3 | **Growing, splitting, merging** ★ *(built, not yet played)* | Watch a slime go up a size mid-fight, a large one come apart into two, and small ones left alone join up | M |
| 4 | **Stage beats** *(built with a stand-in alien, not yet played)* | The alien stands on the well, shoots a slime bigger, sees you and runs. The same system later plays every beat in the prelude | L |
| 5 | **The big slime** ★ *(in, with stand-ins, not yet played)* | Walk toward godly-looking gear and lose it. It grows through the stage, then blocks the road and becomes the way out | L |
| 6 | **Inside it, and the launch** ★ *(built, not yet played)* | Swim to the chest and the shop, then get fired out, both players in one shot | L |
| 7 | **The pit** *(built, not yet played)* | Waves with a crowd watching; the last large slime flattens the gate | S |
| 8 | **The champion** ★ *(the swallow and the sweep are in, in plain shapes, not yet played)* | Beat an enemy with more health than any other, inside a ring of the crowd; get swallowed, mash out or be rescued; take Balon's Sword; watch the alien get away behind a wall of swollen slimes | L |
| 9 | **Four knights** | Pick Ash, Quake, Frost or Gust, each with their own look | M |
| 10 | **The prelude** ★ | Village tutorial, castle, the king's reveal, out into Chapter 1 | L |
| 11 | **Balance and the demo build** | Title to the end of Chapter 1, solo, couch and online | M |

### What each step has to solve

- **4. Stage beats.** Stage data run by the simulation, driven by the host, sent to the guest as one new
  kind of event. Never a script in a stage scene: the architecture test forbids it, rightly.
- **5. The big slime.** The gear it takes is a stage prop with no item card (Michael), never a real drop. A
  real one could be grabbed first, and would be saved.
- **6. Inside it.**
  - A wipe in the pit must wake the party inside the slime, but today a checkpoint belongs to the
    stage before the hand-over. So the slime's inside opens Stage 2, with its own checkpoint. The brief
    settles how Stage 1 then ends.
  - Swimming: hold Jump to rise, let go to sink slowly. No new button, so it works on touch (D17).
  - The launch is one host event that places everyone. A shove would not carry: sideways speed dies in
    the air. M7's worst bugs were one player's transition moving the other.
- **7. The pit.** The crowd is only a picture. Anything it throws that can hurt is spawned by the
  simulation.
- **8. The champion.** For now he is an enemy with a lot of health that swallows (Michael): no phases, no missed-grab
  fall, no new attacks. Still to come: his health bar (with no name on it), his end and the sword, the road with the crowd
  in a ring, and the escape. The ring is rows of the pit's crowd behind the lanes, and one row nearer than the lanes along
  the bottom of the screen, which must never hide a knight or a ground marker. His drawn body goes in as a stand-in, as
  simply as it can, because it will be redrawn.

---

## The art, in two rounds

The looks are picked. **Round 2 is the sheets the game uses,** written by the Art lane as each look is picked, since each one
attaches the winner. Slimes, and the champion, are drawn in two layers, a back and a see-through front,
so an elite's item or a swallowed knight fits between. In the order the Builder needs them:

| For step | Sheets |
|---|---|
| 4, 5 | The alien in parts; the crown's shot; the big slime |
| 6, 7 | Inside the slime; the pit's fence, gate and crowd |
| 8 | The champion in parts; the goo |
| 9 | Two parts sheets per knight, on the skeleton the test knight already uses |
| 10 | The king twice, the butler, the castle courtyard and the crashed ship; the big alien, once it has a look |

---

## What Michael decides

| Question | Recommendation | Needed by |
|---|---|---|
| Which of the five aliens steals the crown | The swarm stands in until he decides | Step 10 |
| The crown projected on the wreck *(Proposed)* | Keep: it says what the aliens want without a word | Step 10 |
| How the big slime looks, as part of the background | Pick from the new pictures | After step 8 |
| How the champion's body should change | He says what is wrong with it | After step 8 |
| The robe, the poster, the shopkeeper in the slime, the crowd changing sides *(Proposed)* | Cheap extras. Decide when there is art to look at | Step 7 on |

---

## Risks

1. **Size.** This is the largest build so far. Steps 5, 6 and 8 hold most of it. If one has to shrink, the
   swimming goes first: a floating room that you walk through tells the same joke.
2. **Being swallowed must never bore a solo player.** Step 8 is judged alone first, then with a partner.
3. **M8's Plan 3 was written before any of this.** Netcode re-reads it against the code before Task 106.
