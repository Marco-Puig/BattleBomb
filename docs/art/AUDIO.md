# Audio

Licensed sound effects, AI music, the same manifest as the art (D55). How sound works in the game: `docs/SYSTEMS.md`, "Sound".

## 1. Before any licensed file is committed

**The repo is public, and most sound licences forbid sharing the raw files.** Make it private (recommended), keep
licensed audio in a git-ignored folder, or use only CC0 sounds. The first sounds are all Kenney's, CC0, in
`Assets/_BattleBomb/Audio/Kenney`. Michael picks any bigger library.

## 2. What is still silent

Every sound has a slot in `Assets/_BattleBomb/Audio/Resources/SoundLibrary.asset`, named by what happens. These are empty,
because nothing in Kenney's packs suits them (the test `SoundTests` prints the list):

| Slot | What it should be |
|---|---|
| HeavyCharge | a heavy held back, rising |
| BowShot | the string let go. One clip, no container: its pitch is set by the game |
| FireHit · EarthHit · AirHit | an elemental hit: sizzle · thud · whoosh |
| FireStatus · IceStatus · EarthStatus · AirStatus | burning · chilled · stunned · launched, as it takes hold. Players hear them too (D40) |
| StatusTick | each bite of a burn |
| MusicTitle · MusicTavern · MusicVillage · MusicInside · MusicPit · MusicChampion | loops, one per place |

Wanted, and nothing in the game asks for them yet: a sputter for a spell with no mana; the clank of an elite; a quiet hum on top-rank
drops; a bow being drawn; footsteps by ground. **Hero voices** wait for Michael: they belong to the characters (D56).

## 3. Libraries

| Library | Cost | Licence, as of 2026-09 | Credit needed | Safe in the public repo? | Good for |
|---|---|---|---|---|---|
| **Kenney audio packs** | free | **CC0** (public domain) | no | **yes** | UI clicks, impacts, simple RPG sounds |
| **Sonniss #GameAudioGDC bundles** | free | Royalty-free, commercial use in games; no attribution; not resold individually; **no AI training** | no | **no** | Professional impacts, whooshes, magic, foley: the backbone |
| **ZapSplat** | free (Standard), or paid (Premium) | Royalty-free; games included | **yes on Standard** ("ZapSplat" in the credits); no on Premium | no | A broad catalogue, including cartoon sounds |
| **Freesound** | free | **Per file**: CC0 fine; CC-BY fine with credit; **CC-BY-NC forbidden** (non-commercial) | per file | CC0 files only | Odd one-offs; quality varies |
| **BOOM Library** | paid, per library | Royalty-free, **single user**, no redistribution | no | no | Premium magic, whoosh and cartoon libraries, if the free ones fall short |

If Kenney falls short, take Sonniss for combat, fill gaps from Freesound and ZapSplat, and pay for BOOM only if a
real hole shows. Licences were read in September 2026: read them again before a sound ships, and record them in the manifest.

## 4. Music

On hold until the story is finished. Prompts are ready in `ArtSource/audio/music/brief.md`. Michael picks the tool.

| Tool | What you get, as of 2026-09 | Verdict |
|---|---|---|
| **AIVA** (Pro plan) | **You own the copyright** of the compositions (as an individual or small business under its revenue and staff limits). Instrumental, orchestral and cinematic. **Exports MIDI.** | **Recommended.** Ownership suits a commercial game and a public repo. The MIDI is the music equivalent of redrawing a draft: a composer can re-orchestrate from it later. |
| **Suno** (paid plans) | A **commercial-use licence, not ownership** (terms reworded after the Warner deal, Nov 2025). Monthly download caps. UMG and Sony litigation still open. The fullest-sounding productions. | A usable second choice if production quality matters more than ownership. |
| **Stable Audio** | Reported to grant ownership and commercial use; **not yet verified on the official site** | Check first |
| **ElevenLabs Music** | Self-serve plans **exclude commercial games** ("Studio Games"); Enterprise only | No |
| **Udio** | **Downloads disabled** since the UMG settlement (Oct 2025) | No |

Tracks: title and menus; the checkpoint room; one per region; boss; short stings for stage clear, wipe and level-up. WAV at
48 kHz with clean loop points, at `ArtSource/audio/music/<track>/AI/<track>__ai_v1.wav`.
