"""Build the deformation guides for the existing PaperLight sprite meshes.

All coordinates are landmarks, in thousandths of the drawing height, relative
to the feet. Only vertex displacements go into the game. No image or blended
copy of a drawing is exported. Run with Python 3, Pillow and numpy.
"""
from pathlib import Path
import struct
import numpy as np
from PIL import Image
from MatchContours import observe, solve


ROOT = Path(__file__).resolve().parents[1] / 'Assets/Content/Resources'
COLS, ROWS, ACROSS = 49, 97, 23
STILL = 'Idle Turn30 Turn60 Side Turn120 Turn150 Back'.split()
ROWS_OF_ART = [
    STILL,
    'LowFront LowNear LowSide LowFar LowBack'.split(),
    'Ready PistolNear PistolSide PistolFar PistolBack'.split(),
    'WatchRifle RifleNear RifleSide RifleFar RifleBack'.split(),
    'AimFront Aim AimSide AimFar AimBack'.split(),
    'AimRifleFront AimRifle AimRifleSide AimRifleFar AimRifleBack'.split(),
    'ReloadFront Reload ReloadSide ReloadFar ReloadBack'.split(),
    'ReloadRifleFront ReloadRifle ReloadRifleSide ReloadRifleFar ReloadRifleBack'.split(),
    'BraceFront BraceNear BraceSide BraceFar BraceBack'.split(),
    'BraceRifleFront BraceRifleNear BraceRifleSide BraceRifleFar BraceRifleBack'.split(),
    *[[f'Land{view}{i}' for view in ('Front', 'Near', 'Side', 'Far', 'Back')] for i in (1, 2)],
    *[[pose + str(step) for pose in series] for series in (
        ('Front', 'Near', 'Walk', 'Far', 'Away'),
        ('RunFront', 'RunNear', 'Sprint', 'RunFar', 'RunBack'),
        ('ProwlFront', 'ProwlNear', 'Sneak', 'ProwlFar', 'ProwlBack')
    ) for step in range(1, 5)]
]

