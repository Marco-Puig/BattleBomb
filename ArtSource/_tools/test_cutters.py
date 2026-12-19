# Tests for the cut tools, run on made-up sheets drawn here (and on the knight's real sheets when present).
# Run from anywhere: python -m pytest ArtSource/_tools -p no:cacheprovider
import importlib.util
import os
import sys

import numpy as np
import pytest
from PIL import Image, ImageDraw

sys.dont_write_bytecode = True
ART = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, ART)
sys.path.insert(0, os.path.join(ART, 'rig', 'hero-template'))
import cut_parts as cp  # noqa: E402
import cut_sheets as cs  # noqa: E402
import evolve_casts as ev  # noqa: E402

g = cp.g
spec = importlib.util.spec_from_file_location('trail_prepare', os.path.join(ART, 'effects', 'melee', 'prepare.py'))
trail = importlib.util.module_from_spec(spec)
spec.loader.exec_module(trail)

INK = (26, 25, 23, 255)
GREY = (205, 205, 200, 255)
WHITE = (250, 250, 248, 255)


def solid(img):
    return np.array(img)[:, :, 3] > 128


def rows_of(m):
    return np.nonzero(m.any(axis=1))[0]


def cols_of(m):
    return np.nonzero(m.any(axis=0))[0]


def trimmed(img):
    return np.array(img.crop(img.getchannel('A').getbbox()))


def iou(a, b):
    return (a & b).sum() / max((a | b).sum(), 1)


def grid_sheet(path, size, cols, rows, draws):
    img = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for k, draw in enumerate(draws):
        if draw:
            draw(d, (k % cols + 0.5) * size[0] / cols, (k // cols + 0.5) * size[1] / rows)
    os.makedirs(os.path.dirname(str(path)), exist_ok=True)
    img.save(path)


# --- cut_parts: skins on the hero body -------------------------------------------------------------

HAND = [g.ellipse((0, 0), 34, 34), g.ellipse((0, -120), 96, 96)]
CLOTH_HAND = HAND + [g.ellipse((60, -170), 110, 70)]
TOWEL = [g.ellipse((0, 0), 60, 30), g.rrect(-55, -400, 55, 0, 20)]
SKIRT = [g.poly([(-150, 0), (170, 0), (190, -130), (-120, -130)])]


def mannequin(name):
    cat = cp.category(name)
    return HAND if cat == 'hand' else g.VARIANTS[cat][next(iter(g.VARIANTS[cat]))]


def parts_sheet(path, size, rows, items, scale):
    img = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    k = 0
    for r, n in enumerate(rows):
        for i in range(n):
            shapes, fill = items[k]
            k += 1
            x0, y0, x1, y1 = g.bounds(shapes)
            ox = (i + 0.5) * size[0] / n - (x0 + x1) / 2 * scale
            oy = (r + 0.5) * size[1] / len(rows) + (y0 + y1) / 2 * scale
            g.draw_shapes(d, shapes, lambda X, Y: (ox + X * scale, oy - Y * scale), fill, scale=scale, ink_w=4)
    img.save(path)


def mug(d, cx, cy):
    s = 0.6
    d.ellipse([cx - 85 * s, cy - 70 * s, cx + 65 * s, cy + 70 * s], fill=GREY, outline=INK, width=4)
    d.ellipse([cx - 65 * s, cy - 40 * s, cx - 5 * s, cy + 40 * s], fill=(0, 0, 0, 0))
    d.rounded_rectangle([cx, cy - 100 * s, cx + 160 * s, cy + 100 * s], radius=12, fill=GREY, outline=INK, width=4)


def barkeep_sheets(folder):
    names_a, names_b, names_c = [names for _, _, names in cp.SKINS['castle-barkeep'][1]]
    parts_sheet(os.path.join(folder, 'barkeep-a.png'), (1024, 1536), [2, 4, 2],
                [(mannequin(n), GREY) for n in names_a], 0.42)
    parts_sheet(os.path.join(folder, 'barkeep-b.png'), (1024, 1536), [2, 1, 4],
                [(mannequin(n), GREY) for n in names_b], 0.40)
    parts_sheet(os.path.join(folder, 'barkeep-c.png'), (1536, 1024), [2, 2],
                [(TOWEL, WHITE), (SKIRT, GREY), ([g.ellipse((0, 0), 1, 1)], GREY), (CLOTH_HAND, GREY)], 0.6)
    img = Image.open(os.path.join(folder, 'barkeep-c.png'))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 512, 768, 1024], fill=(0, 0, 0, 0))
    mug(d, 384, 768)
    img.save(os.path.join(folder, 'barkeep-c.png'))
    return names_a + names_b + names_c


def test_category_keeps_the_optional_parts_whole():
    assert cp.category('back-piece-default') == 'back-piece'
    assert cp.category('waist-piece-default') == 'waist-piece'
    assert cp.category('hand-back-cloth') == 'hand'
    assert cp.category('arm-front-default') == 'arm'


