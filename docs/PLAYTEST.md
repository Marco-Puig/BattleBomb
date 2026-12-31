# What Michael should judge by playing

Tests prove the logic. These need eyes and hands. One sentence per answer is plenty, and "fine" is an answer.
Remove a line once it is answered.

## 1. Chapter 1, on your own PC

Open **Frontend** and press Play. The dev menu is **BattleBomb > Dev** at the top of Unity, while playing.

**The menus** (Escape in the game, then Controls, shows the buttons)
- Title, character select, chapter select, pause, settings, controls, results: like the pages you approved? Everything is bigger now, for
  phones: too big on your screen? The small network box in the corner is ours, and never in a release.
- If your save cannot be read, the title now says so in red under the name (`docs/art/pilot/job31-save-and-banner.png`). Clear, or alarming?
- Chapter select: what you have beaten is listed under its chapter, to play again. Easy to find? On Hard or Nightmare a stage is only there once
  the chapter is beaten on it, so nobody skips to the boss: right?
- The buttons are pictures now, on keyboard, Xbox and PlayStation. Try your own controller: are they the buttons in your hands?
- Walk up to the shopkeeper a few times: is his speech bubble in the way, and long enough to read? Which jokes should go? They are in
  `Assets/_BattleBomb/Data/Dialogue/shopkeeper-lines.txt`, one line each.
- Settings, then Controls: pick a button's box and press the new one. Taking another action's button swaps the two. Moving, Pause and the
  menus' own buttons cannot be changed: do you miss any of them? Is it clear what to do without being told?
- Settings, then Display, in the demo build (the editor has no screen to change): try a window and another size. Press nothing and it
  goes back after 10 s: long enough? Enter also goes back; Keep is one step to the right. Vsync starts on, which stops tearing: does the game still answer at once? Is Half shake useful?
- Settings, then Display: **Text size**, Normal or Large (`docs/art/pilot/job24-chest-large.png`). It starts on Large. Can you read everything from the couch? If anyone has a Steam Deck: the chest and shop have the smallest words.
- The chest takes the mouse now: one click goes to an item, a second opens what you can do with it, the wheel moves through the sack. You can drag now too: onto
  your knight to wear it, onto the sack to take it off (`job43-drag.png`). On the couch, drop it on the HERO or SACK tab: easy to find?
- Press F8 anywhere. A line says which folder has the picture, log, save copy and notes. Send that folder with anything you report.
- Damage numbers: is Medium the right size to start with? Does a white critical hit stand out from the yellow ones?
- Wear an Ember Stone (in Unity, Settings has "[Debug] Give loot"), press A on it in the hero half, then Quick-use: is it clear what the quick button does now? And does its burst feel worth
  giving up the potion for? A knife with an infusion now says so under the sack: easy to read?

**The HUD** (new; pictures: `docs/art/pilot/job21-hud-solo.png` and `job21-hud-couch.png`)
- Your panel: can you read health, mana and the quick item in a fight without looking for them? Its bars have no numbers: do you miss them?
- The small line in the mana bar is what your spell costs, red when you cannot pay. Clear without being told?
- Loot on the ground: does the card help you choose, or is it in the way of the fight? Fill the sack too: is "SACK FULL" clear? And "YOU HAVE 5" for a sixth potion
  (`docs/art/pilot/job27-cards.png`)?
- Wear two equipment pieces, say an Ember Stone and a Lucky Charm: do you feel stronger for it, and is it clear which one a third replaces?
- Reviving: the heart is biggest on the beat. Can you press in time with it? Rays mean a good press, grey a hurried one.
- Two on the couch: do you ever look at the wrong panel?

**Two players** (new; pictures: `docs/art/pilot/job33-camera.png`, `job33-hero-page.png`, `job33-results.png`)
- A hit while you pick up a friend takes a fifth of the rescue, no longer all of it. Do you now manage it in the middle of a fight, and is
  clearing the room first still a choice?
- A friend off the picture has an arrow at the edge in their colour, with the heart if they are down. Do you see it in time?
- After 3 s at the way on it says "Waiting for Player 2." Help, or nagging?
- Player 2: Escape, then "Stop playing". Their knight goes, the fight counts one player again, and what they earned is kept. They
  can sit down again in any chest room. If their controller dies, Player 1's pause menu says "Player 2 stops playing": easy to find?
