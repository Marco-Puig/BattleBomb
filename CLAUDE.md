# BattleBomb

Unity 6.5 LTS (`6000.5.8f1`) + URP, 3D project. A side-on co-op action-RPG brawler with elemental
combat and a loot chase. Built for PC/console, kept viable for mobile.

This file is the working brief. The three documents in `docs/` are the authority behind it:

| Document | Holds |
|---|---|
| `docs/DECISIONS.md` | Locked decisions (D1…D16) and their reasoning. **Wins any disagreement.** |
| `docs/GAME_DESIGN.md` | Pillars, combat, elements, roster, milestones M0–M9. |
| `docs/ARCHITECTURE.md` | Assemblies, layering rules, Core's constraints, testing, conventions. |
| `docs/ROADMAP.md` | The plan from M7 to Steam Early Access: milestones, parallel tracks, decisions due. |

Read the relevant document before proposing anything structural. Do not re-litigate a locked decision
without saying which one and why.

---

## Branches

- **`main`**: current work, the Unity 6 rebuild. `Redo`, where the rebuild began, is merged into it
  and retired. Its local branch was deleted on 2026-12-10, and `origin/Redo` still exists on GitHub.
- **The 2019 project** is commit `12039a6`, in `main`'s history. **Reference only.** Never copy a file
  forward without rewriting it to the architecture rules; the patterns it demonstrates are largely the
  ones those rules exist to prevent.

---

## Layout

```
Assets/_BattleBomb/
├── Core/            BattleBomb.Core             ← depends on nothing of ours
├── Gameplay/        BattleBomb.Gameplay         → Core, Platform
├── Presentation/    BattleBomb.Presentation     → Core, Gameplay  (read-only)
├── UI/              BattleBomb.UI               → Core, Gameplay  (read-only)
├── Platform/        BattleBomb.Platform         → Core
├── Data/            authored assets, no code
├── Editor/          BattleBomb.Editor           → everything
└── Tests/EditMode/  BattleBomb.Tests.EditMode
```

Dependency direction is one-way and enforced by `ArchitectureFitnessTests`. If Core needs to
reference Gameplay, the design is inverted.

---

## The rules that matter most

1. **Core is pure.** No `MonoBehaviour`, `ScriptableObject`, `GameObject`, `SceneManager`,
   `Resources`, `Time.*`, coroutines, or Unity `Random`. Every Core type must be constructible from a
   plain unit test with no scene loaded. `UnityEngine` value types (`Vector2`, `Mathf`) are fine.
2. **Gameplay owns state; Presentation and UI observe it.** Nothing gameplay-relevant may live only
   in an Animator, a particle system, or a UI field. A hitbox that exists because an animation state
   entered is a bug.
3. **Input is commands, never polling.** Devices become `PlayerCommand` structs, and only
   `InputSystemCommandSource`, with the `SeatInput` it owns, touches a device. No
   `Input.GetKey`/`GetAxis`/`GetButton` anywhere.
4. **Players come from `PlayerRegistry`.** `FindGameObjectWithTag("Player")` is forbidden — it cannot
   express two local players, let alone a remote one.
5. **Data is authored as assets, consumed as plain structs.** ScriptableObject is an authoring
   format; Core sees the `.ToRuntime()` struct. A new character is data, never a new C# class.
6. **Steamworks sits behind `IPlatformServices`.** A build with it entirely absent must compile and
   run — `NullPlatformServices` is the default.
7. **`[SerializeField] private`, never public fields.** No singletons holding mutable game state.

---

## Lean codebase: a standing rule, equal in weight to making features work

Michael, 2026-12-11. The concern is duplication more than line counts: a new function written when
a nearly identical one already exists.

**Before writing**
1. **Reuse before writing.** Before adding a function, type, component, shader, state or helper,
   search for one that does nearly that job and report it (file:line). If one exists, extend it.
   If two near-duplicates exist, merge them in this change.
2. **Part 0 for any change over ~50 lines:** what exists that it touches, what it reuses, what it
   deletes, and the expected net lines per folder. Then build.

**While writing**
3. **A fix or refactor replaces the old version.** Delete the old code and everything that selects
   it (flags, fallbacks, shims, compatibility paths). Never keep both.
4. **Nothing kept "in case".** Git keeps history: no archives, no backup copies, no commented-out
   code, no unused parameters or options.
5. **Delete code nothing uses,** with its tests, without asking. (A locked decision's feature whose
   UI has not arrived yet is unbuilt, not unused: say so instead of deleting it.)
6. **One system per job.** Enemies, players, weapons, effects, pickups, stages and screens share
   their common behaviour through one data-driven implementation, never copies with small edits.
   A new enemy, weapon or effect is mostly data.
7. **A fix extends the nearest existing test,** not a new test file. Tests are deleted with the
   code they cover. A change adds no more test lines than code lines, unless it guards a bug that
   came back.
8. **Comments say what the code does,** in a few lines. No history, no plans, no dated notes, no
   "used to".

**At every landing**
9. `python scripts/line_budget.py` counts lines per folder in what is being committed, against
   `scripts/line_budget.json`. A budget rises (`--raise <folder>`) only with a one-line reason in
   the commit message; when a folder shrinks, `--tighten` lowers it.
10. `python scripts/find_duplicates.py --staged` fails if a staged function body is identical or
    nearly identical to one elsewhere. Both run in the orchestrator's pre-commit hook; fix what
    they flag. With no flag, it lists every pair in the repo. `scripts/find_unused.py` lists code,
    assets and docs nothing refers to, to be judged before deleting.
11. Every DONE reports net lines added and removed per folder, and what was reused, merged and
    deleted.

