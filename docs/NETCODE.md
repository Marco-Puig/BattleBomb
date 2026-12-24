# Online play

One PC runs the game (the **host**). The friend's PC (the **guest**) sends its presses and draws what comes back (D58).
Two players in any shape: alone, on one couch, or one per PC. The couch plays exactly as it would without any of this.

## 1. What it is like

- A solo game is open to Steam friends by default; a setting closes it, and a couch game is full. A friend joins at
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
| `Platform/Net/` | `INetTransport` and its versions: in-memory for tests, a local socket for two windows, and a lag simulator that wraps either |
| `Platform/Steam/` | Steam: identity, joining a friend, the relay connection. Compiled only with Steamworks.NET (`STEAMWORKS_NET`); nothing references it, it registers itself in `PlatformRegistry` |
| `Gameplay/Net/` | `NetSession` (lives across scenes), `NetHost`, `NetGuest`, `ReplicaWorld`, the remote command source and menu requests |

**Rules that keep it working:**

1. **The host's simulation does not change for online.** It hears the guest as one more source of `PlayerCommand`s.
2. **The guest never simulates and never rolls.** Its driver runs in replica mode and actors hold the state they are given, so
   everything that watches the game works unchanged.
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

**Steam:** no lobby object. A friend joins through "Join Game" or an invite, which carries `+battlebomb_join <id>`. Until we have our
own app ID it runs on Valve's test app 480.

**Without Steam:** the title's test panel hosts on this PC and shows a code or an address a friend can type
(`LocalSocketTransport`). It closes on anything but a proper greeting.

## 3. How it felt to Michael

| Lag | Moving | Attacking |
|---|---|---|
| None | fine | fine |
| Normal: 100 ms there and back | noticeable, OK | noticeable, OK |
| Bad: 200 ms, 2% lost | too late | too late |

So the guest's own hero must react at once on their own screen (D62). That is not built yet.

## 4. What is left

1. **A tap between two samples is lost** on a slow frame. Remember it until the next step reads it.
2. **Prediction, the guest's own hero only.** Run its movement, swing and mana from its own presses, log each step, and when the
   host's state arrives take it and replay the steps since. No hits, grabs, revives or shops: those stay the host's.
   Test it by replaying the guest's logged steps and expecting the same state, and by counting corrections: none while nothing touches the hero.
3. **Smoothing.** A correction eases away over a few frames. The clock keeps its six-step cushion through a host pause, and the
   "this was a teleport" distance grows with the gap between snapshots.
4. **Michael's feel pass** at both lag settings, with prediction switched on and off. First let `LagSimulator` delay a lost reliable
   message by a resend: today only unreliable ones get lost, so its bad line is kinder than a real one.
5. **Steam Cloud** as a second save store, only on our own app ID.
6. **A real session between two homes,** then our own app ID and the close-out.

The detailed plan for these: `git show 9c14289:docs/superpowers/plans/2026-09-26-m8-plan3-feel-and-steam.md` (Tasks F4, 106 to
108, 112 to 114). It was written before the code around it: treat it as a direction and check each step against what is there.

**Known faults,** each to be checked against the code before it is fixed:

- *Leaving and joining:* a Leave in the frame a launch lands strands the guest in an offline couch game. A guest at the results
  screen has no way out while the host stays. A closed game keeps listening after its guest leaves. Opening to friends
  mid-run leaves a game that cannot host. `PeerLeft` fires at quit. The host's request queue outlives the guest who filled it. After a
  guest session the save name is not put back.
- *Joining late:* `BindLate` uses the current pick while the guest loads the launch's. A refused one logs every step.
  "Host local" started mid-match never admits anyone.
- *Lobby:* the guest's follows only the first seat's device. A host mashing A launches the default chapter the moment the guest is ready.
- *Saving:* the guest's save at the end can be up to 15 steps old. A save this build refuses loads as open to friends, and
  remapping a ladder drops the closed setting (use `.WithClosedToFriends`).
- *Banner:* none while the guest is loading. It overlaps the test panel in small windows, and says "waiting for a checkpoint
  room" while the host is in one.
- *Input:* a Heavy charged through a 250 ms stall fires by itself (`StarvedRepeatSteps`). A jump in a skipped frame lands one step late.
- *Tidying:* a busy port is caught as a socket error in Gameplay and always named 7777; `INetTransport` should report it. Settings
  searches the scene every step.

## 5. Testing it

`docs/ARCHITECTURE.md` §4 has the suites, `docs/PLAYTEST.md` the sittings. A headless guest and a recorded host drive the
guest's side in PlayMode. The editor runs several steps in one drawn frame, so a test that needs one step at a time records from
`Stepped`, never between yields.
