# BattleBomb — Codebase Architecture

How the code is organised and why. Derived from `DECISIONS.md`; if the two ever disagree,
`DECISIONS.md` wins and this file is stale.

**This document is enforcement, not suggestion.** Several rules here exist because violating them is
cheap today and unpayable later — specifically D10 (network-shaped) and D7 (testable Core). Where a
rule is machine-checkable, there is a test for it (§8).

---

## 1. Assemblies

New code compiles into separate assemblies via `.asmdef` files rather than Unity's default
`Assembly-CSharp`. Benefits: editing UI recompiles UI only; layering is enforced by the compiler
instead of by discipline; and Core stays genuinely testable.

```
Assets/_BattleBomb/
├── Core/            BattleBomb.Core             ← no project dependencies at all
├── Gameplay/        BattleBomb.Gameplay         → Core, Platform
├── Presentation/    BattleBomb.Presentation     → Core, Gameplay  (read-only)
├── UI/              BattleBomb.UI               → Core, Gameplay  (read-only)
├── Platform/        BattleBomb.Platform         → Core
├── Data/            (assets only, no code)
├── Editor/          BattleBomb.Editor           → everything
└── Tests/
    ├── EditMode/    BattleBomb.Tests.EditMode   → Core (+ others as needed)
    └── PlayMode/    BattleBomb.Tests.PlayMode   (deferred, D7)
```

**Dependency direction is one-way and never negotiated:**

```
        ┌─────────────┐
        │    Core     │   pure logic — depends on nothing of ours
        └──────┬──────┘
         ┌─────┴─────┐
         ▼           ▼
   ┌──────────┐  ┌──────────┐
   │ Platform │  │          │
   └────┬─────┘  │          │
        └───────▶│ Gameplay │   simulation — owns all game state
                 └────┬─────┘
              ┌───────┴───────┐
              ▼               ▼
       ┌──────────────┐  ┌────────┐
       │ Presentation │  │   UI   │   observe state, never own it
       └──────────────┘  └────────┘
```

If you find yourself wanting Core to reference Gameplay, the design is inverted — the logic you are
reaching for belongs in Core, or the thing calling it belongs in Gameplay.

---

## 2. What "Core" actually means

Core **may** reference `UnityEngine` for value types — `Vector2`, `Vector3`, `Mathf`. Reimplementing
vector math to achieve ideological purity is a waste of effort and a source of bugs.

Core **may not** contain or call:

| Forbidden in Core | Why |
|---|---|
| `MonoBehaviour`, `ScriptableObject`, `GameObject`, `Component` | Requires a scene to exist to test anything. |
| `SceneManager`, `Resources`, `Addressables` | Ties logic to asset loading and scene state. |
| `Time.*`, coroutines, `Update`-driven state | Simulation advances on an explicit passed-in step (D10). |
| `Random.*` (Unity's) | Non-deterministic and untestable. Core uses a seeded RNG it owns. |
| `Debug.Log` in hot paths | — |

The test: **every Core type must be constructible and exercisable from a plain unit test with no
scene loaded.** If it isn't, it is in the wrong assembly.

Core holds: damage resolution, elemental interaction, stat aggregation, item generation and affix
rolling, progression, inventory rules, combat state machines, and mode rules.

---

## 3. Simulation and presentation are separate (D10)

**Gameplay owns state. Presentation and UI read it.**

- Animation, VFX, audio, and camera **observe** simulation state. They never own gameplay-relevant
  data. If a hitbox only becomes active because an Animator entered a state, that is a bug — the
  simulation must own it, and the animation must follow.
- Presentation and UI reference Gameplay, so the compiler cannot stop them mutating it. Prevent it by
  API design: expose read-only views and events outward, keep mutating methods internal to Gameplay.
- Nothing gameplay-relevant may exist *only* in an Animator, a particle system, or a UI field.

This is the rule most likely to be violated by accident, and the one that most reliably makes a
codebase impossible to network, test, or debug later.

---

## 4. Input is commands, never polling (D5, D10)

```
Input System action  →  PlayerCommand (per player, per fixed step)  →  Simulation
```

- `PlayerCommand` is a plain struct: movement vector, button states/flags, frame number.
- **No gameplay code reads input directly.** No `Input.GetKey`, no `Input.GetAxis`, no
  `Input.GetButton` anywhere — the legacy project's single worst coupling, and the reason it could
  never have been networked or ported to touch.
- Two local players are two command sources. A remote player later is a third kind of source, and the
  simulation cannot tell the difference. That equivalence is the entire point.
- Players are resolved through a **player registry**. `GameObject.FindGameObjectWithTag("Player")` is
  forbidden — it is unfixable under co-op, let alone networking.
- Each couch seat owns its own copy of the controls (`SeatInput`), restricted to the devices
  `SeatAssignment` gives it; menus read their own action map, never a combat verb (D57).

Simulation advances on a **fixed step**. Presentation interpolates between steps for smoothness.

---

## 5. Data is authored as assets, consumed as plain structs

ScriptableObjects are an **authoring format**, not a runtime type.

```
CharacterDefinition (ScriptableObject, Gameplay)
        │  .ToRuntime()
        ▼
CharacterData (plain struct, Core)  ──▶  consumed by Core logic
```

**Why:** Core cannot reference `ScriptableObject` (§2), and tests must construct data without loading
assets. This split is what makes item generation and damage math testable at all.
Plain data with nothing to convert (a stage's `BeatSpec`s) may sit in the asset as the struct Core reads.

It also delivers pillar 3 of the design: characters, items, abilities, and enemies are **data**. A new
character is an authored asset plus tuning values, never a new C# class. Any proposal requiring a
bespoke script per character or per item should be pushed back on.

---

## 6. Modes are first-class (D4)

```csharp
interface IGameMode
{
    void         BuildEncounters(/* ... */);   // story: authored chapter. endless: generator.
    RunResult    EvaluateOutcome(/* ... */);   // win/loss is mode-owned
    ISaveScope   SaveScope { get; }            // namespaced, so modes cannot corrupt each other
}
```

No core system may assume story mode. Difficulty tier and loot table are **inputs** to encounter and
reward generation, never baked into authored chapter data — a chapter is content, the tier applied to
it is state (D12).

---

## 7. Platform services are abstracted (D5)

`IPlatformServices` covers achievements, player identity, and leaderboards. Implementations:
`SteamPlatformServices` and `NullPlatformServices`.

**A build with Steamworks entirely absent must compile and run.** The 2019 project called Steam
inline from UI scripts, which would have blocked a console or mobile build outright.

---

## 8. Testing (D7)

- **EditMode tests cover Core,** whose rules are pure functions of their inputs. Loot tests assert exact
  outcomes for a seed, and architecture fitness tests hold the code to the rules above.
- **PlayMode tests are the second gate (D45):** the real scene, two players, the wiring EditMode cannot see.
- **What to run when.** While working: EditMode, which takes seconds, and only the PlayMode classes the
  change touches. Before a DONE: both in full, once. Core's folders follow the Gameplay ones they feed.
  - `World`, `Enemies`, `Cameras`, `UI/Frontend`: `ChapterLoop`, `SameStepRemoval`, `RunSeeds`.
  - `Items`, `Loot`, `UI/Chest`: `LootLoop`, `OnlineMenu`, `GuestMenu`.
  - `Net`, `Session`: every `Online…` and `Guest…` class. `Players`: `SeatJoin`.
  - `Combat`, `Effects`, `Characters`: `OnlineHost`, `GuestReplica`, `ChapterLoop`.
  - `Simulation`, or anything the host sends: all of them, with `ReplicaReplay`.
- **A PlayMode test draws one simulation step a frame** and never waits for the clock. A menu's own timers
  and the network's silences still count real seconds: `SmokeFixture.RealSeconds` waits those out.
- **One set-up, many checks.** Extend the test that already stands where the new check needs to be.
- **A flaky bound is a measurement bug first:** prove both samples are the same moment and objects.

---

## 9. Conventions

- **Root namespace `BattleBomb`**, mirroring folders: `BattleBomb.Core.Combat`,
  `BattleBomb.Gameplay.Movement`, `BattleBomb.UI.Inventory`. Set as the project's root namespace so
  new files get it automatically.
- `[SerializeField] private` for inspector wiring — **not** `public` fields. The 2019 project exposed
  everything publicly, so any script could mutate any other's state.
- **No singletons holding mutable game state.** Stateless service locators are acceptable; a
  `GameManager.Instance` that owns player health is not.
- Interfaces at assembly boundaries so the far side can be substituted and tested.
- 4-space indent, `.editorconfig` is authoritative.
- Legacy code on `main` is **reference only**. Never copy a 2019 file forward without rewriting it to
  these rules — the patterns it demonstrates are largely the ones this architecture exists to prevent.