**Docs**
12. One file per topic, open work only. No dated logs; a plan is deleted when its work is done.
    `docs/DECISIONS.md` is not a log: it is the authority, decisions with their reasoning, and it
    stays. Neither are `docs/art/PROVENANCE.md` and the manifest: they are the AI-art record D55
    requires.

**Delegating**
13. Every brief to a subagent or another session includes rules 1–8, names the files it may touch
    and gives a changed-line limit. Past the limit it stops and reports.
14. Reviewing delegated work, reject near-duplicates of existing code even when the feature works.

Ask Michael only about product decisions. Deleting, merging and refactoring to meet these rules
need no permission, as long as the game behaves the same and both test modes pass.

Full detail and the reasoning for each: `docs/ARCHITECTURE.md` §§1–9.

---

## Working with the Unity editor

The Unity MCP server is connected, so a session can drive the editor directly rather than asking for
manual steps. Useful calls:

- `recompile` / `recompile_status` — after editing scripts.
- `run_tests` with `mode: EditMode` — the primary verification gate.
- `run_tests` with `mode: PlayMode` and `async_tests: true` — the wiring tripwire (D45). It
  **must** be async: entering play mode domain-reloads and drops a synchronous request.
- `console` — read editor and player logs (`level: error` to filter).
- `capture_game_view` / `capture_scene_view` — see the result of a change. Note that a
  ScreenSpaceOverlay canvas is invisible to these; UI must render in camera space to be checked.
- **`run_tests` output overflows.** A full EditMode run is ~134,000 characters and gets spilled to
  a file rather than returned. Read the summary with `head -c 400 "<path>"` and failures with
  `grep -B3 -A8 '"Status": "Failed"' "<path>"`. Pass a `filter` while iterating.
- **`set_transform` silently no-ops on `scale`** — it returns success and changes nothing on disk.
  More generally: **after any scene or asset write, verify by reading back**, never by trusting the
  return value. Two MCP calls in M7 silently did nothing.

**The scenes, since M7 (D48):** `Frontend` is first in the build and is where play starts.
`Gameplay` is *the machine* — sim rig, players, camera, UI — and never reboots; stage geometry
scenes under `Scenes/Stages/` load additively into it and unload behind the player. Opening
`Gameplay` alone still works: with no session, the stage runner launches the fixture chapter.

**Verify with `run_tests` before claiming anything works.** EditMode is green or the change is not
done. **PlayMode is the second gate since D45** — it boots the real scene and walks the loop, and
it exists because M4 and M5 each shipped a bug a green EditMode suite could not see.

**This is a co-op game — test it with two players.** M7's most severe bugs were both two-player
interaction defects (one player's transition teleporting the other), and the PlayMode suite could
not see them because every test ran with one player. It has a partner in it now; keep it that way.

**Live verification protocol (Michael's rule):** for slow-paced checks — positions, registrations,
settled states — drive the editor yourself with synthetic input and `eval` sampling. For anything
with fast motion (jumps, dashes, combat actions, hit feel), do **not** slow-motion-sample your way
to it: Michael watches the screen in real time, so hand him a short checklist of what to verify and
let him confirm what he saw. Spawning subagents is fine when a task genuinely benefits from one.

---

## Progress

| # | Milestone | State |
|---|---|---|
| **M0** | Foundation — Unity 6 + URP, assemblies, Input System, tests green | **complete** |
| **M1** | Movement and camera — two players on the depth plane, shared camera | **complete** |
| **M2** | Combat core — the D19 kit against training dummies | **complete** |
| **M3** | Enemies — plus the aerial pair, deferred into it | **complete** |
| **M4** | Gear and stats | **complete** |
| **M5** | Abilities and elements | **complete** |
| **M5B** | Element rework — D46 signature casts, D47 billboards | **complete** |
| **M6** | Loot loop — D42–D45, the chest, the economy, elites | **complete** |
| **M7** | Chapters — the machine (D48–D52): stages streamed through checkpoint airlocks, the save, tiers, the front door | **machine complete**; authored chapters wait on story |
| — | Groundwork — input switching, button icons, the menu map (D57), two known bugs | **complete** |
| M8 | Online co-op (D54) — designed D58–D62 | **in progress** — Plan 1 (86–96) passed; Plan 2, menus, saves, joining (97–105) |
| M9 | Look & sound — the art pipeline (D55), animation, effects, audio, the HUD | |
| M10 | **Vertical slice** — the real target | |
| M11 | Endless | |
| M12 | Chapter 2 | |
| M13 | Early Access readiness | |

The target is **Steam Early Access** (D54). Each milestone's scope, what it needs from Michael,
and the parallel world, art, and business tracks: `docs/ROADMAP.md`. Build order summary:
`docs/GAME_DESIGN.md` §10.

**The story is Castle Crashers-thin (D56)** and is settled in one World session with Michael and
his collaborator; Claude asks and records, and invents no lore. M8, M9, and Endless need none of
it. Do not draft placeholder lore to fill the gap; it will only be thrown away.

---

## Before considering a change done

- [ ] Did you search for an existing implementation first, and reuse or merge it?
- [ ] Are `scripts/line_budget.py` and `scripts/find_duplicates.py --staged` clean?
- [ ] Could this logic live in Core? Does it?
- [ ] Does Core still avoid everything in rule 1?
- [ ] Does any new code read input directly, or find players by tag?
- [ ] Does presentation own state the simulation should own?
- [ ] Is anything hardcoded to one player, or to story mode?
- [ ] Is new Core logic covered by an EditMode test?
- [ ] Does new Gameplay *wiring* have a PlayMode check, or a reason it does not need one?
- [ ] Would this still work with a second player, and with Steamworks absent?
- [ ] Is `run_tests` green — both modes?
