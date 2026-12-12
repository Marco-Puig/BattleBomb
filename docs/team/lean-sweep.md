# The one-time lean sweep

Michael's lean rule (CLAUDE.md, "Lean codebase") asks for one sweep of the existing code. The
inventory is mechanical: `python scripts/find_duplicates.py` (19 pairs left after batch 1) and
`python scripts/find_unused.py`. Judge only what they flag, plus rule 6's one known structural case.
Each batch is its own DONE:
- both test modes green and a short smoke run;
- `line_budget.py --tighten` run;
- lines before and after per folder;
- the list of merges and deletions.

Behaviour must not change. Each batch's limit is changed lines; past it, stop and report.

**Batch 1b: the test setup that is still repeated** (limit 400 changed lines; after the tavern).
- The body-takeover block (about 9 places; `ChapterLoopSmokeTests.Drive` does it), the arena-quieting
  block (about 7), and the host-with-a-guest launch in OnlineHost, OnlineMenu and OnlineJoin each move
  into `SmokeFixture`.
- Still flagged: LootLoop's two `Counted`, LootTests' two `Find…State`, and one pair each in
  FrontendStateTests and SeatInputTests.

**Batch 2: runtime duplicates** (limit 400). Each pair below is judged and then merged, or left with
a one-line reason:
- `EnemyActor`/`TrainingDummy` `OnEnable`/`OnDisable`, and `ApplySeparation` (`CharacterActor`/`EnemyActor`);
- `CharacterActor.PhaseLootGrab`/`PhaseInteract`;
- the three transports' `TryReceive`;
- `HitRecord` (Core) against `HitEvent` (Gameplay): one struct or two?
- `LootHud`/`ReviveHud` `OnEnable` and `DrawLine`/`DrawLabel`;
- `JunkBar`/`RackRow` `PinRight`, and `ItemCell.Inset`/`UiBuild.Stretch`;
- the driver hook-ups repeated in `ImpactFx`/`SpikeWaveFx`, `HeroPuppet`/`HitFlash`/`EnemyVisual`
  and `ProjectileVisuals`/`PlayerHealthBars`.

**Batch 3: unused code** (limit 200).
- Delete `ChestScreen`'s `Abbreviate`, `DetailFor`, `LabelFor` and `AppendStat`.
- `PlayerInventory.RequestQuickEquipment` is unused. If D37's quick-use slot has another way in,
  delete it; if not, it is unbuilt, so say so.
- `TryPrestige` stays: prestige is locked (D24), and its missing way in is on the M9 backlog.

**Batch 4: one signature-cast system** (rule 6). Part 0 approved 2026-12-11; after D63a-2, as two DONEs.
- **4a, the builder:** `CastFxBuilder`'s 17 makers become one. The four prefabs come out identical.
- **4b, the effects:** `SignatureFx` becomes the only class, playing a list of layers kept in each element's
  prefab. Fire's, Earth's, Air's and Ice's classes go, and Ice's tests join the other three's.
- Limit for both: 650 added .cs lines, at least 800 net removed.
- Ice's spikes run on the cast's clock instead of following the bolt; a hit still ends the row. Every
  element's unplaced pieces wait while a solo game is paused, as Ice's do.

**Batch 5: comments** (rule 8; limit 300, comment lines only).
- Remove dated notes ("Michael, 2026-…"), task and handoff references ("HANDOFF-M8 Task 99"), and
  any "used to" or "no longer" history.
- D-number references stay: they point at the authority, not at the past.

**Batch 6: assets** (Art lane, with the manifest).
- `find_unused.py`'s asset list: `Art/Low_Swordman`'s remaining controllers, prefab, psd and shield;
  `Art/Sprites/Characters/Templar Knight` (source art kept on purpose under D16; it belongs in
  `ArtSource/`, out of Unity's import); the cut hand poses and `fire-spark` that no puppet uses;
  `ChapterSelect_Earth.png`.
- The fonts are a false positive: code finds them by name.

**Docs** (orchestrator).
- Delete each plan, handoff and pass sheet when its work closes. Next: `ROADMAP.md`'s finished
  sections.
- Lane files trim to open work at each lane's next wake.
