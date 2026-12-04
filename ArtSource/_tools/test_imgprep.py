import numpy as np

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
