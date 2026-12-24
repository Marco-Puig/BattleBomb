# Art bible

What every prompt and drawing is checked against. Decisions behind it: D14, D15, D16, D47.

## 1. The look

**Clean-vector cartoon characters in a painted storybook world.** Characters have bold near-black outlines, flat
colour and one hard shadow tone. The world behind them is deeper and richer in colour, softer in contrast, and
crisp. A fighter and their shadow always stand out.

**Outlines mark what a player can touch:** characters, enemies, and anything that can be opened, hit, taken or
talked to. The environment has none. There is no fog, haze, bloom, glow or colour grade today; glowing effects may be
revisited (D63).

The characters alone sit close to Castle Crashers, so the difference is carried by the world, by the element that
colours a region, and by the four knights' own palettes.

## 2. Characters

- **Proportions are the Templar Knight's:** a head about two-thirds of the height, straight on a short round body with no
  visible neck; short arms with big round hands that carry the poses; stubby legs, small boots. Exact joints:
  `HERO_TEMPLATE.md` §3. Knights always wear closed helmets.
- **Enemies differ in silhouette** by archetype, so a crowd reads at a glance: small and round, lanky, tall, huge and blocky.
- **Ink is one warm near-black, `#1A1917`.** The outer line is about 1/36 of the character's height and inner lines half
  that; smooth, even, round-ended.
- **Colour is flat and saturated,** with one hard-edged shadow tone about 25% darker and slightly cooler, and at most one
  small highlight. No gradients, no texture.
- **Light comes from straight above,** so a mirrored character still looks right. Never paint a ground shadow: the engine casts it.
- **In the engine** sprites are lit cards with the shading painted in. No normal maps: AI drafts cannot make them
  consistently, and every redraw would need them too.
- **The test:** filled black and 64 px tall, you can still tell who it is and what it is doing.

## 3. Animation

Snappy anticipation, squash and stretch, follow-through on loose parts. A caster leans back while charging and
forward on release, inside the attack's own startup, so art never delays a hit. A character that is hit shows it.

## 4. Environments

- **Three zones:** a backdrop, simpler and cooler with distance in purples, teals and blues, never grey; the **play band**
  where fights happen; and sometimes a dark framing element at the screen's edge, never over the play band.
- **Shapes** are simplified, exaggerated and rounded: bulbous trees, curving hills, chunky rocks. Never semi-realistic.

**The shadow is the only depth cue, so nothing in the play band may compete with it:**
1. In a greyscale screenshot the floor sits between 55% and 85% brightness, with texture within about ±10%.
2. Only outlines and grounded shadows are darker than 45%. A spell's floor mark follows `EFFECTS.md` instead.
3. Scenery shadows stay out of the band, or soft and faint.
4. Two players and a crowd in greyscale: every shadow is findable at a glance.

## 5. Colour

**Loot owns the quality colours** (`Gameplay/Loot/QualityColors.cs`) and one shape: a ring on the ground, with a
vertical beam at the top of the ladder. Ten colours use up the wheel, so elements are told apart by **shape and
place**, never by hue alone. No spell uses a ring with a beam.

| Element | Base | Light | Dark | Shapes | On the target |
|---|---|---|---|---|---|
| Fire | `#FF7326` (proposed `#FF4A1C`: today it nearly matches Legendary) | `#FFF1B0` | `#9E1B0F` | Flame tongues, embers | Small flames |
| Ice | `#59BFFF` | `#E8FBFF` | `#1F6FA8` | Angular shards, crystal | Frost on the feet, a cool tint |
| Earth | `#8C6B40` | `#E3C99A` | `#4A3320` | Chunky rocks, pale dust | Small rocks round the head |
| Air | `#D9F2FF` | `#FFFFFF` | `#5FA3A0` | Swooshes, spirals, leaves | An upward swirl |

## 6. A region's climate

Its element sets the key light and the weather; the play band's rules still hold.

