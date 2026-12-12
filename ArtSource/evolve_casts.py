# Colours the casts' drawings for their stronger looks (EFFECTS.md "Evolutions"), so no look needs drawing again.
# Run from the repository root: python -B ArtSource/evolve_casts.py
# Each piece's new drawing is <kit>-<piece>-<variant>__ai_v1.png, beside the drawing it was coloured from.
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.dirname(os.path.abspath(__file__))
RED, SHADE, AMBER, CORE = range(4)
FIRE = np.array([[255, 74, 28], [158, 27, 15], [255, 184, 76], [255, 241, 176], [78, 44, 48], [58, 32, 34]], float)
BLUE = {RED: (46, 104, 255), SHADE: (24, 44, 160), AMBER: (150, 205, 255)}
# A gem's colours from its darkest facet to its brightest: (brightness, colour).
VIOLET = [(0, (20, 16, 24)), (60, (58, 24, 120)), (110, (104, 44, 190)), (160, (150, 84, 235)), (210, (205, 160, 255)),
          (245, (248, 240, 255))]
EMERALD = [(0, (20, 18, 16)), (45, (10, 72, 52)), (80, (14, 110, 74)), (120, (26, 160, 100)), (165, (70, 212, 140)),
           (215, (190, 255, 214))]
RUBY = [(0, (20, 16, 18)), (45, (88, 6, 34)), (80, (140, 10, 48)), (120, (204, 24, 66)), (165, (244, 84, 112)),
        (215, (255, 206, 214))]
DIAMOND = [(0, (20, 20, 24)), (45, (104, 122, 150)), (80, (148, 170, 196)), (120, (196, 214, 232)), (165, (230, 240, 250)),
           (215, (255, 255, 255))]


def painted(a, where, colour, soft=0.8):
    w = np.clip(ndimage.gaussian_filter(where.astype(float), soft), 0, 1)[..., None]
    out = a.copy()
    out[..., :3] = a[..., :3] * (1 - w) + colour * w
    return out


def blue(a, tip=1.1, rim=1e9):
    """One frame of fire turned blue above `tip` of its height, and everywhere further than `rim` pixels from its core."""
    smooth = ndimage.gaussian_filter(a[..., :3], (1.5, 1.5, 0))
    tone = np.argmin(((smooth[..., None, :] - FIRE) ** 2).sum(-1), -1)
    flame = (a[..., 3] > 60) & (tone <= CORE)
    if not flame.any():
        return a
    y, x = np.mgrid[:a.shape[0], :a.shape[1]]
    rows = np.where(flame.any(1))[0]
    hot = flame & (tone >= AMBER)
    away = ndimage.distance_transform_edt(~hot) if hot.any() else np.full(a.shape[:2], 99.)
    turned = (rows[-1] - y) / max(1, np.ptp(rows)) > tip + 0.07 * np.sin(x / 17)
    turned |= away > rim + 6 * np.sin(x / 23 + y / 19)
    for t, colour in BLUE.items():
        a = painted(a, flame & turned & (tone == t), np.array(colour, float), 0.6)
    return a


def frames(a, cols, rows, colour):
    return np.concatenate([np.concatenate([colour(c) for c in np.split(r, cols, 1)], 1) for r in np.split(a, rows)])


def brightness(a):
    return a[..., :3] @ np.array([0.299, 0.587, 0.114])


def gem(a, where, colours):
    levels, tones = zip(*colours)
    return painted(a, where, np.stack([np.interp(brightness(a), levels, c) for c in zip(*tones)], -1))


def facets(a):
    return (a[..., 3] > 60) & (brightness(a) >= 38)


def heart(a):
    """An ice drawing with its dark facets turned violet."""
    dark = ndimage.binary_opening(facets(a) & (brightness(a) < 128), iterations=3)
    return gem(a, ndimage.binary_dilation(dark, iterations=3) & facets(a), VIOLET)


def gems(a, stones):
    """An earth drawing with some of its stones turned to gems: {which stone, counted from its biggest, 0: its colours}."""
    parts, n = ndimage.label(ndimage.binary_erosion(facets(a), iterations=2))
    biggest = 1 + np.argsort(-ndimage.sum(parts > 0, parts, range(1, n + 1)))
    for stone, colours in stones.items():
        a = gem(a, ndimage.binary_dilation(parts == biggest[stone], iterations=3) & facets(a), colours)
    return a


# (kit, pieces, variant, how it is coloured)
LOOKS = [
    ('fire', ['blast'], 'tips', lambda a: frames(a, 4, 2, lambda f: blue(f, tip=0.58))),
    ('fire', ['blast'], 'blue', lambda a: frames(a, 4, 2, lambda f: blue(f, tip=0.5, rim=16))),
    ('fire', ['rush'], 'blue', lambda a: frames(a, 2, 4, lambda f: blue(f, rim=16))),
    ('fire', ['ember'], 'blue', lambda a: blue(a, rim=-9)),
    ('ice', ['spike-a', 'spike-b', 'spike-cluster'], 'heart', heart),
    ('earth', ['rock-a', 'pillar-a'], 'gem', lambda a: gems(a, {1: EMERALD})),
    ('earth', ['rock-b', 'pillar-b'], 'gem', lambda a: gems(a, {1: RUBY})),
    ('earth', ['rock-a'], 'gems', lambda a: gems(a, {0: EMERALD, 1: RUBY})),
    ('earth', ['rock-b'], 'gems', lambda a: gems(a, {0: RUBY, 1: DIAMOND})),
    ('earth', ['rock-c'], 'gems', lambda a: gems(a, {0: DIAMOND})),
    ('earth', ['pillar-a'], 'gems', lambda a: gems(a, {1: EMERALD, 2: RUBY, 3: DIAMOND})),
    ('earth', ['pillar-b'], 'gems', lambda a: gems(a, {1: RUBY, 2: EMERALD, 3: DIAMOND, 4: EMERALD, 5: RUBY})),
    ('earth', ['pebble'], 'emerald', lambda a: gems(a, {0: EMERALD})),
    ('earth', ['pebble'], 'ruby', lambda a: gems(a, {0: RUBY})),
    ('earth', ['pebble'], 'diamond', lambda a: gems(a, {0: DIAMOND})),
]


def run(root=ROOT):
    for kit, pieces, variant, colour in LOOKS:
        for piece in pieces:
            path = os.path.join(root, 'effects', kit, 'AI', '%s-%s%%s__ai_v1.png' % (kit, piece))
            drawing = np.asarray(Image.open(path % '').convert('RGBA')).astype(float)
            Image.fromarray(colour(drawing).clip(0, 255).round().astype(np.uint8)).save(path % ('-' + variant))


if __name__ == '__main__':
    run()
