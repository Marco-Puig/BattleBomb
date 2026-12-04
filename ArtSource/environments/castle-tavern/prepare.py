# Turns the tavern's raw floor and back wall into drafts, and copies every draft into the game.
# Run from the repository root:
#   python ArtSource/environments/castle-tavern/prepare.py           make the floor and the wall
#   python ArtSource/environments/castle-tavern/prepare.py --unity   also copy all drafts into Unity
import glob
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


def to_unity():
    os.makedirs(UNITY, exist_ok=True)
    copied = 0
    for path in glob.glob(os.path.join(OUT, 'castle-tavern-*__ai_v*.png')):
        shutil.copyfile(path, os.path.join(UNITY, os.path.basename(path)))
        copied += 1
    print('copied %d drafts to %s (PNG only, never .meta)' % (copied, os.path.relpath(UNITY, REPO)))


if __name__ == '__main__':
    floor()
    back_wall()
    if '--unity' in sys.argv:
        to_unity()
