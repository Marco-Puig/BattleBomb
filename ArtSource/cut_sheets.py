# Cuts ChatGPT sheets that were drawn on a grid into one image per piece, each centred on its canvas.
# Run from the repository root:
#   python ArtSource/cut_sheets.py            cut every sheet whose raw file exists
#   python ArtSource/cut_sheets.py effects    only the jobs whose name starts with "effects"
# The chest and the dummy are cut into pieces that line up on one shared canvas (place_chest, place_dummy).
# An effect drawn as frames stays one sheet, its frames lined up in their cells (place_frames).
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = os.path.dirname(os.path.abspath(__file__))
FILL = 0.85

SMALL = {'ember', 'snowflake', 'leaf', 'pebble', 'sparkle-a', 'sparkle-b', 'spark',
         'hit-light', 'hit-heavy', 'hit-crit',
         'candle-flame-a', 'candle-flame-b', 'dust-mote', 'coin', 'coin-edge', 'ice-chunk', 'ko-star'}
LONG = {'bolt', 'arc-level', 'arc-down', 'arc-up', 'arc-heavy', 'arc-launcher', 'speed-line',
        'spike-cluster', 'floor-crack'}
TALL = {'glow-beam', 'spike-a'}
# These burst out of the floor, so they stand on the bottom edge of their canvas: the pivot is the base.
GROUNDED = {'spike-a', 'spike-b', 'spike-c', 'spike-cluster'}


def effect_canvas(piece):
    if piece in SMALL or piece.startswith('static'):
        return 256, 256
    if piece in LONG:
        return 1024, 512
    if piece in TALL:
        return 512, 1024
    return 512, 512


KITS = {
    'fire': (4, 2, ['flame-tongue-a', 'flame-tongue-b', 'flame-tongue-c', 'flame-burst',
                    'ember', 'burn-flame', 'spark', None]),
    'ice': (4, 2, ['bolt', 'shard-a', 'shard-b', 'shard-c', 'frost-puff', 'snowflake', 'frost-crust', 'spark']),
    'earth': (4, 2, ['rock-a', 'rock-b', 'rock-c', 'pillar-a', 'pillar-b', 'dust-puff', 'pebble', 'spark']),
    'air': (4, 2, ['swoosh-a', 'swoosh-b', 'swoosh-c', 'spiral', 'leaf', 'speed-line', 'spark', None]),
    'melee': (5, 2, ['arc-level', 'arc-down', 'arc-up', 'arc-heavy', 'arc-launcher',
                     'hit-light', 'hit-heavy', 'hit-crit', 'dust-a', 'dust-b']),
    'loot': (4, 1, ['glow-ring', 'glow-beam', 'sparkle-a', 'sparkle-b']),
    'feedback': (5, 1, ['levelup-burst', 'sparkle-rise', 'heart', 'heart-pulse', 'fizzle-puff']),
}

# Soft glows and loose sparks that cross grid lines, and scenery that repeats, are cut by measured rectangles
# (x0, y0, x1, y1) instead.
RECTS = {
    'effects/loot': {'glow-ring': (0, 540, 505, 800), 'glow-beam': (505, 40, 800, 800)},
    'effects/lightning': {'static-a': (1073, 595, 1254, 717), 'static-b': (1289, 576, 1465, 746), 'static-c': (1192, 695, 1290, 797),
                          'static-d': (1072, 797, 1244, 960), 'static-e': (1297, 817, 1472, 911)},
    'village/road': {'verge': (137, 0, 905, 276), 'road': (137, 276, 905, 1024)},
    'village/hills': {'hills': (62, 0, 1448, 1024)},
}

JOBS = [('effects/' + kit, 'effects/AI/_raw/%s.png' % kit, cols, rows, names,
         'effects/%s/AI/%s-{}__ai_v1.png' % (kit, kit), effect_canvas)
        for kit, (cols, rows, names) in KITS.items()]

# Round 2 (2026-12-03): one tavern sheet feeds two slots, and Ice's spike wave has its own sheet.
JOBS += [
    ('effects/tavern', 'effects/AI/_raw/tavern.png', 3, 2,
     ['candle-flame-a', 'candle-flame-b', 'dust-mote', 'skip', 'skip', None],
     'effects/tavern/AI/tavern-{}__ai_v1.png', effect_canvas),
    ('effects/coins', 'effects/AI/_raw/tavern.png', 3, 2,
     ['skip', 'skip', 'skip', 'coin', 'coin-edge', None],
     'effects/coins/AI/coins-{}__ai_v1.png', effect_canvas),
    ('effects/ice-spikes', 'effects/AI/_raw/ice-spikes.png', 3, 2,
     ['spike-a', 'spike-b', 'spike-c', 'spike-cluster', 'ice-chunk', 'floor-crack'],
     'effects/ice/AI/ice-{}__ai_v1.png', effect_canvas),
    ('effects/lightning', 'effects/AI/_raw/lightning.png', 3, 2,
     ['bolt-a', 'bolt-b', 'bolt-c', 'arc-a', 'arc-b', 'skip'],
     'effects/air/AI/air-{}__ai_v1.png', effect_canvas),
    ('effects/ko-star', 'effects/AI/_raw/ko-star.png', 1, 1, ['ko-star'],
     'effects/feedback/AI/feedback-{}__ai_v1.png', effect_canvas),
    ('effects/floor-marks', 'effects/AI/_raw/floor-marks.png', 1, 4, ['fire', 'ice', 'earth', 'air'],
     'effects/{0}/AI/{0}-floor-mark__ai_v1.png', lambda piece: (1024, 384)),
]

