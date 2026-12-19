# Cuts a skin's ChatGPT parts sheets into rig parts on the template's canvases (HERO_TEMPLATE.md §4, §10).
# Run from the repository root:
#   python ArtSource/rig/hero-template/cut_parts.py                   the knight: write the parts and a preview
#   python ArtSource/rig/hero-template/cut_parts.py castle-barkeep    another skin on the same body
#   python ArtSource/rig/hero-template/cut_parts.py castle-patron-1   a seated patron (castle-patron-2 likewise)
#   add --measure to print each part's extent around its pivot instead
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(HERE, 'guides'))
import make_guides as g  # noqa: E402

SHEET_A = ['head-neutral', 'torso-default', 'arm-front-default', 'arm-back-default',
           'hand-front-open', 'hand-back-open', 'leg-front-default', 'leg-back-default']
SHEET_B = ['head-attack', 'head-hurt', 'head-ko', 'hand-front-fist', 'hand-front-grip', 'hand-back-fist', 'hand-back-grip']
# skin: (its folder under ArtSource, [(raw sheet, drawings per row, names in reading order)])
SKINS = {
    'hero-template': ('rig/hero-template', [
        ('sheet-a.png', [2, 4, 2], SHEET_A),
        ('sheet-b.png', [2, 1, 4], SHEET_B),
    ]),
    'castle-barkeep': ('npcs/castle-barkeep', [
        ('barkeep-a.png', [2, 4, 2], SHEET_A),
        ('barkeep-b.png', [2, 1, 4], ['head-greet', 'head-cheer', 'head-blink', 'hand-front-fist',
                                      'hand-front-grip', 'hand-back-fist', 'hand-back-grip']),
        ('barkeep-c.png', [2, 2], ['back-piece-default', 'waist-piece-default', 'mug', 'hand-back-cloth']),
    ]),
}
# The four knights (heroes/brief.md); two of them have a loose part, in a fourth row.
for knight, loose in (('ash', ['back-piece-default']), ('quake', []), ('frost', []), ('gust', ['back-piece-default'])):
    SKINS[knight] = ('heroes/' + knight, [(knight + '-a.png', [2, 4, 2] + [1] * len(loose), SHEET_A + loose),
                                          (knight + '-b.png', [2, 1, 4], SHEET_B)])
# The tavern's patrons sit behind the table, so they have no legs: one sheet each (guides/parts-sheet-seated.png).
SEATED = ['head-neutral', 'head-cheer', 'torso-default', 'arm-front-default', 'arm-back-default',
          'hand-front-grip', 'hand-back-open']
for n in (1, 2):
    SKINS['castle-patron-%d' % n] = ('npcs/castle-patrons/castle-patron-%d' % n,
                                     [('patron-%d.png' % n, [2, 1, 4], SEATED)])
# Where the hand starts on a drawn arm, as a share of its height, when the arm's narrowest row is not its wrist.
WRIST = {'ash': 1, 'quake': 0.64, 'gust': 1}
PIVOT_END = {'head': 'bottom', 'torso': 'bottom', 'arm': 'top', 'hand': 'top', 'leg': 'top'}
HANGING = ('back-piece', 'waist-piece')
NORMALISE_TO = {'head': 'head-neutral', 'hand-front': 'hand-front-open', 'hand-back': 'hand-back-open'}
# A hand drawn holding something is matched to its open hand by the wrist cap: its area includes the thing.
HOLDING = {'hand-back-cloth'}
BASE = {'head': 'head-neutral', 'torso': 'torso-default', 'arm': 'arm-front-default',
        'hand': 'hand-front-open', 'leg': 'leg-front-default',
        'back-piece': 'back-piece-default', 'waist-piece': 'waist-piece-default'}
# Held props follow the weapon rules (§9, §10): name: (canvas, pivot fraction from bottom-left, drawn height)
PROPS = {'mug': ((384, 320), (0.30, 0.50), 200)}
# A skin drawn without an open front hand (a seated patron) sizes its hands by the open back hand instead.
FALLBACK = {'hand-front-open': 'hand-back-open'}


def present(parts, ref):
    return ref if ref in parts else FALLBACK.get(ref)


