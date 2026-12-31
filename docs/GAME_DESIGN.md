# BattleBomb: game design

What the game is and how its parts fit. `DECISIONS.md` holds the exact rulings and why (D numbers).

## 1. Vision

> Castle Crashers-style co-op combat, Skyrim / Dungeon Defenders-style gear progression, and an
> endless loot chase. (D9)

| From Castle Crashers | From Dungeon Defenders | Our own |
|---|---|---|
| Side-on co-op brawling that anyone can pick up | Loot that rolls, gets upgraded and never runs out | Depth as a real axis, read by shadows |
| Short button combos, launchers, magic on one button | A build made in gear and stats, not in button skill | Two elements per player that can react |
| A thin, silly story told while you play | Difficulty tiers worth replaying | Levels that never cap |
| Four knights who differ by element | A calm place between fights to sort loot | Friends dropping in online |

**Pillars**

1. **Combat is simple and responsive.** A proposal that adds inputs or rules to a fight usually loses.
2. **Depth lives in gear.** Finding gear is exciting without making combat complicated.
3. **Characters are data.** They play alike and look different. A new hero, enemy or weapon is assets and numbers.
4. **Co-op is the frame.** Two players, from the first line of code.
5. **Every space earns twice.** Chapters are replayed at higher tiers.

**The loop:** fight through a stage → grab what drops → reach a checkpoint room → open the chest to equip, sell,
upgrade or gamble → fight on, stronger → beat the chapter → play it on a harder tier for better loot.

## 2. Combat

### 2.1 Space
A side-on ground plane. Left and right cross the level; up and down move within a depth band whose width
never changes. Depth has its own position, velocity and reach tests. Folding it into height is how the 2019
build failed.

### 2.2 Reach
Melee is limited in depth. Projectiles cross it freely, and pay for that in damage or pace. The tolerance is
about one lane unit, and attacks lunge softly, so a near miss becomes a hit.

### 2.3 Legibility
Hard-edged ground shadows under every character, enemy and object tell the player where things stand. No HUD
element does that job, and no background may compete with the shadows.

### 2.4 Feel
Skill is timing, left-right spacing and using abilities, not fine depth alignment, which touch controls
could not manage. The numbers in `Assets/_BattleBomb/Data/Combat/` are a baseline Michael approved by playing;
tune them against finished art and enemies. Defence is moving well and the armor stat.

The five verbs, the combos and the casts: D17, D19, D39.

## 3. Heroes

Ash (Fire), Quake (Earth), Frost (Ice), Gust (Air). They share one ability framework and the same slots, and
differ in element, look, animation and small tuning values. A design that needs a script for one character is wrong.

## 4. Elements

```
base damage → attacker's element → defender's resistance → the stage's climate → gear and stats → damage
```

Each player has two elements: the weapon's infusion on hits, and their own on Magic. One player can combine
them alone; a partner adds a third. The roster and casts: D46. Statuses, resistance, climate: D38, D40, D41.

## 5. Gear and progression

The reason people come back. Depth here is meant to be large, unlike in combat.

### 5.1 Quality
**Nothing < Battlescarred < Rusty < Torn < Clean < Shiny < Pristine < Legendary < Mythical**, with Godly to
come. A rank sets the stat budget, the number of affixes and the room to upgrade. Progress and difficulty push
drops up the ladder. Weapons start with plain names; boss drops and later finds get names of their own.

### 5.2 Stats
- **The hero's**, bought with points: Strength, HP, Mana, Speed (D32).
- **Core stats on gear:** damage and swing speed (a bow: draw and shot speed); Defence and Weight on armor.
- **Affixes:** Crit Chance, Crit Damage, Life Steal, Max HP, Max Mana, Mana Regen, Reduced Weight, Knockback
  Power, Magic Damage, Magic Range, Elemental Resistance (per element), Weapon Infusion.

### 5.3 Generation
```
drop context → rank → kind → definition → core rolls → affix rolls → required level → item
```
Pure Core logic, the same in every mode, and the most valuable thing to test: a loot bug is subtle and
destroys trust in the chase.

### 5.4 Drops
A drop pops from the body with a small bounce: its own picture over a small shadow, stained and dull when it
is poor, rich and shining when it is fine, with no frame and no glow (it only turned the sand yellow). Walking over it shows its card; Light takes it with a quick grab, never
a swing. A full sack refuses it with a red X and a 200/200 flash. Who gets it and how good it is: D23.

### 5.5 Growing stronger
Gear is the big lever, levels are the endless one (D24). Power shows in the reach of magic, the look of the
spell, and damage numbers without a ceiling (D63).

### 5.6 The chest and the shop
Every drop ends worn and upgraded, sold, or combined. Selling junk pays for improving the piece you keep, and
duplicates tempt you to gamble (D42–D44).

## 6. Enemies and bosses

| Archetype | The pressure it puts on you |
|---|---|
| Melee grunt | Limited in depth like you; crowds you into moving |
| Ranged | Crosses depth; punishes standing still |
| Caster | Slow, hard elemental hits with long warnings: kill it first |
| Brute | Slow and telegraphed; dodged by a jump or by depth |

Regions skin them, ranks mix them, tiers scale them, elites wear what they drop (D22). They fight as a crowd (D28).
**Bosses** mix attacks dodged by jumping with attacks dodged by depth, each has a twist of its own, and each
drops a signature item. Chapter 1: the slimes, and the champion.

## 7. Co-op

Two players on a couch or online. The camera frames both, so a fight must stay readable when they separate.
Difficulty scales with player count. Hitting your partner shoves them (D21), a downed one is revived with a
heartbeat (D31), and drops belong to whoever grabs them. On the couch Player 2 can sit down in any chest room and stop playing from the pause menu, and the
results count what the two did to each other. Online: D58–D62 and `NETCODE.md`.

## 8. Modes

**Story** in chapters, replayed on six tiers (D50). **Endless** is in Early Access: generated, escalating, needs no
story. PvP and missions may come later. Tier and loot table are inputs to an encounter, never baked into a chapter.
Chapters, stages, the wipe and the save: D48–D53.

## 9. Story

Thin, silly, told while you play (D56). `docs/world/STORY.md` and `docs/world/CHAPTER_1.md`.

## 10. Not now

Mobile and console builds (kept viable), PvP, missions, daily rewards, any monetisation beyond the price.