- Both down, and the last enemy dies after you (a poison will do it): you stand up where you lie, and the fight counts. Fair?
- Alone in a chest room, press a button on a second controller (`job34-join.png`): a friend picks a knight and joins, and the next slimes count two.
  The line that offers it (`job34-invite.png`) shows for 8 s after the room opens or a controller is plugged in: long enough to notice? If you only swapped controllers
  yourself, B ("Not now") keeps it yours: clear?
- The results count friends picked up, times swallowed, the biggest hit and friends shoved. The words are placeholders. Do you laugh?
- At a chest on the couch, your half of the screen shows your knight: big enough?
- Online, as the guest: pick up a friend at both lag settings. Is a press at the biggest heart a good one now?

**Sound and levels** (new)
- Sounds should land with the blow now; about a twelfth of a second of delay is gone. Right on your wired headphones? Any crackle in a full fight?
- A new level: a ring, a few stars and the number over your head, bigger every tenth (`docs/art/pilot/job43-level.png`). Too little, or in the way?
- The chest: is every knight whole and in the same place, whatever they hold (`job43-chest-after.png`)?

**Weapons and drops** (new; pictures: `docs/art/pilot/job28-weapons.png`, `job28-results.png`)
- Each weapon is in the hand now. Wear each and swing: is the knife too small to see? The bow is aimed for light attacks and still swung like
  a club for heavy ones: funny, or wrong?
- Drops have no frame now: the item is dirty and dull when it is poor, rich and shining when it is fine (`job43-drops-after.png`). Can you tell
  from across the screen how good it is? Grey steel differs least at the top, where only the shine tells.
- Every piece also carries the first letter of its quality, in the sack, in the shop and on the card over a drop (`job24-sack.png`), for who
  cannot tell the colours apart. In the way?
- The Red Sword (short, fast) and the Crystal Sword (weaker, better spells) are new. Both names are placeholders: what are they called?
- The results show your best find and what you are nearest to. Does it make you want one more run?

**Prestige** (new; pictures: `docs/art/pilot/job37-keep.png`, `job37-ready.png`. *Dev > Take both players to level 99*, open a chest, then up from the gear in the hero half)
- After the two questions you mark up to three pieces. Is it plain that the rest can never be worn by this knight again? Is three the right number?
- What you kept waits in a green chest where Stage 1 begins (the usual one in another colour, until it is drawn). The first slimes wait while you
  stand at it with something inside, and it stays shut during a fight. Did you find it without being told? A save that is further on reaches it by
  starting Stage 1 again.
- The gear of Stage 1 needs level 8, so after a prestige you fight bare for about the first half of Stage 1, a little longer after the tenth. Is that right?
- After it: does level 1 with a badge feel like a reward? The numbers on the badge wait for ten drawings; the colour changes every ten.

**Sound** (new; nobody has heard it yet, only measured it. No music so far, only short jingles)
- Fight a few slimes with your eyes half shut: do you hear an attack coming before it lands? Each kind should warn in its own voice.
- Your hits: do light, heavy and critical feel different, and does the sound land with the blow? Do slimes sound wet, the small aliens like aliens?
- Is anything too loud, too thin, or tiring after ten minutes? Footsteps and menu clicks are the likely ones. Name it and it is changed in a minute.
- A crowd dying together, and the champion's grab and slam: still clear, or mush?
- Loot: does a good drop make you look? Does its pop rise with how good it is?
- Reviving: does the heartbeat help you press in time?
- The jingles for a cleared stage, a level, a checkpoint and a wipe: right mood, or silly?
- Settings, then Sound: four volumes. Is the start (80% of everything) right beside your other games?

**The prelude** (pick it under Chapter 1 in chapter select; *Dev > Start as a new player* shows it as a stranger gets it)
- It is still mostly grey shapes. Judge what happens and how fast, not the look.
- The opening has its first two paintings, each filling the screen with your words low on it, one passage after another. Is that right, or should
  the words still travel up the screen? Is there time to read each one? Should a press skip all of it, as now, or only the passage?
