# Online play

One PC runs the game (the **host**). The friend's PC (the **guest**) sends its presses and draws what comes back (D58).
Two players in any shape: alone, on one couch, or one per PC. The couch plays exactly as it would without any of this.

## 1. What it is like

- A solo game is open to Steam friends by default; a setting closes it, and a couch game is full, from the moment a friend sits down in a chest room to when they stop playing. A friend joins at
  character select or waits for the host's next checkpoint room, and appears once their PC has loaded (D59).
- Nothing pauses online: chests, shops and settings open over a running game (D60). The stage exit waits for both PCs.
- Each player keeps what they earned. Each PC saves its own player, at the host's autosave moments; only the host's save
  remembers where the run is (D61).
- If the guest leaves, the host carries on alone. If the host leaves, the guest returns to the title with everything up to
  the last autosave. One second of silence shows a banner, ten seconds is a drop.

## 2. How it is built

| Where | What |
|---|---|
| `Core/Net/` | The bytes: writer, reader, one codec per message, the input and snapshot buffers. Pure and tested |
| `Platform/Net/` | `INetTransport` and its versions: in-memory for tests, a local socket for two windows, and a lag simulator that wraps either (Normal loses 0.5%, Bad 2%; a lost reliable message comes a round trip late) |
| `Platform/Steam/` | Steam: identity, joining a friend, the relay connection. Compiled only with Steamworks.NET (`STEAMWORKS_NET`); nothing references it, it registers itself in `PlatformRegistry` |
| `Gameplay/Net/` | `NetSession` (lives across scenes), `NetHost`, `NetGuest`, `ReplicaWorld`, `LocalPrediction`, the remote command source and menu requests |

**Rules that keep it working:**

1. **The host's simulation does not change for online.** It hears the guest as one more source of `PlayerCommand`s.
2. **The guest never rolls, and steps nobody but its own knight.** Its driver runs in replica mode and actors hold the state they are
   given, so everything that watches the game works unchanged.
3. **Anything that happens is told, with the step it happened on.** Twice an event was worked out from something missing, or
   from when a message arrived, and both broke. Snapshots can be lost; reliable events cannot.
4. **Every field that travels has a test.** The coverage test fails when a struct gains a field no codec carries. Changing the
   bytes, or the save version, raises `NetProtocol.Version`; two versions refuse each other and say why.
5. **Never trust a size from the wire.** Every count is capped in `NetProtocol`, which holds all the timing numbers too.
6. **Menus ask.** A screen sends a request; the host stamps it with the sender's id, checks it against the sack's
   revision and answers. Screens redraw from state, never from the answer.
7. **"On this display" is not "in the world".** Layout, camera and pause look at local players only.

**What travels:** the guest sends its last four commands every step. The host sends a snapshot every second step on the
unreliable channel, and on the reliable one the events, stage loads, answers, the guest's own character and the session's
moments (`NetMessageKind`). The guest draws the world six steps behind.

**Cost:** about 105 KB a second for 2 players, 20 enemies and 20 bolts; one snapshot is about 147 KB at the worst case the caps allow.
Sending only what changed is the lever, kept for Endless.

**Steam:** no lobby object. A friend joins through "Join Game" or an invite, which carries `+battlebomb_join <id>`. A friend who comes back before their old connection is known to be
dead takes its seat. Steam opened after the game is found when the title or the game's window is come back to, and their save is read then. Until we have our
own app ID it runs on Valve's test app 480.

**When a join fails,** the guest's title and the host's banner say why, and both logs carry a line per step (`NetTrail`, "Online" in Player.log and
in an F8 report, in UTC, with no account number or address). Lay the two side by side.

**Without Steam:** the title's test panel hosts on this PC and shows a code or an address a friend can type
(`LocalSocketTransport`). It closes on anything but a proper greeting.

## 3. How it felt to Michael

| Lag | Moving | Attacking |
|---|---|---|
| None | fine | fine |
| Normal: 100 ms there and back | noticeable, OK | noticeable, OK |
| Bad: 200 ms, 2% lost | too late | too late |

That was before prediction. It has to be judged again with it on.

**Prediction (D62), the guest's own knight only.** `LocalPrediction` steps them with `CharacterActor.Step` as each command is sent.
A snapshot says which command the host had played and where that left them: they are put there and the commands since are
played again. A difference is slid away over about ten steps. Moving, being crowded, swinging and spending mana are predicted. Hits,
grabs, revives, draughts and shops are the host's. After 0.75 s with no answer the knight waits.
- Their own rescue's heart and its sound run ahead by the steps the host will have played when a press reaches it
  (`CharacterActor.StepsToHost`), so a press at the biggest heart is a good press at any lag.
- Whatever a step carries that nothing drawn shows (a lunge, a throw) must be in `CarriedMotion`, or the replay goes wrong.
- A blow that lands freezes the attacker on the host. The guest hears it a round trip later and steps back into the swing:
  `CombatPhase` keeps that from being drawn as a second strike.
- Their health and stagger come with the newest answer, about a tenth of a second before the blow is drawn.

## 4. What is left

1. **Michael's feel pass** at both lag settings, with prediction switched on and off.
2. **Steam Cloud** as a second save store, only on our own app ID.
3. **A real session between two homes,** then our own app ID and the close-out.

The detailed plan for these: `git show 9c14289:docs/superpowers/plans/2026-09-26-m8-plan3-feel-and-steam.md` (Tasks 108,
112 to 114). It was written before the code around it: treat it as a direction and check each step against what is there.

**Left as it is:** when the host plays two of the guest's steps in one to catch up, or repeats one because none came, the two are a
step apart until the next answer. That is a slide of a tenth of a unit.

## 5. Testing it

`docs/ARCHITECTURE.md` §4 has the suites, `docs/PLAYTEST.md` the sittings. A headless guest and a recorded host drive the
guest's side in PlayMode. The editor runs several steps in one drawn frame, so a test that needs one step at a time records from
`Stepped`, never between yields.