def test_barkeep_cut_on_made_up_sheets(tmp_path):
    names = barkeep_sheets(str(tmp_path))
    canvases = cp.cut('castle-barkeep', raw=str(tmp_path), out=str(tmp_path))
    assert sorted(canvases) == sorted(names) and len(names) == 19
    for name, canvas in canvases.items():
        assert os.path.exists(tmp_path / ('castle-barkeep-%s__ai_v1.png' % name))
        m = solid(canvas)
        assert not (m[0].any() or m[-1].any() or m[:, 0].any() or m[:, -1].any()), name + ' is clipped'
        if name not in cp.PROPS:
            assert canvas.size == g.canvas_for(cp.category(name))[:2], name
    assert os.path.exists(tmp_path / 'assembled-preview.png')

    for name, below in (('back-piece-default', 400), ('waist-piece-default', 110)):
        w, h, fx, fy = g.canvas_for(cp.category(name))
        ys = rows_of(solid(canvases[name]))
        pivot_row = h * (1 - fy)
        assert abs(ys.max() + 1 - pivot_row - below) <= below * 0.04 + 2, name
        assert 0 < pivot_row - ys.min() <= 30, name

    cloth, bare = canvases['hand-back-cloth'], canvases['hand-back-open']
    assert solid(cloth).sum() > 1.25 * solid(bare).sum(), 'the cloth hand was shrunk to the open hand'
    assert abs(cp.cap_width(trimmed(cloth)) / cp.cap_width(trimmed(bare)) - 1) < 0.06

    m = solid(canvases['mug'])
    assert canvases['mug'].size == (384, 320)
    ys, xs = rows_of(m), cols_of(m)
    assert abs(ys.max() - ys.min() + 1 - 200) <= 6
    px, py = round(384 * 0.30), round(320 * 0.50)
    assert m[py, px], 'the mug pivot is not on the handle'
    assert px < (xs.min() + xs.max()) / 2


KNIGHT_RAW = os.path.join(ART, 'rig', 'hero-template', 'AI', '_raw')


@pytest.mark.skipif(not os.path.exists(os.path.join(KNIGHT_RAW, 'sheet-b.png')),
                    reason="the knight's raw sheets are local only (_raw is git-ignored)")
def test_knight_cut_still_matches_the_committed_parts():
    placed, props = cp.prepare('hero-template')
    assert len(placed) == 15 and not props
    out = cp.folders('hero-template')[1]
    for name, (img, px, py) in placed.items():
        canvas, _ = cp.on_canvas(name, img, px, py)
        ref = np.array(Image.open(os.path.join(out, 'hero-template-%s__ai_v1.png' % name)))
        assert np.array_equal(np.array(canvas), ref), name


# --- cut_sheets: the tavern, coins and ice spikes --------------------------------------------------

ORANGE, CORE, GOLD = (255, 180, 60, 255), (255, 241, 176, 255), (237, 198, 90, 255)
ICE = (200, 235, 255, 255)


def flame(tall):
    def draw(d, cx, cy):
        d.polygon([(cx, cy - tall), (cx + 45, cy + 20), (cx - 45, cy + 20)], fill=ORANGE)
        d.ellipse([cx - 45, cy - 25, cx + 45, cy + 65], fill=ORANGE)
        d.ellipse([cx - 20, cy + 5, cx + 20, cy + 50], fill=CORE)
    return draw


def spike(half_w, h):
    return lambda d, cx, cy: d.polygon([(cx, cy - h / 2), (cx + half_w, cy + h / 2), (cx - half_w, cy + h / 2)],
                                       fill=ICE, outline=INK, width=6)


def cluster(d, cx, cy):
    for dx, h in ((-150, 160), (-60, 260), (40, 320), (140, 200)):
        d.polygon([(cx + dx, cy + 120 - h), (cx + dx + 50, cy + 120), (cx + dx - 50, cy + 120)],
                  fill=ICE, outline=INK, width=6)


def crack(d, cx, cy):
    d.line([(cx - 220, cy), (cx - 120, cy - 25), (cx - 20, cy + 20), (cx + 90, cy - 15), (cx + 220, cy + 10)],
           fill=(235, 248, 255, 255), width=8)


def test_tavern_coins_and_ice_jobs(tmp_path):
    root = str(tmp_path)
    grid_sheet(tmp_path / 'effects/AI/_raw/tavern.png', (1536, 1024), 3, 2, [
        flame(110), flame(140), lambda d, cx, cy: d.ellipse([cx - 14, cy - 14, cx + 14, cy + 14], fill=CORE),
        lambda d, cx, cy: d.ellipse([cx - 80, cy - 80, cx + 80, cy + 80], fill=GOLD, outline=INK, width=8),
        lambda d, cx, cy: d.rectangle([cx - 12, cy - 80, cx + 12, cy + 80], fill=GOLD, outline=INK, width=6),
        None])
    grid_sheet(tmp_path / 'effects/AI/_raw/ice-spikes.png', (1536, 1024), 3, 2, [
        spike(40, 300), spike(50, 220), spike(30, 140), cluster,
        lambda d, cx, cy: d.polygon([(cx - 40, cy - 10), (cx, cy - 45), (cx + 45, cy), (cx + 5, cy + 40)],
                                    fill=ICE, outline=INK, width=6),
        crack])
    cs.run('effects', root=root)

    def made(folder):
        return sorted(os.listdir(tmp_path / folder))

    assert made('effects/tavern/AI') == ['tavern-candle-flame-a__ai_v1.png', 'tavern-candle-flame-b__ai_v1.png',
                                         'tavern-dust-mote__ai_v1.png']
    assert made('effects/coins/AI') == ['coins-coin-edge__ai_v1.png', 'coins-coin__ai_v1.png']
    for folder in ('effects/tavern/AI', 'effects/coins/AI'):
        for f in made(folder):
            assert Image.open(tmp_path / folder / f).size == (256, 256), f
    sizes = {'spike-a': (512, 1024), 'spike-b': (512, 512), 'spike-c': (512, 512),
             'spike-cluster': (1024, 512), 'ice-chunk': (256, 256), 'floor-crack': (1024, 512)}
    for piece, size in sizes.items():
        img = Image.open(tmp_path / ('effects/ice/AI/ice-%s__ai_v1.png' % piece))
        assert img.size == size, piece
        ys = rows_of(solid(img))
        if piece in cs.GROUNDED:
            assert ys.max() == size[1] - 1, piece + ' does not stand on the bottom edge'
        else:
            assert abs(ys.min() - (size[1] - 1 - ys.max())) <= 3, piece + ' is not centred'