# Left to right, the seven original bearings. Each band's y values mark the
# same anatomical feature. Its horizontal markers follow the visible surface
# (e.g. the nearer cuff moves across the trunk while the shoulder rotates).
STANDING = [
    ([  0,   0,   0,   0,   0,   0,   0], [
        [-37, -8, 24], [-45,-11,25], [-34,  1,39], [-49,-12, 16], [-44,-9,25], [-38,0,38], [-24, 8,43]]),
    ([ 66,  68,  62,  60,  66,  69,  66], [
        [-86,-52, -3, 54, 84], [-102,-60,-6,38,77], [-85,-37,11,56,86], [-90,-11,19,45,79],
        [-83,  4,25, 50,87], [-80,-35, 18,55,78], [-86,-53,4,50,86]]),
    ([113, 118, 112, 111, 114, 110, 113], [
        [-116,-89,-43, 1,44,86,116], [-133,-69,-38,15,53,79,98], [-110,-37,3,44,69,87,105],
        [-93,-15,17,50,69,86,105], [-99,2,27,51,70,89,109], [-113,-51,-25,2,33,66,106],
        [-117,-73,-36,0,36,73,117]]),
    ([163, 172, 171, 168, 169, 169, 163], [
        [-126,-82,-48,-27,  2, 29,52, 86,124], [-139,-77,-35,-16, 19,45,63,79,104],
        [-117,-52,-12, 4, 28, 48,66,77,91], [-105,-42,10,30,50,66,78,87,99],
        [-111,-33,17,40,59,71,79,86,96], [-121,-76,-11,17,42,61,73,88,111],
        [-123,-86,-50,-25,0,25,50,86,123]]),
    ([206, 214, 208, 206, 210, 206, 206], [
        [-111,-56,-26, 2,28,57,111], [-126,-52,-9,27,48,63,88], [-106,-30,6,47,63,74,87],
        [-102,-15,20,51,65,75,84], [-118,-32,7,40,59,73,87], [-99,-52,-22,5,39,68,99],
        [-111,-55,-28,0,28,55,111]]),
    ([249, 253, 251, 249, 251, 252, 249], [
        [-58,-26,0,26,52], [-81,-24,5,31,51], [-68,-22,9,32,49], [-47,-9,15,35,51],
        [-67,-26,7,34,58], [-63,-29,1,29,60], [-49,-25,3,27,54]]),
    ([281, 284, 283, 281, 283, 284, 281], [
        [-94,-71,-46, 1,93], [-96,-66,-30, 7,74], [-59,-30, 1,26,66], [-35,-5,18,40,72],
        [-67,-16,25,52,79], [-88,17,50,68,82], [-96,25,58,80,100]]),
    ([355, 362, 361, 356, 358, 357, 353], [
        [-115,-108,-85,-59,108], [-117,-108,-77,-51,93], [-83,-71,-36,-1,105], [-57,-41,-10,24,112],
        [-80,20,54,86,106], [-109,43,72,100,111], [-113,59,86,112,123]]),
    ([388, 399, 398, 388, 391, 392, 388], [
        [-115,-103,-82,-59,104], [-115,-103,-79,-54,95], [-78,-63,-33,-2,91], [-54,-36,-5,24,95],
        [-79,30,61,89,98], [-101,50,73,100,111], [-104,64,86,109,119]]),
    ([445, 452, 454, 444, 449, 449, 446], [
        [-148,-116,-98,-76,120], [-137,-108,-88,-66,104], [-101,-62,-41,-19,89], [-91,-29,-9,12,95],
        [-90,52,72,93,105], [-110,66,86,108,116], [-125,77,106,129,140]]),
    ([500, 506, 509, 495, 512, 504, 495], [
        [-156,-136,-126,-111,-93,130], [-156,-138,-116,-97,-74,117], [-122,-94,-62,-40,-20,102],
        [-99,-77,-34,-10,10,92], [-105,-47,59,82,107,119], [-120,-41,77,101,119,128],
        [-135,1,96,118,139,150]]),
    ([552, 562, 565, 554, 565, 566, 555], [
        [-145,-135,-120,-106,135], [-131,-116,-95,-74,132], [-91,-69,-45,-18,121], [-63,-47,-18,7,86],
        [-115,73,96,121,133], [-128,86,108,132,142], [-144,114,131,150,159]]),
    ([599, 611, 613, 600, 612, 615, 599], [
        [-99,-45,1,46,99], [-102,-48,1,52,102], [-68,-15,32,66,105], [-45,-8,32,57,76],
        [-93,-41,14,66,112], [-105,-45,2,56,109], [-96,-44,4,52,102]]),
    ([693, 699, 704, 694, 704, 702, 693], [
        [-74,-43,-5,44,76], [-85,-51,-3,39,75], [-55,-21,23,49,65], [-37,-16,2,17,41],
        [-70,-25,8,36,67], [-80,-49,-9,25,63], [-71,-32,4,49,81]]),
    ([776, 782, 784, 780, 784, 784, 775], [
        [-90,-53,-3,49,86], [-110,-67,-19,31,71], [-86,-47,-6,21,48], [-61,-36,-18,0,22],
        [-101,-68,-25,9,51], [-109,-69,-22,20,64], [-83,-43,6,56,96]]),
    ([844, 850, 847, 846, 852, 853, 849], [
        [-77,-52,-2,47,73], [-97,-69,-16,33,60], [-73,-43,-14,13,38], [-50,-36,-23,-10,5],
        [-92,-64,-27,8,37], [-98,-71,-24,22,53], [-68,-45,7,57,81]]),
    ([881, 896, 897, 892, 900, 902, 894], [
        [-80,-52,-3,48,76], [-90,-66,-16,36,63], [-71,-43,-11,18,43], [-47,-33,-20,-6,11],
        [-86,-60,-26,8,35], [-92,-67,-24,24,51], [-65,-42,6,58,80]]),
    ([964, 969, 970, 966, 972, 967, 965], [
        [-86,-51,-1,48,83], [-100,-50,0,57,118], [-78,-27,24,68,117], [-61,-24,19,62,95],
        [-99,-50,7,62,116], [-104,-54,3,57,110], [-81,-43,8,56,96]]),
    ([1000] * 7, [
        [-86,-51,-1,48,83], [-100,-50,0,57,118], [-78,-27,24,68,117], [-61,-24,19,62,95],
        [-99,-50,7,62,116], [-104,-54,3,57,110], [-81,-43,8,56,96]]),
]

