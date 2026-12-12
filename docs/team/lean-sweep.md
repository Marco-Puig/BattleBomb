# The one-time lean sweep

Michael's lean rule (CLAUDE.md, "Lean codebase") asks for one sweep of the existing code. The
inventory is mechanical: `python scripts/find_duplicates.py` (16 pairs left after batch 1b) and
`python scripts/find_unused.py`. Judge only what they flag, plus rule 6's one known structural case.
Each batch is its own DONE:
- both test modes green and a short smoke run;
- `line_budget.py --tighten` run;
- lines before and after per folder;
- the list of merges and deletions.

Behaviour must not change. Each batch's limit is added lines; past it, stop and report.

**Batch 2: runtime duplicates.** Part 0 approved 2026-12-11, as two DONEs. Each removes more than it adds.
- **2a, the simulation** (190 added). Enemies and dummies share one base class, `SimTarget`, which replaces
  `ISimTarget`. One copy each of the nudge, the knockback launch, the teleport check, the claim on Light and
  the transports' `TryReceive`. `HitRecord` and `HitEvent` stay two: Core can't hold live components.
  Also `Online_the_hosts_menu_stands_the_host_still_and_the_world_runs_on`, which passes with the host's
  controls disconnected: close the menu with the stick held and check that the host walks.
- **2b, the displays** (180 added). One `SimulationDriver.Find` for every "find the driver" block, one
  `HitObserver` for the displays that listen for hits, and one copy each of the HUDs' text drawing,
  `PinRight` and `Inset`. `SpikeWaveFx` waits for 4b, which deletes it.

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

**Docs** (orchestrator). Delete each plan, handoff and pass sheet when its work closes. Lane files trim to
open work at each lane's next wake.
