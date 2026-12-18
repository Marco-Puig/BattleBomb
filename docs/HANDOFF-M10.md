# M10: building Chapter 1 and the prelude

The order of work for `docs/world/CHAPTER_1.md` and `docs/world/PRELUDE_NOTES.md`; what the enemies
need drawn is in `docs/world/ENEMY_ART_BRIEF.md`. Kept by the orchestrator; deleted when M10 closes.
**Not started: it waits for Michael's go.**

**What may be built:** what Chapter 1 marks *Yours*. Anything it marks *Proposed* waits for a yes (the
table under "What Michael decides").

**Why now, before M8 and M9 close:** M8's next task is a sitting with Michael and Marco (105), so the
Builder is free, and M9's enemy and hero art was waiting for exactly this story. M8 goes first again
the moment that sitting is done. The network code from its first two plans is in, so every step below
is built for two networked players from its first day.

---

## How it runs

1. **Grey shapes first, art second.** Each step is playable with plain shapes, so the fun is judged
   before anyone draws for it. Art drops in later without touching the rules.
2. **One step at a time,** one brief each (lean rules 1–8, named files, a line limit), both test modes
   green with two players, then committed.
3. **The art runs alongside** and never blocks a step.
4. **Michael judges feel** from a short checklist, at the points marked ★.

## What already works and needs only data

Four elements with matchups in both directions, a neutral climate, waves, gates, checkpoint rooms,
three stages in a chapter, enemies authored per element, a forced signature item, and four heroes as far
as the rules go (they would all look the same).

---

## The Builder's steps

| # | Step | What you can do at the end | Size |
|---|---|---|---|
| 1 | **Jumping dodges** ★ | Jump over a slam. Today you cannot: an enemy hit reaches 2.5 units up and a jump peaks at 1.6, so D17's "evasion is jump" is not true in the game | S |
| 2 | **One slime** | Fight small, medium and large slimes of any element or none, from two pieces of data: size sets health, reach, spacing and job; element sets the matchup and the colour | M |
| 3 | **Growing and splitting** ★ | Watch a slime go up a size mid-fight, and a large one come apart into two | M |
| 4 | **Stage beats** | The alien stands on the well, shoots a slime bigger, sees you and runs. The same system later plays every beat in the prelude | L |
| 5 | **The big slime** ★ | Walk toward godly-looking gear and lose it. It grows through the stage, then blocks the road and becomes the way out | L |
| 6 | **Inside it, and the launch** ★ | Swim to the chest and the shop, then get fired out, both players in one shot | L |
| 7 | **The pit** | Waves with a crowd watching; the last large slime flattens the gate | S |
| 8 | **The champion** ★ | Dodge the grab by lane and the slam by jump; get swallowed, mash out or be rescued; take Balon's Sword | L |
| 9 | **Four knights** | Pick Ash, Quake, Frost or Gust, each with their own look | M |
| 10 | **The prelude** ★ | Village tutorial, castle, the king's reveal, out into Chapter 1 | L |
| 11 | **Balance and the demo build** | Title to the end of Chapter 1, solo, couch and online | M |

Steps 1–3 need no drawing and no new story answer. Steps 9 and 10 need their art.

### What each step has to solve

- **2. One slime.** Enemies have no body size today: hits test a point, spacing uses one constant, and
  `EnemyVisual` hard-codes a shape per archetype. Replace `EnemyVisual` with a drawn card that stays the
  only thing tinting an enemy (two would flicker). Slimes are drawn in greys and tinted in the game, so
  five colourings cost one drawing. The element is rolled when a slime appears, by the host, and the guest
  is told: today an enemy's element is fixed by its data file.
- **3. Growing and splitting.** A guest builds an enemy once, so a slime never changes size under the same
  id: the old one leaves and the new one takes its place. The gate opens when nobody is left, so the new
  ones are counted before the old one goes. One slime pays XP and loot once, however often it splits.