def read_outlines():
    selected = {name for row in ROWS_OF_ART for name in row}
    outlines = {}
    files = {}
    for entry in (ROOT / 'Frames/Atlas.txt').read_text().splitlines():
        if not entry.strip():
            continue
        page, name, x, y, w, h, _, *offset = entry.split()
        if name not in selected:
            continue
        if page not in files:
            files[page] = np.asarray(Image.open(ROOT/f'Frames/{page}.png').getchannel('A'))
        alpha = files[page]
        x, y, w, h = map(int, (x, y, w, h))
        y = alpha.shape[0] - y - h
        pivot = int(offset[0]) if offset else w * .5
        outlines[name] = (alpha[y:y+h, x:x+w] > 175, pivot)
    return outlines


def section(item, band):
    """Bounds and the centre of mass around this transverse ring."""
    mask, pivot = item
    h, w = mask.shape
    centre = int(h * band * .001)
    spread = int(h * .024)
    weight = mask[max(0, centre-spread):centre+spread+1].mean(axis=0)
    values = np.flatnonzero(weight > .22)
    if len(values) < 3:
        values = np.flatnonzero(weight > 0)
    if len(values) < 3:
        return np.array([-20., -10., 0., 10., 20.])
    left, right = values[0], values[-1]
    centre = (.38 * np.average(values, weights=weight[values]) + .31 * (left + right))
    anchors = [left, (left + centre) / 2, centre, (centre + right) / 2, right]
    return (np.array(anchors) - pivot) * 1000 / h


def guides(poses, outlines):
    if poses == STILL:
        return STANDING

    # Phase stays the same through a turn: never interpolate two walking poses
    # or bend the tip of a rifle as if it were a swinging arm.
    rings = []
    for band in [0, 68, 108, 155, 194, 228, 263, 302, 345, 390, 437, 483, 530, 577, 619, 670,
                 716, 758, 811, 858, 897, 926, 961, 1000]:
        bounds = [section(outlines[name], band) for name in poses]
        rings.append(([band] * len(poses), bounds))
    return rings


def smooth(a, axis, passes=1):
    for _ in range(passes):
        front = np.take(a, np.maximum(0, np.arange(a.shape[axis])-1), axis=axis)
        back = np.take(a, np.minimum(a.shape[axis]-1, np.arange(a.shape[axis])+1), axis=axis)
        a = (front + 2 * a + back) * .25
    return a


def map_band(x, anchors, targets):
    """Monotonic registration at a horizontal section, preserving off-axis lengths."""
    displacement = np.interp(x, anchors, targets - anchors)
    dx = x[1] - x[0]
    for _ in range(3):
        difference = np.diff(displacement)
        extra = (difference - np.clip(difference, -.61 * dx, 1.18 * dx)) * .5
        displacement[:-1] += extra
        displacement[1:] -= extra
        displacement = smooth(displacement, 0)
    return displacement


def limit_span(values, axis, rate):
    """Bound stretch in both directions. Keeps wrists and boot soles intact."""
    if axis == 1:
        return limit_span(values.T, 0, rate).T
    span = np.arange(len(values))[:, None] * rate
    lower = np.minimum(np.minimum.accumulate(values - span, 0) + span,
                       np.minimum.accumulate((values + span)[::-1], 0)[::-1] - span)
    upper = np.maximum(np.maximum.accumulate(values + span, 0) - span,
                       np.maximum.accumulate((values - span)[::-1], 0)[::-1] + span)
    return (lower + upper) * .5


