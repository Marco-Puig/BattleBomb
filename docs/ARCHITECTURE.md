# BattleBomb: architecture

How the code is organised, how it is tested, and what bites. Decisions behind it: D7, D8, D10, D45, D52, D58.

## 1. Assemblies

```
Assets/_BattleBomb/
├── Core/            pure rules                       → nothing of ours
├── Platform/        saves, identity, lobby, network  → Core
│   └── Steam/       the only code that knows Steam   → Core, Platform
├── Gameplay/        the simulation, owns all state   → Core, Platform
├── Presentation/    characters, effects, camera      → Core, Gameplay (read-only)
├── UI/              menus and HUD                    → Core, Gameplay (read-only)
├── Editor/          tools and asset builders         → everything
├── Data/            authored assets
└── Tests/           EditMode, PlayMode, Steam
```

The compiler and `ArchitectureFitnessTests` hold the direction. If Core seems to need Gameplay, the logic is in
the wrong place. Namespaces mirror folders under `BattleBomb`.

## 2. The rules

**Core is pure.** It may use Unity's value types (`Vector2`, `Mathf`) and `JsonUtility`. It may not use
`MonoBehaviour`, `ScriptableObject`, `GameObject`, scenes, resource loading, `Time`, coroutines or Unity's
`Random`; it owns a seeded one. Every Core type can be built in a plain unit test.

**Gameplay owns state.** Animation, effects, sound, camera and UI observe it through read-only views and events.
Nothing that matters to a fight lives only in an Animator, a particle system or a UI field.

**Input is commands.** A device becomes a `PlayerCommand` per player per fixed step. Only
`InputSystemCommandSource` and its `SeatInput` touch devices; menus read their own action map (D57). A remote
player is one more command source and the simulation cannot tell. Players come from `PlayerRegistry`.

**Data is authored as assets and read as structs.** A ScriptableObject has a `ToRuntime()`; Core sees the
struct. Plain data that needs no conversion may sit in the asset as the struct itself.

**No mode is assumed.** Tier and loot table are inputs to an encounter. A chapter is content; the tier is state.

**Platform services are optional.** `NullPlatformServices` is the default, and a build without Steamworks works.

**Style.** `[SerializeField] private`, never public fields. No singletons that hold game state. Comments, where
one is needed, say what the code does. `.editorconfig` has the rest.

## 3. The scenes

`Frontend` starts the game. `Gameplay` is the machine (simulation, players, camera, UI) and never reloads. Stage
scenes under `Scenes/Stages/` hold geometry and markers only, load additively and unload behind the players. Opening
`Gameplay` alone launches the fixture chapter, which is where the test chapter lives.

## 4. Tests

- **EditMode** covers Core's rules and the architecture. Loot tests assert exact results for a seed.
- **PlayMode** boots the real scene and walks the loop with two players. Every milestone's worst bugs were wiring
  or one player's transition moving the other, and only this suite sees them.
- **What to run:** while working, EditMode (seconds) and the PlayMode classes your change touches. Both in full
  before it is done.

| Changed | PlayMode classes |
|---|---|
| `World`, `Enemies`, `Cameras`, `UI/Frontend` | `ChapterLoop`, `SameStepRemoval`, `RunSeeds` |
| `Items`, `Loot`, `UI/Chest` | `LootLoop`, `OnlineMenu`, `GuestMenu` |
| `Net`, `Session` | every `Online…`, `Guest…` and `FriendJoin` class |
| `Players` | `SeatJoin` |
| `Combat`, `Effects`, `Characters` | `OnlineHost`, `GuestReplica`, `ChapterLoop` |
| `Simulation`, or anything the host sends | all, with `ReplicaReplay` |

- A PlayMode test draws one step a frame and never waits for the clock. Menu timers and network silences still
  count real seconds; `SmokeFixture.RealSeconds` waits those out.
- Extend the test that already stands where the check needs to be. A flaky bound is usually a measuring mistake:
  prove both samples are of the same moment and the same objects.
- Tests never touch the real save. They use `MemorySaveStore` or `OfflinePlatform`.

## 5. Driving Unity

From any shell, with the editor open, the `unity` CLI (never `unity test`, which starts a second editor):

```
unity status --json
unity command "test run" --mode editor --filter <Name> --json --result-only
unity command "console get" --tail 20 --json --result-only
unity command --query <term> --detail compact --json
```

An MCP client sees the same commands as tools (`test_run`, `script_recompile`, `console_get`,
`capture_game_view`, `script_eval`). Results are written to
`%USERPROFILE%/AppData/LocalLow/BattleBomb/BattleBomb/TestResults.xml`.

**What bites**
- One session drives the editor at a time.
- PlayMode runs must be asynchronous (`async-tests: true`): entering play mode reloads the domain and drops the reply.
- Never start a test run while code does not compile or a scene has unsaved changes. Unity opens a dialog and
  everything stops until Michael clicks it.
- `gameobject_set_transform` reports success and ignores `scale`. Read back every scene or asset write.
- A full EditMode run prints about 200,000 characters. Use a filter, or read the results file.
- A `.cs` file inside `Art/` breaks the editor, and importing art with its `.meta` files duplicates ids.
