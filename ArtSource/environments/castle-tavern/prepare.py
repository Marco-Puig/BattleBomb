# Turns the tavern's raw floor, back wall and wall extension into drafts, and copies every draft into the game.
# Run from the repository root:
#   python ArtSource/environments/castle-tavern/prepare.py                  the floor, the wall, and the extension if saved
#   python ArtSource/environments/castle-tavern/prepare.py wall-extension   only the named pieces
#   python ArtSource/environments/castle-tavern/prepare.py --unity          also copy all drafts into Unity
import glob
import json
import os
import shutil
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', '..', '_tools'))
import imgprep  # noqa: E402

RAW = os.path.join(HERE, 'AI', '_raw')
OUT = os.path.join(HERE, 'AI')
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
LAYOUT = os.path.join(HERE, 'layout.json')
UNITY = os.path.join(REPO, 'Assets', '_BattleBomb', 'Art', 'environments', 'castle-tavern', 'AI')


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


STEPS = {'floor': floor, 'back-wall': back_wall, 'wall-extension': wall_extension}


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
        if name == 'wall-extension' and not os.path.exists(os.path.join(RAW, 'wall-extension.png')):
            print('wall-extension: not saved yet (AI/_raw/wall-extension.png)')
            continue
        STEPS[name]()
    if '--unity' in sys.argv:
        to_unity()
