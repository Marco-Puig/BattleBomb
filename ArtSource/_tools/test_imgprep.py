import numpy as np
import pytest

import imgprep


def test_seamless_joins_the_last_column_to_the_first():
    a = np.tile(np.arange(100, dtype=float), (10, 1))[..., None].repeat(3, axis=2)
    out = imgprep.seamless(a, 1)
    assert abs(out[0, 0, 0] - out[0, -1, 0]) <= 1.0


def test_seamless_both_joins_both_axes():
    a = (np.arange(64)[:, None] + np.arange(64)[None, :]).astype(float)[..., None].repeat(3, axis=2)
    out = imgprep.seamless_both(a)
    assert np.abs(out[:, 0] - out[:, -1]).max() <= 1.001
    assert np.abs(out[0] - out[-1]).max() <= 1.001


def test_level_floor_brings_a_too_bright_floor_under_the_cap():
    a = np.full((32, 32, 3), 250.0)
    out = imgprep.level_floor(a, max_p95=84.0)
    assert np.percentile(imgprep.brightness(out), 95) <= 84.01


def test_level_floor_leaves_a_floor_already_in_range_alone():
    a = np.full((32, 32, 3), 180.0)
    assert np.array_equal(imgprep.level_floor(a, max_p95=84.0), a)


def test_floor_report_gives_mean_p5_p95_and_min():
    a = np.full((8, 8, 3), 255.0)
    mean, p5, p95, low = imgprep.floor_report(a)
    assert round(mean) == 100 and round(p5) == 100 and round(p95) == 100 and round(low) == 100


def bricks(seed=3, h=240, w=600):
    rng = np.random.default_rng(seed)
    a = np.full((h, w, 3), 60.0)
    for row, y in enumerate(range(0, h, 40)):
        x = -int(rng.integers(0, 90))
        while x < w:
            length = int(rng.integers(60, 120))
            a[y + 4:y + 36, max(x + 4, 0):max(x + length - 4, 0)] = 150 + rng.integers(0, 60)
            x += length
    return a


def test_loop_cut_joins_columns_that_were_already_neighbours():
    a = bricks()
    n = a.shape[1]
    assert np.abs(a[:, 0] - a[:, -1]).max() > 50
    out, b, _ = imgprep.loop_cut(a)
    assert out.shape[1] == n - b
    assert np.array_equal(out[:, -1], a[:, n - b - 1])
    assert np.array_equal(out[:, 0], a[:, n - b])


def test_loop_cut_switches_ends_instead_of_ghosting_them():
    a = bricks()
    out, b, _ = imgprep.loop_cut(a, feather=2)
    n = a.shape[1]
    head, tail, joined = a[:, :b], a[:, n - b:], out[:, :b]
    mixed = (np.abs(joined - head).max(axis=2) > 1) & (np.abs(joined - tail).max(axis=2) > 1)
    assert mixed.sum(axis=1).max() <= 4


BRACE = (240, 120, 30)


def timbered(period, w=600, h=240, top=60):
    # Bricks under a beam hung with slanting braces. The brace spacing doesn't divide the width, so
    # the two ends' braces only line up at some overlaps, as on the tavern wall extension.
    from PIL import Image, ImageDraw
    img = Image.fromarray(bricks(3, h, w).astype(np.uint8))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w, 20], fill=BRACE)
    d.rectangle([0, 21, w, top], fill=(40, 30, 60))
    for x in range(10, w, period):
        d.polygon([(x, 21), (x + 14, 21), (x + 40, top), (x + 26, top)], fill=BRACE)
        d.polygon([(x + 60, 21), (x + 74, 21), (x + 48, top), (x + 34, top)], fill=BRACE)
    return np.array(img).astype(float)


@pytest.mark.parametrize('period', [103, 109])
def test_loop_cut_keeps_every_brace_whole(period):
    from scipy import ndimage
    out, _, _ = imgprep.loop_cut(timbered(period))
    band = np.all(np.abs(out[22:60] - BRACE) < 30, axis=2)
    twice = np.concatenate([band, band], axis=1)
    lab, n = ndimage.label(twice)
    sizes = ndimage.sum(twice, lab, range(1, n + 1))
    cut_off = set(lab[:, 0]) | set(lab[:, -1])
    whole = [s for i, s in enumerate(sizes) if i + 1 not in cut_off]
    assert min(whole) >= 0.85 * max(whole), 'a brace was cut in two at the join'


def test_snap_alpha_fixes_webp_alpha_and_keeps_soft_edges():
    a = np.zeros((1, 6, 4), np.uint8)
    a[0, :, 3] = [0, 1, 3, 120, 252, 254]
    out, changed = imgprep.snap_alpha(a)
    assert list(out[0, :, 3]) == [0, 0, 0, 120, 255, 255]
    assert changed == 4
    assert list(a[0, :, 3]) == [0, 1, 3, 120, 252, 254], 'the input was changed'


def test_repeat_top_stacks_whole_links_above():
    links = np.zeros((24, 20, 4), np.uint8)
    links[2:10, 6:14] = (80, 80, 90, 255)
    links[14:22, 9:11] = (60, 60, 70, 255)
    chain = np.concatenate([links] * 10, axis=0)[5:]
    body = np.full((60, 20, 4), (200, 150, 60, 255), np.uint8)
    lamp = np.concatenate([chain, body], axis=0)
    longer, period = imgprep.repeat_top(lamp, 500)
    assert period == 24
    assert longer.shape == (500, 20, 4)
    assert np.array_equal(longer[-len(lamp):], lamp), 'the original was changed'
    assert np.array_equal(longer[:-60][:-24], longer[:-60][24:]), 'the stacked links do not repeat'
    same, none = imgprep.repeat_top(lamp, 100)
    assert none == 0 and same is lamp
