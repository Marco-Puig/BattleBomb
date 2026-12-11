# Team board

Kept by the orchestrator (currently named "Battlebomb"). The live state of the team: who is doing what,
who holds the sim, what is waiting on whom. Rules: `docs/team/PROTOCOL.md`.

**Updated:** 2026-12-03

---

## Lanes

| Lane | Session | Status | Working on | Waiting on |
|---|---|---|---|---|
| Builder | Builder | working (2026-12-11) | Michael's playtest polish: P1 camera never rotates → P2 smaller heads → P3 light sweep vs heavy chop → P4 living magic (Fire, Ice) → P5 Earth and Air casts | — |
| Netcode | Netcode | idle — ready to compact; on call for the Builder | — | **On wake:** protocol is version 11 since 7e0c6c6 (P3: CombatState carries SwingKind, one byte after CurrentCast); version 10 since 0826a08 (N5: HitRecord gains HitstopSteps, one byte; the codec round-trip and handshake tests cover it) |
| World | World | idle — ready to compact | The story session: Q1 answered (artifact open); at Q2b (tone); 10 drafts to choose from | Michael (Marco has stepped back from building but still tests, 2026-12-03) |
| Art | Art | idle, READY TO COMPACT | Dressing prompts 44–48 committed (b7a9ac6; the entrance arch 46 in 55b2c42); cleanup 88edc77; records 4c81681 | Michael: GPT steps 44–48 (47–48 optional) and the barkeep sheet A edit |
| Producer | — | starts at M9 | — | — |

*Session* is the name each lane shows in `ListAgents`. Michael renames sessions freely, so replies
go to the address a message came from.

## The sim

**Holder:** Builder (default) · **Queue:** empty

## Quiet

**Off**

## Michael's queue

What is waiting on Michael, in priority order.

0. **Read the overnight report:** `docs/team/OVERNIGHT-2026-12-10.md`, then play the tavern with its checklist.
0b. **Camera distance:** pick from `docs/art/pilot/n2b-camera-14/10/9.png` (10 is in; 12 is the middle option).
0c. **`origin/Redo`** is fully merged into `main`; the local branch is deleted. Delete it on GitHub too? (Public, on Marco's account.)

**Marco has stepped back from building (2026-12-03).** AI takes over the build. He is still glad
to test. Items 1–4 come from that and from Michael's art direction of the same day.

1. **The repo is on Marco's GitHub account** (`Marco-Puig/BattleBomb`, public). **Michael is asking
   him to transfer it** (2026-12-03).
   - Marco transfers it to Michael's account (Settings → Transfer ownership; the
     history and links come with it). Then decide public or private (item 11).
2. **Who makes Marco's calls now:**
   - **The story:** D56 says "Michael and his collaborator make every call; Claude invents no lore".
     **Michael is asking Marco** whether that rule stands, or whether Claude now proposes and
     Michael picks.
   - ~~The hand redraws~~ **Answered (D55 amended, 2026-12-03):** full force on AI. AI art and
     music ship, disclosed. Redraws or a hired artist are decided with Marco once an Early Access
     build is ready.
   - ~~The testers~~ **Answered:** Marco still tests (Tasks 105 and 113).
3. ~~Ice's signature cast~~ **Answered (D46 amended, 2026-12-03):** a spike wave along the ground,
   working exactly as the bolt does. Only the look changes.
4. ~~Outlines on the 3D world too?~~ **Answered (2026-12-03, D16 amended):** outlines mark what a
   player can touch. The world stays unoutlined and is painted crisp, with no haze.
