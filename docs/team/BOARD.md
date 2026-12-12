# Team board

Kept by the orchestrator. The live state of the team: who is doing what, who holds the sim, what is
waiting on whom. Open work only; done work lives in git. Rules: `docs/team/PROTOCOL.md`.

---

## Lanes

| Lane | Status | Working on | Waiting on |
|---|---|---|---|
| Builder | working | Fire's evolutions (D63), then the lean sweep's batch 5 (`docs/team/lean-sweep.md`) | — |
| Netcode | idle, ready to compact | — | **On wake:** protocol is version 11 (P3: CombatState carries SwingKind, one byte after CurrentCast). Trim `docs/team/netcode.md` and `docs/team/netcode/` to open work (CLAUDE.md, lean rule 12) |
| World | idle, ready to compact | The story session, at Q2b (tone); 10 drafts to choose from | Michael |
| Art | idle | Nothing until one of the next column's arrives | Michael: the barkeep sheet A edit, and seeing Fire's looks in the game (then Ice, Earth and Air's prompts) |
| Producer | starts at M9 | — | — |

Replies go to the address a message came from; Michael renames sessions freely.

## The sim

**Holder:** Builder · **Queue:** empty

## Quiet

**Off**

## Michael's queue

What is waiting on Michael, in priority order.

1. **One play session, when the Builder and Art have finished everything planned** (Michael's call). This is
   its checklist; each DONE adds to it. BattleBomb → Dev → Element in play mode sets a player's element.
   - Downed: do the stars look dizzy at that speed, is the propped pose better than lying flat, and do the
     stars go on the revive?
   - Ice: does 8 feel long enough, and does the burst land on an enemy near the far end?
   - Tavern: do the patrons sway, sip and cheer a sale well? Any gap along the floor's front edge, flicker
     on the rug, or anything that hides a player?
   - Heads: 85% is in. Enough, or 75% with a smaller sword? Keep the barkeep at full size?
   - Swings: does the heavy's windup (unchanged at 12 steps) still feel heavy enough?
   - Magic: do the flames read alive or as flicker (plan B: a ChatGPT flame-loop sheet)? Is Earth's
     closing dust too much? Is Fire's windup lean too much?
   - Coins: does a purchase's arc read from straight in front of the counter?
   - Enemies: a grunt winding up (white) and one dying (grey), easy to tell apart at full speed?
   - Hits: do swings, casts, arrows, item bursts and lunges (ground and air) feel the same as before? And Light
     beside loot and a chest: does it take the loot first?
   - Cast each element and open the settings menu straight away: the effect holds still, then finishes when you
     close it. Ice's row still reaches the enemy as the hit lands, and cast right against one it now bursts too.
   - Cast each element with no Magic Damage gear, then with a lot: the second is fuller and taller, reaches exactly
     as far as it hits, and you can still find both heroes and the enemies in it.
   - Lock an item in the sack, then one you are wearing: the menu's last row and the hint below say Unlock.
2. **Spell evolutions (D63):** Fire's looks II and III are drawn. Still open: the ranks (look II at
   Shiny, III at Legendary unless Michael says otherwise; on the test stages' loot numbers both arrive
   in the first chapter), and the other three elements' looks in `docs/art/EFFECTS.md`, "Evolutions",
   whose prompts wait until Michael has seen Fire's in the game.
3. **The barkeep sheet A edit** in its own chat: open eyes on the head, no sleeve on the torso. Save
   into `ArtSource/_raw/` and tell the orchestrator.
4. **Sound.**
   - Pick a sound-effect library; downloads need your word.
   - Licensed audio against the public repo (`docs/art/AUDIO.md` §1): most licences forbid
     redistributing raw files. Make the repo private (recommended), git-ignore licensed audio, or
     CC0 only.
   - The music tool waits on the story (AI music ships, disclosed, D55).
5. **`origin/Redo`** is fully merged into `main`. Delete it on GitHub too?
6. **The repo is on Marco's GitHub account** (public). Michael is asking him to transfer it; then
   choose public or private.
7. **The story:** D56 says Michael and his collaborator make every call. Does that stand now Marco has
   stepped back from building, or does Claude propose and Michael pick? The World session waits at Q2b.
8. *(Small)* **Two couch players on the same hero** share one character save, so the second
   overwrites the first. Stop equal picks at character select, or save per seat?
9. *(Small)* **The HUD additions, yes or no to each:** separate pause and settings menus; volume,
   damage-number and controls-view settings; "sack full" on the loot card; white-hot crit numbers;
   Settings and Quit on the title screen.
10. *(Before M8's end)* **Marco's availability** for Task 105 (the Plan 2 sitting) and Task 113 (the
    two-PC pass, Marco as the remote player). The 105 sitting also covers Groundwork item 7 (two
    controllers).
11. *(At M8's close-out, Task 114)* **The Steamworks account and app ID.** Start Valve's paperwork a
    few days ahead.
12. *(When there is a gap)* **The art bible review** (`docs/art/ART_BIBLE.md`), where glowing effects
    are revisited (D63 keeps them open), with two proposals:
    Fire's colour `#FF7326` → `#FF4A1C` (it nearly matches Legendary orange), and unlit painted-cel
    sprites rather than normal maps.
13. *(No date)* **A pet art direction;** the terrier stays at its v1 draft until then.
14. *(No rush)* **A real sword item?** The knights hold a sword; the only sword-class item is the
    Hunting Knife (id 7).

## M8: what is left

Spec: `docs/HANDOFF-M8.md`. Plan 1 passed (Michael, 2026-09-26). Plan 2's code is in (97–104).
Plan 3 is written: `docs/superpowers/plans/2026-09-26-m8-plan3-feel-and-steam.md`, Tasks F4 and
106–114, Michael's sheet `docs/team/m8-plan3-pass.md`, the collaborator's one-pager
`docs/team/netcode/collaborator-how-to-run.md`. Quiet: 108, 113 (Steps 3–4), 114.

**Task 105, Michael and Marco's sitting** (`docs/team/m8-plan2-pass.md`, with Groundwork items 7 and
12 folded in). Confirm there:
- 96a's fix: Join then Enter in P2 stays in the lobby; Leave lands on the title; cycling Lag in P2 at
  the title doesn't move its front door. 96b: the arrow keys in one window never move the other's player.
- **Michael's wording calls:** the banner reads "waiting for the host to reach a checkpoint room"
  while the host is in one; the guest's "The host left." shows for any close without a Bye.

**Close-out items carried from Plan 2** (each checked against the code before it is fixed):
- The SessionEnd save can be ≤15 steps behind; the guest's lobby follows only seat 0's device; a
  host mashing A launches the default chapter the frame the guest readies; the couch-pair test runs
  unlagged.
- "Host local" started mid-match is never admitted (dev only); the banner overlaps the top-left Net
  panel in windows ≤ ~960 px; `BindLate` uses the current pick while the guest loads the Launch's; a
  refused `BindLate` logs every step; the playback tests' lead-in margins.
- The re-Hello `_refusedAt` arming; the LoadStage hand-over; `RequestRoute` cleared unconditionally;
  fold Lost's `if (wasJoined)` blocks; SettingsMenu's Find every step; the Open-to-friends row on a
  guest or couch.
- From the review: **R6** a Leave or drop in the frame a Launch lands strands the guest in an offline
  couch game; **R7** `PeerLeft` fires from `NetSession.OnDestroy` at quit; R2's one-way switch
  (restore the save name when the guest session ends); R4 (no banner while the host knows the guest
  is loading); `A_guest_who_leaves_is_let_go_at_once…` passes because the body leaves.
- A guest at its results has no way out while the host stays (only the dev panel's Leave works); the
  host's request queue outlives the guest who filled it; a close is refused when the body is gone.
- Cosmetic: the guest's results can open ~0.1 s before its picture reaches the exit.
- Watch: SaveService's `_stash` fallback lookup; safe while Gameplay.unity wires it.

**Into Plan 3:**
- **R5** a closed game keeps listening after its last guest leaves; **R8** Friends turned on mid-run
  leaves a game with no host half; **R9** a save this build refuses loads as open; RemapLadder drops
  the closed flag (use `.WithClosedToFriends`). Real in-game ways out for a waiting or results-held guest.
- The teleport threshold should scale with the snapshot gap; a host pause lets the guest's clock
  climb to the newest snapshot, losing the jitter cushion ~0.4 s after resume.
- A starved remote lets go with a release, so a Heavy charged through a 250 ms stall fires (tune
  `StarvedRepeatSteps`).
- `catch (SocketException)` sits in Gameplay and always names port 7777; report Listen failure
  through `INetTransport`. Delta snapshots parked for M11 (bandwidth ~105 KB/s paper case, worst
  ~147 KB).
- Task 107: a Jump landing in a skipped frame registers at N+1 on the host; if the feel pass shows
  it, snapshots carry the host's held baseline.

## M9 backlog

- **Spell evolutions need no wire change:** the host sends a partner's worn gear, rank included, whenever it
  changes (`PlayerInventory.ApplyMirror`), so a guest can pick the partner's look.
- **Fire's looks, from the Art lane:** the kits are `ArtSource/effects/fire-2` and `fire-3`, with look I's
  piece names after the prefix. Bed pivot (flame-tongue-c's base): 0.28 look I, 0.31 II, 0.27 III;
  crown 0.33. Crown: once, at the line's far end, at most 0.25 s, about 2.2 u wide; it must not hide a
  player standing there for longer. Look III's tongues stand wider apart, and its second wave starts
  as the first dies.
- **Fire's element colour** `#FF7326` → `#FF4A1C` in `Data/Elements/Fire.asset`, on Michael's word.
- **The HUD plan inherits** the approved mockups in `design/hud-menus/` and the additions in Michael's
  queue (item 9).
- **Keyboard players get no visual indication:** keyboard key art on a par with the pad badges, and a
  way to see the controls.
- **The chest has no approved mockup.** Settle where the close ✕ lives (in couch co-op the Hero tab
  hides it); the strip's right end collides with the hero panel's LEVEL readout; at 16:10 the scroll
  bar hangs ~12 px into the pad's right margin.
- **The prestige badge (D24, amended 2026-12-11):** built with the HUD and the way in below. A guest needs
  the partner's level and prestige count on the wire to draw theirs; add them with the weapon-rank byte.
- **The sack while down (D64, deferred):** sell and sort only, and it closes when a rescue starts.
- **XP is on placeholder numbers (D24's pace):** set the exponent and base from the real story's XP when
  the first real chapter exists (M10).
- **A worn piece's active has no way in (D37):** `RequestQuickEquipment` is built and its Core is tested, but
  no screen calls it. It needs a row on the worn item's menu, and a request kind on the wire for guests.
- **The compare panel hides three stats:** magic range, weapon infusion and elemental resistance. Its 12
  places are all taken, so this is a layout choice for the chest's mockup.
- **Prestige has no way in:** `PlayerInventory.TryPrestige` is built and its Core is tested, but
  nothing calls it (D24).

## Later: M13 and Early Access readiness

- **Rebinding:** runtime binding overrides must be applied to every seat's copy of the controls.
- **Steam Input may expose a PlayStation pad twice** (raw and virtual).
- **Seat edge cases accepted (never a lockout):** Player 1's pad sleeping at character select
  un-homes them; two identical serial-less pads asleep at once can wake swapped; a pad returning as a
  new device loses its seat until the title; the Gameplay-scene-alone stand-in follows the lowest-id pad.
- **Front-door edge cases accepted:** a game started by mouse homes nobody, so the first press at
  character select is Player 1's; two players pressing in the same frame can drop a join.
- **One stuck button blocks everyone's A on the results screen;** only the settings menu's owner can
  close it; the driver's catch-up loop does not re-check the pause.
- **The prompt guess prefers a PlayStation pad** over an idle keyboard before any press (cosmetic).
- **Loot card:** with both players at one drop it names only the first player's button; the front
  door's body text draws in the built-in font.
- **Watch: `TargetRegistry.Ordered` hands out its own live list.** Anything that despawns mid-walk
  brings F1's skip back in `StepEnemies` or `StepStatuses`; collect first, or walk a snapshot.
- **M11:** past 256 live enemies (the snapshot list cap) a guest would delete living ones; give
  enemies an explicit removal event if Endless can pass the cap.
- **Chest scrolling by wheel or touch drag,** with M13's pointer work.
- **Ultrawide couch co-op:** the doll columns draw over the stats panel (unsupported layout).

## Pending commits

None.
