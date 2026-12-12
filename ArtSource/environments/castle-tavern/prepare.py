# Turns the tavern's raw floor, back wall, wall extension and floor lip into drafts, lengthens the cut
# lantern's chain, fades the cut rug, darkens the cut entrance arch's opening, and copies every draft into
# the game. Run from the repository root:
#   python ArtSource/environments/castle-tavern/prepare.py                  every piece whose input is saved
#   python ArtSource/environments/castle-tavern/prepare.py wall-extension   only the named pieces
#   python ArtSource/environments/castle-tavern/prepare.py --unity          also copy all drafts into Unity
import glob
import json
import os
import shutil
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', '..', '_tools'))
import imgprep  # noqa: E402

RAW = os.path.join(HERE, 'AI', '_raw')
OUT = os.path.join(HERE, 'AI')
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
LAYOUT = os.path.join(HERE, 'layout.json')
UNITY = os.path.join(REPO, 'Assets', '_BattleBomb', 'Art', 'environments', 'castle-tavern', 'AI')
DARKEST = 46  # nothing on the play band's floor is darker than 45% bright, so shadows stand out (bible §4)
BEAM = 7.57  # the underside of the back wall's ceiling beam, in u above the floor
LIP_BEAM = 0.45  # how tall frame C's front beam is, in u: it sets the floor lip's scale
LANTERN = {'_bottom': 4.0, '_width': 0.8}  # where the brief hangs it, until layout.json has a lantern card
DOOR = 5.08  # how tall the door frames stand, in u: the entrance arch matches them
SHADOW = '#2E2242'  # the surround's dark, if layout.json has none


def draft(piece):
    return os.path.join(OUT, 'castle-tavern-%s__ai_v1.png' % piece)


def floor():
    a = np.array(Image.open(os.path.join(RAW, 'floor.png')).convert('RGB')).astype(float)
    a = imgprep.seamless_both(a)
    a = np.array(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS)).astype(float)
    a = imgprep.level_floor(a)
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(draft('floor'))
    mean, p5, p95, low = imgprep.floor_report(a)
    ok = 55 <= p5 and p95 <= 85
    print('floor: brightness %.0f%%, 5th-95th percentile %.0f-%.0f%%, darkest %.0f%% %s'
          % (mean, p5, p95, low, 'OK' if ok else 'OUTSIDE bible §4 (55-85%): ask for a lighter, calmer floor'))


def back_wall():
    Image.open(os.path.join(RAW, 'back-wall.png')).convert('RGB').save(draft('back-wall'))
    print('back-wall: saved')


def card(piece):
    with open(LAYOUT, encoding='utf-8') as f:
        return next(c for c in json.load(f)['_cards'] if c['_piece'] == piece)


def beam_shift(a, wall, reach=48):
    # The rows from the ceiling down through the arch braces, matched as row averages so the braces
    # needn't sit at the same x: returns how far down the extension's beam sits from the wall's.
    rows = np.arange(int(len(wall) * 0.25))
    target = wall[rows].mean(axis=1)
    return min(range(-reach, reach + 1),
               key=lambda s: np.abs(a[np.clip(rows + s, 0, len(a) - 1)].mean(axis=1) - target).mean())


def wall_extension(raw=os.path.join(RAW, 'wall-extension.png'), out=OUT, wall_path=None):
    wall = np.array(Image.open(wall_path or draft('back-wall')).convert('RGB')).astype(float)
    img = Image.open(raw).convert('RGB')
    if img.height != len(wall):
        img = img.resize((round(img.width * len(wall) / img.height), len(wall)), Image.LANCZOS)
    a = np.array(img).astype(float)
    shift = beam_shift(a, wall)
    a = a[np.clip(np.arange(len(a)) + shift, 0, len(a) - 1)]
    a, overlap, differ = imgprep.loop_cut(a)
    os.makedirs(out, exist_ok=True)
    Image.fromarray(np.clip(a, 0, 255).round().astype(np.uint8)).save(
        os.path.join(out, 'castle-tavern-wall-extension__ai_v1.png'))
    back = card('back-wall')
    height = back['_width'] * len(wall) / wall.shape[1]
    width = a.shape[1] * height / len(a)
    left, right = back['_x'] - back['_width'] / 2, back['_x'] + back['_width'] / 2
    print('wall-extension: moved %d px %s so its beam meets the back wall beam; ends joined along the mortar '
          '(%d px overlap; along the cut the ends differ by %.1f levels of 255, under ~6 is invisible)'
          % (abs(shift), 'up' if shift > 0 else 'down', overlap, differ))
    print("  %d x %d px, so %.2f u wide at the back wall's %.2f u height. Cards at z %.2f, bottom %g, x %s"
          % (a.shape[1], len(a), width, height, back['_z'], back['_bottom'],
             ', '.join('%+.2f' % x for k in (0.5, 1.5) for x in (left - width * k, right + width * k))))
    return width, shift, overlap


