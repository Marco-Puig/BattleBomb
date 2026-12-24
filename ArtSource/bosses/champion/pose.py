"""Puts the champion's parts together into the poses the game draws him in: a back, a front and a face on one canvas.

  python ArtSource/bosses/champion/pose.py    writes Assets/_BattleBomb/Art/bosses/champion/AI/champion-<pose>-<layer>__ai_v1.png

Joints and scales are brief.md's. The body is the stand-in, AI/_raw/champion-body.png. The canvas is SPAN units a side: the enemy's
_cardHeight. Angles turn a part from hanging straight down, up toward the right.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

HERE = Path(__file__).parent / 'AI'
OUT = Path(__file__).parents[3] / 'Assets/_BattleBomb/Art/bosses/champion/AI'
SPAN, SIZE, BODY, ARMS, FAR = 7.0, 1024, 174, 0.85, 0.62
PX = SIZE / SPAN

# pose: how high the base hangs, then (upper arm, forearm, hand, which hand) for the near and the far arm, and its face
POSES = {
    'rest': (0.9, (-12, 6, 0, 'fist'), (14, 0, 0, 'fist'), 'rest'),
    'grab': (0.45, (-40, 42, 0, 'fist'), (134, 186, 78, 'open'), 'windup'),
    'sweep': (0.45, (24, 78, 70, 'fist'), (42, -40, 0, 'fist'), 'windup'),
    'hurt': (0.3, (-48, 20, 0, 'open'), (122, 184, 84, 'open'), 'hurt'),
}


def part(name, scale=ARMS):
    image = Image.open(HERE / f'champion-{name}__ai_v1.png').convert('RGBA')
    k = scale * PX / BODY
    return image.resize((round(image.width * k), round(image.height * k)), Image.LANCZOS)


def put(canvas, image, pivot, at, angle=0.0):
    """Lays the image with its pivot (fractions from its bottom left) on a point in units from the canvas's bottom middle."""
    reach = 2 * max(image.size)
    around = Image.new('RGBA', (2 * reach, 2 * reach))
    around.paste(image, (round(reach - pivot[0] * image.width), round(reach - (1 - pivot[1]) * image.height)))
    around = around.rotate(angle, Image.BICUBIC)
    layer = Image.new('RGBA', canvas.size)
    layer.paste(around, (round(SIZE / 2 + at[0] * PX - reach), round(SIZE - at[1] * PX - reach)))
    canvas.alpha_composite(layer)


def along(at, name, start, end, angle):
    image = part(name)
    v = np.array([(end[0] - start[0]) * image.width, (end[1] - start[1]) * image.height]) / PX
    a = np.radians(angle)
    return at[0] + v[0] * np.cos(a) - v[1] * np.sin(a), at[1] + v[0] * np.sin(a) + v[1] * np.cos(a)


def arm(shoulder, pose, light=1.0):
    upper, fore, hand, shape = pose
    canvas = Image.new('RGBA', (SIZE, SIZE))
    elbow = along(shoulder, 'arm-upper', (0.60, 0.72), (0.48, 0.31), upper)
    wrist = along(elbow, 'arm-fore', (0.50, 0.71), (0.50, 0.16), fore)
    put(canvas, part(f'hand-{shape}'), (0.50, 0.73) if shape == 'fist' else (0.22, 0.49), wrist, hand)
    put(canvas, part('arm-fore'), (0.50, 0.71), elbow, fore)
    put(canvas, part('arm-upper'), (0.60, 0.72), shoulder, upper)
    rgba = np.asarray(canvas).astype(float)
    rgba[..., :3] = 255 * (light * (rgba[..., :3] / 255) ** 2.2) ** (1 / 2.2)
    return Image.fromarray(rgba.astype('uint8'), 'RGBA')


def main():
    raw = Image.open(HERE / '_raw/champion-body.png').convert('RGBA')
    raw = raw.crop(raw.getchannel('A').point(lambda a: 255 * (a > 127)).getbbox())
    body = raw.resize((round(raw.width * PX / BODY), round(raw.height * PX / BODY)), Image.LANCZOS)
    wide, tall = body.width / PX, body.height / PX
    inside = Image.fromarray((np.asarray(body.convert('L')) > 90).astype('uint8') * 255)
    inside = Image.fromarray(np.minimum(np.asarray(inside), np.asarray(body.getchannel('A')))).filter(ImageFilter.MinFilter(3))
    for name, (base, near, far, face) in POSES.items():
        def on(x, y):
            return (x - 0.5) * wide, base + y * tall
        close = arm(on(0.21, 0.55), near)
        back = arm(on(0.76, 0.55), far, FAR)
        put(back, body, (0.5, 0), (0, base))
        back.alpha_composite(close)
        skin = body.copy()
        skin.putalpha(inside)
        front = Image.new('RGBA', back.size)
        put(front, skin, (0.5, 0), (0, base))
        front.putalpha(Image.fromarray(np.where(np.asarray(close)[..., 3] > 0, 0, np.asarray(front)[..., 3])))
        look = Image.new('RGBA', back.size)
        put(look, part(f'face-{face}', 1.0), (0.5, 0.5), on(0.58, 0.73))
        for layer, image in (('back', back), ('front', front), ('face', look)):
            image.save(OUT / f'champion-{name}-{layer}__ai_v1.png')


if __name__ == '__main__':
    main()
