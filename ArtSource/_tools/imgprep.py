# Shared image helpers for the art pipeline. The tavern pilot started this; the fixture's
# prepare.py still has its own copies of seamless() and brightness() (see PIPELINE_LOG).
import numpy as np

BAND = 0.08


def brightness(rgb):
    a = rgb[..., :3].astype(float) / 255
    return (0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]) * 100


def snap_alpha(a, clear=3, solid=250):
    # Lossy WebP leaves solid paint at alpha 252-254 and specks of 1-3 across the empty background,
    # and both survive a conversion to PNG. Snaps them back to 255 and 0; true soft edges, in
    # between, are kept. Returns the image and how many pixels changed.
    out = a.copy()
    alpha = out[..., 3]
    changed = int(((alpha > 0) & (alpha <= clear)).sum() + ((alpha >= solid) & (alpha < 255)).sum())
    alpha[alpha <= clear] = 0
    alpha[alpha >= solid] = 255
    return out, changed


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


def cut_path(err):
    h, b = err.shape
    cost = err.astype(float)
    for y in range(1, h):
        prev = cost[y - 1]
        cost[y] += np.minimum(np.minimum(np.r_[np.inf, prev[:-1]], prev), np.r_[prev[1:], np.inf])
    path = np.empty(h, int)
    path[-1] = int(np.argmin(cost[-1]))
    for y in range(h - 2, -1, -1):
        lo = max(0, path[y + 1] - 1)
        path[y] = lo + int(np.argmin(cost[y, lo:path[y + 1] + 2]))
    return path, cost[-1].min() / h


def loop_cut(a, lo=32, hi=None, feather=2, near=8, stretch=16):
    # Makes a left-to-right repeat without ghosting: the image's two ends overlap, and instead of
    # crossfading them it switches from one to the other along the path where they differ least
    # (on stone, the mortar), softened over a couple of pixels. The path keeps clear of the overlap's
    # own edges, where switching would bring the old join back, so the new join is two columns that
    # were already neighbours. Returns the image, the overlap, and how much the two ends differ along
    # the path (mean levels of 255 per channel: 0 is identical).
    # The overlap is picked by how the ends compare near the path, over its worst stretch of rows:
    # a path can slip through the one point where two edges cross, leaving half a shape on each
    # side (a wedge of bracing under the tavern wall's beam, 2026-12-10).
    a = a.astype(float)
    n = a.shape[1]
    hi = hi or n // 3
    best = None
    keep = feather + 2
    for b in range(max(lo, 4 * keep), hi + 1, 4):
        diff = np.abs(a[:, :b] - a[:, n - b:])
        diff = diff.sum(axis=2) if diff.ndim == 3 else diff
        err = diff.copy()
        err[:, :keep] = err[:, b - keep:] = np.inf
        path, score = cut_path(err)
        cols = np.clip(path[:, None] + np.arange(-near, near + 1)[None, :], 0, b - 1)
        rows = diff[np.arange(len(path))[:, None], cols].mean(axis=1)
        k = min(stretch, len(rows))
        worst = np.convolve(rows, np.ones(k) / k, mode='valid').max()
        if best is None or worst < best[0]:
            best = (worst, b, path, score)
    _, b, path, score = best
    t = np.clip((np.arange(b)[None, :] - path[:, None] + feather) / (2 * feather), 0, 1)
    if a.ndim == 3:
        t = t[..., None]
    joined = a[:, n - b:] * (1 - t) + a[:, :b] * t
    return np.concatenate([joined, a[:, b:n - b]], axis=1), b, score / (a.shape[2] if a.ndim == 3 else 1)


def repeat_top(a, rows, lo=6, hi=160, span=96):
    # Lengthens something that repeats straight up, such as a lantern's chain, by stacking more of
    # its top above it: finds the shortest repeat (in rows) of its top stretch, then adds copies of
    # that many top rows until the image is `rows` tall. Returns the image and the repeat used.
    a = np.asarray(a)
    if len(a) >= rows:
        return a, 0
    f = a.astype(float)
    hi = min(hi, len(a) - span)
    errs = {p: np.abs(f[:span] - f[p:p + span]).mean() for p in range(lo, hi + 1)}
    best = min(errs.values())
    period = min(p for p, e in errs.items() if e <= best * 1.15 + 0.5)
    copies = -(-(rows - len(a)) // period)
    stacked = np.concatenate([a[:period]] * copies + [a], axis=0)
    return stacked[len(stacked) - rows:], period


def level_floor(a, max_p95=84.0):
    p95 = np.percentile(brightness(a), 95)
    return a * (max_p95 / p95) if p95 > max_p95 else a


def floor_report(a):
    l = brightness(a)
    return l.mean(), np.percentile(l, 5), np.percentile(l, 95), l.min()


if __name__ == '__main__':
    # python ArtSource/_tools/imgprep.py snap-alpha <png>...   fix sheets converted from WebP, in place
    import sys
    from PIL import Image
    if sys.argv[1:2] != ['snap-alpha']:
        raise SystemExit('usage: imgprep.py snap-alpha <png>...')
    for path in sys.argv[2:]:
        img = Image.open(path)
        if img.mode != 'RGBA':
            print('%s: no alpha, left alone' % path)
            continue
        fixed, changed = snap_alpha(np.array(img))
        Image.fromarray(fixed).save(path)
        print('%s: %d pixels snapped' % (path, changed))