- The alien that takes the crown runs in empty-handed and out with it, and the camera keeps it in view. Do you see it happen?
- The carriage: funny? You cannot steer for its 2.5 s. Its wheels turn now, the horse trots, and it jolts as it throws you out
  (`docs/art/pilot/job47-carriage.gif`): enough, or a harder stop? It comes once: after a wipe it stands beside you and drives off. The grey shapes wait for drawings.
- The thief runs with its legs now (`job47-thief.gif`): does it read as running away with the crown?
- The new first area, on the red carpet: is it calm before the one slime, and is the slime funny? It comes once you have talked and stepped away,
  or have walked on. The villager is the barkeep in blue, and the horse and carpet are plain shapes, all until they are drawn.
- Light beside the villager is another line, as often as you like. Do the shopkeeper's lines fit somebody with no shop?
- Levels come slower now: about one for every two small slimes at first, and near 9 when the opening ends (it was 25). Right, or slower still?
- Stage 1, alone: is it harder than before? You arrive there with fewer points, and a small slime needs about 26 hits to down you, not 35.
- The prompts: is a button over your head enough to know what to do? Each goes as soon as you have done it
  once now, and rests after 8 s if you do not. Two are newer: the burst round you when three enemies stand close, and the second
  jump in the pit (`docs/art/pilot/job32-points-and-moves.png`). Does each come when the move helps?
- Over a chest, the villager and loot there is a word from afar (Open, Talk, Take), and the button only where it works. Clearer?
- Points to spend: a gold +3 on your panel, and words over the chest when you stand near. Enough to make you open it, or too much?
- The castle: can you follow it, from the cheering to the king leaving? It takes 9 s before you may fight: too long?
- Did you see what happened to the crown? Most players should miss it, but not all.
- The minions are a knight's height, and the alien the king fights is twice that: big enough?
- The quake: too weak, too strong?
- The king twice as big with his golden sword: is that the joke?
- After it, the crashed ship and the road run straight into Stage 1. Did you notice the join?

**Stage 1, the village road**
- Earth slimes are deep olive now. Do they stand out on the grass, and from Fire?
- Slimes breathe, hop along and wobble when hit now (`docs/art/pilot/job47-small-slime.gif`, `job47-large-slime.gif`). Alive, or too much in a crowd?
  Is a wind-up still as easy to see coming? Do your blows still seem to hit what they touch?
- Slimes: can you read each one's element, its wind-up (its face; the small one swells), and the item inside some
  of them, in the middle of a fight?
- Jumping a small one's bump: too easy, too hard? Is the large one's slam fair to jump?
- Jump now works in the middle of fighting: it cuts short the end of a Light or Heavy, and a charge. Does it feel like your knight listens?
- Slam (Jump, then Heavy): from a tiny hop it is weak, from the top of the jump strong. Did you notice, and is waiting for the top fun?
- Light, Light, Heavy now hits up to four and hard. Is it worth finishing?
- A large one fades for 0.75 s, then comes apart. Right, or should it burst at once?
- Two small ones left alone for 8 s merge. Does it read as "stop them"?
- *Dev > Grow the nearest enemy*: clear? Enough time?
- The alien: stand still for 2 s, then walk right. Is it clear that its shot makes a slime bigger? Does it panic
  and run at the right distance? Its drawing is twice as tall as the grey one was: still "small"?
- The big slime: do you want the sword, and feel robbed rather than cheated? Is it plainly the same one each time,
  and bigger (sword, cart, shed, house)? At the end, is it clear that it is the way on?
- Each theft now plays before the fight starts: did you see all four? After a wipe you wait 2 to 3 s for them again: does it grate?
- The well: run straight at the alien and it panics before it has grown three slimes. Did you find that out by yourself?
- The big slime's fight, alone on Normal, is lighter now: still the hardest of the stage, or dull? Two still get the old one.
- Arriving at a chest fills your health and mana, and a potion you pick up is ready to drink if nothing else is. Did you notice, and is it too kind?

- Slimes now come from ahead instead of popping up beside you, and the first fight is shorter and easier for it. Better, or do you miss being surrounded?
- Four ideas, all off. Clips in `Builds/Clips`: `arriving-off` and `-on` (slimes are thrown in), `bowling-off` and `-on` (a thrown slime knocks over the next).
  Without a clip: alone, once per chest, you beat your own heart back up (`job29-second-wind.png`); and a Light no longer stops a slime that has begun to swell, which now warns longer. Which do you want?
