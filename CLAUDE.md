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

- [ ] Could this logic live in Core? Does it?
- [ ] Does Core still avoid everything in rule 1?
- [ ] Does any new code read input directly, or find players by tag?
- [ ] Does presentation own state the simulation should own?
- [ ] Is anything hardcoded to one player, or to story mode?
- [ ] Is new Core logic covered by an EditMode test?
- [ ] Does new Gameplay *wiring* have a PlayMode check, or a reason it does not need one?
- [ ] Would this still work with a second player, and with Steamworks absent?
- [ ] Is `run_tests` green — both modes?