def test_fire_frames_share_one_scale_and_one_ground_line(tmp_path):
    def balls(name, cols, rows, frames):
        # Draws one ball (x and y from its cell's middle, radius) per frame, cuts, and returns the frames as masks.
        draws = [lambda d, cx, cy, x=x, y=y, r=r: d.ellipse([cx + x - r, cy + y - r, cx + x + r, cy + y + r], fill=ORANGE)
                 for x, y, r in frames]
        grid_sheet(tmp_path / ('effects/AI/_raw/%s.png' % name), (1536, 1024), cols, rows, draws)
        cs.run('effects/' + name, root=str(tmp_path))
        m = solid(Image.open(tmp_path / ('effects/fire/AI/%s__ai_v1.png' % name)))
        return [cell for row in np.split(m, rows) for cell in np.split(row, cols, axis=1)]

    # Frame 3 is wider than its cell and starts inside frame 2's; the second row stands higher; frame 6 is 40 px up.
    drawn = [(0, 130, 90), (-20, 115, 100), (-12, 25, 198), (0, 45, 180), (0, 60, 100), (0, 20, 100), (0, 0, 50), (0, 0, 40)]
    blast = balls('fire-blast', 4, 2, drawn)
    scale = (384 - 2 * cs.MARGIN) / 397
    assert all(abs(len(cols_of(f)) - (2 * r + 1) * scale) <= 2 for f, (_, _, r) in zip(blast, drawn))
    assert abs(cols_of(blast[2]).min() - cs.MARGIN) <= 1
    above = [511 - rows_of(f).max() for f in blast]
    assert all(abs(a - cs.GROUND) <= 1 for a in above[:5]) and abs(above[5] - cs.GROUND - 40 * scale) <= 1

    rush = balls('fire-rush', 2, 4, [(x, 0, 60) for x in (-300, -310, -290, -300, -305, -295, -280, -100)])
    lefts = [cols_of(f).min() for f in rush]
    assert len(set(lefts[:6])) == 1 and [x - lefts[0] for x in lefts[6:]] == [20, 200]