def folders(skin):
    folder = os.path.join(ART, SKINS[skin][0])
    return os.path.join(folder, 'AI', '_raw'), os.path.join(folder, 'AI')


def template_size(cat):
    shapes = [sh for v in g.VARIANTS[cat].values() for sh in v]
    x0, y0, x1, y1 = g.bounds(shapes)
    if cat == 'head':
        return 'above', y1
    if cat == 'torso':
        return 'neck', g.CHILD_JOINTS['torso']['neck'][1]
    return 'below', -y0


def drawn_size(img, pivot, how):
    px, py = pivot
    if how == 'above':
        return py
    if how == 'neck':
        return py - ball_pivot(img, 'top')[1]
    return img.shape[0] - py


def category(name):
    for cat in HANGING:
        if name.startswith(cat + '-'):
            return cat
    return name.split('-')[0]


def extract(path, rows, names):
    rgba = np.array(Image.open(path).convert('RGBA'))
    solid = rgba[:, :, 3] > 128
    lab, n = ndimage.label(solid, structure=np.ones((3, 3)))
    sizes = ndimage.sum(solid, lab, range(1, n + 1))
    objs = ndimage.find_objects(lab)
    big = [i + 1 for i, sz in enumerate(sizes) if sz > solid.size * 0.002]
    if len(big) != len(names):
        print('   ! %s: %d drawings found, %d expected' % (os.path.basename(path), len(big), len(names)))
    centres = {i: ndimage.center_of_mass(solid, lab, i) for i in big}
    order = sorted(big, key=lambda i: centres[i][0])
    ordered, k = [], 0
    for r in rows:
        ordered += sorted(order[k:k + r], key=lambda i: centres[i][1]); k += r
    owner = {i: [i] for i in ordered}
    for j, sz in enumerate(sizes):
        j += 1
        if j in owner or sz < 20:
            continue
        sy, sx = ndimage.center_of_mass(solid, lab, j)
        best = min(ordered, key=lambda i: gap(objs[i - 1], sy, sx))
        if gap(objs[best - 1], sy, sx) < 90:
            owner[best].append(j)
    parts = {}
    for name, i in zip(names, ordered):
        keep = np.isin(lab, owner[i])
        ys, xs = np.nonzero(keep)
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        crop = rgba[y0:y1, x0:x1].copy()
        crop[~keep[y0:y1, x0:x1]] = 0
        parts[name] = crop
    return parts


def gap(sl, y, x):
    dy = max(sl[0].start - y, 0, y - sl[0].stop)
    dx = max(sl[1].start - x, 0, x - sl[1].stop)
    return (dx * dx + dy * dy) ** 0.5


def spans(img):
    solid = img[:, :, 3] > 128
    widths, centres = [], []
    for row in solid:
        xs = np.nonzero(row)[0]
        widths.append(xs[-1] - xs[0] + 1 if len(xs) else 0)
        centres.append((xs[0] + xs[-1]) / 2 if len(xs) else 0)
    return np.array(widths, float), np.array(centres, float)


