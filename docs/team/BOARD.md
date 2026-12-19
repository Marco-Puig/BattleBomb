# Team board

Kept by the orchestrator. The live state of the team: who is doing what, who holds the sim, what is
waiting on whom. Open work only; done work lives in git. Rules: `docs/team/PROTOCOL.md`.

---

## Lanes

| Lane | Status | Working on | Waiting on |
|---|---|---|---|
| Builder | paused | **On wake,** in this order: finish the see-through body (uncommitted in `EnemyCard.cs` and `ChapterLoopSmokeTests.cs`; `A_stages_slimes_are_drawn_in_the_elements_they_rolled` fails on the large slime with the knight in front, cause unknown, full runs not done); small changes from Michael's answers (Earth slimes olive, the knights' heads lower, the swarm alien as stand-in); step 8c, the champion's health bar and his end; 8d, the road with the crowd in a ring and the alien's escape; his drawn body as a stand-in; the ticket booth; the five screens and four knights on the title | Michael's word to go on |
| Netcode | idle, ready to compact | — | **On wake:** protocol is version 11 (P3: CombatState carries SwingKind, one byte after CurrentCast). Trim `docs/team/netcode.md` and `docs/team/netcode/` to open work (CLAUDE.md, lean rule 12) |
| World | idle, ready to compact | The story moved to the session "Battlebomb story drafts"; Chapter 1 is settled | — |
| Art | idle, ready to compact | **On wake:** new looks for the big slime (as scenery) and the champion; the swarm alien cut as a stand-in; the title with four knights; the booth | Michael's word to go on; GPT steps 111–116 and 119–123 |
| Producer | starts at M9 | — | — |

Replies go to the address a message came from; Michael renames sessions freely.

## The sim

**Holder:** nobody, free for Michael · **Queue:** empty

## Quiet

**Off**

## Michael's queue

What is waiting on Michael, in priority order.

1. **Chapter 1, still open:** what should change about the champion's body; which of the new pictures the big slime
   should look like (they are coming); which aliens are in the game. Not known yet, so not built: whether touching the
   big slime throws you back, whether the gear floating inside it is loot, the crown projected on the crashed ship, and a
   Chapter 1 picture between choosing the difficulty and starting.
2. **One play session,** whenever it suits him; tell the Builder first. Its checklist:
   - Downed: do the stars look dizzy at that speed, is the propped pose better than lying flat, and do the
     stars go on the revive?
   - Ice: does 8 feel long enough, and does the burst land on an enemy near the far end? Is its first look too bare up close?
   - Tavern: do the patrons sway, sip and cheer a sale well? Any gap along the floor's front edge, flicker
     on the rug, or anything that hides a player?
   - Heads: 85% is in. Enough, or 75% with a smaller sword? Keep the barkeep at full size?
   - Swings: does the heavy's windup (unchanged at 12 steps) still feel heavy enough?
   - Magic: is Earth's closing dust or Fire's windup lean too much? Do the floor marks run out with the spell and cool smoothly? Do the wind's two bolts feel right, and are 5 leaves too many?
   - Coins: does a purchase's arc read from straight in front of the counter?
   - Slimes: a matching element does half damage. Can you read each one's element, its wind-up (its face; the small one swells)
     and the item inside some of them, in the middle of a fight?
   - Splitting: a beaten large slime fades for 0.75 s, then comes apart. Is that pause right, or should it burst at once?
     Beside you, is there time to react? Is stage 1's last fight too long now?
   - Growing (in play, BattleBomb > Dev > Grow the nearest enemy): is it clear, is 0.75 s enough time, is it the crown's purple?
   - Merging: two small ones left alone for 8 s walk together into a medium. Does it read as "stop them"?
   - Chapter 1 is at the front door; the old test chapter opens from the Gameplay scene. The alien (stand still for 2 s,
     then walk right): is it clear that its shot makes a slime bigger? Is the purple line up long enough (0.15 s)? Does it
     notice you at the right distance, panic and run?
   - The big slime: do you see the last shot make it? Do you want the sword, and feel robbed, not cheated? Is it plainly the same
     one each time, and bigger: sword, cart, shed, house? Are the cart and the shed clearly two? Is it ever in your way in a fight?
     Is the shopkeeper easy to find at the stall?
     At the end of the road: is it clear that it is the way on, and does walking in feel like going inside?
     Inside: is rising (hold Jump) or sinking too fast or too slow? Is it calm? Does the floating gear you cannot take bother you?
     The launch: is it funny? Is the squeeze (1.5 s) or the flight (1.5 s) too long or too short? Does the stirring tell the first
     knight to wait? Does it bother you that you cannot swim away in its second half, or that you slide on landing? With a partner down, going
     to the end leaves them behind 1.5 s later: too harsh?
     The pit: do the six waves feel like a first real test, or a wall? Is it clear, and funny, that the last slime broke the gate?
     It flies 0.8 s and lies 0.75 s: too long or too short? Is the crowd funny, or too busy behind the fight?
   - The champion (in play, BattleBomb > Dev > Fight the champion; plain shapes): does the grab warn you in time to step to
     another lane? Is ten presses the right amount of work, and does wiggling the stick feel as if it helps? Alone, does being
     inside bore you? Do his 2 s of standing still read as the moment to hit him? Does the camera's step back feel right? Do you lose your knight when you
     fight from behind him? Can you tell his two wind-ups apart in time, and is the sweep fair to jump? Is a sweep always after a
     grab too easy to predict?
   - Hits: do swings, casts, arrows, item bursts and lunges feel as before? Does Light beside a chest take loot first?
   - Cast each element and open the settings menu straight away: the effect holds still, then finishes when you
     close it. Ice's row still reaches the enemy as the hit lands, and cast right against one it now bursts too.
   - Every spell at looks 1 to 5 (in play, BattleBomb > Dev > Look and Dev > Element): is each step clearly better than
     the last, and does it come at the right time? With both players casting look 5, can you each still follow your own hero?
   - Press Escape (Start), and in the settings choose "[ DEBUG ] grant test loot, coin and XP" once. At a
     chest, wear the Legendary pieces for a lot of Magic Damage. Cast each element with none, then with a lot: the second
     is taller, reaches exactly as far as it hits, and still shows both heroes and the enemies.
   - Jump (M10 step 1): is jumping a small slime's bump too easy or too hard, does jumping non-stop in a crowd feel
     safe, and is the slam of the large one that ends stage 1 fair to jump?
   - Lock an item in the sack, then one you are wearing: the menu's last row and the hint below say Unlock.