# 'skip' marks a cell that was drawn only for reference: cut, then thrown away.
ICON = 'icons/items/{0}/AI/{0}__ai_v%d.png'
JOBS += [
    ('icons/batch-a', 'icons/items/AI/_raw/batch-a.png', 3, 2,
     ['skip', 'leather-chestplate', 'leather-boots', 'steel-helmet', 'steel-chestplate', 'steel-boots'],
     ICON % 1, lambda piece: (512, 512)),
    ('icons/batch-b', 'icons/items/AI/_raw/batch-b.png', 2, 1, ['hunting-knife', 'hunting-bow'],
     ICON % 1, lambda piece: (512, 512)),
    ('icons/batch-c', 'icons/items/AI/_raw/batch-c.png', 3, 1, ['terrier', 'lucky-charm', 'ember-stone'],
     ICON % 1, lambda piece: (512, 512)),
]
FILLS = {'icons': 0.80, 'effects/floor-marks': 0.94}

# The tavern's furniture is placed in the world by size (layout.json), so its pieces are saved
# trimmed to their solid edge: a canvas of None means "no canvas", and the bottom of the image is
# where the piece stands on the floor.
TAVERN = 'environments/castle-tavern/AI/castle-tavern-{}__ai_v1.png'
JOBS += [
    ('tavern/props-a', 'environments/castle-tavern/AI/_raw/props-a.png', 2, 2,
     ['bar-counter', 'back-shelf', 'hearth', 'barrel-pair'], TAVERN, lambda piece: None),
    ('tavern/props-b', 'environments/castle-tavern/AI/_raw/props-b.png', 2, 2,
     ['table', 'bench', 'barrel', 'stool'], TAVERN, lambda piece: None),
    ('tavern/door-frames', 'environments/castle-tavern/AI/_raw/door-frames.png', 2, 1,
     ['door-frame-left', 'door-frame-right'], TAVERN, lambda piece: None),
    ('tavern/dressing', 'environments/castle-tavern/AI/_raw/dressing.png', 3, 2,
     ['crates', 'lantern', 'pot-rack', 'rug', 'firewood', 'broom'], TAVERN, lambda piece: None),
    ('tavern/entrance', 'environments/castle-tavern/AI/_raw/entrance.png', 1, 1,
     ['entrance-arch'], TAVERN, lambda piece: None),
]

JOBS += [('village/' + sheet, 'environments/village/AI/_raw/village-%s.png' % sheet, cols, rows, names,
          'environments/village/AI/village-{}__ai_v1.png', lambda piece: None)
         for sheet, cols, rows, names in (
             ('road', 1, 2, ['verge', 'road']), ('hills', 1, 1, ['hills']),
             ('cottages', 2, 2, ['cottage-a', 'cottage-b', 'cottage-c', 'cottage-d']),
             ('shed', 2, 2, ['shed', 'stall', 'fence', 'patch']), ('cart', 2, 1, ['cart', 'well']))]

PIT, INSIDE = 'environments/pit/AI/', 'environments/big-slime-inside/AI/'
BIG_SLIME = 'props/big-slime/AI/'
CHAMPION = 'bosses/champion/AI/'
JOBS += [(job, folder + '_raw/%s.png' % sheet, cols, rows, names, out + '-{}__ai_v1.png', lambda piece: None)
         for job, folder, sheet, cols, rows, names, out in (
             ('pit/fence', PIT, 'pit-fence', 3, 2, ['fence', 'gate-posts', 'gate', 'gate-flat', 'stand', 'flag'], PIT + 'pit'),
             ('pit/crowd', PIT, 'pit-crowd', 3, 2, ['%s-%s' % (size, mood) for mood in ('cheer', 'boo')
                                                    for size in ('small', 'medium', 'large')], PIT + 'pit-crowd'),
              ('inside/pieces', INSIDE, 'inside-pieces', 2, 2, ['stall', 'bubble', 'lump', 'bubbles'], INSIDE + 'big-slime-inside'),
              ('props/big-slime-faces', BIG_SLIME, 'big-slime-faces', 3, 2,
               ['rest', 'eyeing', 'gulp', 'full', 'strain', 'relief'], BIG_SLIME + 'big-slime-face'),
             ('champion/arms', CHAMPION, 'champion-arms', 2, 2, ['arm-upper', 'arm-fore', 'hand-fist', 'hand-open'],
              CHAMPION + 'champion'),
             ('champion/faces', CHAMPION, 'champion-faces', 3, 2, ['rest', 'windup', 'swallow', 'full', 'hurt', 'dizzy'],
              CHAMPION + 'champion-face'),
              ('champion/goo', CHAMPION, 'champion-goo', 3, 2, ['puddle', 'slump', 'splat-a', 'splat-b', 'drop', 'drops'],
               'effects/goo/AI/goo'))]

JOBS += [('ui/' + kit, 'ui/AI/_raw/ui-' + kit + '.png', cols, rows, names,
          'ui/%s/AI/%s-{}__ai_v1.png' % (kit, kit), lambda piece: None)
         for kit, cols, rows, names in (
             ('frames', 3, 2, ['panel', 'button', 'ring', 'bar', 'bar-fill', 'pointer']),
             ('symbols', 4, 3, ['sack', 'sword', 'helmet', 'chestplate', 'boots', 'paw', 'charm', 'potion',
                                'padlock', 'controller', 'keyboard', 'cross']),
             ('emblems', 2, 2, ['fire', 'ice', 'earth', 'air']))]