- Six more, all off. Clips: `friend-off` and `-on` (a friend is thrown high enough for a big slam), `ice-bolt-off` and `-on` (the bolt goes on through everybody in its lane).
  Without a clip: Mana points also make spells stronger; your weapon's hits give mana; Legendary and Mythical pieces do something of their own (`job29-powers.png`, placeholder
  words); combining pays more often, and the champion's sword is sometimes Mythical from Hard on. Which do you want?

**Inside it, and the launch**
- Rising (hold Jump) and sinking: too fast, too slow? Does the floating gear you cannot take bother you?
- The launch: funny? Are the squeeze and the flight (1.5 s each) the right length? With a partner down, going to
  the end leaves them behind: too harsh?

**The pit and the champion** (*Dev > Fight the champion* skips there)
- Six waves: a real first test, or a wall? Is the last slime breaking the gate clear and funny? Is the crowd too busy?
- The ticket booth after it, now drawn: is it clearly a stall you can buy at? Is the queue of slimes funny or in the way?
- Can you tell his grab from his sweep in time? Is the sweep fair to jump, and worth keeping?
- Swallowed: is ten presses the right amount? Alone, is it boring?
- Do his 2 s of standing still read as the moment to hit him? Do you lose your knight behind him?
- His health bar: does the pale part show what your last hits did? Does the bar ever cover something you need to see?
- The road has a chest before the champion, so losing to him lets you change gear. Seconds after the ticket booth's: one too many?
- The road (stage 3): do the crowds pour in and close a ring? Does the row along the bottom feel like standing in one, or is it in
  the way? He is taller now, 7 with his arm up: does he tower?
- His drawn body: can you tell the raised hand (grab) from the crossed arm (sweep)?
- His end: he sinks into goo in 0.6 s. Too quick? Does Balon's Sword, standing in it, look like the prize?

**The alien's escape** (it starts 2.5 s after he is beaten, and the chapter ends on it)
- Do you see why it panics? Is the slip funny? It now hops off backwards in its standing drawing: does that
  read as fleeing?
- The purple wall with the alien running off behind it: is this the picture to end the demo on? Long enough before the results?
- Did you have time to take Balon's Sword? The chapter waits for it: was that clear?
- With one of you far to the left, that knight may leave the picture for a moment. Does it bother you?

**Magic** (*Dev > Look* and *Dev > Element*)
- Every spell at looks 1 to 5: is each clearly better than the last? With both players casting look 5, can you
  still follow your own hero?
- Ice: is the first look too bare? Wind: are five leaves too many, and do the two bolts feel right?
- In Escape, Settings choose "[Debug] Give loot, coin and XP" once, wear the Legendary pieces, and cast again: the spell should be
  taller and reach exactly as far as it hits.

**How hard, how fast** (`BALANCE.md` has the numbers; your own save is already far along, so *Dev > Start as a new player*)
- After beating the chapter its page opens on the hardest difficulty your knight is ready for: Hard from level 35, Nightmare from 50. A harder one
  says "Too hard for Frost yet" (`job35-too-hard.png`) and still lets you in. Right, or should it stay shut?
- The champion always drops his Legendary sword, so a second Normal run is very easy, and Hard is made for a knight who has it. Right?
- Hard, then Nightmare: does each feel like a step up from the last? Does a hit there hurt enough, or too much?
- Three difficulties after Nightmare, each opened by beating the one before: *Nightmare 2* sends the groups two at a time, *3* makes one of every
  group a size bigger, *4* does both. Different fights, or only harder? They need real names.
- The difficulty row has arrows now, and the knights who have beaten that difficulty light up beside it (`job36-difficulty.png`). Old saves start
  with none lit, because they never noted who won. Does it make you want the missing heads?
- Two ideas, both off: `Builds/Clips/champion-quick-sweep-on.mp4` beside `-off.mp4` (is the quicker sweep fair?), and a twist for each run on a difficulty you have beaten
  (`job36-twist.png`): Together, Joining, Armoured, Big ones. Wanted?