def ball_pivot(img, end):
    widths, centres = spans(img)
    h = len(widths)
    order = range(h) if end == 'top' else range(h - 1, -1, -1)
    smooth = np.convolve(widths, np.ones(5) / 5, mode='same')
    rows = list(order)[: int(h * 0.35)]
    peak = rows[len(rows) // 3]
    for a, b, c in zip(rows, rows[1:], rows[2:]):
        if smooth[b] >= smooth[a] and smooth[b] > smooth[c] + 0.5 and abs(b - rows[0]) > 4:
            peak = b
            break
    return float(centres[peak]), float(peak)


def hang_pivot(img, cat):
    x0, y0, x1, y1 = g.bounds([sh for v in g.VARIANTS[cat].values() for sh in v])
    py = img.shape[0] * y1 / (y1 - y0)
    _, centres = spans(img)
    return float(centres[min(int(py), len(centres) - 1)]), float(py)


def pivot(name, img):
    cat = category(name)
    return hang_pivot(img, cat) if cat in HANGING else ball_pivot(img, PIVOT_END[cat])


def cap_width(img):
    widths, _ = spans(img)
    return widths[int(ball_pivot(img, 'top')[1])]


def handle_grip(img):
    solid = img[:, :, 3] > 128
    h, w = solid.shape
    holes, n = ndimage.label(ndimage.binary_fill_holes(solid) & ~solid)
    best = None
    for i in range(1, n + 1):
        ys, xs = np.nonzero(holes == i)
        if len(ys) > solid.size * 0.002 and xs.mean() < w * 0.45 and (best is None or xs.mean() < best[0]):
            best = (xs.mean(), ys.mean())
    if best is None:
        ys, xs = np.nonzero(solid[:, : max(1, w // 4)])
        return float(xs.mean()), float(ys.mean())
    y = int(round(best[1]))
    xs = np.nonzero(solid[y])[0]
    bar = np.split(xs, np.nonzero(np.diff(xs) > 1)[0] + 1)[0]
    return float(bar.mean()), float(y)


def trim_hand_off_arm(img, at=None):
    widths, _ = spans(img)
    h = len(widths)
    lo, hi = int(h * 0.45), int(h * 0.9)
    wrist = int(h * at) if at else lo + int(np.argmin(widths[lo:hi]))
    out = img.copy()
    out[wrist + 4:] = 0
    ys = np.nonzero(out[:, :, 3] > 0)[0]
    return out[: ys.max() + 1]


def area(img):
    return float((img[:, :, 3] > 128).sum())


def resized(img, scale):
    im = Image.fromarray(img)
    w, h = im.size
    return np.array(im.resize((max(1, round(w * scale)), max(1, round(h * scale))), Image.LANCZOS))


def largest_shape(img):
    solid = img[:, :, 3] > 128
    lab, _ = ndimage.label(solid, structure=np.ones((3, 3)))
    nearest = ndimage.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    out = img.copy()
    out[lab[tuple(nearest)] != np.bincount(lab[solid]).argmax()] = 0
    return out


def prepare(skin='hero-template', raw=None):
    raw = raw or folders(skin)[0]
    parts = {}
    for sheet, rows, names in SKINS[skin][1]:
        if os.path.exists(os.path.join(raw, sheet)):
            parts.update(extract(os.path.join(raw, sheet), rows, names))
    props = {n: parts.pop(n) for n in list(parts) if n in PROPS}
    for name in list(parts):
        if category(name) == 'arm':
            parts[name] = trim_hand_off_arm(parts[name], WRIST.get(skin))
    pivots = {n: pivot(n, img) for n, img in parts.items()}
    fit = {}
    for cat, ref in BASE.items():
        ref = present(parts, ref)
        if ref in parts:
            how, target = template_size(cat)
            fit[cat] = target / drawn_size(parts[ref], pivots[ref], how)
    scales = {}
    for name in parts:
        key = 'head' if category(name) == 'head' else '-'.join(name.split('-')[:2])
        ref = present(parts, NORMALISE_TO.get(key))
        if name in HOLDING:
            ratio = cap_width(parts[ref]) / cap_width(parts[name])
        else:
            ratio = (area(parts[ref]) / area(parts[name])) ** 0.5 if ref and ref != name else 1.0
        if category(name) in ('arm', 'leg') and ref is None:
            ratio = 1.0
        scales[name] = fit[category(name)] * ratio
    placed = {}
    for name, img in parts.items():
        s = scales[name]
        px, py = pivots[name]
        img = resized(img, s)
        # The game circles its own stars round a downed head (D64), so the drawn ones are cleared.
        placed[name] = (largest_shape(img) if name == 'head-ko' else img, px * s, py * s)
    return placed, props


def extents(placed):
    ext = {}
    for name, (img, px, py) in placed.items():
        cat = category(name)
        h, w = img.shape[:2]
        box = (-px, -(h - py), w - px, py)
        old = ext.get(cat, box)
        ext[cat] = (min(old[0], box[0]), min(old[1], box[1]), max(old[2], box[2]), max(old[3], box[3]))
    return ext


def on_canvas(name, img, px, py):
    cw, ch, fx, fy = g.canvas_for(category(name))
    canvas = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
    ox, oy = round(cw * fx - px), round(ch * (1 - fy) - py)
    if category(name) in HANGING:
        ox = min(ox, cw - img.shape[1])
    canvas.alpha_composite(Image.fromarray(img), (max(ox, 0), max(oy, 0)),
                           (max(-ox, 0), max(-oy, 0)))
    clipped = area(img) - float((np.array(canvas)[:, :, 3] > 128).sum())
    return canvas, clipped / max(area(img), 1)


def place_prop(name, img):
    (cw, ch), (fx, fy), height = PROPS[name]
    img = resized(img, height / img.shape[0])
    gx, gy = handle_grip(img)
    canvas = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
    ox, oy = round(cw * fx - gx), round(ch * (1 - fy) - gy)
    canvas.alpha_composite(Image.fromarray(img), (max(ox, 0), max(oy, 0)), (max(-ox, 0), max(-oy, 0)))
    clipped = area(img) - float((np.array(canvas)[:, :, 3] > 128).sum())
    return canvas, clipped / max(area(img), 1)


def preview(canvases):
    W, H = 1500, 1800
    img = Image.new('RGBA', (W, H), (236, 233, 222, 255))
    gx, gy = 700, 1720
    joints = {'torso': (0, g.ROOT_Y)}
    t = g.CHILD_JOINTS['torso']
    for slot, key in (('head', 'neck'), ('arm-front', 'shoulder-front'), ('arm-back', 'shoulder-back'),
                      ('leg-front', 'hip-front'), ('leg-back', 'hip-back')):
        joints[slot] = (t[key][0], g.ROOT_Y + t[key][1])
    for slot in HANGING:
        joints[slot] = (t[slot][0], g.ROOT_Y + t[slot][1])
    for side in ('front', 'back'):
        a = joints['arm-' + side]
        joints['hand-' + side] = (a[0], a[1] + g.CHILD_JOINTS['arm']['wrist'][1])
    joints['weapon'] = (joints['hand-front'][0], joints['hand-front'][1] - 80)
    labels = {'head': 'neutral', 'hand-front': 'grip', 'hand-back': 'open'}
    for slot in g.LAYERS:
        name = 'mug' if slot == 'weapon' else '%s-%s' % (slot, labels.get(slot, 'default'))
        if slot not in joints or name not in canvases:
            continue
        canvas = canvases[name]
        if name in PROPS:
            (cw, ch), (fx, fy), _ = PROPS[name]
        else:
            cw, ch, fx, fy = g.canvas_for(category(name))
        jx, jy = joints[slot]
        img.alpha_composite(canvas, (round(gx + jx - cw * fx), round(gy - jy - ch * (1 - fy))))
    return img


def cut(skin='hero-template', raw=None, out=None):
    raw = raw or folders(skin)[0]
    out = out or folders(skin)[1]
    placed, props = prepare(skin, raw)
    canvases = {}
    for name, (img, px, py) in placed.items():
        canvases[name], clipped = on_canvas(name, img, px, py)
        print('%-20s %dx%d  clipped %.1f%%' % (name, canvases[name].width, canvases[name].height, clipped * 100))
    for name, img in props.items():
        canvases[name], clipped = place_prop(name, img)
        print('%-20s %dx%d  clipped %.1f%%  (held prop, pivot on the handle)'
              % (name, canvases[name].width, canvases[name].height, clipped * 100))
    os.makedirs(out, exist_ok=True)
    for name, canvas in canvases.items():
        canvas.save(os.path.join(out, '%s-%s__ai_v1.png' % (skin, name)))
    view = preview(canvases)
    path = os.path.join(raw, 'assembled-preview.png')
    view.resize((view.width // 2, view.height // 2), Image.LANCZOS).save(path)
    print('preview: ' + os.path.relpath(path))
    return canvases


if __name__ == '__main__':
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    skin = args[0] if args else 'hero-template'
    if '--measure' in sys.argv:
        for cat, box in extents(prepare(skin)[0]).items():
            print("    '%s': (%d, %d, %d, %d)," % (cat, *[round(v) for v in box]))
        sys.exit()
    cut(skin)