5. **The World session** — the prelude is recorded, and D56 is amended (story beats play out in
   gameplay; the prelude is M10's opening). Stands at question 2b (tone); ten drafts to choose from.
6. *(Small decision)* **Two couch players on the same hero** share one character save (audit §7.2)
   — the second overwrites the first. Stop equal picks at character select, or save per seat?
7. **The ChatGPT image prompts:** steps 1–41 done (34–41 delivered and cut 2026-12-10). **Left:** one edit of barkeep sheet A
   (in its own chat: open eyes on the head, no sleeve on the torso), then steps 42–43 of the tavern's morning batch (the chest,
   dummy, barkeep, candle and dust, coins, sword trail, ice spikes, wall extension, the hero's sword). Save
   them into `ArtSource/_raw/`, then tell the orchestrator. The music (44–50) is on hold until the story.
8. *(Small decisions)* **The HUD additions, yes or no to each** — separate pause and settings menus;
   volume, damage-number and controls-view settings; "sack full" on the loot card; white-hot crit
   numbers; Settings and Quit on the title screen.
9. *(Before M8's end — Tasks 105 and 113)* **Marco's availability** for the sittings. He still tests:
   105 is the Plan 2 sitting, and 113 is the two-PC pass, where he is the remote player (D59, ROADMAP §4 M8).
   The same sitting can cover Groundwork item 7 (two controllers), untested for want of a second pad.
10. *(At M8's close-out — Task 114)* **Create the Steamworks account and app ID** — start Valve's paperwork a few
   days ahead; it can take that long.
11. *(Before M9's first licensed sound — after item 1)* **Licensed audio
   vs the public repo** (`docs/art/AUDIO.md` §1). Most sound-effect licences forbid redistributing the
   raw files, and a public GitHub repo does exactly that. Options: make the repo private
   *(orchestrator's recommendation: it also covers unreleased source and third-party art, and a
   two-person team cannot live with clones that build silent)*; git-ignore licensed audio and back it
   up privately; or CC0 sounds only.
12. **Pick the music tool** — *on hold (Michael, 2026-12-03) until the story is finished, so the music fits each level's theme. AI music ships, disclosed (D55).* (placeholders now: AIVA free or Suno Pro — ChatGPT cannot make audio; **blocks GPT steps 26–32**) — Art's research (`AUDIO.md`): AIVA Pro grants
   ownership plus MIDI; Udio no longer allows downloads; ElevenLabs' self-serve plans exclude games.
13. *(Whenever there is a gap)* **Review the art bible v0** (2026-12-03: the character look is confirmed — cel-shaded, black outlines) — `docs/art/ART_BIBLE.md`, in the Art
   lane's session. Two proposals ride with it: Fire's colour `#FF7326` → `#FF4A1C` (it nearly matches
   Legendary's loot orange), and unlit painted-cel sprites instead of normal maps for M9.
14. *(No date)* **A new pet art direction** — the simple-chunky direction is provisional; the terrier stays
   at its v1 draft until then.
15. *(Small decision, no rush)* **Should the heroes start with a real sword item?** Frame C's knight holds a
   sword, and the puppet will too, but the only sword-class item is the Hunting Knife (id 7). The sword art's
   slot is `weapon/sword` until an item exists.

## M8 — Plan 2 underway

Spec approved by Michael: `docs/HANDOFF-M8.md`. Built in three plans, each written while the one
before is underway: **Plan 1** = stages A+B, **Plan 2** = C+D, **Plan 3** = E+F and the close-out.
**Starts only after** Groundwork is merged **and** the Builder backlog below is done.

- **Plan 1 is written** — `docs/superpowers/plans/2026-09-24-m8-plan1-wire-and-mirror.md`, Tasks 86–96.
  Tasks 90, 93, 94, 95, 96 need **quiet** (two-editor Multiplayer Play Mode runs). Task 90 adds the
  `com.unity.multiplayer.playmode` package and sets `runInBackground = true`. Task 96 ends with
  Michael's lag table, which Plan 3 is written from.
- **Plan 2 is written** (5bba6ed) — `docs/superpowers/plans/2026-09-25-m8-plan2-menus-saves-joining.md`,
  Tasks 97–105; started before Task 96 (Michael's word). Only 105 needs **quiet** (Michael's pass,
  `docs/team/m8-plan2-pass.md`). A Plan 1 pass finding lands as an inserted `96a`, `96b`… before the
  first Plan 2 task touching the same file. **The couch changes once** (orchestrator's call): from
  99 a combine in progress cancels only when the sack itself moves, not on a partner's XP.
  F4 opens Plan 3 (or jumps in as `96x` if Michael's pass shows lost presses); G8's pause
  re-check rides 100.
- **Plan 2 done:** 97 (03c6bab), 98 (548cc97), 99 (9cc67b8), 100 (9dafe93), 101 (691ecac), 101a (29e79af), 102 (39746c9), 103 (2209aa3).
- **104 parked (2026-09-26, end of day):** S1–S4 built and red-first green (OnlineJoinSmokeTests 27/27);
  full gates (847/134), mutation proofs (Q10, W3), the Opus review and Step 11's live check are
  left. Its work sits in `git stash` "104 WIP (Builder)" (24 files); the tree and GitHub are at 103's
  code, which compiles clean. **Resume:** `git stash pop`, then the Builder's step 1.
- ~~Rule until 102 lands: no online play on a real save~~ — lifted at 102 (the relaunch race closed). Since 99 a guest can equip from the shared
  sack onto the stand-in body, and the host's save dedupes by element on load, so the item is lost.
  Michael's sitting is after 104, so it only bites if someone plays online in the editor before then.
- **Michael and Marco run Plan 2's pass together (Task 105)** once 97–104 are built — with the
  96a/96b check and Groundwork items 7 and 12 folded into the same sitting (`m8-plan2-pass.md`,
  "Also in this sitting"). So the 96a/96b sitting is not held separately: 102 goes ahead (the
  Builder's evidence says it closes 96a's likely cause), and the sitting confirms it.
- **Carried from 97 (Builder's review):**
  - **99:** a guest's press can land blind — the answer and bag copy apply at the top of a frame, so
    a press later that frame acts on a cursor never drawn (a mashed X sells what slid under it, with
    the new revision). Fix red-first: wait one tick after an answer, or carry the revision as last
    drawn (the couch keeps the current one). Also: StaleSack/Busy/NoScreen get one flash and skip
    the verb's own callback; an upgrade that succeeded while the bag shrank reports "capacity spent".
  - **99 (from 98):** OpenScreen on a replica still runs ClearRack (latent — fix red-first once
    ApplyReplicaRack exists); clamp the guest's rack to RackSize (the wire allows 16, the screen
    draws 4); refused buys all say "Not enough coin" unless the sack is full (with the flash item).
  - **100 (from 98):** D43's Clean ceiling on the junk sweep lives only in ChestScreen — clamp it in
    the runner (a modified guest could sweep its own Legendaries).
  - **101a (inserted, Netcode's scope answer, accepted):** from 99 the guest's inventory copy re-sends
    the whole sack on any change, XP included — every kill, up to ~68 KB/s on the reliable channel,
    which stalls hits and menu answers at Bad (105's D6). Send the whole sack only when its revision,
    coin or auto flags changed since the last whole copy; otherwise the character alone; always
    whole after a bind or rejoin. No wire change. Rapid selling still sends one whole copy per sale —
    a sack delta joins M11's parked deltas if D6 shows sluggish menus.
  - **99's carried items, closed or declined with evidence (99):** the blind press and the replica's
    ClearRack fixed red-first; one flash on refusals, "capacity spent" and the rack clamp declined
    (the Builder's evidence: last flash wins, the ordered channel, a hostile host only).
  - **101 (from 99):** tie `SaveCodec.CurrentVersion` to `NetProtocol.Version` (a save-format bump
    without a protocol bump drops an older guest as "malformed"). `ParticipantMinSteps`' doc claims
    an autosave forces a send — true only once 100/101's SendMoment exists.
  - **Closed at 100:** the online host's wide chest (CameraRig), the junk sweep's Clean ceiling (now
    in Core), G8's catch-up re-check.
  - **101 (from 100):** on a guest, `SaveService.OnChapterCompleted` → `Progress.RecordCompletion`
    clears the guest's own resume point (D61: the resume is the host's) — record the credit only;
    the checkpoint and stage handlers would `SetResume` the host's position into the guest's save.
    Until 101 both players share one sack and flags on the host, so a guest's auto-flag toggle and
    debug grant also hit the host's.
  - **Closed at 101:** the guest's resume kept (RecordCredit); the host's position never enters the
    guest's save; the save version tied to the protocol; the shared flags and sack.
  - **102 (from 101, red first):** (a) a guest who brought nothing — launch only on a ready pick;
    (b) a second match on one connection — un-ready the guest (clear `GuestReady`/`GuestBrought`,
    keep the pick) when the host's match ends, beside the SessionEnd send, and re-send the pick
    when the front door returns. 96a's fix is 102's lobby.
  - **103 (from 101a, red first):** a drop-in guest's own body is hidden, so NetGuest's
    `InventoryOf` is null and the host's baseline whole copy is dropped; since 101a later copies are
    partial, so the guest shows an empty bag and never saves (`MirroredFromHost` false). Fix: the
    Participant case falls back to the hidden actor's `PlayerInventory`. Test: a drop-in guest who
    picks nothing up still holds what they brought, and a checkpoint writes their save.
  - **Closed at 102:** 101's (a) and (b); the refusal reason and the guest's live front door (Plan 1's
    items); the guest saves on the host's clean end. **96a:** the likely trigger found and removed —
    the dev Net panel sat over the front door's Choose/Ready/Launch button in the small P2 window
    (IMGUI clicks reach uGUI beneath), and Plan 1's sheet cycled Lag there; the panel is now
    top-left. Not observed directly: the 105 sitting confirms (Join then Enter in P2 stays in the
    lobby; Leave lands on the title; cycling Lag in P2 at the title doesn't move its front door).
  - **103 (from 102):** a mid-run joiner reads "choosing" (the lobby isn't republished during a
    match; `NetHost.cs:96`'s comment is wrong); a guest already at its front door when SessionEnd
    arrives isn't re-sent its pick; `SetFull` is a frame late and `IsFull` stale mid-match.
  - **104 (from 102):** a second Hello inside the refusal window keeps `_refusedAt` armed.
  - **105 close-out (from 102):** the SessionEnd save can be ≤15 steps behind; the guest's lobby
    follows only seat 0's device; a host mashing A launches the default chapter the frame the guest
    readies; the couch-pair test runs unlagged.
  - **Closed at 103:** the drop-in baseline (every drop, screen and rack), the stale-load generation,
    `IsOnline` on a late bind, a hidden guest's bag copy (W1), a mid-run joiner's lobby, a guest at
    its front door on SessionEnd (W4), drop-in over a couch Player 2 (W3).
  - **104 (from 103):** reset the per-guest state (`_bound`, `_launchSent`, `_guestReady`) in
    `OnPeerLeft` — a rejoin is fully clean only then; clear the request queue; a waiting guest can
    leave only by the dev panel; the LoadStage case still drops a hand-over that isn't ready.
  - **105 close-out (from 103):** "Host local" started mid-match is never admitted (dev-only); the
    banner overlaps the top-left Net panel in windows ≤ ~960 px wide; `BindLate` uses the current
    pick while the guest loads the Launch's; **Michael's wording call:** the banner reads "waiting for
    the host to reach a checkpoint room" while the host is in one; a refused `BindLate` logs every
    step (mis-wired scene only); the playback tests' lead-in margins.
  - **105 close-out (from 104):** the re-Hello `_refusedAt` arming; the LoadStage hand-over;
    `RequestRoute` cleared unconditionally; fold Lost's `if (wasJoined)` blocks; SettingsMenu's Find
    every step; the Open-to-friends row on a guest or couch. From the Opus review: **R6** a Leave or
    drop in the frame a Launch lands strands the guest in an offline couch game of the host's chapter
    (track "loading Gameplay", restore the couch in LeaveToFrontDoor); **R7** `PeerLeft` fires from
    `NetSession.OnDestroy` at quit, so NetHost's handler can meet half-destroyed objects (noise at
    most; none in 136 teardowns); R2's one-way switch (restore the save name when the guest session
    ends); R4 (suppress the banner while the host knows the guest is loading); the guest's "The host
    left." shows for any close without a Bye (**Michael's wording call**, with the banner items);
    `A_guest_who_leaves_is_let_go_at_once…` passes because the body leaves (assert on the remote
    stream if its reset still matters).
  - **Plan 3 (from 104):** **R5** a closed game keeps listening after its last guest leaves (closing
    there would also hide the host's "Player 2 left."; matters most for the Steam lobby's
    visibility); **R8** Friends turned on mid-run leaves a game with no host half; **R9** a save this
    build refuses loads as open (treat it as closed); RemapLadder drops the closed flag (use
    `.WithClosedToFriends`). Plan 3/M9: real in-game ways out for a waiting or results-held guest.
  - Watch (101): SaveService's `_stash` fallback lookup has Z3's shape; safe while Gameplay.unity
    wires it.
  - **103 (from 100):** `IsOnline` is set only in `NetHost.Begin`; a late bind or rejoin must set it.
  - **104 (from 100):** a guest at its results has no way out while the host stays on its own (Leave
    is a no-op on a replica; settings won't open under results) — only the dev panel's Leave works.
  - Cosmetic (100): the Moment is taken on arrival, so the guest's results can open ~0.1 s before
    its picture reaches the exit.
  - **103/104:** the host's request queue outlives the guest who filled it (clear on leave/unbind);
    NetGuest clears `RequestRoute` without checking it's its own; a close is refused when the body
    is gone.
- **Plan 3 is written** (5db14e6) — `docs/superpowers/plans/2026-09-26-m8-plan3-feel-and-steam.md`,
  Tasks F4, 106–114; Michael's sheet `docs/team/m8-plan3-pass.md`; the collaborator's one-pager
  `docs/team/netcode/collaborator-how-to-run.md`. **Quiet:** 108, 113 (Steps 3–4), 114. No delta
  snapshots in M8 (parked for M11); friends join by Steam rich presence, not lobby objects;
  `steam_appid.txt` (480) at the repo root from 109 (approved in principle). The couch changes
  once more: F4 (a tap between two steps counts).
- **Michael's Plan 1 pass (2026-09-26): Stages A and B pass**, B2/B6 at Bad too. Lag table — None:
  fine; Normal: noticeable but OK; Bad: too late (moving and attacking alike) — so Plan 3's
  prediction is required. Two bugs, inserted as tasks (the Builder root-causes each first):
  - **96a — hosting at the title.** Host/Join local clicked before the title's Continue starts the
    game with the wrong players or controls; Continue first in both windows works. Plan 2's D1
    hosts at the title, so this is fixed before 102 (or 102 provably removes the cause).
  - **96b — the arrow keys cross windows.** In the two-window test, the arrow keys in one window
    moved the other window's player. Likely the test rig (two editors, one keyboard), but find it:
    Plan 2's pass is keyboard-only in both windows. Fixed or explained before 105.
- **Plan 1 done:** 86 (5e586a4), 87 (4f42e0c), 88 (5fd0920), 89 (fd33bea), 90 (d00c552), 91 (5be281c), 92 (07a8c64), 93 (c8744bc), 94 (3d567b1), 95 (f393d98), 96 (b87a21d, the close-out — HANDOFF-M8's Plan 1 build log).
- **Michael's clone-side checks** collect in `docs/team/m8-plan1-pass.md` (the bridge can't click in
  Player 2's window; he declined screen control). Stage A is ready.
- **Carried into later tasks** (found while building; the orchestrator's calls, 2026-09-25):
  - **96 (done):** bandwidth re-measured — paper case 2.9 KB/snapshot (86 KB/s) with no statuses,
    3.9 KB (117 KB/s) with two each; worst 56 KB at the real four-status ceiling. Drop ids never
    counted in the paper case. What follows moves to **Plan 3**:
    Also: a starved remote lets go with a release, so a Heavy charged through a 250 ms stall fires
    — by design; tune `StarvedRepeatSteps`. Bandwidth measured at 91: ~3.5 KB/snapshot, ~105 KB/s
    for the paper case (2 players, 20 enemies, 20 bolts) against the paper's 2.5 KB; worst case
    ~147 KB (under the 256 KB frame).
    From 93: the teleport threshold should scale with the gap between the snapshots around the
    render frame; a host pause stops snapshots and the guest's clock climbs to the newest, losing
    the jitter cushion ~0.4 s after resume — hold at newest − delay while the newest isn't advancing.
  - **Plan 2 (Netcode):** unregistering a source by id can remove a newer source under the same id
    (both `RemoteCommandSource` and `InputSystemCommandSource`) — bites on D61's solo carry-on and
    rejoin; unregister only when `TryGet` returns this source. The refusal reason is lost (the
    host's Lost("left") overwrites it; a lagged guest sees "The host left") — keep Status when never
    welcomed, and let the guest close on Refuse. `UseSeat` assumes Player 2 is authored active. The
    guest's own front door stays live while connected, and the guest's abandoned body still holds
    gates shut (D60/D61). **Task 103:** the drop-in baseline sends a `DropSpawned` for every drop
    still on the ground before the first snapshot.
    From 93: `ApplyReplicaPlayerSide` doesn't raise ScreenChanged (the guest's screens).
    From 95: HANDOFF-M8 §15 makes `HoldMenuPause` a no-op online — keep a "menu open" count
    separate from "the world pauses", or `MenuPauseHeld` never goes true online and the guest's
    menu gate (and SettingsMenu:99) silently stop working; `The_guests_own_menu_never_reaches_the_host`
    fails if missed. While the host sits in the results screen, a remote Player 2's last buttons
    stay held, so only the pointer gets out (the couch version is G8's, on the Later list).
    From 94: a stale `BeginLoad` completion can unload a stage requested again — add a load
    generation. A guest who rejoins mid-match deadlocks the airlock (the host waits for a
    StageReady the new guest was never asked for); until then, Task 96 tests a rejoin by
    relaunching the run, not re-hosting in place.
  - **Plan 3 (Netcode):** `catch (SocketException)` sits in Gameplay and always names port 7777 —
    Listen should report failure through `INetTransport` when the Steam transport arrives. Decide
    whether delta snapshots are needed (the 96 bandwidth above). **Task 107:** a Jump landing in a
    skipped frame is registered by the host at N+1 while the guest's log has it at the skipped
    frame; the next snapshot corrects it — if the feel pass shows it, snapshots carry the host's
    held baseline.

## Builder backlog — after Groundwork, before M8

Found by the Netcode audit (`docs/team/netcode/readiness.md`), checked against the code by the
orchestrator. **Planned:** `docs/superpowers/plans/2026-09-24-pre-m8-fixes.md`, Tasks F1–F3 — the
Builder runs it straight after Groundwork, before M8 Plan 1.

1. ~~**Destroyed enemies keep acting for the rest of the frame** (§4.3 item 1).~~ **Premise false on
   Unity 6000.5.8f1** (Builder, 2026-09-25): `Destroy` runs `OnDisable` at once, and every registry
   leaves there, so nothing acts after removal — the plan's tripwires pass on today's code. The real
   bug underneath: `ResolveDeaths` walks the registry's own list while `Destroy` shrinks it, so the
   enemy after each corpse settles a step late (XP, loot order). **F1 reshaped (orchestrator):**
   collect the dead, then settle them, red-first; the tripwires stay as regression guards. **Done — F1, 15778dd.**
2. ~~**The debug grant row ships in release builds** (§5.2).~~ **Done — F2, 724d44e.** Put it behind the same `#if` as the
   tier-overlay row.
3. ~~**Every run replays the same loot** (§7.1).~~ **Done — F3, 5abd671.** The three seeds are constants 1/2/3. Seed from the
   session at launch — *orchestrator's call, flagged to Michael*.

**Candidate F4 — Netcode to assess when its lane reopens** (found in G4, pre-existing): a tap shorter
than one Input System update, or one that lands in a frame with no simulation step (above 60 fps),
is lost — the sample only sees what is held at that instant. It matters for the revive heartbeat's
mashing (D31) and for M8's remote input path. Fix shape: record press edges between samples.
*Note for Netcode:* F1's finding (removal is immediate here) changes the read of the catch-up-loop
pause item and F4, both filed as F1's "frame-step family" — reassess them on their own.

~~**F5 — the chest grid past 40 stacks**~~ **Done — F5.1 2610ef0, F5.2 cc7a9fe.** (found in G13's review, pre-existing; the orchestrator's
call). The sack holds 200 but the grid draws 40, so the cursor walks into undrawn cells and the
popover opens under cell 39 naming another item — and X sells instantly, so a player can sell a
stack they cannot see. Fix: scroll the grid with the cursor (no clamping — it would strand items
41+). After F1–F3; the Builder sizes it when it gets there.

Into M8's plan (Netcode designs them; they are online blockers, not bugs today):
- The shop rack is rolled, stored, and priced in the UI, and `RequestBuy` trusts the UI's item and
  price (§5.1) — a rule 2 violation; the rack moves into the simulation.

## M9 backlog — for whoever builds the art pipeline

From the Art lane's provenance spec (`docs/art/PROVENANCE.md` §§8, 10):
- ~~The four `.cs` files in `Art/Low_Swordman/Demo/Scripts/`, `Art/AI/maincharactertemp.ai`, and
  `Art/World/Props/`~~ **Done 2026-12-11 in e03a184 (C1):** each GUID-swept to zero outside references,
  then deleted; the whole `Demo/` went with its scripts, and Assembly-CSharp no longer exists.

From the Art lane's bible (`docs/art/ART_BIBLE.md` §§3, 5) — both wait on Michael's sign-off:
- **Fire's element colour** `#FF7326` → `#FF4A1C` in `Data/Elements/Fire.asset`, so it no longer
  reads as Legendary loot.
- **M9's rig session confirms on the Unity side** (`docs/art/HERO_TEMPLATE.md` §7, proposals not
  decisions): Sprite Resolver label swaps keyed in clips on rigid parts (2D Animation 15.1), pivots
  set by an importer preset, one Sorting Group per character, sorted by depth.
- **M9's effects start from** `docs/art/EFFECTS.md` §1–2: particle systems driving still-sprite kits
  (flipbooks only where a kit cannot do the job), and every effect fired by a simulation event, so
  it works online.
- **M9's HUD plan inherits** the approved mockups in `design/hud-menus/` (direction approved; colours may
  shift) **and these additions, still pending Michael's word on each:** separate
  pause and settings menus; volume, damage-number (on/off, S/M/L) and controls-view settings; "sack
  full" drawn on the loot card (GDD §5.4); white-hot crit numbers (orange clashes with Fire and
  Legendary); Settings and Quit on the title screen.
- **M9's lighting session starts from:** unlit sprites with painted cel shading, an engine climate
  tint, and a rim light — not normal maps, which AI drafts cannot produce consistently.
- **Keyboard players get no visual indication** (Michael's Groundwork pass, 2026-09-26): the pads
  get button badges, the keyboard doesn't feel the same. Keyboard key art on a par with the pad
  badges, and a way to see the controls (the HUD additions' controls view).
- **The chest has no approved mockup** — `design/hud-menus/` covers everything else. When the HUD
  plan reaches it, settle where the close ✕ lives: in couch co-op the Hero tab hides it with the
  sack half, so a mouse or touch player has no visible way out (B, Esc and Start still work).
  The strip's right end collides with the hero panel's LEVEL readout (G13b's review).
  Also F5's scroll bar: at 16:10 (Steam Deck's 1280×800) the solo grid is width-bound and the bar
  hangs ~12px into the pad's right margin — cosmetic; the restyle places it properly.

## Later — M13 and Early Access readiness

From Groundwork (G4's review):
- **Rebinding (M13):** runtime binding overrides are not copied into each seat's copy of the
  controls — the rebinding work must apply them to every seat.
- **Steam Input may expose a PlayStation pad twice** (raw and virtual) — check before Early Access.
- **Seat edge cases accepted in G5** (never a lockout): Player 1's own pad sleeping at character
  select un-homes them until they press again; two identical serial-less pads asleep at once can
  wake swapped; a pad that returns as a brand-new device (not a reconnect) loses its seat until the
  title; the Gameplay-scene-alone stand-in follows the lowest-id pad (dev only).
- **Front-door edge cases accepted in G6:** a game started by mouse homes nobody, so the first press
  at character select is Player 1's — a would-be Player 2's A readies Player 1 instead of joining;
  and two players pressing in the same frame can drop a join or eject Player 2 at chapter select
  (pre-existing loop order).
- **From G8's review:** one stuck button on any pad blocks everyone's A on the results screen (the
  pointer still works — per-player arming would fix it); only the settings menu's owner can close it,
  so if their pad dies the game stays paused; and the driver's catch-up loop does not re-check the
  pause, so a menu opened mid-frame lets a few more steps run (the same frame-step family as F1 and
  candidate F4 — Netcode to assess with them).
- **Dead helpers in `ChestScreen`** — `DetailFor`, `AppendStat`, `Abbreviate`, `LabelFor` have no
  callers (G11's review). Remove in a later tidy-up.
- **Before any press, the prompt guess prefers a PlayStation pad** (it streams reports) over an idle
  keyboard — cosmetic; it corrects on the first press.
- **From G12 (for M9's HUD):** with both players at one drop, the loot card names only the first
  player's button; the front door's body text still draws in the built-in font (only its badge
  row uses the project fonts).
- **Watch — `TargetRegistry.Ordered` hands out its own live list** (F1's review). Anything that
  despawns mid-walk — a self-destructing enemy, a reaction that despawns what it kills (reactions
  land by M10) — brings F1's skip back in `StepEnemies` or `StepStatuses`. Collect first, or walk a
  snapshot. Also: an `EnemyDied` handler that throws would consume a step's corpses unsettled (only
  StageRunner's counter listens today). Netcode: both matter to M8's exact-order host.
- **M11 (Endless), from M8 Task 93:** the guest removes an enemy when it's absent from a snapshot;
  past 256 live enemies (the list cap) that would delete living ones. Give enemies an explicit
  removal event, as drops got, if Endless can pass the cap.
- **Chest scrolling by mouse wheel or touch drag** (F5's not-done list) — with M13's pointer work:
  whether the view detaches from the cursor or drags it along is that work's design call.
- **Ultrawide couch co-op:** the doll columns run into the stats panel and now draw over it (G13b's
  review) — outside the supported layouts; look again if ultrawide becomes one.

## Pending commits

None.

## Git

`main` · pushed through: see `git log origin/main` — the orchestrator pushes after every commit

## Log

- 2026-12-11 — **Testing lesson (from two flakes, N8's guest wave and P4b's coins):** both compared two samples
  that were not the same thing, two moments in one and two sets of coins in the other. Before widening a timing or
  distance bound, prove the two samples are comparable; fix the measurement, not the bound.
- 2026-12-11 — Michael played the overnight build: "overall a huge improvement… really happy with the art style and
  mechanics". Four polish items for a fun, playable tavern: the camera must never rotate (recorded under D15), light
  swings a horizontal sweep distinct from the heavy, smaller heads, magic that's animated rather than a popping image.
  Builder queue P1–P5.
- 2026-12-11 — Overnight push 2: N2b committed (56e2d72); cleanup outside Assets (1.8 GB worktree, local Redo,
  brainstorm scratch, old screenshots; CLAUDE.md branches fixed); Builder queue N3–N8 with T1 and C1; Art: dressing
  prompts and an ArtSource cleanup. Report: docs/team/OVERNIGHT-2026-12-10.md.
- 2026-12-10 — Morning batch cut, 43 pieces (5441b1a); the Art report is in builder.md's inbox (68a666d). Art READY TO COMPACT.
- 2026-12-10 — Back after a week's pause (usage limit). Michael delivered GPT 34–41; the orchestrator saved them to
  ArtSource/_raw/ as PNG and sent Art CONTINUE. Unity closed; Builder waits for it.
- 2026-12-04 — Michael up; the Unity dialog was answered Save (harmless: the diff is still only `_baseDistance` 10). Builder resumed.
- 2026-12-04 — Art: the held sword, GPT step 43, committed (4d11d7b); a compliant Templar stand-in next. Michael's
  queue rewritten for the morning (items 0, 0b, 7, 15).
- 2026-12-04 — Builder READY TO COMPACT (still blocked): N3–N5 drafted and dry-run. Drafts copied to
  docs/team/drafts/ (local only, excluded). Art CONTINUE: a held-sword prompt.
- 2026-12-03 — Builder BLOCKED: N2b's EditMode run waits on Unity's save-scene dialog (screen control declined).
  Michael clicks Don't Save in the morning. Floor tone measured against frame C: within 4%, unchanged.
- 2026-12-03 — Art: wall extension GPT step 42 and the candle flame rewording committed (ac485d5). Art READY TO COMPACT.
- 2026-12-03 — N2 committed (8977a20): the tavern's fire, candles and dust, plus the layout tuning. N2b next: camera
  distance 14 → 10 (orchestrator's call, flagged for Michael) and the floor's tone. Art CONTINUE: wall extension prompt, candle check.
- 2026-12-03 — Art cut tools committed (fbf097e). Art READY TO COMPACT; resume steps in art.md (uncommitted).
- 2026-12-03 — Morning ChatGPT batch committed (861f49e): GPT steps 34–41. Art readies the cut tools next.
- 2026-12-03 — Tavern Tasks 10–12 committed: RoomKitBuilder and the kit (c35ba5f), the kit in Room B (bb6ec61).
  Checkpoint 2 photographed. Lit chosen over unlit (unlit loses the grounded shadows). Builder on N2 with layout
  tuning: the door frames, furniture scale, wall height, the grey ground.
- 2026-12-03 — **Overnight push** (Michael asleep, autonomy granted): the Builder runs N2–N8 after tavern
  Tasks 10–12; the Art lane writes the morning ChatGPT batch. Running record: `docs/team/OVERNIGHT-2026-12-03.md`.
- 2026-12-03 — Tavern room pieces in, and 12 drafts prepped into Unity (966eca9). Builder sent CONTINUE on
  Tasks 10–12.
- 2026-12-03 — **Tavern frame C approved** ("the correct direction, obviously not final"). Room-piece
  prompts written from it (GPT steps 29–33). Layout re-measured off the frame, with all furniture behind
  the walkable band so nobody walks through the bar. Interior style block in the bible §9.
- 2026-12-03 — Builder READY TO COMPACT (resume point in builder.md: tavern 10–12 on CONTINUE, 105 on
  QUIET). Every lane is idle; the tavern waits on Michael's frames A and B.
- 2026-12-03 — Tavern Task 9 committed (RoomKitLayout; EditMode 852). Corrected the Builder's and the
  orchestrator's lane files: Marco stepped back from building but still tests, so 105 is still his
  sitting with Michael.
- 2026-12-03 — **104 committed (fae4157):** leaving, drops, open by default (protocol 9). EditMode
  847, PlayMode 136, live check passed. Review fixes R1–R3 and G1 in; the rest carried to 105's
  close-out and Plan 3 (above). Two notes added to `m8-plan2-pass.md`. The Builder moves to the
  tavern's Task 9 while 105 waits for Michael and Marco.
- 2026-12-03 — **Tavern pilot part 1 planned** (`docs/superpowers/plans/2026-12-03-castle-tavern-pilot-part1.md`):
  12 tasks from the style frame (A/B, checkpoint 1) to the room kit in FixtureStage1's Room B, widened to
  10 u (checkpoint 2). The orchestrator does the prompts and image prep; the Builder does RoomKitLayout,
  RoomKitBuilder and the scene after 104. Parts 2 (chest, barkeep) and 3 (room life) are planned after
  checkpoint 2. The spec's manifest-test line is wrong (that test is M9's); the plan says so.
- 2026-12-03 — **Castle tavern art pilot designed and approved**
  (`docs/superpowers/specs/2026-12-03-castle-tavern-pilot-design.md`): a checkpoint room dressed as the
  home castle's tavern, built picture-first. Covers the room kit, the chest, a barkeep on the hero body,
  and the room's life. Music is on hold until the story is finished. 104 un-stashed; the Builder is
  blocked on Unity being closed and runs the Opus review meanwhile.
- 2026-12-03 — Michael: Marco still tests; Michael is asking him to transfer the repo and about D56's
  no-lore rule. D55 amended: **full force on AI**. AI art and music ship, disclosed; redraws or
  a hire are decided with Marco at Early Access. (Hand-drawn finals with AI mockups only were
  considered the same day.) D46 amended: Ice's cast is a ground spike wave, mechanically the bolt.
- 2026-12-03 — **Michael back after a break.** Marco has stepped away; AI takes over his share. Recorded
  Michael's art direction (cel-shaded, black outlines) and his VFX weight rules: D16 amended,
  ART_BIBLE, EFFECTS "Weight comes first" (the six rules, the eight beats, weapon trails). New queue
  items 1–4: the repo's owner, who makes Marco's calls, Ice's cast (A/B), and outlines on the world.
  104 still parked in its stash.
- 2026-09-26 — **End of day** (Michael). 104 parked in a stash; GitHub at e016a6f with 103's code (green,
  compiles clean). World: Q1 answered, drafts 1–10 pushed for Michael and Marco. Every lane ready
  to compact.
- 2026-09-26 — Task 103 committed: drop-in at checkpoint rooms — a mid-run guest waits in its lobby, is
  sent the run in a checkpoint room, and stands up there once loaded. Protocol 8. EditMode 844,
  PlayMode 121.
- 2026-09-26 — Task 102 committed: the lobby at character select — the guest picks from its own save and
  readies, the host launches once they're ready; the guest's own front door can't launch; the dev
  Net panel moves top-left (96a's likely trigger). Protocol 7. EditMode 842, PlayMode 111. The
  no-online-play rule is lifted.
- 2026-09-26 — Task 101a committed: the guest's whole bag travels only when its sack, coins or flags moved
  (a kill's XP sends the character alone). PlayMode 106.
- 2026-09-26 — Task 101 committed: two stashes, two saves — the guest brings its own hero and save,
  keeps what it earns, saves at the host's moments and its own exits; the chapter credit lands
  without touching its resume. Protocol 6. EditMode 831, PlayMode 103. No online play until 102.
- 2026-09-26 — Task 100 committed: online, nothing pauses (D60) — a menu idles its own player; camera
  and chest follow the one local player; the host's chapter end drives the guest's results;
  G8's catch-up fixed; Clean ceiling in Core. Protocol 5. EditMode 824, PlayMode 96.
- 2026-09-26 — World session under way with Michael and Marco: prelude recorded (3bbdcd7). **D56 amended**
  (Michael): the prelude's story beats are scripted stage events played through, not cutscenes or
  storybook pages; the prelude is built in M10 as the opening and tutorial; new characters (king,
  alien, Knight Squad, villagers, carriage) for Art once the bible lands.
- 2026-09-26 — Task 99 committed: the guest's own screens and bag; the host sends screen and rack events
  and a deflated copy of the guest's bag; B never reaches the host as Magic; a drink repaints a
  partner's chest (an old couch gap). Protocol 4. EditMode 820, PlayMode 88.
- 2026-09-26 — Inserted 101a (Netcode → Builder, accepted): the guest's sack travels whole only when it
  changed, not on every kill's XP.
- 2026-09-26 — Michael: he and Marco (the collaborator) run the tests together when Plan 2 is built.
  The 96a/96b check and Groundwork items 7/12 fold into that sitting.
- 2026-09-26 — Task 98 committed: the shop's rack lives in the simulation; a purchase names a slot and
  the buyer's price book prices it (the audit's rule 2 finding closed). EditMode 810, PlayMode 74.
- 2026-09-26 — Task 97 committed (03c6bab): every menu action is a request; the couch unchanged
  (LootLoopSmokeTests untouched), a guest's action runs on the host and is answered. Protocol 3.
  EditMode 808, PlayMode 70. The 96a/96b five-minute check is ready for Michael (needs quiet).
- 2026-09-26 — Netcode `READY TO COMPACT`; on call for the Builder's Plan 2 and 3 questions.
- 2026-09-26 — **M8 Plan 3 committed** (5db14e6): F4, prediction (106–108), Steam (109–113), close-out
  (114). All three M8 plans written. Netcode prepares to compact.
- 2026-09-26 — **Task 96 committed (b87a21d): M8 Plan 1 closed.** HANDOFF-M8 has its build log; ROADMAP §4
  its progress line. Bandwidth re-measured (paper case 2.9–3.9 KB). The Builder is on 97.
- 2026-09-26 — **Groundwork complete** (Michael's pass; item 7 carried, one pad on hand). **M8 Plan 1
  passed**: lag table in, bugs 96a (hosting at the title) and 96b (arrow keys cross windows). The
  Builder closes 96 then builds Plan 2; Netcode writes Plan 3.
- 2026-09-25 — Builder `READY TO COMPACT` (acf3c65): Task 97 prepped (anchors, premise, staging), 98
  pre-checked. Resumes on Unity opening. Every lane is now idle.
- 2026-09-25 — Builder `BLOCKED`: Unity is closed. Anchors for 97 checked (40, verbatim); read-only prep
  continues. Asked Michael to open the project.
- 2026-09-25 — Netcode `READY TO COMPACT` (lane file committed); wakes for Plan 3 on the lag table.
- 2026-09-25 — **M8 Plan 2 committed** (5bba6ed): Tasks 97–105, anchored edits only, every carried item
  placed; Michael's Plan 2 sheet for Task 105. The Builder starts 97; Netcode prepares to compact.
- 2026-09-25 — Netcode reopened; writing M8 Plan 2 (97–105) against f393d98. Michael's pass can come
  later; a finding from it lands in Plan 2 as a small inserted fix.
- 2026-09-25 — Task 96 Step 1: EditMode 791, PlayMode 65 at f393d98. The Builder drafted Plan 1's
  build log and close-out notes (builder.md) and is ready to compact.
- 2026-09-25 — Task 95 committed (f393d98): a recorded fight replays into a real guest frame by
  frame; a remote Player 2 finishes the chapter; the guest's own menu stays off the wire (D57
  amended); drop ids left the snapshot (protocol v2). EditMode 791, PlayMode 65. **M8 Plan 1's
  code is complete**; Task 96 is Michael's pass and the close-out. Checklists merged into one sitting.
- 2026-09-25 — Task 94 committed (3d567b1): the guest streams the host's stages; the launch and the
  airlock wait for it; hand-overs carry the host's step. EditMode 785, PlayMode 61.
- 2026-09-25 — Task 93 committed (c8744bc): replica mode — the guest draws the host's world; drops
  leave on DropRemoved; PlaybackTransport (from 95) drives the first real guest-scene tests.
  EditMode 784, PlayMode 55. Michael's Stage B checks added.
- 2026-09-25 — Task 92 committed (07a8c64): the host sends 30 Hz snapshots and step-stamped reliable
  events; bursts split across messages; lists capped (nearest drops kept). EditMode 772, PlayMode 47.
- 2026-09-25 — Task 91 committed (5be281c): ids and the snapshot model; every travelling struct
  under a field-coverage test (now swap-proof). EditMode 767.
- 2026-09-25 — Task 90 committed (d00c552): Multiplayer Play Mode 2.0.2. Michael's Stage A check
  saved to `m8-plan1-pass.md`.
- 2026-09-25 — Task 90: Multiplayer Play Mode added. Step 4's clone-side Join needs a click the
  bridge cannot make and Michael declined screen control, so it folds into his step 6 checklist.
  Quiet on and off again.
- 2026-09-25 — Task 89 committed (fd33bea): the session and handshake — a remote Player 2, the dev
  panel. EditMode 746, PlayMode 43. Review saved Michael's save twice (a replica never saves; the
  stand-in hero never enters the session). Flagged items placed under M8.
- 2026-09-25 — Task 88 committed (5fd0920): the input buffer and the remote command source.
  EditMode 736, PlayMode 35. Seven gaps found against the plan; calls recorded under M8.
- 2026-09-25 — Task 87 committed (4f42e0c): the transport seam — loopback (with the socket's frame
  limit), lag simulator, local socket. EditMode 723. Busy-port handling lands in 89.
- 2026-09-25 — **M8 begins.** Task 86 committed (5e586a4): the wire in Core/Net — bytes, the stick,
  the command packet. EditMode 708. The loopback transport will enforce the socket's frame limit
  (87); the Events batch gets bounded or split at 92.
- 2026-09-25 — F5.2 committed (cc7a9fe): the chest grid scrolls; the menu anchors to the drawn cell;
  X and Y refuse an undrawn cursor; a bar shows there is more. EditMode 694, PlayMode 35. **The
  pre-M8 batch is done (F1–F3, F5). M8 Plan 1 starts.** Checklist item 16 added.
- 2026-09-25 — F5.1 committed (2610ef0): the chest's navigation model owns the scrolled view. EditMode
  694. F5.2 (the drawing) next.
- 2026-09-25 — F5's plan approved (ded6e1e): the view lives in `ChestNavigation`; the grid draws
  from it; X and Y refuse an undrawn cursor; a thin bar shows there is more. Item 12 sized (~⅓ of F5).
- 2026-09-25 — F3 committed (5abd671): each launch draws its own seeds onto the session; the driver
  takes them through `UseSeeds`, M8's host door. EditMode 689, PlayMode 34. F1–F3 done. The
  Builder writes F5's plan (`2026-09-25-f5-chest-grid-scrolling.md`); Netcode to reopen for M8.
- 2026-09-25 — F1 committed (15778dd): the death pass collects, then settles, so same-step deaths
  settle together in registry order. The plan's F1 carries a revision note.
- 2026-09-25 — F2 committed (724d44e): the DEBUG grant row compiles out of a release (proven by a
  release compile read with Cecil). EditMode 686, PlayMode 32.
- 2026-09-25 — F1's premise didn't hold (Destroy's OnDisable is immediate in this Unity); reshaped to
  the death pass's skip-the-next-enemy bug (option A). F2 runs alongside.
- 2026-09-25 — **Groundwork built** (G1–G13b, 56e4be5..527df2b); G14 applied D57's corrections and
  the shared-doc updates (5f3799a). Michael's controller pass is queued. The Builder starts F1–F3.
- 2026-09-25 — G13b committed (527df2b): the SACK/HERO strip stays up on the couch Hero tab with a
  cursor; item menus draw over the panels they overhang; the couch worn-gear menu now shows
  (A was spending coin on rows nobody could see). EditMode 680, PlayMode 28. Close ✕ → M9.
- 2026-09-25 — G13 committed (7c3014f): the grid's top follows the filter chips (couch co-op);
  solo Up from the filter row stays put. EditMode 680, PlayMode 28. Its review found three
  pre-existing chest bugs: the Hero-tab strip focus and the popover under the compare panel
  become G13b (both on Michael's G14 route); past-40-stacks becomes F5.
- 2026-09-25 — G12 committed (ad189cb): every other prompt in the player's own buttons;
  Start on the title only; results dwell 0.75 s; the front door loads its fonts. EditMode 679,
  PlayMode 28. G14's checklist gains: A can't skip the results for ~¾ s; Start does nothing at
  character or chapter select; with Player 1 on the keyboard the join line says only A.
- 2026-09-25 — Art `READY TO COMPACT`; its lane file committed (9902064). Netcode and World
  lane files as they closed, committed (35f5441).
- 2026-09-25 — PROTOCOL rule 11 (Michael): blocked or out-of-work lanes, the orchestrator included, are
  readied to compact (`PREPARE TO COMPACT` → `READY TO COMPACT`). Orchestrator lane file added.
- 2026-09-25 — Michael restarted the Unity bridge; the Builder continues Task 12.
- 2026-09-25 — Task 12 code in; the Unity bridge jammed after a synchronous test run timed out.
  Waiting on Michael to restart it.
- 2026-09-24 — G10 (8502289), **G11 committed**: the chest and hero footers are badge rows in the player's
  own buttons (keyboard caps and pad badges captured).
- 2026-09-24 — G9 committed (61e5366). Art round 2: storybook fixture kit v2; terrier redo parked
  until Michael sets a pet direction.
- 2026-09-24 — **G8 committed**: settings and results on the new map; Escape/Start never double-fire.
  PlayMode 27. Results gets a short minimum time on screen in Task 12. Art round 1 done; D16 gains
  Michael's look (storybook world, simple pets).
- 2026-09-24 — **G7 committed**: the chest on the new map. EditMode 672, PlayMode 23. A pre-existing solo
  bug (Up from the filter row enters an invisible tab strip) rides Task 13. Art: 49 effect pieces and
  5 fixture pieces cut from Michael's second batch (d5c5ff0).
- 2026-09-24 — **G6 committed** (4b602b7): the front door seats the couch; Player 2 joins on the pad they
  press A on. PlayMode 18. D57 gains "Start starts the game on the title only".
- 2026-09-24 — **G5 committed** (3e6b3bb): PlayerInput gone, the seat is the player's id (the solo "P2"
  fix), sleeping controllers keep their seat, project-wide actions cleared. EditMode 667, PlayMode 15.
  Art: the knight cut into 15 rig parts from Michael's first ChatGPT batch (1e0661c).
- 2026-09-24 — G2 (c73ef97), G3 (66e8492), G4 (aaeaa1f) committed. D57 amended (08f7c40): Player 1's
  home is the device they came into character select on; seats survive a controller reconnect.
- 2026-09-24 — G2 committed (c73ef97). Art back online: HUD canvas approved and exported to
  `design/hud-menus/`; 31 GPT prompts queued in `ArtSource/GPT_PROMPTS.md`.
- 2026-09-24 — Unity open; Builder baseline EditMode 626 / PlayMode 15. **G1 committed** (56e4be5) — also
  fixed Pause reusing Heavy's binding ids. The orchestrator restarted mid-task; the Builder's
  unreachable-orchestrator fallback worked (messages parked in its lane file). Netcode, World, Art
  sessions closed — restart them from `PROMPTS.md` when wanted.
- 2026-09-24 — Netcode `DONE`: pre-M8 fixes plan, F1–F3. The Builder's queue is fully planned:
  Groundwork → F1–F3 → M8 Plan 1.
- 2026-09-24 — Netcode `DONE`: M8 Plan 1, Tasks 86–96 (1a7fdac). Next for Netcode: the pre-M8 fixes plan.
- 2026-09-24 — Art: fixture kit brief (80b5030); HUD and menus canvas v1 up for Michael's review.
- 2026-09-24 — Art `DONE`: audio v0 (b144d79); first pass complete. Approved: a minimal story-free
  fixture environment kit; next, HUD and menu mockups (ROADMAP §5.2 item 6). Licensed-audio question
  → Michael's queue.
- 2026-09-24 — Netcode `DONE`: `HANDOFF-M8.md`, approved by Michael. Task numbers to be moved to
  start at 86 (84 and 85 are M7's). Plan 1 next.
- 2026-09-24 — Art `DONE`: item-icon brief (3ce0274); effects spec, seven kit prompts, held-weapons
  brief (8f16b69). `.gitignore`'s `Icon?` was hiding `icons/` folders on Windows — fixed (05919b0).
- 2026-09-24 — Art `DONE`: hero template — 21 parts, fixed canvases and pivots, layering, guide
  images, and the first (story-free) skin's prompts (f9b6611).
- 2026-09-24 — Netcode `DONE`: M8 design session. Recorded as **D58–D62**; D57 (the menu layer,
  Groundwork) recorded now so the log stays in order. ROADMAP §4/§5.3 and GAME_DESIGN §7 follow.
- 2026-09-24 — Art `DONE`: art bible v0 and six style-frame prompts. Bible review added to
  Michael's queue.
- 2026-09-24 — Art `DONE`: existing art classified with Michael (4435833) — hand-final except the
  unlicensed props; two deletions added to the M9 backlog.
- 2026-09-24 — Netcode `DONE`: options memo (e9de806); M8 design session opened. Art `DONE`:
  provenance spec + manifest (dc58c91); ChatGPT images chosen; D55 amended (slot = whole skin).
- 2026-09-24 — Netcode `DONE`: readiness audit (bdc1f58). Three findings → Builder backlog, one
  → M8's plan, one → Michael's queue.
- 2026-09-24 — Art, Builder, World `ONLINE`. Builder `BLOCKED` on Unity. The orchestrator was
  renamed twice; PROTOCOL rule 6 now uses reply addresses, not names. Netcode `ONLINE`.
- 2026-09-24 — Team set up: protocol, board, four lane files, startup prompts.