# Greys the game colours in: as ChatGPT drew them, and as the game reads them. A floor mark's are its cracks, inside
# and edge; a slime's are its ink, the crowd's faces, its shadow, its body and its highlight.
SLIME_GREYS = [34, 70, 80, 122, 142, 174, 192, 246], [25, 74, 74, 138, 138, 196, 196, 255]
GREYS = {'effects/floor-marks': ([70, 72, 130, 134, 190, 192], [0, 0, 128, 128, 255, 255]), 'pit/crowd': SLIME_GREYS,
         'ui/frames': ([0, 255], [0, 255]), 'ui/symbols': ([0, 255], [255, 255]),
         'champion/arms': SLIME_GREYS, 'champion/faces': SLIME_GREYS, 'champion/goo': SLIME_GREYS}

# Held weapons sit on HERO_TEMPLATE §9's canvases with the grip on the pivot, not centred.
# name: (output, canvas, pivot fraction from bottom-left, length along the long axis, grip rule, or the
# grip's centre as a fraction of the drawing from its top left)
WEAPONS = {
    'knife': ('weapons/hunting-knife/AI/hunting-knife__ai_v1.png', (256, 640), (0.5, 0.125), 480, 'handle'),
    'bow': ('weapons/hunting-bow/AI/hunting-bow__ai_v1.png', (384, 768), (0.4, 0.5), 640, 'middle'),
    'arrow': ('weapons/hunting-bow/AI/hunting-bow-arrow__ai_v1.png', (512, 128), (0.5, 0.5), 400, 'centre'),
    'sword': ('weapons/sword/AI/sword__ai_v1.png', (512, 1152), (0.5, 0.2), 960, 'hilt'),
    'balons-sword': ('weapons/balons-sword/AI/balons-sword__ai_v2.png', (640, 1152), (0.5, 0.2), 960, (0.336, 0.797)),
    'onyx-ghoul': ('weapons/onyx-ghoul/AI/onyx-ghoul__ai_v1.png', (512, 1408), (0.5, 0.25), 1242, (0.5, 0.75)),
    'crystal-sword': ('weapons/crystal-sword/AI/crystal-sword__ai_v1.png', (512, 1152), (0.5, 0.2), 960, 'hilt'),
    'red-sword': ('weapons/red-sword/AI/red-sword__ai_v1.png', (512, 1152), (0.5, 0.2), 768, 'hilt'),
}
# job: (sheet, columns of its one row, the weapons in it)
WEAPON_SHEETS = {
    'weapons': ('weapons/AI/_raw/sheet.png', 3, ['knife', 'bow', 'arrow']),
    'weapons/sword': ('weapons/AI/_raw/sword.png', 1, ['sword']),
    'weapons/balons-sword': ('weapons/AI/_raw/balons-sword-2.png', 1, ['balons-sword']),
    'weapons/three': ('weapons/AI/_raw/swords-onyx-crystal-red-2.png', 3, ['onyx-ghoul', 'crystal-sword', 'red-sword']),
}