| Climate | Light | In the air |
|---|---|---|
| Fire | Warm orange-red, low | Embers, a dark warm backdrop |
| Ice | Pale blue-white, soft | Light snow, frost on edges |
| Earth | Ochre | Pebbles, a warm backdrop |
| Air | Crisp white, high | Streaming leaves, bright open sky |

## 7. Sizes

The largest a character is ever shown is the hero panel, about 1,550 px tall at 4K. Hand-drawn masters aim for
1,600 px; AI drafts reach about 1,400, which is enough.

## 9. Writing prompts

Subject, then pose or layout, then the style block word for word, then the output line.

- **Never name a game or an artist.** Describe the qualities instead.
- **Attach the approved picture** and say "Match the style of the attached image exactly: same outline weight and
  colour, same flat colours and single shadow tone." Edit rather than re-roll: "Keep everything the same; change only …".
- A one-shot burst animates well, since every frame is meant to differ. Things lying on the floor should state their
  brightness, or they come back too dark.
- Judge an effect at the size it is played, not on its sheet.
- Characters are portrait 1024×1536, icons and effect sheets square 1024×1024, scenes landscape 1536×1024.

### The character style block
```
Style: clean 2D vector cartoon art for a side-scrolling action game. Bold, smooth, clean outlines
in warm near-black (#1A1917): the outer silhouette line is thick, about 1/36 of the character's
height; inner detail lines are half that. Flat, saturated fill colours, each with exactly one
hard-edged shadow tone about 25% darker and slightly cooler, and at most one small highlight.
Light comes from directly above, so the shading is symmetrical left to right. No gradients, no
texture, no noise, no painted ground shadow. Big-head proportions: the head is about two-thirds
of the total height and sits straight on a short, round body with no visible neck; short arms
with big round hands; short stubby legs with small boots. Friendly, expressive, bouncy.
```

### The environment style block
```
Environment style: a whimsical storybook world painted for a 2D side-scrolling game. Simplified,
exaggerated, rounded shapes (bulbous trees, curving hills, chunky rocks) with clean painted edges,
rich saturated colour and bold colour contrast between layers. Crisp and clear: no fog, haze, bloom or
glow. Hand-painted but clearly stylised, never realistic: no photographic detail, no fine textures, no realistic
leaves or grass blades, no hazy washed-out distance. Distant layers are simpler and cooler (vivid
purples, teals and blues), near layers warmer and more saturated (greens and golds). Softer than
the game's bold-outlined characters and with no black outlines, so the characters and their
shadows stand out.
```

### The interior style block
```
Environment style: a whimsical storybook interior painted for a 2D side-scrolling game.
Simplified, exaggerated, rounded shapes (chunky rounded timber beams, big soft-cornered stones,
bulging barrels, curving shelves) with clean painted edges and rich, saturated, clear colour. Warm
hearth and candle light in golds and ambers, with cooler deep blues and purples in the shadowed
corners and through the windows, all painted as clean flat shapes. Crisp and clear: no fog, haze,
mist, bloom, glow halos or soft light overlay anywhere. Hand-painted but clearly stylised, never
realistic: no photographic detail, no fine textures, no realistic wood grain or stone pores, no
washed-out colours. The room itself has no black outlines; only the things a player can touch
(characters, the chest, the training dummy, the shopkeeper) carry the bold outline.
```

### The touchable-prop style block
```
Style: a touchable object in a 2D side-scrolling action game, drawn exactly like the game's
characters. Bold, smooth, clean outlines in warm near-black (#1A1917): the outer silhouette line is
thick, inner detail lines are half that. Flat, saturated fill colours, each with exactly one
hard-edged shadow tone about 25% darker and slightly cooler, and at most one small highlight. Light
comes from directly above, so the shading is symmetrical left to right. Chunky, rounded, slightly
exaggerated storybook shapes. No gradients, no fine texture or realistic wood grain, no noise, no
painted ground shadow, and no symbols, emblems or writing anywhere.
```

### The output line
```
Output: a single image, [portrait 1024x1536 | square 1024x1024], transparent background, the whole
subject inside the frame with a clear margin, nothing cropped, no text, no watermark, no border.
```