def displacements(poses, i, adjacent, outlines, bands, measurements=None):
    j = adjacent
    mirror = j < 0 or j >= len(poses)
    if mirror:
        j = i + i - j
    mask, pivot = outlines[poses[i]]
    h, w = mask.shape
    x = (np.linspace(0, w, COLS) - pivot) * 1000 / h
    y = np.linspace(0, 1000, ROWS)
    shift_x, shift_y, levels = [], [], []
    for heights, landmarks in bands:
        src = np.asarray(landmarks[i], dtype=float)
        dst = np.asarray(landmarks[j], dtype=float)
        if mirror:
            src = -src[::-1]
            dst = -dst[::-1]
        assert np.all(np.diff(src) > 0) and np.all(np.diff(dst) > 0)
        levels.append(heights[i])
        dx = map_band(x, src, dst)
        if poses != STILL:
            confidence = .67
            if heights[i] < 242:
                confidence = .84
            if poses[0].startswith('Low'):
                confidence = .86
            if heights[i] > 814:
                confidence += .09
            if len(poses) == 3:
                confidence *= .53
            dx = np.clip(dx * confidence, -103, 103)
        shift_x.append(dx)
        shift_y.append(heights[i] - heights[j])

    # The origin in Python is at the top. Unity's UVs and heights run up.
    dx = np.stack([np.interp(y, levels, col) for col in np.array(shift_x).T], axis=1)
    stretch = .54
    slope = .49
    if poses == STILL and (i == 3 or j == 3):
        blend = np.interp(y, [0, 238, 321, 514, 617, 708, 1000], [0, 0, 1, 1, 1, 0, 0])[:,None]
        if i + j == 5:
            amount = np.interp(y, [220, 320, 511, 600, 712], [0, 18, 27, 21, 0])
            dx = dx * (1 - blend * .58) + np.sign(j-i) * amount[:,None] * .58 * blend
        else:
            # The near sleeve crosses the torso in profile. The cuff leads the hip,
            # while the far sleeve appears from behind the left edge of the shirt.
            levels_arm = [237, 313, 386, 455, 521, 577, 619]
            axis = [-7,-2,-6,-10,-11,-13,-19] if i == 3 else [10,43,59,77,91,99,104]
            centre = np.interp(y,levels_arm,axis)[:,None]
            travel = np.interp(y,levels_arm,[0,49,68,85,96,108,116])[:,None]
            width = (x[None,:] - centre) / 71
            arc = np.exp(-.91*width**2) * travel
            dx = dx * (1 - blend*.68) + np.sign(j-i) * arc * blend*.68
            stretch = .862
            slope = .68
    dx = smooth(dx, 0, 3)
    dx = limit_span(dx, 1, (x[1] - x[0]) * stretch)
    dx = limit_span(dx, 0, (y[1] - y[0]) * slope)
    dx = np.clip(smooth(dx, 0, 2), -94, 94)
    dy = smooth(np.interp(y, levels, shift_y), 0)
    dy[0] = dy[-1] = 0
    height = np.broadcast_to(dy[:, None], dx.shape)
    if measurements:
        start, end = measurements[poses[i]], measurements[poses[j]]
        ax,ay = solve(start,end,x,y,dx,-height,mirror)
        lx,ly = x[1]-x[0], y[1]-y[0]
        weight = .86 if poses == STILL else .72
        dx = dx * (1-weight) + ax * weight
        if poses == STILL and i + j == 7 and abs(i-j) == 1:
            # Keep the wrist straight as the nearer fingers pass the hip.
            lock = np.exp(-.58 * ((x[None, :] - centre) / 39)**2)
            guide = np.interp(y,[458,521,571,614,688],[0, .52, .9, .8, 0])[:,None] * lock
            move = np.interp(y,[458,521,581,614],[62,84,93,97])[:,None]
            dx = dx * (1-guide) + np.sign(j-i) * guide * move
        dx = limit_span(dx, 1, lx * max(stretch,.77))
        dx = limit_span(dx, 0, ly*.72)
        height = limit_span((1-.895*weight) * height - .895*weight * ay, 1, lx*.38)
        height = limit_span(height, 0, ly*.43)
        height *= np.clip(np.minimum(y,1000-y)/38,0,1)[:,None]
    field = np.stack([dx, height * 2], axis=-1)[::-1]
    assert np.abs(field).max() < 127
    return np.rint(field + 128).astype(np.uint8)


def write_guides():
    outlines = read_outlines()
    output, ids = [], []
    for poses in ROWS_OF_ART:
        measurements = observe(ROOT, poses)
        bands = guides(poses, outlines)
        for i, name in enumerate(poses):
            corners = [displacements(poses, i, dest, outlines, bands, measurements) for dest in (i - 1, i + 1)]
            grid = np.concatenate(corners, axis=2)
            ids.append(name.encode('ascii'))
            output.append(grid)
    output.extend(np.full_like(output[0], 128) for _ in range(-len(ids) % ACROSS))
    layers = np.array(output).reshape(-1, ACROSS, ROWS, COLS, 4)
    packed = layers.transpose(0, 2, 1, 3, 4).tobytes()
    with (ROOT / 'Paper/TurnGuides.bytes').open('wb') as bank:
        bank.write(struct.pack('<4s4H', b'ARC1', COLS, ROWS, ACROSS, len(ids)))
        for key in ids:
            bank.write(struct.pack('B', len(key)) + key)
        bank.write(packed)
    print(f'{len(ids)} turning meshes, {COLS * ROWS} control points per drawing')


if __name__ == '__main__':
    write_guides()
