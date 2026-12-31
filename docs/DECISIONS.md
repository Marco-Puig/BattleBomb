# BattleBomb: decisions

What is decided and why, as it stands now. When a decision changes, rewrite its entry; git keeps the
old text. Code and docs cite these numbers, so numbers are never reused. Design detail is in
`GAME_DESIGN.md`, code structure in `ARCHITECTURE.md`.

"Paper" marks a number picked on paper: tune it freely.

## Foundation

## D1: Rebuilt from scratch
The 2019 project is commit `12039a6`, for reference only. Its patterns are mostly what the architecture
rules exist to prevent, so nothing is copied forward unrewritten.

## D2: Unity 6.7 LTS, `6000.7.1f1`
The same version for Michael and Marco, so they can test together.

## D3: Universal Render Pipeline
Keeps mobile viable. Readability never depends on post-processing.

## D4: Story first, many modes by design
Core never assumes story mode. Win and loss, the run's lifecycle and saved progress belong to the mode.
Endless is next; PvP and missions may follow.

## D5: PC and console first, mobile kept viable
That means the Input System, a platform interface, touch-sized targets, and a budget set by the weakest machine.
Every screen built or reworked from now on works on a phone: at 1920 × 1080, text no smaller than 30, anything to tap
at least 120 high with its invisible margin, and nothing that needs a key or a hover. The chest and shop are still too small.
Text starts on Large everywhere (Michael, 25 December 2026); Normal is a choice in Settings, and a page is laid out and judged at Large.

## D6: The plan covers the whole game and changes as we learn
`ROADMAP.md`.

## D7: Logic is tested in EditMode, on a Core that needs no scene
D45 adds the PlayMode suite.

## D8: Assembly definitions enforce the layers
`ARCHITECTURE.md` §1.

## D9: The hook
**Castle Crashers-style co-op combat, Skyrim / Dungeon Defenders-style gear progression, and an endless
loot chase.** Co-op is the frame; combat is simple and responsive; characters are data; elements interact
with the world; gear is why people come back.

## D10: Network-shaped code
Input is commands, simulation is separate from presentation, there are no mutable singletons, players come
from a registry, and the step is fixed. D54 and D58 cash this in.

## D11: Two players on a ground plane with depth
Castle Crashers' space without cloning it: depth, the elemental world and the gear build are our own.

## D12: The loot chase lives in every mode
Tier and loot table are inputs to the generator, never assumptions about story.

## Movement, camera and look

## D13: Free continuous depth in a fixed-width band
Melee is limited in depth, projectiles cross it, and jump is general purpose.

## D14: Shadows show depth, a soft lunge forgives it
Everything casts a hard-edged ground shadow. Attacks lunge softly toward a target within about one lane
unit of depth.

## D15: A 3D world, a fixed side-on camera, 2D characters
The camera slides and zooms, never rotates. Characters are 2D art on one shared rig; an invisible proxy
casts the shadow; sprites sort by depth.

## D16: The art direction
Layered source art, bold outlines, cel shading, Templar proportions, crisp storybook backgrounds with no
fog, haze or glow. An outline marks what a player can touch. Effects have weight. `docs/art/ART_BIBLE.md`.

## D17: One thumb, five verbs
| Verb | Keyboard | Gamepad |
|---|---|---|
| Light (also revive, grab, interact) | J | X |
| Heavy | K | Y |
| Magic | L | B |
| Quick-use | I | RB |
| Jump | Space | A |

No dodge, interact or special button, and never two buttons at once: every verb has to fit on a phone's
right thumb. Menus have their own map (D57).

