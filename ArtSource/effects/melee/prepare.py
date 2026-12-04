# Turns the raw sword-trail sheet (two bands drawn on black, effects/brief.md "Sword trail") into the
# slash strip and its mask. Run from the repository root:
#   python ArtSource/effects/melee/prepare.py
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', '..', '_tools'))
import imgprep  # noqa: E402

RAW = os.path.join(HERE, '..', 'AI', '_raw', 'trail.png')
OUT = os.path.join(HERE, 'AI')
SIZE = (512, 128)
BLACK = 24
FLOOR = 8


def bands(rgb):
    h = rgb.shape[0]
    lit = np.percentile(rgb.max(axis=2), 99.5, axis=1) >= BLACK
    best, run = (0, None), 0
    for y in range(int(h * 0.25), int(h * 0.75)):
        run = 0 if lit[y] else run + 1
        if run > best[0]:
            best = (run, y - run // 2)
    if best[1] is None:
        raise ValueError('no black gap between the two bands in the middle half of the sheet')
    out = []
    for a, b in ((0, best[1]), (best[1], h)):
        rows = np.nonzero(lit[a:b])[0]
        out.append(rgb[a + rows.min():a + rows.max() + 1])
    return out


def wrapped(a, size):
    w, h = size
    big = Image.fromarray(np.concatenate([a, a, a], axis=1)).resize((w * 3, h), Image.LANCZOS)
    return big.crop((w, 0, 2 * w, h))


def strip(band):
    a = imgprep.seamless(band, 1)
    alpha = np.clip((a.max(axis=2) - FLOOR) / (255 - FLOOR), 0, 1)
    rgb = np.clip(a / np.maximum(alpha, 1e-6)[..., None], 0, 255) * (alpha > 0)[..., None]
    rgba = np.dstack([rgb, alpha * 255]).round().astype(np.uint8)
    flipped = rgba[:, :, 3].mean(axis=1).argmax() < len(rgba) / 2
    if flipped:
        rgba = rgba[::-1]
    return wrapped(rgba, SIZE), flipped


def mask(band):
    a = imgprep.seamless(band, 1)
    return wrapped(np.clip(imgprep.brightness(a) * 2.55, 0, 255).round().astype(np.uint8), SIZE)


def prepare(raw=RAW, out=OUT):
    top, bottom = bands(np.array(Image.open(raw).convert('RGB')))
    slash, flipped = strip(top)
    wisps = mask(bottom)
    os.makedirs(out, exist_ok=True)
    slash.save(os.path.join(out, 'melee-slash-strip__ai_v1.png'))
    wisps.save(os.path.join(out, 'melee-slash-mask__ai_v1.png'))
    print('slash strip: band %d px tall%s, now %dx%d, %.0f%% opaque on average'
          % (len(top), ', flipped so its bright edge is at the bottom' if flipped else '',
             *SIZE, np.array(slash)[:, :, 3].mean() / 2.55))
    print('slash mask:  band %d px tall, now %dx%d, %.0f%% bright on average'
          % (len(bottom), *SIZE, np.array(wisps).mean() / 2.55))
    return slash, wisps, flipped


if __name__ == '__main__':
    prepare()