- **4. Stage beats.** Stage data run by the simulation, driven by the host, sent to the guest as one new
  kind of event. Never a script in a stage scene: the architecture test forbids it, rightly.
- **5. The big slime.** The gear it takes is a stage prop that shows a loot glow and an item card, never a
  real drop. A real one could be grabbed first, and would be saved.
- **6. Inside it.**
  - A wipe in the pit must wake the party inside the slime, but today a checkpoint belongs to the
    stage before the hand-over. So the slime's inside opens Stage 2, with its own checkpoint. The brief
    settles how Stage 1 then ends.
  - Swimming: hold Jump to rise, let go to sink slowly. No new button, so it works on touch (D17).
  - The launch is one host event that places everyone. A shove would not carry: sideways speed dies in
    the air. M7's worst bugs were one player's transition moving the other.
- **7. The pit.** The crowd is only a picture. Anything it throws that can hurt is spawned by the
  simulation.
- **8. The champion.** No boss exists yet: this adds a boss health bar, more than one attack per enemy,
  and the swallowed state. A swallowed knight cannot be hit, targeted or pushed, and the guest sees it.
  Chapter 2's boss reuses all of it as data.

---

## The art, in two rounds

**Round 1: the looks (now).** Fourteen pictures, steps 66–79 of `ArtSource/GPT_PROMPTS.md`. Most are
menus to pick from. They settle the slime, how it shows its element, the champion, the crown, the alien,
the four knights, three places, and the king with his butler. Balon's Sword and three more of Michael's
2019 swords are real game art already.

**Round 2: the sheets the game uses,** written by the Art lane as each look is picked, since each one
attaches the winner. Slimes, and the champion, are drawn in two layers, a back and a see-through front,
so an elite's item or a swallowed knight fits between. In the order the Builder needs them:

| For step | Sheets |
|---|---|
| 2, 3 | Slime bodies at three sizes, faces, element markers; the crown's shot |
| 4, 5 | The alien in parts; the village kit, with houses that can be taken away; the big slime |
| 6, 7 | Inside the slime; the pit's fence, gate and crowd |
| 8 | The champion in parts; the goo |
| 9 | Two parts sheets per knight, on the skeleton the test knight already uses |
| 10 | The king twice, the butler, the castle courtyard and the crashed ship; the big alien, once it has a look |

---

## What Michael decides

| Question | Recommendation | Needed by |
|---|---|---|
| The looks, and three of the enemy brief's questions with them: what an alien is, bigger or more muscular, colour alone or a small shape too | Pick from the Round 1 pictures | As they come |
| Do slimes split, and do small ones merge? *(Proposed)* | Split, yes. Try merging in grey shapes and judge it by playing | Step 3 |
| Does the gear the big slime takes show its item card? *(Proposed)* | Yes, and call it Mythical, not Godly: Godly is not in Early Access, so the demo would promise something nobody can get | Step 5 |
| The crown projected on the wreck *(Proposed)* | Keep: it says what the aliens want without a word | Step 4 |
| The ticket booth after the pit *(Proposed)* | Keep: Stage 2 has to end in a checkpoint room anyway | Step 7 |
| The wall of buffed slimes that covers the alien's escape *(Proposed)* | Keep: it stops a fast player catching the alien | Step 8 |
| The robe, the poster, the shopkeeper in the slime, the crowd changing sides, elites with their item inside *(Proposed)* | Cheap extras. Decide when there is art to look at | Step 7 on |
| Is the champion called Balon, and does it have no element? *(Proposed: none)* | No element: with one, it would shrug off half of one knight's magic | Step 8 |

---

## Risks

1. **Size.** This is the largest build so far. Steps 5, 6 and 8 hold most of it. If one has to shrink, the
   swimming goes first: a floating room that you walk through tells the same joke.
2. **Being swallowed must never bore a solo player.** Step 8 is judged alone first, then with a partner.
3. **M8's Plan 3 was written before any of this.** Netcode re-reads it against the code before Task 106.