3. **Sound.**
   - Pick a sound-effect library; downloads need your word.
   - Licensed audio against the public repo (`docs/art/AUDIO.md` §1): most licences forbid
     redistributing raw files. Make the repo private (recommended), git-ignore licensed audio, or
     CC0 only.
   - The music tool waits on the story (AI music ships, disclosed, D55).
4. **`origin/Redo`** is fully merged into `main`. Delete it on GitHub too?
5. **The repo is on Marco's GitHub account** (public). Michael is asking him to transfer it; then
   choose public or private.
6. *(Small)* **Two couch players on the same hero** share one character save, so the second
   overwrites the first. Stop equal picks at character select, or save per seat?
7. *(Small)* **The HUD additions, yes or no to each:** separate pause and settings menus; volume,
   damage-number and controls-view settings; "sack full" on the loot card; white-hot crit numbers;
   Settings and Quit on the title screen.
8. **Marco's availability** for Task 105 (the Plan 2 sitting, one PC) and Task 113 (the two-PC pass). Two PCs can meet by the dev panel's link (`docs/team/netcode/collaborator-how-to-run.md`); Steam's
    way (109–111) comes after Chapter 1 (Michael). The 105 sitting also covers Groundwork item 7 (two
    controllers).
9. *(At M8's close-out, Task 114)* **The Steamworks account and app ID.** Start Valve's paperwork a
    few days ahead.
10. *(When there is a gap)* **The art bible review** (`docs/art/ART_BIBLE.md`), where glowing effects
    are revisited (D63 keeps them open), with two proposals:
    Fire's colour `#FF7326` → `#FF4A1C` (it nearly matches Legendary orange), and unlit painted-cel
    sprites rather than normal maps.
11. *(No date)* **A pet art direction;** the terrier stays at its v1 draft until then.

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

- **Fire's element colour** `#FF7326` → `#FF4A1C` in `Data/Elements/Fire.asset`, on Michael's word.
- **The HUD plan inherits** the mockups in `design/hud-menus/` and the additions in Michael's queue (item 7).
- **Keyboard players get no visual indication:** keyboard key art on a par with the pad badges, and a
  way to see the controls.
- **The chest has no approved mockup.** Settle where the close ✕ lives (in couch co-op the Hero tab
  hides it); the strip's right end collides with the hero panel's LEVEL readout; at 16:10 the scroll
  bar hangs ~12 px into the pad's right margin.
- **Prestige (D24) has no way in:** `PlayerInventory.TryPrestige` is tested, but nothing calls it. Its badge
  comes with the HUD; a guest needs the partner's level and prestige count on the wire to draw theirs.
- **The sack while down (D64, deferred):** sell and sort only, and it closes when a rescue starts.
- **XP is on placeholder numbers (D24's pace):** set the exponent and base from the real story's XP when
  the first real chapter exists (M10).
- **A worn piece's active has no way in (D37):** `RequestQuickEquipment` is built and its Core is tested, but
  no screen calls it. It needs a row on the worn item's menu, and a request kind on the wire for guests.
- **The compare panel hides three stats:** magic range, weapon infusion and elemental resistance. Its 12
  places are all taken, so this is a layout choice for the chest's mockup.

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