def trimmed(rgba, box):
    x0, y0, x1, y1 = box
    region = rgba[y0:y1, x0:x1]
    ys, xs = np.nonzero(region[:, :, 3] > 8)
    return Image.fromarray(region[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy())


def box_gap(box, y, x):
    y0, x0, y1, x1 = box
    dy = max(y0 - y, 0, y - y1)
    dx = max(x0 - x, 0, x - x1)
    return (dx * dx + dy * dy) ** 0.5


def gap_bounds(ink, rows):
    # For a sheet whose drawings sit low or high in their cells: the rows are split at the middles
    # of the widest empty horizontal bands between them, not at equal heights.
    empty = np.nonzero(~ink.any(axis=1))[0]
    bands = [r for r in np.split(empty, np.nonzero(np.diff(empty) > 1)[0] + 1)
             if len(r) and r[0] > 0 and r[-1] < len(ink) - 1]
    if len(bands) < rows - 1:
        return None
    return sorted((r[0] + r[-1]) / 2 for r in sorted(bands, key=len)[len(bands) - (rows - 1):])


def cut(sheet, cols, rows, names, rects=None, gaps=False):
    rgba = np.array(Image.open(sheet).convert('RGBA'))
    h, w = rgba.shape[:2]
    ink = rgba[:, :, 3] > 8
    lab, n = ndimage.label(ink, structure=np.ones((3, 3)))
    sizes = ndimage.sum(ink, lab, range(1, n + 1))
    centres = ndimage.center_of_mass(ink, lab, range(1, n + 1))
    bounds = gap_bounds(ink, rows) if gaps else None
    cells = {}
    for i, (size, (cy, cx)) in enumerate(zip(sizes, centres)):
        if size < 30:
            continue
        row = sum(cy >= b for b in bounds) if bounds else min(int(cy / (h / rows)), rows - 1)
        cell = row * cols + min(int(cx / (w / cols)), cols - 1)
        cells.setdefault(cell, []).append(i + 1)
    rects = rects or {}
    named = {c: ndimage.find_objects(np.isin(lab, cells[c]).astype(int))[0]
             for c, name in enumerate(names) if name and name not in rects and c in cells}
    for c, name in enumerate(names):
        if name is None and c in cells:
            for mark in cells.pop(c):
                cy, cx = centres[mark - 1]
                boxes = {k: (s[0].start, s[1].start, s[0].stop, s[1].stop) for k, s in named.items()}
                nearest = min(boxes, key=lambda k: box_gap(boxes[k], cy, cx))
                cells[nearest].append(mark)
    pieces, warnings = {}, []
    for name, box in rects.items():
        pieces[name] = trimmed(rgba, box)
    for cell, name in enumerate(names):
        found = cells.get(cell)
        if name is None or name in rects or name == 'skip':
            continue
        if not found:
            warnings.append('%s: cell %d is empty' % (name, cell + 1))
            continue
        keep = ndimage.binary_dilation(np.isin(lab, found), iterations=6)
        ys, xs = np.nonzero(keep)
        crop = rgba[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()
        crop[~keep[ys.min():ys.max() + 1, xs.min():xs.max() + 1]] = 0
        pieces[name] = Image.fromarray(crop)
        pieces[name].info['at'] = int(xs.min()), int(ys.min())
    return pieces, warnings


def solid(piece, at=128):
    a = np.array(piece)
    a[a[:, :, 3] < at] = 0
    img = Image.fromarray(a)
    return img.crop(img.getchannel('A').getbbox())


def on_canvas(piece, size, fill=FILL, grounded=False):
    cw, ch = size
    scale = min(cw * fill / piece.width, ch * fill / piece.height)
    img = piece.resize((max(1, round(piece.width * scale)), max(1, round(piece.height * scale))), Image.LANCZOS)
    canvas = Image.new('RGBA', size, (0, 0, 0, 0))
    y = (ch - img.height) // 2
    if grounded:
        rows = np.nonzero((np.array(img)[:, :, 3] > 128).any(axis=1))[0]
        y = ch - (rows.max() + 1 if len(rows) else img.height)
    canvas.alpha_composite(img, ((cw - img.width) // 2, y))
    return canvas


def grip(piece, rule):
    a = np.array(piece)[:, :, 3] > 128
    h, w = a.shape
    if rule == 'centre':
        rule = 0.5, 0.5
    if isinstance(rule, tuple):
        return w * rule[0], h * rule[1]
    if rule == 'hilt':
        # A sword: below its guard (the widest row), the grip is the longest run of rows of about
        # the same width, whether or not a wider pommel ends it.
        widths = row_widths(a)
        guard = int(np.argmax(widths))
        below = guard
        while below < h and widths[below] >= widths[guard] * 0.6:
            below += 1
        rest = widths[below:]
        typical = np.median(rest[rest > 0])
        near = np.nonzero(np.abs(rest - typical) <= typical * 0.2)[0]
        rows = below + max(np.split(near, np.nonzero(np.diff(near) > 1)[0] + 1), key=len)
        mids = [(np.nonzero(a[r])[0][0] + np.nonzero(a[r])[0][-1]) / 2 for r in rows]
        return float(np.mean(mids)), float(rows.mean())
    if rule == 'handle':
        y = int(h * 0.84)
    else:
        y = h // 2
    xs = np.nonzero(a[y])[0]
    runs = np.split(xs, np.nonzero(np.diff(xs) > 1)[0] + 1)
    wood = max(runs, key=len)
    return float(wood.mean()), float(y)


def scaled(piece, s):
    return piece.resize((max(1, round(piece.width * s)), max(1, round(piece.height * s))), Image.LANCZOS)


def mask(piece):
    return np.array(piece)[:, :, 3] > 128


def put(canvas, img, x, y):
    x, y = round(x), round(y)
    canvas.alpha_composite(img, (max(x, 0), max(y, 0)), (max(-x, 0), max(-y, 0)))


def iou(p, padded, m, x, y):
    win = padded[y + m:y + m + p.shape[0], x + m:x + m + p.shape[1]]
    return (p & win).sum() / max((p | win).sum(), 1)


def align(piece, target, x0, y0, ys, xs):
    # Slides piece over target and keeps the offset where their shapes overlap best (coarse, then fine).
    p, m = mask(piece), max(piece.size)
    padded = np.pad(mask(target), m)
    step = max(1, max(len(ys), len(xs)) // 48)
    best = max((iou(p, padded, m, x0 + dx, y0 + dy), dx, dy) for dy in ys[::step] for dx in xs[::step])
    near = [(dy, dx) for dy in range(best[2] - step, best[2] + step + 1) if ys[0] <= dy <= ys[-1]
            for dx in range(best[1] - step, best[1] + step + 1) if xs[0] <= dx <= xs[-1]]
    score, dx, dy = max((iou(p, padded, m, x0 + dx, y0 + dy), dx, dy) for dy, dx in near)
    return x0 + dx, y0 + dy, score


def spread(n):
    return list(range(-n, n + 1))


def save_set(root, pattern, canvases):
    for name, canvas in canvases.items():
        out = os.path.join(root, pattern.format(name))
        os.makedirs(os.path.dirname(out), exist_ok=True)
        canvas.save(out)


def preview(path, panels, marks):
    w, h = panels[0].size
    view = Image.new('RGBA', (w * len(panels), h), (236, 233, 222, 255))
    for i, panel in enumerate(panels):
        view.alpha_composite(panel, (i * w, 0))
    d = ImageDraw.Draw(view)
    for i, (x, y) in marks:
        x += i * w
        d.line([x - 14, y, x + 14, y], fill=(220, 40, 40, 255), width=4)
        d.line([x, y - 14, x, y + 14], fill=(220, 40, 40, 255), width=4)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    view.save(path)


# The chest: the box and the lid drawn twice (props/chest/brief.md). Every piece goes on one 768 x 768
# canvas, standing on its bottom centre, lined up so the box plus either lid makes the closed chest.
CHEST = 'props/chest/AI/chest-{}__ai_v1.png'
CHEST_CANVAS = 768
CHEST_WIDTH = 0.70


def place_chest(sheet, root=ROOT):
    pieces, warnings = cut(sheet, 2, 2, ['closed', 'base', 'lid-closed', 'lid-open'])
    for w in warnings:
        print('   ! ' + w)
    if len(pieces) < 4:
        return None
    src = {n: solid(img) for n, img in pieces.items()}
    W, H = src['closed'].size
    norm = {n: (1.0 if n == 'closed' else W / img.width) for n, img in src.items()}
    p = {n: (img if n == 'closed' else scaled(img, norm[n])) for n, img in src.items()}
    pos = {'closed': (0, 0)}
    bx, by, base_iou = align(p['base'], p['closed'], (W - p['base'].width) // 2, H - p['base'].height,
                             spread(H // 12), spread(W // 30))
    pos['base'] = (bx, by)
    lx, ly, lid_iou = align(p['lid-closed'], p['closed'], (W - p['lid-closed'].width) // 2, 0,
                            list(range(-(p['lid-closed'].height // 4), max(1, H - p['lid-closed'].height))),
                            spread(W // 30))
    pos['lid-closed'] = (lx, ly)
    base = mask(p['base'])
    bw = base.shape[1]
    sides = list(range(int(bw * 0.08), int(bw * 0.15))) + list(range(int(bw * 0.85), int(bw * 0.92)))
    tops = [np.argmax(base[:, x]) for x in sides if base[:, x].any()]
    hinge = by + float(np.median(tops))
    overlap = round(W * 0.02)
    pos['lid-open'] = (bx + (p['base'].width - p['lid-open'].width) // 2, hinge + overlap - p['lid-open'].height)
    top = min(y for x, y in pos.values())
    left = min(x for x, y in pos.values())
    right = max(x + p[n].width for n, (x, y) in pos.items())
    c = CHEST_CANVAS
    s = min(c * CHEST_WIDTH / W, (c - 16) / (H - top), (c - 16) / (right - left))
    canvases = {}
    for name, (x, y) in pos.items():
        canvas = Image.new('RGBA', (c, c), (0, 0, 0, 0))
        put(canvas, scaled(src[name], norm[name] * s), c / 2 + (x - W / 2) * s, c - (H - y) * s)
        canvases[name] = canvas
    lock = chest_lock(canvases)
    if lock is not None:
        canvases['lock'] = lock
    save_set(root, CHEST, canvases)
    hx, hy = c / 2 + (bx + p['base'].width / 2 - W / 2) * s, c - (H - hinge) * s
    hinge_pivot = (hx / c, 1 - hy / c)
    shut = canvases['base'].copy()
    shut.alpha_composite(canvases['lid-closed'])
    if lock is not None:
        shut.alpha_composite(lock)
    opened = canvases['lid-open'].copy()
    opened.alpha_composite(canvases['base'])
    preview(os.path.join(root, 'props/chest/AI/_raw/chest-preview.png'),
            [canvases['closed'], shut, opened], [(1, (hx, hy)), (2, (hx, hy))])
    print('props/chest      the closed chest is %d x %d px on its %d x %d canvas; hinge pivot (%.3f, %.3f)'
          % (round(W * s), round(H * s), c, c, *hinge_pivot))
    print('                 fits the closed chest: base %.2f, closed lid %.2f (1.00 = exact)%s'
          % (base_iou, lid_iou, '' if min(base_iou, lid_iou) >= 0.85 else '  ! check the preview'))
    print('                 sort order: the open lid behind the box, the closed lid in front of it%s'
          % (', the lock in front of both' if lock is not None else ''))
    if lock is not None:
        x0, y0, x1, y1 = lock.getchannel('A').getbbox()
        print('                 lock: the part of the box drawn over the closed lid, x %d-%d, y %d-%d on the canvas'
              % (x0, x1 - 1, y0, y1 - 1))
    return {'hinge': hinge_pivot, 'base_iou': base_iou, 'lid_iou': lid_iou, 'scale': s, 'lock': lock is not None}


def chest_lock(canvases, differ=60):
    # The lock plate is on the box, but it overlaps the closed lid's lower edge, so a lid drawn in front
    # of the box hides its top. The lock piece is the part of the box that matches the whole chest
    # where the lid does not, near the middle where the plate sits; it is drawn in front of the lid.
    whole, box, lid = (np.array(canvases[n]).astype(int) for n in ('closed', 'base', 'lid-closed'))
    both = (box[..., 3] > 128) & (lid[..., 3] > 128) & (whole[..., 3] > 128)
    near_box = np.abs(box[..., :3] - whole[..., :3]).sum(axis=2)
    near_lid = np.abs(lid[..., :3] - whole[..., :3]).sum(axis=2)
    front = both & (near_lid > near_box + differ)
    xs = np.nonzero(whole[..., 3] > 128)[1]
    if not front.any() or not len(xs):
        return None
    middle, half = (xs.min() + xs.max()) / 2, (xs.max() - xs.min()) / 2
    core = ndimage.binary_opening(front, iterations=2)
    lab, n = ndimage.label(core)
    centres = ndimage.center_of_mass(core, lab, range(1, n + 1))
    central = [i + 1 for i, (cy, cx) in enumerate(centres) if abs(cx - middle) < 0.2 * half]
    if not central:
        return None
    whole_parts, _ = ndimage.label(front)
    hit = np.unique(whole_parts[np.isin(lab, central)])
    keep = ndimage.binary_fill_holes(np.isin(whole_parts, hit[hit > 0]))
    keep = ndimage.binary_dilation(keep, iterations=2) & (box[..., 3] > 0)
    out = box.copy()
    out[~keep] = 0
    return Image.fromarray(out.astype(np.uint8))


# The dummy: the stand and the body (props/training-dummy/brief.md). Both go on one 768 x 1024 canvas,
# standing on its bottom centre, lined up so the stand plus the body make the whole dummy.
DUMMY = 'props/training-dummy/AI/training-dummy-{}__ai_v1.png'
DUMMY_CANVAS = (768, 1024)


def row_widths(m):
    out = np.zeros(m.shape[0])
    for y, row in enumerate(m):
        xs = np.nonzero(row)[0]
        out[y] = xs[-1] - xs[0] + 1 if len(xs) else 0
    return out


def place_dummy(sheet, root=ROOT):
    pieces, warnings = cut(sheet, 3, 2, ['whole', 'stand', 'body', 'straw-a', 'straw-b', 'straw-c'], gaps=True)
    for w in warnings:
        print('   ! ' + w)
    if not all(n in pieces for n in ('whole', 'stand', 'body')):
        return None
    src = {n: solid(pieces[n]) for n in ('whole', 'stand', 'body')}
    whole = src['whole']
    W, H = whole.size
    widths = row_widths(mask(whole))
    norm = {'whole': 1.0, 'stand': widths[int(H * 0.9):].max() / src['stand'].width}
    stand = scaled(src['stand'], norm['stand'])
    norm['body'] = widths[:max(1, H - stand.height)].max() / src['body'].width
    body = scaled(src['body'], norm['body'])
    sx, sy, stand_iou = align(stand, whole, (W - stand.width) // 2, H - stand.height,
                              spread(H // 25), spread(W // 25))
    bx, by, body_iou = align(body, whole, (W - body.width) // 2, 0,
                             list(range(-(H // 20), max(1, H - body.height + H // 20))), spread(W // 25))
    pos = {'whole': (0, 0), 'stand': (sx, sy), 'body': (bx, by)}
    bm = mask(body)
    foot = [np.nonzero(row)[0].mean() for row in bm[-max(2, bm.shape[0] // 40):] if row.any()]
    foot_x, foot_y = bx + float(np.mean(foot)), by + body.height
    cw, ch = DUMMY_CANVAS
    top = min(0, by, sy)
    left = min(0, bx, sx)
    right = max(W, bx + body.width, sx + stand.width)
    s = min(ch * 0.85 / H, cw * 0.85 / W, (ch - 16) / (H - top), (cw - 16) / (right - left))
    canvases = {}
    for name, (x, y) in pos.items():
        canvas = Image.new('RGBA', DUMMY_CANVAS, (0, 0, 0, 0))
        put(canvas, scaled(src[name], norm[name] * s), cw / 2 + (x - W / 2) * s, ch - (H - y) * s)
        canvases[name] = canvas
    for name in ('straw-a', 'straw-b', 'straw-c'):
        if name in pieces:
            canvases[name] = on_canvas(pieces[name], (256, 256))
    save_set(root, DUMMY, canvases)
    px, py = cw / 2 + (foot_x - W / 2) * s, ch - (H - foot_y) * s
    pivot = (px / cw, 1 - py / ch)
    rest = canvases['body'].copy()
    rest.alpha_composite(canvases['stand'])
    tipped = canvases['body'].rotate(-12, resample=Image.BICUBIC, center=(px, py))
    tipped.alpha_composite(canvases['stand'])
    preview(os.path.join(root, 'props/training-dummy/AI/_raw/dummy-preview.png'),
            [canvases['whole'], rest, tipped], [(1, (px, py)), (2, (px, py))])
    print('props/training-dummy  the whole dummy is %d x %d px on its %d x %d canvas; post-foot pivot (%.3f, %.3f)'
          % (round(W * s), round(H * s), cw, ch, *pivot))
    print('                 fits the whole dummy: stand %.2f, body %.2f (1.00 = exact)%s'
          % (stand_iou, body_iou, '' if min(stand_iou, body_iou) >= 0.85 else '  ! check the preview'))
    print('                 sort order: the body behind the stand')
    return {'pivot': pivot, 'stand_iou': stand_iou, 'body_iou': body_iou, 'scale': s}


# Effects drawn as the frames of one life: (columns, rows, how many frames stand on the ground before the
# rest lift off it, how many line up on their left ends).
FRAMES = {'fire-blast': (4, 2, 5, 0), 'fire-rush': (2, 4, 8, 6),
          'air-whirl': (4, 2, 3, 0), 'air-rush': (2, 4, 4, 6)}
GROUND, MARGIN = 16, 12


def place_frames(sheet, root=ROOT):
    # Every frame gets the same scale and the same ground line, GROUND px above its cell's bottom edge. The
    # frames keep their places left to right, and their whole span is centred in the cell.
    name = os.path.splitext(os.path.basename(sheet))[0]
    cols, rows, standing, lined = FRAMES[name]
    pieces, warnings = cut(sheet, cols, rows, range(cols * rows))
    grid = Image.new('RGBA', Image.open(sheet).size)
    cw, ch = grid.width // cols, grid.height // rows
    frames = []
    for n, piece in pieces.items():
        x, y = piece.info['at'][0] - n % cols * cw, piece.info['at'][1] - n // cols * ch
        x0, y0, x1, y1 = Image.fromarray(mask(piece)).getbbox()
        x = frames[0][2] - x0 if 0 < n < lined else x
        ground = y + y1 if n < standing else ground
        frames.append((x, y - ground, x + x0, x + x1, ground - y - y0))
    xs, ys, lefts, rights, heights = zip(*frames)
    middle, wide = (min(lefts) + max(rights)) / 2, max(rights) - min(lefts)
    s = min(1, (cw - 2 * MARGIN) / wide, (ch - GROUND - MARGIN) / max(heights))
    for n, x, y in zip(pieces, xs, ys):
        put(grid, scaled(pieces[n], s), (n % cols + 0.5) * cw + (x - middle) * s, (n // cols + 1) * ch - GROUND + y * s)
    save_set(root, 'effects/%s/AI/{}__ai_v1.png' % name.rsplit('-', 1)[0], {name: grid})
    print('effects/%-10s scale %.3f, ground %d px up, first left end %d px in, widest %d px, tallest %d px%s' % (
        name, s, GROUND, cw / 2 + (lefts[0] - middle) * s, max(np.subtract(rights, lefts)) * s, max(heights) * s,
        ''.join('\n   ! ' + w for w in warnings)))


# Inside the big slime, the tunnel's round opening: its middle, at the picture's right edge, and its half width and height.
TUNNEL = (1535, 554), (68, 73)


def place_room(sheet, root=ROOT):
    # The room as it is, and its tunnel squeezed shut: everything within REACH openings of the middle is drawn in
    # until the wall around the opening meets there. Only the part that moved is kept, at its own place.
    room, reach, shut = Image.open(sheet).convert('RGB'), 4, 1.05
    a, ((cx, cy), (rx, ry)) = np.array(room).astype(float), TUNNEL
    x0, y0, y1 = cx - reach * rx, cy - reach * ry, cy + reach * ry
    y, x = np.mgrid[y0:y1, x0:room.width] - 1e-6
    r = np.hypot((x - cx) / rx, (y - cy) / ry)
    pull = np.where(r < reach, shut + (reach - shut) * (r / reach) ** (reach / (reach - shut)), r) / r
    at = cy + (y - cy) * pull, cx + (x - cx) * pull
    squeezed = np.dstack([ndimage.map_coordinates(a[..., c], at, order=1, mode='nearest') for c in range(3)])
    save_set(root, INSIDE + 'big-slime-inside-{}__ai_v1.png',
             {'room': room, 'clenched': Image.fromarray(squeezed.round().astype(np.uint8))})
    print('inside/room      clenched goes over the room at x %d, y %d from its top left' % (x0, y0))


# The slimes (enemies/brief.md). A sheet is four drawings: the body without a face, then at rest, winding up and
# hurt. A body is cut into a back (its outline, filled with its greys, very slightly see-through) and a front (its
# greys alone), and its face is lifted off. All of one slime's pieces share a canvas, its body standing in the middle.
SLIME_CANVAS, INK, SHADOW, BODY, SOLID = 512, 25, 138, 196, 0.92
# name: (its shadow, body and highlight as ChatGPT drew them, its outline's width, its body changes to wind up)
SLIMES = {'slime-grunt': ((131, 183, 255), 18, False), 'slime-ranged': ((133, 180, 239), 13, True),
          'slime-brute': ((128, 179, 242), 8, True)}


def slime_layers(piece, drawn, line):
    near = lambda m, r: ndimage.distance_transform_edt(~m) <= r
    a = np.array(piece)
    inside, depth = a[..., 3] > 128, ndimage.distance_transform_edt(a[..., 3] > 128)
    v = np.interp(a[..., :3].mean(-1), (45,) + drawn, (INK, SHADOW, BODY, 255))
    for grey in (SHADOW, BODY, 255):
        v[np.abs(v - grey) < 10] = grey
    dark, edge = inside & (v < 82), depth <= line + 3
    # The face is the ink that doesn't join the outline, and eyes that do: white ringed with ink, or solid ink.
    lab, _ = ndimage.label(dark | ~inside)
    joined = dark & (lab == lab[0, 0])
    eyes, count = ndimage.label(inside & (v > 235))
    white = np.isin(eyes, [i for i in range(1, count + 1)
                           if dark[near(eyes == i, 4) & ~near(eyes == i, 2)].mean() > 0.75])
    thick = near(joined & (ndimage.distance_transform_edt(dark) > line * 0.8) & (depth > line * 2), line * 0.8)
    face = near(ndimage.binary_opening(ndimage.binary_fill_holes((dark & ~joined) | thick)), 2)
    face |= ndimage.distance_transform_edt(near(white, line + 16)) > 16
    tone = v[tuple(ndimage.distance_transform_edt(~inside | near(dark | white, 3), return_indices=True)[1])]
    uninked, lifted = np.clip((v - INK) / (tone - INK), 0, 1), face & ~edge
    clear = np.where(edge, uninked, 1)
    seen = np.where(near(white, 3), 1, np.clip((BODY - v) / (BODY - INK), 0, 1)) * face
    return [Image.fromarray(np.dstack([grey, grey, grey, alpha * a[..., 3]]).round().astype(np.uint8))
            for grey, alpha in ((np.where(lifted, tone, v), 1 - (1 - SOLID) * np.where(lifted, 1, uninked) * inside),
                                (np.where(edge | face, tone, v), clear),
                                (np.where(near(white, 3), v, INK), seen))]


def place_slime(sheet, root=ROOT):
    name = os.path.splitext(os.path.basename(sheet))[0]
    drawn, line, changes = SLIMES[name]
    pieces, warnings = cut(sheet, 2, 2, ['body', 'rest', 'windup', 'hurt'])
    boxes = {n: Image.fromarray(mask(p)).getbbox() for n, p in pieces.items()}
    middle = {n: (b[0] + b[2]) / 2 for n, b in boxes.items()}
    if changes:
        feet = {n: np.nonzero(mask(pieces[n])[boxes[n][3] - 6])[0][[0, -1]].mean() for n in ('body', 'windup')}
        middle['windup'] = feet['windup'] + middle['body'] - feet['body']
    s = min((SLIME_CANVAS / 2 - 4) / max(middle[n] - b[0], b[2] - middle[n]) for n, b in boxes.items())
    out = {}
    for n, piece in pieces.items():
        back, front, face = slime_layers(piece, drawn, line)
        layers = {'-back': back, '-front': front} if n == 'body' else {'-face-' + n: face}
        if n == 'windup' and changes:
            layers.update({'-back-windup': back, '-front-windup': front})
        for key, img in layers.items():
            out[key] = Image.new('RGBA', (SLIME_CANVAS, SLIME_CANVAS), (0, 0, 0, 0))
            put(out[key], scaled(img, s), SLIME_CANVAS / 2 - middle[n] * s, SLIME_CANVAS - 3 - boxes[n][3] * s)
    out[''] = Image.alpha_composite(Image.alpha_composite(out['-back'], out['-front']), out['-face-rest'])
    save_set(root, 'enemies/%s/AI/%s{}__ai_v1.png' % (name, name), out)
    print('enemies/%-13s %d pieces, scale %.2f; its body is %.3f of the canvas tall%s' % (
        name, len(out), s, (boxes['body'][3] - boxes['body'][1]) * s / SLIME_CANVAS,
        ''.join('\n   ! ' + w for w in warnings)))


PLACED = [('props/chest', 'props/chest/AI/_raw/chest.png', place_chest),
          ('props/training-dummy', 'props/training-dummy/AI/_raw/dummy.png', place_dummy)]
PLACED += [('effects/' + name, 'effects/AI/_raw/%s.png' % name, place_frames) for name in FRAMES]
PLACED += [('inside/room', INSIDE + '_raw/inside-room.png', place_room)]
PLACED += [('enemies/' + name, 'enemies/AI/_raw/%s.png' % name, place_slime) for name in SLIMES]


def place_weapons(sheet, cols, names, root=ROOT):
    pieces, warnings = cut(sheet, cols, 1, names)
    for name, piece in pieces.items():
        out, (cw, ch), (fx, fy), length, rule = WEAPONS[name]
        scale = length / max(piece.width, piece.height)
        img = piece.resize((max(1, round(piece.width * scale)), max(1, round(piece.height * scale))), Image.LANCZOS)
        gx, gy = grip(img, rule)
        canvas = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
        canvas.alpha_composite(img, (round(cw * fx - gx), round(ch * (1 - fy) - gy)))
        kept = (np.array(canvas)[:, :, 3] > 128).sum() / max((np.array(img)[:, :, 3] > 128).sum(), 1)
        path = os.path.join(root, out)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        canvas.save(path)
        print('weapons          %-6s on %dx%d, %.0f%% inside the canvas' % (name, cw, ch, kept * 100))
        if rule == 'hilt':
            a = np.array(img)[:, :, 3] > 128
            xs = np.nonzero(a[int(gy)])[0]
            print('                 grip %d px wide at the pivot (the knife handle the grip hand fits is 93)%s'
                  % (xs[-1] - xs[0] + 1, '' if np.argmax(row_widths(a)) > a.shape[0] / 2
                     else '\n   ! the widest part is in the top half: is the sword upside down?'))
    for w in warnings:
        print('   ! ' + w)


def run(only='', root=ROOT):
    for job, (sheet, cols, names) in WEAPON_SHEETS.items():
        path = os.path.join(root, sheet)
        if job.startswith(only) and os.path.exists(path):
            place_weapons(path, cols, names, root)
    for job, sheet, place in PLACED:
        path = os.path.join(root, sheet)
        if job.startswith(only) and os.path.exists(path):
            place(path, root)
    for job, sheet, cols, rows, names, pattern, canvas_for in JOBS:
        path = os.path.join(root, sheet)
        if not job.startswith(only) or not os.path.exists(path):
            continue
        pieces, warnings = cut(path, cols, rows, names, RECTS.get(job))
        for name, piece in pieces.items():
            out = os.path.join(root, pattern.format(name))
            os.makedirs(os.path.dirname(out), exist_ok=True)
            size = canvas_for(name)
            fill = FILLS.get(job, FILLS.get(job.split('/')[0], FILL))
            img = solid(piece) if size is None else on_canvas(piece, size, fill, name in GROUNDED)
            if job in GREYS:
                a = np.array(img)
                a[..., :3] = np.interp(a[..., :3].mean(-1), *GREYS[job]).round()[..., None]
                img = Image.fromarray(a)
            img.save(out)
        print('%-16s %d pieces%s' % (job, len(pieces), ''.join('\n   ! ' + w for w in warnings)))


if __name__ == '__main__':
    run(sys.argv[1] if len(sys.argv) > 1 else '')