- With two: half again the health and one more slime in most waves. Too easy, or a slog?

**Heroes and loot**
- The four knights: is each one plainly themselves in the middle of a fight, Frost and Gust above all, who are both pale? Ash's
  fists have an orange cuff that his open hand has not: do you notice?
- The cape and the scarf swing back as they run: enough, or too much?
- Heads sit lower on the shoulders now, at 85%: enough, or 75% with a smaller sword?
- Does Heavy's wind-up still feel heavy?
- Downed: do the stars look dizzy? Is the propped pose better than lying flat?
- The tavern: does anything flicker, show a gap, or hide a player?

## 2. Online with Marco, from two PCs

Both need the same version (top right of the title) and Steam open. If a join fails, both screens say why: press F8 on both PCs and keep the two folders. Steam will say you are playing "Spacewar", Valve's test app.
1. Michael starts a solo game. Marco, at the title, finds Michael in Steam's friends list and chooses **Join
   Game**. Or Marco types the number from Michael's Net panel into the **Join** box.
2. Marco picks a hero, readies, and appears at the next checkpoint room.

**Without Steam:** same network or VPN. The host sets **Other PCs: on**, then **Host local**, and sends the line the
Net panel shows. The guest pastes it over `127.0.0.1:7777` and presses **Join**. If the host cannot be joined, Windows
may be blocking Unity there; whether to allow it is the host's choice.

- Your own hero, moving and attacking: fine, noticeable, or too late?
- Fight, revive, grab a drop, open a chest, buy, wipe, and finish the chapter. Does each work on both screens? With loot lying beside a fallen friend, the heart shows and the loot's card waits.
- Steam can be opened after the game now: once it is up, click back into the game at the title. While Marco picks a hero in the middle of your run, a line at the top says so, and his page tells him to press Ready: clear to both?
- The guest leaves and joins again. The guest closes the window outright. The host quits: does the guest read "The host left." at once?
- Afterwards each starts a solo game. Did both keep what they earned?

## 3. Online in two windows, on one PC

For checks that need no second person. **Window > Multiplayer > Multiplayer Play Mode**, tick **Player 2**, open
**Frontend**, press Play. In the Net panels: **Host local** in the main window, **Join local** in the other. Keyboard
only, with WASD and not the arrows. A window that joins plays from its own test save. Untick Player 2 at the end.

- **The guest's chest and shop** open in its own window only, full screen, while the host plays on. Sell, lock,
  equip, combine and buy: each happens once, after a short pause.
- **Nothing pauses** when either opens the settings or a chest.
- **Dropping in:** set **Friends: local socket** and start a solo game. The guest waits, then appears in the next
  checkpoint room, never in a fight. Repeat with the host walking on: it appears at the room after.
- **Go quiet 4 s** shows a warning and recovers. **Go quiet 12 s** ends with "Player 2 left".
- **Lag: Bad** in both: menus are slower, and nothing happens twice or is lost.
- **Two old bugs to confirm.** At the title, press Lag a few times in the guest's window: it must stay on the title.
  Join, then press Enter once: it readies in the lobby and does not start a game of its own. Hold an arrow key in one window:
  only that window's hero may move.
- **Wording,** all ours to change: "You join the host in a checkpoint room.", "Waiting for Player 2 to load.", and "Leave the game"
  on the guest's results. Is it right that the guest can leave the results before the host does?

**Prediction:** the guest's own knight answers at once now. The guest's Net panel turns it on and off, and counts how often the host
moved them. Lag is set in the guest's window before joining: do None, Normal and Bad.
- Moving, jumping, swinging, casting, on and off: is Bad lag playable now? They may slide a little; they must never snap.
- Hit something at Bad lag: the damage still comes late, and the swing hangs a moment after the blow. Does that bother you?
- Get hit: they flinch a touch before the enemy's blow is drawn. Can you see it?

## 4. On the couch

- Two pads: each moves only its own hero, and B at character select leaves.
- One of you browses the chest while the other sells. Does an item sliding under your cursor bother you?
- Mash a button as fast as you can: every tap counts now, even on a slow frame. Does anything fire that you did not mean?
- Everything works as it did before online play; opening a chest alone still pauses.