def floor_lip(raw=os.path.join(RAW, 'floor-lip.png'), out=OUT):
    # The floor's front edge seen from the front: a thick beam, posts under it, and below them one flat
    # dark colour that the Builder carries on down. The beam is measured to set the scale.
    a = np.array(Image.open(raw).convert('RGB')).astype(float)
    a, overlap, differ = imgprep.loop_cut(a)
    void = np.median(a[-max(4, len(a) // 20):].reshape(-1, 3), axis=0)
    share = (np.linalg.norm(a - void, axis=2) < 40).mean(axis=1)
    top = int(np.argmax(share < 0.5))
    under = share[top:] > 0.5
    if not under.any():
        print('floor-lip: no dark space under the beam; ask for an edit: "the space under the floor is one '
              'flat dark colour"')
        return None
    beam = int(np.argmax(under))
    a = a[top:]
    share = share[top:]
    flat = len(a) - int(np.argmax(share[::-1] < 0.97)) if share[-1] >= 0.97 else len(a)
    a[flat:] = void
    os.makedirs(out, exist_ok=True)
    Image.fromarray(np.clip(a, 0, 255).round().astype(np.uint8)).save(
        os.path.join(out, 'castle-tavern-floor-lip__ai_v1.png'))
    per_u = beam / LIP_BEAM
    width, height = a.shape[1] / per_u, len(a) / per_u
    with open(LAYOUT, encoding='utf-8') as f:
        fl = json.load(f)['_floor']
    colour = '#%02X%02X%02X' % tuple(int(round(v)) for v in void)
    print('floor-lip: ends joined (%d px overlap; along the cut the ends differ by %.1f levels of 255, under ~6 '
          'is invisible)%s' % (overlap, differ, '; %d px above the beam trimmed' % top if top else ''))
    print('  beam %d px = %.2f u, so %d x %d px is %.2f x %.2f u. %s'
          % (beam, LIP_BEAM, a.shape[1], len(a), width, height,
             'From %.2f u down it is one flat %s.' % (flat / per_u, colour) if flat < len(a)
             else 'Its bottom is NOT one flat colour: ask for an edit, or cover it.'))
    print('  Lay it like the floor: one upright quad %.2f u wide at x %.2f, its texture repeating every %.2f u, '
          'at z %.2f (the floor\'s front edge), top at y +0.03, %.2f u tall. Below it, %s: a plain quad, or the '
          'camera\'s background.' % (fl['_width'], fl['_x'], width, fl['_z'] - fl['_depth'] / 2, height, colour))
    return width, height, colour


def lantern(path=None):
    # Its chain must reach the beam however low it hangs: the chain's links are stacked up to it.
    path = path or draft('lantern')
    with open(LAYOUT, encoding='utf-8') as f:
        spot = next((c for c in json.load(f)['_cards'] if c['_piece'] == 'lantern'), LANTERN)
    img = np.array(Image.open(path).convert('RGBA'))
    rows = round((BEAM - spot['_bottom']) * img.shape[1] / spot['_width'])
    was = len(img)
    img, period = imgprep.repeat_top(img, rows)
    img = img[len(img) - rows:]
    Image.fromarray(img).save(path)
    print('lantern: %d px tall, was %d (chain repeat %d px). At _width %g and _bottom %g its chain meets the '
          'beam at %.2f u.' % (rows, was, period, spot['_width'], spot['_bottom'], BEAM))
    return rows, period


def rug(path=None):
    # Players walk on it, so it is faded toward its own light stripe until its darkest part is light enough.
    path = path or draft('rug')
    img = np.array(Image.open(path).convert('RGBA')).astype(float)
    bright = imgprep.brightness(img)
    low, high = np.percentile(bright[img[..., 3] > 250], [5, 95])
    stripe = np.median(img[(img[..., 3] > 250) & (bright >= high - 2)][:, :3], axis=0)
    fade = max(0, DARKEST - low) / max(high - low, 1)
    img[..., :3] += (stripe - img[..., :3]) * fade
    Image.fromarray(img.round().astype(np.uint8)).save(path)
    print('rug: 5th-95th percentile %.0f-%.0f%% bright, faded by %.0f%%' % (low, high, fade * 100))


def entrance(path=None, tol=48):
    # The opening is the passage the players came from: one flat, solid dark, the surround's own.
    # A see-through opening is filled with it, and a drawn one is flattened to it.
    path = path or draft('entrance-arch')
    with open(LAYOUT, encoding='utf-8') as f:
        shade = json.load(f).get('_surround', {}).get('_shadow', SHADOW)
    dark = np.array([int(shade[i:i + 2], 16) for i in (1, 3, 5)] + [255], np.uint8)
    img = np.array(Image.open(path).convert('RGBA'))
    h, w = img.shape[:2]
    seed = (int(h * 0.6), w // 2)
    solid = img[..., 3] > 128
    any_ = solid.any(1)
    left = np.where(any_, solid.argmax(1), w)
    right = np.where(any_, w - 1 - solid[:, ::-1].argmax(1), -1)
    span = (np.arange(w) >= left[:, None]) & (np.arange(w) <= right[:, None])
    lab, _ = ndimage.label(span & ~solid)
    hole = lab == lab[seed] if lab[seed] else np.zeros((h, w), bool)
    img[hole] = dark
    rgb = img[..., :3].astype(float)
    near = ((np.linalg.norm(rgb - rgb[seed], axis=-1) <= tol) | (np.linalg.norm(rgb - dark[:3], axis=-1) <= tol))
    lab, _ = ndimage.label(near & (img[..., 3] > 128))
    opening = ndimage.binary_fill_holes(lab == lab[seed]) if lab[seed] else hole
    img[opening] = dark
    Image.fromarray(img).save(path)
    ys, xs = np.nonzero(opening)
    wide = (xs.max() - xs.min() + 1) / w if len(xs) else 0
    tall = (h - ys.min()) / h if len(ys) else 0
    width = DOOR * w / h
    print('entrance-arch: %dx%d px; the opening is %.0f%% of its width and %.0f%% of its height, %s %s. '
          'Card: _width %.2f makes it %.2f u tall, like the door frames.'
          % (w, h, wide * 100, tall * 100, 'filled' if hole.any() else 'flattened to', shade, width, DOOR))
    if wide < 0.35 or tall < 0.5:
        print('   ! the opening looks small: check the picture before it goes into the game')
    return width, wide, tall


STEPS = {'floor': floor, 'back-wall': back_wall, 'wall-extension': wall_extension, 'floor-lip': floor_lip,
         'lantern': lantern, 'rug': rug, 'entrance': entrance}
NEEDS = {'wall-extension': os.path.join(RAW, 'wall-extension.png'), 'floor-lip': os.path.join(RAW, 'floor-lip.png'),
         'lantern': draft('lantern'), 'rug': draft('rug'), 'entrance': draft('entrance-arch')}


def to_unity():
    os.makedirs(UNITY, exist_ok=True)
    copied = 0
    for path in glob.glob(os.path.join(OUT, 'castle-tavern-*__ai_v*.png')):
        shutil.copyfile(path, os.path.join(UNITY, os.path.basename(path)))
        copied += 1
    print('copied %d drafts to %s (PNG only, never .meta)' % (copied, os.path.relpath(UNITY, REPO)))


if __name__ == '__main__':
    names = [a for a in sys.argv[1:] if not a.startswith('--')] or list(STEPS)
    for name in names:
        if name in NEEDS and not os.path.exists(NEEDS[name]):
            print('%s: not ready yet (%s)' % (name, os.path.relpath(NEEDS[name], HERE)))
            continue
        STEPS[name]()
    if '--unity' in sys.argv:
        to_unity()