## D18: The jump is one fixed height
Extra height is always a separate, explicit mechanic (D39's leap).

## Combat

## D19: Rhythm melee, two element sources, equipment is spice
- **Light** is fast and makes space. **Heavy** is slower and cleaves; holding it charges one big hit, the
  only hold in the kit.
- **Combos are button sequences** (`L-L-L`, and `L-L-H` launches), authored as data, never code. The stick
  aims; it never picks the melee combo.
- **Aerials:** jump then Light pops enemies up for a hit or two, short of juggling. Jump then Heavy slams
  where the shadow lands, and is worth its height: half its damage from a tiny hop, all of it from the top of a jump, up to
  double from higher. Both ends are numbers in the kit.
- **Each player has two elements:** the weapon's infusion on hits, the character's own on Magic. Statuses react.
- **Equipment never becomes the meta:** its damage derives from the weapon's, and cooldowns are real.
- *Gear* means armor and weapon. *Equipment* means the worn utility pieces (D27).

## D20: Damage numbers on every hit
They are how a better weapon is felt. Size and off are settings; numbers are presentation only.

## D21: Hitting your partner shoves them and never hurts them
It keeps the couch lively without punishing fighting side by side. A partner in the way never uses up one of a swing's targets.

## D22: Enemies are archetypes × regions × ranks, plus elites
- Four archetypes carry all behaviour: melee grunt, ranged, caster, brute (slow and telegraphed).
- A region skins them with its element, attacks and look, as data. Rank sets the mix; difficulty (D50) scales it.
- **Elites** are rare, visibly armored and tougher, and drop exactly what they wear.
- **Chapter 1's slimes** are one family in three sizes: small grunt, medium ranged, large brute. The
  element is random, with a chance of none, and sets the colour. Purple shows only while a slime grows.

## D23: Drops are shared, and whoever grabs one keeps it
One roll per drop. Chance comes from enemy rank; quality from progress × difficulty × multipliers, with
elites adding 5–10%. A boss always drops an authored signature item above a quality floor.

## D24: Progression never caps
The main difference from Castle Crashers and Dungeon Defenders, which both cap.
- Levels 1–99, then **prestige**: back to level 1 with one permanent stat point. Forever. Each prestige
  makes a level cost 50% more XP than the last did, but for the first few levels, which stay at the least (Pace, below) so that a late climb moves at
  once. That makes the first about 7 Nightmare runs and the tenth 248: meant.
- **A knight keeps only a few pieces of gear through a prestige,** in a special chest at the start, each locked until
  its level is reached again. The climb gets harder every time, so what is saved had better be worth it.
  Three pieces. The rest stays in the shared sack (D51): that knight can never wear it again, the others can.
- **The badge is the reward, not the power.** Ten emblems, one per prestige, each with one, two, then three
  dots (levels 1, 34, 67). Every ten prestiges add a new background, forever, tinted in code.
- **Pace:** two small slimes make a first level and the opening ends near 9. Two Normal runs of the story reach about 40 and 53, one Hard run 65,
  and four or five Nightmare runs 99. Tiers pay 1, 1.5 and 2.25 times XP, and those after Nightmare as much a run as Nightmare.
  The curve: exponent 2.25, base = the story's XP on Normal / 75,000, and no level costs less than 2000, in any cycle, so a kill is never a burst of levels. The base is set again with every chapter (`BALANCE.md` shows it).
- Rejected: XP doubling per level. A bar that never visibly moves feels capped.

## D25: A downed player is revived by their partner
Walk over and press Light. With nobody left to hit, a mashed Light revives too, instead of swinging on. Both down returns to the last checkpoint; solo, going down ends the attempt.
If the last enemy falls after them, the fight is won: they stand up where they lie, on the least a revive gives.
D31 is how the revive plays, D53 what happens meanwhile.

## D26: No block
Defence is the armor stat and moving well. The thumb budget (D17) has no room for a sixth verb. Heavy is
on watch for the same reason. So Jump always answers: it is remembered during a swing, and ends a charge or the recovery of a
Light or Heavy. It never cuts a cast, a slam or a swing before it hits.

## D27: Two passive equipment slots
No turrets or placed objects, no items that gate the story, and bows are weapons. Potions are instant use.
Some pieces carry an active, fired from D37's slot. A new piece takes the empty slot, else the one last chosen on the hero panel.

## D28: Enemies fight like a crowd, not a queue
- One melee attacker per player at a time (paper); the rest circle at a hover ring. The brute never waits.
- Melee backs off after a hit. Archers and casters drift in depth and scatter when dived, and never seek
  the player's depth. Every enemy has its own seed, so none move in lockstep.
- Later, if wanted: enemies reacting to the player's swings.

## D29: Reviving takes skill
How well you do it sets the health restored. D31 is the current form.

## D30: Loot is looked at, then taken
Walking over a drop shows its stats, and Light takes it into the sack. Auto-equip is a setting, off by default: it
fills an empty slot or puts on a better one of the same item, and never swaps a build away.

## D31: The heartbeat revive
A heartbeat pulses over the downed partner every 45 steps. A press on the beat is worth 2.0 progress; a
rushed press (within 15 steps of the last) 0.5. Average accuracy sets the health, 25% to 65%. Sixty quiet
steps drain a chunk, and an empty bar drops the channel. Mashing is fast and poor, rhythm slow and rich.
A hit on the reviver takes 2 of the 10 it needs, not everything (`_reviveLostToHit`; 10 is how it was). A default from the
bots, which wiped 15 times in 30 instead of 25: Michael can turn it back.

## Stats, loot and gear

## D32: Four base stats, one point per level
Strength +1% weapon damage, HP +5, Mana +5, Speed +0.5% per point (paper). Speed has a hard cap; points
past it shrink slows by 2% each, up to 75%. Prestige resets the points. Gear rolls direct stats, never attributes.

## D33: One quality ladder
**Nothing < Battlescarred < Rusty < Torn < Clean < Shiny < Pristine < Legendary < Mythical.**
- A rank sets the stat budget, the affix count (3–4 at the top) and the upgrade capacity.
- **Godly** is reserved above Mythical for a later release. Never name the top rank in code: derive it from
  `QualityTable.RankCount`.
- Sell value is 2^rank. Materials ("Steel", "Leather") are flavour. Colours: `Gameplay/Loot/QualityColors.cs`.

## D34: Five gear slots
Helmet, Chest, Boots, Weapon, Pet. Weapon classes are Sword and Bow; a class is data. Pets come as
attackers, stat pets and uniques; only stat pets are built.

## D35: Rolled affixes that never change, plus capacity to invest
- Weapons always have damage and speed; armor always has Defence and Weight, which rise together, so
  weight is the price of defence. Defence adds across pieces: about 70% for a full tank, 30% for a light build.
- Affixes roll at the drop and never change. Capacity to upgrade grows with quality (D44).
- One generator makes everything, equipment included.

## D36: Gear has a required level
From where it dropped. A stage's stamp follows the level a lone knight arrives with, a little under, so its first drop can be worn: 1, 8, 25 and 35
in Chapter 1. It also sets the price and what the difficulty page suggests. What a prestige keeps (D24) is locked by it again.

## D37: One quick-use slot
Holds a consumable or a worn piece with an active; a potion picked up goes in while it is empty, and one for health replaces one for mana
that came there the same way. What a player chose stays. Actives deal damage derived from the weapon and have real cooldowns.

## Elements and magic

## D38: An element is an asset, never an enum entry
Core knows ids, never names. Burn deals about 50% of the hit that applied it over 3 s; a new hit refreshes
it and the stronger source wins, so gear scales statuses with no second tuning axis.

## D39: Magic is one button with three casts
| Input | Cast | Mana (paper) |
|---|---|---|
| Press | The element's signature (D46) | 20 |
| Stick down + press | Aura: a circle around you | 45 |
| Press in the air | Leap: a second jump that hits below, once per airborne | 15 |

Pool 100, about 1 per second back. Magic damage is character base × gear; Strength never touches it. Stick
up is left free on purpose. No charged casts.

## D40: Statuses work both ways, and the same element cancels
Enemies status players too. Matching elements halve elemental damage and block the status; weapon damage is
untouched. Defence reduces hits. Elemental Resistance reduces an element's damage and shortens its statuses.

## D41: Reactions are built, and the pairs are still to pick
The system works and its table is empty until Michael and Marco choose pairs for this roster. A stage's
climate multiplies an element's damage for everyone, enemies included.

## D46: Fire, Ice, Earth, Air
| Element | Signature cast | On hit |
|---|---|---|
| Fire | Mid-range line along the ground | Burn |
| Ice | Long-range, low damage, drawn as a wave of spikes; one lane | Chill (working name): slowed; a weapon's roll sets how long |
| Earth | Short rock wall that erupts and falls | Stun; infusion gives the wielder crit chance |
| Air | Mid-range gust that launches | Launch; infusion gives the wielder knockback |

The cast belongs to the element, not the hero. Fire, Earth and Air are limited in depth like melee; crossing
depth is the bow's identity. Earth's and Air's infusions are provisional.

## D63: Power you can see
- Magic Range extends the cast on a slowing curve up to a ceiling, and the drawing always matches the real
  reach. Ice gains range, never width.
- **Spells evolve**: five looks per element, by the equipped weapon's quality rank. `docs/art/EFFECTS.md`, "Evolutions".
- Intensity rises to a ceiling: never bury the screen or choke a phone. Glow stays open for later.
- Prestige shows on the badge (D24), never on spells.

## The loot loop

## D42: The inventory is a place, not a button
You open it at **the chest**, in checkpoint rooms. Solo it fills the screen and pauses; on the couch it takes
the opener's half while the other plays on; online see D60. The sack is a grid with every action beside it;
the hero panel has stats and the worn loadout.

## D43: Selling is the only source of money
- Enemies never drop coins: a flat drop means nothing in a game without a cap. An item sells for half its
  value, which grows with rank × required level.
- **Shopkeepers** buy anything and sell potions and a rack of four rolled pieces. The counter has a Buy and
  a Sell side, and no hero panel. They greet a knight with a random joke or a friendly line, out of about a hundred.
- **The sack holds 200**; consumables stack to 5. Auto-sell at the cap is a setting and takes the
  worst unlocked item. Locks are absolute.
- **"Clear the junk"** sells everything unlocked below a chosen rank, up to Clean at most, because it has
  no confirmation. It spares consumables.

## D44: Deepen or gamble
- **Upgrade:** a capacity point raises a stat the item already has by about 8%. The price doubles with each
  point spent on that item. Worn gear is upgraded where it is worn.
- **Combine:** two of the same item at the same rank become one fresh roll, with a 2% chance of the next
  rank. Combine all, on Magic, repeats it, and a promoted piece leaves the pile. Locked items refuse.

## Testing and rendering

## D45: PlayMode smoke tests
They boot the real scene and walk the loop with two players, because M4's and M5's only bugs were wiring
that a green EditMode suite could not see.

## D47: Characters are 2D billboards
The simulation does not know. The ground shadow matters more for it.

## Chapters and saves

## D48: Chapters are stages, streamed through checkpoint rooms
- **The goal is something you move toward, never something you defend.**
- A chapter is an ordered list of 5–10 minute stages. A stage scene holds geometry and markers only; the
  stage's data asset holds the game. Endless will generate the same `StageSpec`.
- The Gameplay scene never reboots. The next stage loads behind the checkpoint room's door, so no loading
  screen shows. A room may close a stage or open the next one.
- Stage select becomes a map when its art exists.

## D49: A wipe keeps everything you earned
Loot, XP and money stay; enemies since the last chest come back. Quitting mid-stage resumes by the same rule.
Reaching a chest room that becomes the wipe point (D53) gives everyone full health and mana: a wipe did, so arriving hurt was worse than dying.

## D50: Difficulty tiers, shown by name only
Normal, Hard, Nightmare, and beyond it three more (Nightmare 2, 3 and 4 until Michael names them), each a different fight: in the first the groups
arrive two at a time, in the next one of every group is a size bigger, in the last both. A tier is a row: enemy stats, enemy level, loot progress, and how the groups come. Chapter N opens when N−1 is beaten on any tier;
the next tier of a chapter opens when it is beaten on the one below. The numbers never show in the shipped game.

## D51: One save per machine, shared by the couch
No profiles. The sack, wallet and settings belong to the save. XP, level, prestige and the worn loadout
belong to the character. Nothing launches above the save's unlocks.

## D52: The save model is in Core, the store behind the platform
Versioned: older saves migrate, newer ones refuse to load. Items save by id and rolled values. Autosave on
entering a room, finishing a stage, closing a chest and quitting, so a crash costs what a wipe costs.

## D53: A downed partner stays where they fell
Nothing moves the body: not the arena's edge, not a shove. While anyone is down, rooms do not become the
wipe point, and reaching a room revives nobody. Pressing on alone really is leaving your partner behind.

## D64: Stars circle a downed player
Later: the sack while down, to sell and sort only, closing as a rescue starts.

## Release

## D54: Steam Early Access on PC, with online co-op
Four heroes, two chapters with bosses on every tier, and Endless. No launch date: a milestone finishes when
it is right. Online came before content, because adding it late means rebuilding every boss, effect and menu.

## D55: AI art and music first, always recorded
- AI drafts ship, disclosed on Steam from the day the store page goes up. Whether to redraw by hand or hire
  an artist is decided with Marco when an Early Access build is ready.
- Every asset's origin is recorded by its folder (`AI/` or `Hand/`), its filename (`__ai_v1`) and
  `docs/art/MANIFEST.csv`. The game references slots, never files, so a redraw is one re-pointed entry.
  A slot is swapped whole: a character's parts change together.
- Sound effects come from a licensed library.
- `ArtManifestTests` fails when Unity holds art that no row covers.

## D56: The story is Castle Crashers-thin
- A goal, four heroes, regions and bosses. No dialogue or cutscene system: a story beat is a scripted stage
  event owned by the simulation, and the player keeps control.
- **Michael and Marco write the story; Claude invents no lore.** It asks, records and builds.
- The heroes are Ash (Fire), Quake (Earth), Frost (Ice) and Gust (Air). The tone is never serious, and
  fights, readability and loot stay straight.
- The prelude is the game's opening and its tutorial. `docs/world/`.

## D57: Menus and seats
| Role | Gamepad | Keyboard |
|---|---|---|
| Navigate | Left stick, D-pad | WASD, arrows |
| Confirm | A | Enter, Space |
| Back | B | Esc, one level at a time |
| Sell the stack (Combine all, mid-pick) | X | J |
| Lock or unlock | Y | K |
| Switch tab or side | LB / RB | Q / E |
| Pause; inside a menu, leave it | Start | Esc, outside menus |

- Menus have their own action map. No two buttons do the same job, and X and Y are only shortcuts for
  things reachable by pointing, so touch stays possible. X sells instantly; the lock is the safety.
- The results screen closes only with A (or its button), after every button is up and ¾ s has passed.
  A guest may leave it before the host, whose results stay up.
  Start starts the game at the title. A button held across a scene change is not a press.
- **The five fight buttons can be changed**, for controller and keyboard each, for everyone on the machine. A button another
  action has is swapped. Moving, Pause and the menus' buttons never change, so nobody can lock themselves out.
- **Seats:** Player 2 owns the device they joined with, Player 1 every other one. With Player 1 alone in a chest room, a press on a
  device they are not playing with is a friend asking to join (D59). A controller that sleeps
  keeps its seat. Prompts show the device last pressed, in Kenney's button pictures:
  PlayStation's on a PlayStation pad, Xbox's on every other. A key with a word on it is drawn by name.

## Online

`NETCODE.md` is how it works.

## D58: The host runs the game, over our own thin layer
The guest sends commands; the host sends snapshots and events. It needs no identical maths on two PCs, and
the host's game plays exactly as it does alone. The transport sits behind the platform layer: Steam through
Steamworks.NET today, something free and cross-platform for mobile later. Nothing above it may assume Steam.
Rejected: lockstep, rollback, Netcode for GameObjects, Photon. FishNet is the fallback.

## D59: Two players, any shape
Solo, a couch pair, or one player on each of two PCs. A friend joins at character select or a checkpoint
room; a request mid-fight waits for the next room. A solo game is open to friends by default, with a setting
to close it. The host's save decides what can launch.
The two never play the same knight, on a couch or online. The host's pick stands; whoever joins picks from the rest.

## D60: Nothing pauses online
Every screen opens full size on its own player's display while the world goes on. The host drives the shared
moments: launching, leaving results, chapter select.

## D61: The host holds the guest's gear during a run
The guest keeps all loot, money, XP and chapter credit, written to their own save at each autosave moment. If
the host drops, the guest keeps everything up to the last one. If the guest leaves, the host plays on alone.

## D62: The guest's own hero is predicted
Moving, jumping and starting an attack react at once on the guest's PC, then correct to the host. Hits,
damage and enemies come from the host.

## Open
- **Reaction pairs** (D41), the attack for **pets**, **Godly** (D33): Michael and Marco.
- **Proposed after the reviews of 24 December, Michael's to settle:** with two players an elite and the boss drop a piece for each (`_paysEach`,
  built, off; Hard has to get tougher first); a far weaker partner never does or survives less than half of what their friend does; levels 1 to 65
  cost the same after every prestige, so gear comes back as fast the tenth time; a twist for each run of a beaten difficulty; life steal
  slows toward a ceiling (6% proposed, 100% today). The rules already on trial are in `SYSTEMS.md`.
- **O2, Git LFS:** not used. Commit hero binaries rarely, keep one high-resolution source per asset. Turn
  it on when an asset wants more than 50 MB or the repo's pack grows by about 500 MB (from 1.51 GiB).
