# Provenance: where every picture and sound came from

We must always know who made a file (AI, a person, a licensed library), which version the game shows, and what could
still be redrawn. Steam's AI disclosure depends on it (D55). Three things record it: the folder, the filename and the manifest.

## 1. Folders

`ArtSource/` is outside Unity. Each asset has one folder with everything about it:

```
ArtSource/icons/items/
  brief.md                     what it is and the exact prompt; a brief covers every folder beneath it
  steel-helmet/
    AI/    _raw/               untouched output, never committed
           steel-helmet__ai_v1.png
    Hand/                      the layered master and its exports, when redrawn
```

`_style/` and `reference/` never ship. Heroes, regions, enemies and bosses get a folder once the story names them.

## 2. AI, Hand or Licensed

- **AI:** any file whose pixels or shapes came from a generator, even after it was cut, recoloured, tidied or traced.
- **Hand:** drawn by a person. The AI draft may lie underneath as a locked reference, but hide it and everything left
  is your own strokes.
- **Licensed:** third-party work under a recorded licence.

In the US, purely AI-made images are not protected by copyright, and a real redraw is. (Not legal advice.)

## 3. Filenames

`<name>__<ai|hand|proc>_v<N>.<ext>`, in lowercase words joined by hyphens. A character's part is
`<asset>-<part>-<label>` (`HERO_TEMPLATE.md` §2). `proc` is made by a script. `_v0` is a stand-in. N rises when a new
version replaces the one the game uses. The pattern: `^[a-z0-9]+(-[a-z0-9]+)*__(ai|hand|proc)_v[0-9]+\.[a-z0-9]+$`.

## 4. Old versions

Deleted once the game uses the new one: git has them (for `_raw/`, see `ArtSource/README.md`). Unity holds only the current one.

## 5. The manifest

`docs/art/MANIFEST.csv`: one row per **slot**, the thing that is swapped whole (an icon, an effect kit, a track, a whole
character skin). UTF-8, 12 columns, fields with a comma in double quotes; check it with `csv.reader`.

| Column | Holds |
|---|---|
| `slot` | A stable id, never renamed or reused |
| `asset`, `category` | A human name; one of rig, hero, enemy, boss, npc, weapon, item-icon, effect, environment, prop, ui, font, store, music, sfx, pack, reference |
| `status` | `briefed`, `ai-draft`, `redrawing`, `hand-final`, `licensed`, or `unclassified` (cannot ship) |
| `ai_path`, `hand_path` | The folders, relative to `ArtSource/`. A hand-final row keeps its `ai_path`: it is the record that a draft came first |
| `path` | Art outside those folders, relative to the Unity art root (`../` for what a tool makes from the drawings) |
| `licence`, `ai_tool`, `date`, `brief`, `notes` | `brief` is relative to `ArtSource/` |

## 6. Slots in the game

The game points at a slot, so a new version is one changed entry. `item-icon/<id>` uses the item's id and is bound by the
`Icon` field of its `ItemDefinition`. A skin's part and label names are the template's, identical in every skin, so every
animation fits every skin; an NPC may add labels and never renames one.

## 7. Into Unity

The same relative path under `Assets/_BattleBomb/Art/`. Copy the current PNG or audio file alone, never its `.meta`, and
never masters, `_raw/` or briefs. Change art in `ArtSource/` and copy it again; never edit it inside `Assets/`.

## 8. Tests still to build (M9)

`ArtManifestTests` checks that a row covers every art file Unity holds, and is not `briefed` or `unclassified`. Still missing:

- **R2** names match their folders. **R3** no `.cs` in `Art/`.
  **R4** no duplicate GUIDs. **R6** its paths exist.
  **R7** every icon and skin in use is the row's current version. **R8** nothing references art outside the root.
- A menu item that writes Steam's disclosure: every slot whose current version is AI, and every hand-final one that began as AI.

## 9. Git

Commit briefs, current exports and hand masters. `_raw/` is ignored. Commit a version when it becomes current, not while
it is being tried.
