# Shared image helpers for the art pipeline. The tavern pilot started this; the fixture's
# prepare.py still has its own copies of seamless() and brightness() (see PIPELINE_LOG).
import numpy as np

BAND = 0.08


def brightness(rgb):
    a = rgb[..., :3].astype(float) / 255
    return (0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]) * 100


def seamless(a, axis, b=None):
    n = a.shape[axis]
    b = b or int(n * BAND)
    a = a.astype(float)
    head = np.take(a, range(b), axis=axis)
    tail = np.take(a, range(n - b, n), axis=axis)
    shape = [1] * a.ndim
    shape[axis] = b
    t = (np.arange(b) / b).reshape(shape)
    blended = tail * (1 - t) + head * t
    rest = np.take(a, range(b, n - b), axis=axis)
    return np.concatenate([blended, rest], axis=axis)


def seamless_both(a):
    return seamless(seamless(a, 1), 0)


def level_floor(a, max_p95=84.0):
    p95 = np.percentile(brightness(a), 95)
    return a * (max_p95 / p95) if p95 > max_p95 else a


def floor_report(a):
    l = brightness(a)
    return l.mean(), np.percentile(l, 5), np.percentile(l, 95), l.min()