def test_floor_marks_and_slime_parts_come_out_in_the_greys_the_game_reads(tmp_path):
    def mark(d, cx, cy):
        for w, h, v in ((400, 120, 192), (360, 80, 132), (300, 15, 71)):
            d.rectangle([cx - w, cy - h, cx + w, cy + h], fill=(v, v, v, 255))
    grid_sheet(tmp_path / 'effects/AI/_raw/floor-marks.png', (1024, 1536), 1, 4, [mark] * 4)
    cs.run('effects/floor-marks', root=str(tmp_path))
    for kit in ('fire', 'ice', 'earth', 'air'):
        a = np.array(Image.open(tmp_path / ('effects/%s/AI/%s-floor-mark__ai_v1.png' % (kit, kit))))
        assert a.shape == (384, 1024, 4) and [a[y, 512, 0] for y in (192, 140, 85)] == [0, 128, 255]

    grid_sheet(tmp_path / 'bosses/champion/AI/_raw/champion-arms.png', (2048, 1024), 2, 2, [mark] * 4)
    cs.run('champion/arms', root=str(tmp_path))
    a = np.array(Image.open(tmp_path / 'bosses/champion/AI/champion-hand-open__ai_v1.png'))
    assert [a[a.shape[0] // 2 - dy, a.shape[1] // 2, 0] for dy in (0, 50, 105)] == [74, 138, 196]


def test_the_slimes_tunnel_squeezes_shut_and_still_meets_the_room(tmp_path):
    room, ((cx, cy), (rx, ry)) = Image.new('RGB', (1536, 1024), (200, 120, 230)), cs.TUNNEL
    ImageDraw.Draw(room).ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(60, 0, 90))
    raw = tmp_path / (cs.INSIDE + '_raw/inside-room.png')
    raw.parent.mkdir(parents=True)
    room.save(raw)
    cs.run('inside/room', root=str(tmp_path))
    shut = np.array(Image.open(tmp_path / (cs.INSIDE + 'big-slime-inside-clenched__ai_v1.png')))
    assert shut.shape[:2] == (8 * ry, 1536 - cx + 4 * rx) and (shut[..., :3] == (200, 120, 230)).all()


# --- cut_sheets: the chest and the dummy ---------------------------------------------------------

LID, BOX, WOOD, STRAW = (175, 100, 60, 255), (150, 80, 50, 255), (140, 90, 50, 255), (225, 185, 70, 255)


PLATE = (240, 200, 60, 255)


def test_a_stronger_look_changes_a_drawings_colours_and_never_its_shape():
    img = Image.new('RGBA', (200, 200))
    d = ImageDraw.Draw(img)
    d.ellipse((20, 20, 180, 180), fill=(255, 74, 28, 255))
    d.ellipse((70, 110, 130, 170), fill=(255, 241, 176, 255))
    tips = ev.blue(np.array(img).astype(float), tip=0.6)
    for y, colour in ((40, ev.BLUE[ev.RED]), (95, (255, 74, 28)), (140, (255, 241, 176))):
        assert np.allclose(tips[y, 100, :3], colour, atol=2)

    stones = Image.new('RGBA', (200, 200))
    d = ImageDraw.Draw(stones)
    for box, width in (((10, 60, 110, 190), 8), ((110, 120, 190, 190), 8)):
        d.rectangle(box, fill=(140, 107, 64, 255), outline=INK, width=width)
    gem = ev.gems(np.array(stones).astype(float), {1: ev.EMERALD})
    assert np.allclose(gem[120, 60, :3], (140, 107, 64), atol=2) and gem[155, 150, 1] > 1.5 * gem[155, 150, 0]
    assert np.array_equal(gem[..., 3], np.array(stones)[..., 3]) and np.array_equal(tips[..., 3], np.array(img)[..., 3])


def chest_sheet(path):
    # The lock plate sits on the box but overlaps the closed lid's lower band, as on the real chest.
    # The feet make the box's height unambiguous when it is slid over the whole chest.
    def plate(d, cx, top, k):
        d.rectangle([cx - 30 * k, top, cx + 30 * k, top + 75 * k], fill=PLATE, outline=INK, width=5)

    def feet(d, cx, top, k):
        for x0 in (cx - 170 * k, cx + 130 * k):
            d.rectangle([x0, top, x0 + 40 * k, top + 20 * k], fill=BOX, outline=INK, width=6)

    def closed(d, cx, cy):
        d.rectangle([cx - 170, cy - 20, cx + 170, cy + 100], fill=BOX, outline=INK, width=6)
        feet(d, cx, cy + 100, 1)
        d.chord([cx - 170, cy - 140, cx + 170, cy + 60], 180, 360, fill=LID, outline=INK, width=6)
        d.rectangle([cx - 170, cy - 45, cx + 170, cy - 5], fill=LID, outline=INK, width=6)
        plate(d, cx, cy - 35, 1)

    def base(d, cx, cy):
        k = 1.2
        d.rectangle([cx - 170 * k, cy - 70 * k, cx + 170 * k, cy + 50 * k], fill=BOX, outline=INK, width=6)
        feet(d, cx, cy + 50 * k, k)
        d.rectangle([cx - 150 * k, cy - 60 * k, cx + 150 * k, cy - 40 * k], fill=(90, 50, 30, 255))
        plate(d, cx, cy - 85 * k, k)

    def lid_closed(d, cx, cy):
        k = 0.9
        d.chord([cx - 170 * k, cy - 100 * k, cx + 170 * k, cy + 100 * k], 180, 360, fill=LID, outline=INK, width=6)
        d.rectangle([cx - 170 * k, cy - 5 * k, cx + 170 * k, cy + 35 * k], fill=LID, outline=INK, width=6)

    def lid_open(d, cx, cy):
        k = 1.1
        d.rounded_rectangle([cx - 170 * k, cy - 68 * k, cx + 170 * k, cy + 68 * k], radius=40, fill=(120, 70, 40, 255),
                            outline=INK, width=6)

    grid_sheet(path, (1536, 1024), 2, 2, [closed, base, lid_closed, lid_open])


def test_chest_pieces_line_up_on_one_canvas(tmp_path):
    chest_sheet(tmp_path / 'props/chest/AI/_raw/chest.png')
    cs.run('props/chest', root=str(tmp_path))
    out = {n: Image.open(tmp_path / ('props/chest/AI/chest-%s__ai_v1.png' % n))
           for n in ('closed', 'base', 'lid-closed', 'lid-open')}
    assert all(img.size == (768, 768) for img in out.values())
    assert os.path.exists(tmp_path / 'props/chest/AI/_raw/chest-preview.png')
    closed = solid(out['closed'])
    xs, ys = cols_of(closed), rows_of(closed)
    assert ys.max() == 767, 'the chest does not stand on the bottom edge'
    assert abs((xs.min() + xs.max()) / 2 - 383.5) <= 2
    assert abs(xs.max() - xs.min() + 1 - 768 * cs.CHEST_WIDTH) <= 4
    assert iou(solid(out['base']) | solid(out['lid-closed']), closed) > 0.95

    report = cs.place_chest(str(tmp_path / 'props/chest/AI/_raw/chest.png'), str(tmp_path))
    hinge_row = 768 * (1 - report['hinge'][1])
    assert abs(report['hinge'][0] - 0.5) < 0.01
    base = solid(out['base'])
    side = cols_of(base).min() + (cols_of(base).max() - cols_of(base).min()) // 10
    assert abs(np.argmax(base[:, side]) - hinge_row) <= 2, 'the hinge is not on the box\'s back top edge'
    lid_bottom = rows_of(solid(out['lid-open'])).max()
    assert hinge_row <= lid_bottom <= hinge_row + 0.04 * (xs.max() - xs.min())
    assert report['base_iou'] > 0.9 and report['lid_iou'] > 0.9

    lock = Image.open(tmp_path / 'props/chest/AI/chest-lock__ai_v1.png')
    assert report['lock'] and lock.size == (768, 768)

    def plate_px(*names):
        img = Image.new('RGBA', (768, 768))
        for n in names:
            img.alpha_composite(out[n] if n in out else lock)
        return (np.abs(np.array(img).astype(int)[:, :, :3] - PLATE[:3]).sum(axis=2) < 30).sum()
    on_box = plate_px('base')
    assert plate_px('base', 'lid-closed') < on_box * 0.8, 'the closed lid should hide part of the plate'
    assert plate_px('base', 'lid-closed', 'lock') >= on_box * 0.97, 'the lock does not restore the plate'


def dummy_sheet(path, stand_drop=60):
    def stand(d, cx, bottom, k):
        d.rectangle([cx - 12 * k, bottom - 70 * k, cx + 12 * k, bottom - 20 * k], fill=WOOD, outline=INK, width=5)
        d.ellipse([cx - 80 * k, bottom - 40 * k, cx + 80 * k, bottom], fill=WOOD, outline=INK, width=5)

    def body(d, cx, top, k, post=True):
        if post:
            d.rectangle([cx - 12 * k, top + 250 * k, cx + 12 * k, top + 375 * k], fill=WOOD, outline=INK, width=5)
        d.rectangle([cx - 100 * k, top + 130 * k, cx + 100 * k, top + 160 * k], fill=STRAW, outline=INK, width=5)
        d.ellipse([cx - 50 * k, top + 80 * k, cx + 50 * k, top + 260 * k], fill=STRAW, outline=INK, width=5)
        d.ellipse([cx - 45 * k, top, cx + 45 * k, top + 90 * k], fill=STRAW, outline=INK, width=5)

    def whole(d, cx, cy):
        top = cy - 200
        d.rectangle([cx - 12, top + 250, cx + 12, top + 375], fill=WOOD, outline=INK, width=5)
        stand(d, cx, top + 400, 1)
        body(d, cx, top, 1, post=False)

    def straw(dx):
        return lambda d, cx, cy: d.line([(cx - 40, cy + dx), (cx + 40, cy - dx)], fill=STRAW, width=8)

    grid_sheet(path, (1536, 1024), 3, 2, [
        whole, lambda d, cx, cy: stand(d, cx, cy + stand_drop, 1.3), lambda d, cx, cy: body(d, cx, cy - 160, 0.85),
        straw(10), straw(-20), straw(30)])


# 330: the stand drawn low, level with the whole dummy's base, so its centre is in the sheet's lower
# half (as ChatGPT drew it, 2026-12-10).
@pytest.mark.parametrize('stand_drop', [60, 330])
def test_dummy_pieces_line_up_on_one_canvas(tmp_path, stand_drop):
    dummy_sheet(tmp_path / 'props/training-dummy/AI/_raw/dummy.png', stand_drop)
    cs.run('props/training-dummy', root=str(tmp_path))
    out = {n: Image.open(tmp_path / ('props/training-dummy/AI/training-dummy-%s__ai_v1.png' % n))
           for n in ('whole', 'stand', 'body', 'straw-a', 'straw-b', 'straw-c')}
    for n, img in out.items():
        assert img.size == ((256, 256) if n.startswith('straw') else (768, 1024)), n
    assert os.path.exists(tmp_path / 'props/training-dummy/AI/_raw/dummy-preview.png')
    whole = solid(out['whole'])
    ys, xs = rows_of(whole), cols_of(whole)
    assert ys.max() == 1023
    assert abs((xs.min() + xs.max()) / 2 - 383.5) <= 2
    assert abs(ys.max() - ys.min() + 1 - 0.85 * 1024) <= 4
    assert iou(solid(out['stand']) | solid(out['body']), whole) > 0.93

    report = cs.place_dummy(str(tmp_path / 'props/training-dummy/AI/_raw/dummy.png'), str(tmp_path))
    assert abs(report['pivot'][0] - 0.5) < 0.01
    assert abs(rows_of(solid(out['body'])).max() + 1 - 1024 * (1 - report['pivot'][1])) <= 2
    assert report['stand_iou'] > 0.9 and report['body_iou'] > 0.9


# --- the sword trail's prep ------------------------------------------------------------------------

def test_a_slime_is_cut_into_layers_and_no_face_stays_on_its_body(tmp_path):
    sheet = tmp_path / 'enemies/AI/_raw/slime-ranged.png'
    sheet.parent.mkdir(parents=True)
    img = Image.new('RGBA', (1536, 1024))
    d = ImageDraw.Draw(img)
    for n, eye in enumerate((180, 23, 255, 23)):
        x, y = n % 2 * 768 + 150, n // 2 * 512 + 100
        d.ellipse([x, y, x + 450, y + 300], fill=(180, 180, 180, 255), outline=(23, 23, 23, 255), width=13)
        if n:
            d.ellipse([x + 250, y + 90, x + 310, y + 170], fill=(eye, eye, eye, 255), outline=(23, 23, 23, 255), width=6)
    img.save(sheet)
    cs.run('enemies', root=str(tmp_path))
    at_eye = {key: tuple(np.array(Image.open(
        tmp_path / ('enemies/slime-ranged/AI/slime-ranged%s__ai_v1.png' % key)))[319, 317, [0, 3]])
        for key in ('', '-back', '-front', '-front-windup', '-face-rest', '-face-windup')}
    assert at_eye == {'': (25, 255), '-back': (196, 235), '-front': (196, 255), '-front-windup': (196, 255),
                      '-face-rest': (25, 255), '-face-windup': (255, 255)}
    back = np.array(Image.open(tmp_path / 'enemies/slime-ranged/AI/slime-ranged-back__ai_v1.png'))
    assert tuple(back[rows_of(solid(back)).min() + 7, 256, [0, 3]]) == (25, 255)


def trail_sheet(path, flip=False, gap=True):
    a = np.zeros((1024, 1536, 3), np.uint8)
    rng = np.random.default_rng(1)
    for _ in range(14):
        y, x0, length = rng.integers(130, 360), rng.integers(0, 1400), rng.integers(200, 900)
        a[y:y + 6, x0:x0 + length] = (int(rng.integers(90, 230)), 225, 255)
    a[380:396] = 255
    for _ in range(20):
        y, x0, length = rng.integers(620, 880), rng.integers(0, 1400), rng.integers(150, 700)
        a[y:y + 5, x0:x0 + length] = int(rng.integers(60, 255))
    if flip:
        a[100:420] = a[100:420][::-1].copy()
    if not gap:
        a[256:768, ::50] = 200
    Image.fromarray(a).save(path)


def seam_ok(img):
    a = np.array(img).astype(float)
    a = a[:, :, 3] if a.ndim == 3 else a
    steps = np.abs(np.diff(a, axis=1)).mean(axis=0)
    return np.abs(a[:, 0] - a[:, -1]).mean() <= np.percentile(steps, 95) + 1


@pytest.mark.parametrize('flip', [False, True])
def test_trail_prep_makes_a_seamless_strip_and_mask(tmp_path, flip):
    raw = str(tmp_path / 'trail.png')
    trail_sheet(raw, flip=flip)
    slash, wisps, flipped = trail.prepare(raw, str(tmp_path))
    assert flipped == flip
    assert os.path.exists(tmp_path / 'melee-slash-strip__ai_v1.png')
    assert os.path.exists(tmp_path / 'melee-slash-mask__ai_v1.png')
    assert slash.mode == 'RGBA' and slash.size == (512, 128)
    assert wisps.mode == 'L' and wisps.size == (512, 128)
    alpha = np.array(slash)[:, :, 3].astype(float)
    assert alpha.mean(axis=1).argmax() >= 128 * 0.9, 'the bright edge is not along the bottom'
    assert alpha.min() == 0
    assert seam_ok(slash) and seam_ok(wisps)


def test_trail_prep_refuses_a_sheet_without_a_gap(tmp_path):
    raw = str(tmp_path / 'trail.png')
    trail_sheet(raw, gap=False)
    with pytest.raises(ValueError):
        trail.prepare(raw, str(tmp_path))


# --- the tavern's wall extension --------------------------------------------------------------------

spec = importlib.util.spec_from_file_location('tavern_prepare', os.path.join(ART, 'environments', 'castle-tavern',
                                                                          'prepare.py'))
tavern = importlib.util.module_from_spec(spec)
spec.loader.exec_module(tavern)


def test_wall_extension_meets_the_back_wall_and_repeats(tmp_path, capsys):
    wall = np.array(Image.open(tavern.draft('back-wall')).convert('RGB'))
    fake = np.concatenate([np.repeat(wall[:1], 10, axis=0), wall[:-10]], axis=0)[:, 100:1500]
    raw = str(tmp_path / 'wall-extension.png')
    Image.fromarray(fake).resize((1400 * 3 // 4, 1024 * 3 // 4)).save(raw)
    width, shift, overlap = tavern.wall_extension(raw=raw, out=str(tmp_path))
    out = Image.open(tmp_path / 'castle-tavern-wall-extension__ai_v1.png')
    assert out.height == wall.shape[0], 'not brought to the back wall height'
    assert abs(shift - 10) <= 1, 'the beam was not lined up with the back wall'
    assert out.width == 1400 - overlap
    back = tavern.card('back-wall')
    assert abs(width - out.width * back['_width'] / wall.shape[1]) < 0.01
    differ = float(capsys.readouterr().out.split('differ by ')[1].split(' ')[0])
    assert differ < 6


# --- the held sword (HERO_TEMPLATE section 9) -------------------------------------------------------

STEEL, BRASS, GRIP = (220, 222, 242, 255), (250, 190, 40, 255), (150, 80, 55, 255)


def sword_sheet(path, pommel):
    img = Image.new('RGBA', (1024, 1536), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx = 512
    d.polygon([(cx - 70, 1000), (cx - 70, 260), (cx, 140), (cx + 70, 260), (cx + 70, 1000)],
              fill=STEEL, outline=INK, width=14)
    d.rectangle([cx - 45, 1040, cx + 45, 1300], fill=GRIP, outline=INK, width=14)
    d.rounded_rectangle([cx - 230, 990, cx + 230, 1060], 30, fill=BRASS, outline=INK, width=14)
    if pommel:
        d.ellipse([cx - 75, 1280, cx + 75, 1420], fill=BRASS, outline=INK, width=14)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)


@pytest.mark.parametrize('pommel', [True, False])
def test_sword_grip_lands_on_the_pivot(tmp_path, capsys, pommel):
    sword_sheet(str(tmp_path / 'weapons/AI/_raw/sword.png'), pommel)
    cs.run('weapons/sword', root=str(tmp_path))
    out = Image.open(tmp_path / 'weapons/sword/AI/sword__ai_v1.png')
    _, (cw, ch), (fx, fy), length, _ = cs.WEAPONS['sword']
    assert out.size == (cw, ch)
    a = np.array(out)
    m = a[:, :, 3] > 128
    assert m.sum() > 0 and not m[0].any() and not m[-1].any(), 'the sword is cut off by the canvas'
    assert abs(len(rows_of(m)) - length) <= length * 0.02
    centre = a[:, cw // 2, :3].astype(int)
    brown = np.nonzero(np.abs(centre - GRIP[:3]).sum(axis=1) < 40)[0]
    # Within an outline's width: the grip's lower outline counts as grip, its upper one is the guard's.
    assert abs(brown.mean() - ch * (1 - fy)) <= length * 0.01, 'the pivot is not in the middle of the grip'
    assert abs(cols_of(m).mean() - cw * fx) <= 3
    printed = capsys.readouterr().out
    assert 'grip' in printed and 'upside down' not in printed


# --- the overnight tavern dressing (2026-12-11): patrons, the dressing sheet, the floor lip ----------

def test_patron_cut_on_made_up_sheets(tmp_path):
    names = cp.SKINS['castle-patron-1'][1][0][2]
    parts_sheet(os.path.join(str(tmp_path), 'patron-1.png'), (1024, 1536), [2, 1, 4],
                [(mannequin(n), GREY) for n in names], 0.38)
    canvases = cp.cut('castle-patron-1', raw=str(tmp_path), out=str(tmp_path))
    assert sorted(canvases) == sorted(names) and len(names) == 7
    for name, canvas in canvases.items():
        assert os.path.exists(tmp_path / ('castle-patron-1-%s__ai_v1.png' % name))
        assert canvas.size == g.canvas_for(cp.category(name))[:2], name
        m = solid(canvas)
        assert not (m[0].any() or m[-1].any() or m[:, 0].any() or m[:, -1].any()), name + ' is clipped'
    grip, back = solid(canvases['hand-front-grip']).sum(), solid(canvases['hand-back-open']).sum()
    assert abs(grip / back - 1) < 0.05, 'the grip hand was not sized by the open back hand'
    assert os.path.exists(tmp_path / 'assembled-preview.png')


def lantern(d, cx, cy):
    d.ellipse([cx - 70, cy + 20, cx + 70, cy + 200], fill=(70, 70, 80, 255))
    for y in range(0, int(cy) + 30, 30):
        d.ellipse([cx - 10, y, cx + 10, y + 24], outline=(60, 60, 70, 255), width=5)


def test_dressing_sheet_cut(tmp_path):
    box = lambda w, h: lambda d, cx, cy: d.rectangle([cx - w, cy - h, cx + w, cy + h], fill=(150, 100, 60, 255))
    grid_sheet(tmp_path / 'environments/castle-tavern/AI/_raw/dressing.png', (1536, 1024), 3, 2, [
        box(180, 160), lantern, box(200, 90), box(220, 130), box(170, 80), box(60, 190)])
    cs.run('tavern/dressing', root=str(tmp_path))
    folder = tmp_path / 'environments/castle-tavern/AI'
    names = ['crates', 'lantern', 'pot-rack', 'rug', 'firewood', 'broom']
    assert sorted(os.listdir(folder)) == sorted(['_raw'] + ['castle-tavern-%s__ai_v1.png' % n for n in names])
    rug = Image.open(folder / 'castle-tavern-rug__ai_v1.png')
    assert rug.size == (441, 261)
    chain = Image.open(folder / 'castle-tavern-lantern__ai_v1.png')
    assert chain.height > 400, 'the chain was cut off the lantern'


def lip_sheet(w=1536, h=1024, beam=170, flat=820):
    void = np.array([45, 30, 70], float)
    a = np.empty((h, w, 3))
    a[:] = void
    x = np.arange(w)
    a[:beam] = [215, 130, 60]
    a[:12] = [240, 170, 90]
    a[:beam, (x % 384) < 6] = [150, 80, 40]
    shade = np.linspace(1.0, 0.45, flat - beam)[:, None]
    posts = ((x - 150) % 768) < 110
    a[beam:flat, posts] = (np.array([150, 90, 50]) * shade)[:, None, :].repeat(posts.sum(), axis=1)
    rng = np.random.default_rng(3)
    a[flat:] += rng.normal(0, 1.2, a[flat:].shape)
    return np.clip(a, 0, 255).round().astype(np.uint8), void


def test_floor_lip_sets_its_scale_by_the_beam_and_flattens_its_bottom(tmp_path, capsys):
    sheet, void = lip_sheet()
    raw = str(tmp_path / 'floor-lip.png')
    Image.fromarray(sheet).save(raw)
    width, height, colour = tavern.floor_lip(raw=raw, out=str(tmp_path))
    out = np.array(Image.open(tmp_path / 'castle-tavern-floor-lip__ai_v1.png').convert('RGB')).astype(int)
    per_u = 170 / tavern.LIP_BEAM
    assert out.shape[0] == 1024
    assert abs(width - out.shape[1] / per_u) < 0.01 and abs(height - 1024 / per_u) < 0.01
    assert colour == '#%02X%02X%02X' % tuple(int(v) for v in void)
    assert (out[830:] == void.astype(int)).all(), 'the bottom is not one flat colour'
    printed = capsys.readouterr().out
    assert 'one flat %s' % colour in printed and 'z -4.05' in printed
    assert float(printed.split('differ by ')[1].split(' ')[0]) < 6


def test_floor_lip_trims_space_above_the_beam(tmp_path):
    sheet, void = lip_sheet()
    sheet = np.concatenate([np.full((40, sheet.shape[1], 3), void, np.uint8), sheet[:-40]], axis=0)
    raw = str(tmp_path / 'floor-lip.png')
    Image.fromarray(sheet).save(raw)
    width, _, _ = tavern.floor_lip(raw=raw, out=str(tmp_path))
    out = np.array(Image.open(tmp_path / 'castle-tavern-floor-lip__ai_v1.png').convert('RGB')).astype(int)
    assert out.shape[0] == 1024 - 40
    assert abs(np.median(out[0], axis=0) - [240, 170, 90]).max() <= 2, 'the top row is not the beam'


def test_rug_is_faded_until_no_shadow_can_be_lost_on_it(tmp_path):
    img = Image.new('RGBA', (200, 120), (165, 50, 40, 255))
    ImageDraw.Draw(img).rectangle([20, 20, 180, 40], fill=(237, 178, 123, 255))
    img.save(tmp_path / 'rug.png')
    for _ in range(2):
        tavern.rug(str(tmp_path / 'rug.png'))
        out = np.array(Image.open(tmp_path / 'rug.png'))
        assert tavern.imgprep.brightness(out).min() == pytest.approx(46, abs=0.5)
        assert tuple(out[30, 100]) == (237, 178, 123, 255), 'its light stripe changed'


def test_lantern_chain_reaches_the_beam(tmp_path):
    img = Image.new('RGBA', (200, 420), (0, 0, 0, 0))
    lantern(ImageDraw.Draw(img), 100, 200)
    path = str(tmp_path / 'castle-tavern-lantern__ai_v1.png')
    img.save(path)
    rows, period = tavern.lantern(path)
    out = np.array(Image.open(path))
    assert period == 30
    assert out.shape[0] == rows == round((tavern.BEAM - 4.0) * 200 / 0.8)
    assert np.array_equal(out[-420:], np.array(img)), 'the lantern itself was changed'
    tavern.lantern(path)
    assert np.array_equal(np.array(Image.open(path)), out), 'a second run changed it again'


STONE = (154, 120, 160)
DARK = (46, 34, 66)


def arch_sheet(path, opening):
    # A made-up archway on a portrait sheet: a ring of stone with darker mortar lines, a notch bitten
    # out of the top of the ring, and an opening that is see-through, or drawn dark and uneven.
    img = Image.new('RGBA', (1024, 1536), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle([212, 600, 812, 1400], fill=STONE + (255,))
    d.ellipse([212, 300, 812, 900], fill=STONE + (255,))
    for y in range(650, 1400, 90):
        d.line([212, y, 361, y], fill=(110, 84, 120, 255), width=6)
    d.rectangle([490, 300, 534, 330], fill=(0, 0, 0, 0))
    inner = Image.new('L', img.size, 0)
    g = ImageDraw.Draw(inner)
    g.rectangle([362, 750, 662, 1400], fill=255)
    g.ellipse([362, 600, 662, 900], fill=255)
    a = np.array(img)
    m = np.array(inner) > 0
    if opening == 'see-through':
        a[m] = 0
    else:
        rng = np.random.default_rng(5)
        ramp = np.linspace(-14, 14, a.shape[0])[:, None, None]
        shade = np.array(DARK, float) + ramp + rng.normal(0, 3, a.shape[:2] + (3,))
        a[..., :3][m] = np.clip(shade, 0, 255).round().astype(np.uint8)[m]
        a[..., 3][m] = 255
    path.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(a).save(path)
    return m


@pytest.mark.parametrize('opening', ['see-through', 'drawn'])
def test_entrance_arch_cut_and_its_opening_made_one_flat_dark(tmp_path, opening):
    from scipy import ndimage
    sheet = tmp_path / 'environments/castle-tavern/AI/_raw/entrance.png'
    m = arch_sheet(sheet, opening)
    ys, xs = np.nonzero(np.array(Image.open(sheet))[..., 3] > 128)
    y0, x0 = ys.min(), xs.min()
    cs.run('tavern/entrance', root=str(tmp_path))
    path = str(tmp_path / 'environments/castle-tavern/AI/castle-tavern-entrance-arch__ai_v1.png')
    before = np.array(Image.open(path))
    h, w = before.shape[:2]
    assert (y0 + h - 1, x0 + w - 1) == (1400, 812)
    width, wide, tall = tavern.entrance(path)
    out = np.array(Image.open(path))
    inside = m[y0:y0 + h, x0:x0 + w]
    assert (out[inside] == DARK + (255,)).all(), 'the opening is not one solid dark'
    ring = (before[..., 3] > 128) & ~ndimage.binary_dilation(inside, iterations=2)
    assert np.array_equal(out[ring], before[ring]), 'the stone was changed'
    assert (out[305 - y0:331 - y0, 492 - x0:533 - x0, 3] == 0).all(), 'the notch in the ring was filled'
    assert width == pytest.approx(5.08 * w / h)
    assert wide == pytest.approx(301 / w, abs=0.01) and tall == pytest.approx(801 / h, abs=0.01)
    tavern.entrance(path)
    assert np.array_equal(np.array(Image.open(path)), out), 'a second run changed it again'
