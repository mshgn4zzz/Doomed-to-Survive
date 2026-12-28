"""Shadow-only meshes measured from the Mila artwork. Rebuild with Python 3,
OpenVDB's Python bindings, numpy and Pillow. No colour data is exported.
"""
import math
import struct
import numpy as np
from PIL import Image
# Use one worker when the TBB bindings are present. This also keeps TBB's
# native mesh workers from racing the Python extension at interpreter exit.
try:
    import tbb
except ImportError:
    tbb = None
if tbb is not None:
    workers = tbb.global_control(tbb.global_control.max_allowed_parallelism, 1)
import openvdb as vdb
from TurnSurfaces import ROOT, ROWS_OF_ART, STILL, STANDING


SHEETS = set('Mila MilaTurn MilaLow MilaStride MilaPass MilaGuard Talk Armed Step Stride DashInk Cover '
             'Partner Reflex Rations Remedies FirstAid Passage Balustrade'.split())
OUTPUT = ROOT / 'Paper/MilaShadows.bytes'


def outlines(sheets=SHEETS):
    items = {}
    pages = {}
    for entry in (ROOT / 'Frames/Atlas.txt').read_text().splitlines():
        if not entry.strip():
            continue
        page, name, x, y, w, h, _, *offset = entry.split()
        if page not in sheets:
            continue
        if page not in pages:
            pages[page] = np.asarray(Image.open(ROOT/f'Frames/{page}.png').getchannel('A'))
        alpha = pages[page]
        x, y, w, h = map(int, (x, y, w, h))
        y = alpha.shape[0] - y - h
        pivot = int(offset[0]) if offset else w * .5
        items[name] = (alpha[y:y+h, x:x+w] > 175, pivot)
    return items


def distance(mask, span):
    """Distance from an occupied sample to the nearest unoccupied outline."""
    grid = np.arange(mask.shape[0])[:, None]
    left = np.maximum.accumulate(np.where(mask, -span, grid), axis=0)
    right = np.minimum.accumulate(np.where(mask, grid + span, grid)[::-1], axis=0)[::-1]
    across = np.minimum(grid - left, right - grid) ** 2
    field = across.copy()
    for step in range(1, span):
        field[:, step:] = np.minimum(field[:, step:], across[:, :-step] + step * step)
        field[:, :-step] = np.minimum(field[:, :-step], across[:, step:] + step * step)
    return np.sqrt(field.astype(np.float32))


def section(drawing, axis, y, samples, correction=None):
    """Register a transverse section in metres at unit height."""
    alpha, pivot = drawing
    h, w = alpha.shape
    if correction is not None:
        y = 1 - np.interp(1 - y, *correction)
    columns = np.floor(axis * h + pivot).astype(int)[:, None]
    rows = np.floor((1 - y) * h).astype(int)[None, :]
    valid = (columns >= 0) & (columns < w) & (rows >= 0) & (rows < h)
    mask = valid & alpha[rows.clip(0, h - 1), columns.clip(0, w - 1)]
    span = int(.22 * samples)
    inside = distance(mask, span)
    outside = distance(~mask, span)
    return np.where(mask, inside - .5, .5 - outside) / samples


def ellipse(x, y, z, position, radii):
    a, b, c = radii
    return (1 - np.sqrt(((x-position[0])/a)**2 + ((y-position[1])/b)**2 +
                        ((z-position[2])/c)**2)) * min(a, b, c)


def limit(a, b, r):
    # Round off the corners of intersecting silhouette projections.
    return np.minimum(a, b) - np.maximum(0, r - np.abs(a-b)) ** 2 / (4*r)


def tube(x, y, z, start, end, size_a, size_b):
    vx, vy, vz = np.subtract(end, start)
    dx, dy, dz = x - start[0], y - start[1], z - start[2]
    fraction = np.clip((dx*vx + dy*vy + dz*vz) / (vx*vx + vy*vy + vz*vz), 0, 1)
    radius = size_a + fraction * (size_b - size_a)
    return radius - np.sqrt((dx-vx*fraction)**2 + (dy-vy*fraction)**2 + (dz-vz*fraction)**2)


def stride(x, y, z, phase):
    # Slightly unequal stride lengths and foot pitch keep both supports separate.
    planted = 1 if phase in (1, 2) else -1
    stride_pose = phase in (1, 3)
    legs = -1
    for side in (-1, 1):
        lead = side == planted
        if stride_pose:
            knee_z, toe_z, lift = (-.108, -.204, .0) if lead else (.069, .189, .012)
        else:
            knee_z, toe_z, lift = (-.019, .0, 0) if lead else (-.065, .087, .122)
        heel = (.052*side, .093 + lift, toe_z)
        knee = (.046*side, .268+lift*.43, knee_z)
        hip = (.046*side, .461, -.007)
        thigh = tube(x, y, z, hip, knee, .059, .039)
        shin = tube(x, y, z, knee, heel, .043, .027)
        boot = ellipse(x, y, z, (.052*side, .053 + lift, toe_z - .023), (.04, .057, .072))
        toe = ellipse(x, y, z, (.052*side, .034 + lift, toe_z - .072), (.042, .036, .048))
        legs = np.maximum(legs, np.maximum(np.maximum(thigh, shin), np.maximum(boot, toe)))
    return legs


def fit_body(group, shapes, samples, is_mounted=False):
    pose = group[0]
    is_walk = pose.startswith('Front')
    is_still = group == STILL
    is_low = pose == 'LowFront'
    front, profile = shapes[pose], shapes[group[len(group)//2]]
    w = max(front[1], front[0].shape[1] - front[1]) / front[0].shape[0]
    d = max(profile[1], profile[0].shape[1] - profile[1]) / profile[0].shape[0]
    if is_low:
        d = max(d, .269)
    if is_walk:
        d = max(d, .334)
    if is_still or pose in ('Ready', 'WatchRifle'):
        d = max(d, .166)
    x, y, z = axes(w, d, samples)
    correction = None
    if is_still:
        correction = np.array([[ring[0][i] for ring in STANDING] for i in [0, 3]]) * .001
    fx = section(front, x, y, samples)
    sz = section(profile, -z, y, samples, correction)
    x, y, z = x[:, None, None], y[None, :, None], z[None, None, :]
    front, side = fx[:, :, None], sz.T[None, :, :]
    if is_still:
        front = np.where((y > .41) & (y < .602) & (x < -.103), front[::-1], front)
        side = np.where((y > .444) & (y < .596), np.minimum(side, .057-z), side)
    if is_walk:
        # The arm which swings behind the body does not fill the whole torso.
        arm = (y > .38) & (y < .69) & (np.abs(z) > .086)
        side = np.where(arm, np.minimum(side, .043 - np.abs(x - .099*np.sign(z)*(1 if pose=='Front1' else -1))), side)
    body = limit(front, side, np.where(y > .75, .087, .046))
    if is_still or is_walk:
        # The tail changes its projected position, yet stays attached to the same point.
        tail = ellipse(x, y, z, (0, .508, .087), (.033, .045, .045))
        tip = tube(x, y, z, (0, .510, .099), (.004, .566, .101), .032, .003)
        body = np.maximum(body, np.maximum(tail, tip))
    # A thin curl above her head is visible from every bearing. It disappears
    # under a strict silhouette intersection because the drawings differ by a few pixels.
    scale = 1.55 if is_low else 1
    curve = [(.012, .078, .006), (.018, .043, .002), (.016, .020, -.004),
             (-.002, .009, -.009), (-.027, .011, -.013), (-.042, .027, -.015)]
    curl = [(a*scale, 1-b*scale, c*scale) for a,b,c in curve]
    crown = y[0, :, 0] > 1 - .125*scale
    for i, (start, end) in enumerate(zip(curl, curl[1:])):
        hair = tube(x, y[:, crown], z, start, end, .009*scale, (.004 if i == 4 else .009)*scale)
        body[:, crown] = np.maximum(body[:, crown], hair)
    if is_mounted:
        if is_low:
            radius = np.interp(y,[.297,.338,.40,.48,.54,.63],[.278,.234,.144,.123,.119,.205])
            boundary = np.maximum(radius-np.abs(x),np.maximum(.306-y,y-.612))
        else:
            radius = np.interp(y,[.394,.468,.535,.606,.701,.753,.782],
                               [.123,.108,.086,.061,.084,.085,.108])
            boundary = np.maximum(radius-np.abs(x),np.maximum(.398-y,y-.758))
        body = np.minimum(body,boundary)
        if is_walk:
            depth = np.interp(y,[.38,.49,.59,.65,.72,.76],[.121,.105,.067,.083,.086,.129])
            body = np.minimum(body,np.maximum(depth-np.abs(z),np.maximum(.393-y,y-.758)))
    if is_walk:
        lower = stride(x, y, z, int(pose[-1]))
        body = np.maximum(np.minimum(body, y - .455), lower)
    return body


def fit_pose(frame, samples):
    a, pivot = frame
    half_width = max(pivot, a.shape[1] - pivot) / a.shape[0]
    depth = min(.226, max(.141, .084 + .117 * half_width))
    x, y, z = axes(half_width, depth, samples)
    outline = section(frame, x, y, samples)[:, :, None]
    radius = np.sqrt(np.maximum(0, outline) * .104) + .008
    radius = np.minimum(radius, depth - .01)
    return limit(outline, radius - np.abs(z[None, None, :]), .022)


def axes(w, d, samples):
    width = math.ceil(w * samples) + 3
    depth = math.ceil(d * samples) + 3
    return [np.arange(low, high+1, dtype=np.float32) / samples for low, high in [
        (-width, width), (-3, samples+3), (-depth, depth)]]


def surface(field, samples, adaptivity):
    # Smooth the implicit geometry before meshing so thin cuffs and soles do
    # not cast rows of rectangular voxel shadows.
    field = np.clip(field * samples, -3, 3).astype(np.float32)
    field[:, :3] = -2
    field[:, -3:] = -2
    for axis in (0, 1, 2):
        field = (np.roll(field, 1, axis) + 2 * field + np.roll(field, -1, axis)) * .25
    grid = vdb.FloatGrid(background=-3)
    offset = (-(field.shape[0]//2), -3, -(field.shape[2]//2))
    grid.copyFromArray(np.ascontiguousarray(field), ijk=offset)
    vertices, triangles, quads = grid.convertToPolygons(isovalue=0, adaptivity=adaptivity)
    vertices = vertices / samples
    triangles = np.concatenate((triangles, quads[:, [0, 1, 2]], quads[:, [0, 2, 3]]))
    vertices[:, 1] = (vertices[:, 1] - vertices[:, 1].min()) / np.ptp(vertices[:, 1])
    v = vertices[triangles]
    volume = np.einsum('ij,ij->i', v[:, 0], np.cross(v[:, 1], v[:, 2])).sum()
    if volume < 0:
        triangles = triangles[:, ::-1]
    return weld(vertices, triangles)


def weld(vertices, triangles):
    # Quantise to the same resolution as the runtime bank and merge collapsed edges.
    positions, indices = np.unique(np.rint(vertices * 16000).astype(np.int32), axis=0, return_inverse=True)
    faces = indices.reshape(-1)[triangles]
    a, b, c = positions[faces].transpose(1, 0, 2)
    faces = faces[np.any(np.cross(b-a, c-a), axis=1)]
    roots = list(range(len(positions)))

    def find(i):
        while i != roots[i]:
            roots[i] = roots[roots[i]]
            i = roots[i]
        return i

    for a,b,c in faces.tolist():
        root = find(a)
        roots[find(b)] = root
        roots[find(c)] = root
    group = np.array([find(i) for i in range(len(positions))])
    counts = np.bincount(group)
    faces = faces[counts[group[faces[:, 0]]] >= max(14, .002*len(positions))]
    unique, compact = np.unique(faces.ravel(), return_inverse=True)
    compact = compact.reshape(-1, 3)
    turns = np.argmin(compact, axis=1)
    compact = np.take_along_axis(compact, (turns[:, None] + np.arange(3)) % 3, axis=1)
    return positions[unique] / 16000, np.unique(compact, axis=0)


def all_meshes():
    shapes = outlines()
    angular = {name for row in ROWS_OF_ART for name in row}
    for group in ROWS_OF_ART:
        samples = 134
        yield group[0], surface(fit_body(group, shapes, samples), samples, .43)
        if group[0] in ('Idle','LowFront') or group[0].startswith('Front'):
            mounted = fit_body(group, shapes, samples, True)
            yield group[0]+'Armed', surface(mounted, samples, .43)
    for name in sorted(shapes):
        if name in angular:
            continue
        samples = 92
        yield name, surface(fit_pose(shapes[name], samples), samples, .44)


def write_bank(gather=all_meshes, output=OUTPUT):
    pieces = list(gather())
    with output.open('wb') as bank:
        bank.write(struct.pack('<4sH', b'UMB1', len(pieces)))
        for key, (vertices, triangles) in pieces:
            assert 4 < len(vertices) < 65535
            assert np.isfinite(vertices).all() and np.abs(vertices).max() < 1.6
            assert 0 <= triangles.min() and triangles.max() < len(vertices)
            encoded = key.encode('ascii')
            bank.write(struct.pack('B', len(encoded)) + encoded)
            bank.write(struct.pack('<HI', len(vertices), len(triangles)))
            bank.write(np.rint(vertices * 16000).astype('<i2').tobytes())
            bank.write(triangles.astype('<u2').tobytes())
    print(f'{len(pieces)} shadow meshes, {sum(len(t) for _, (_, t) in pieces)} triangles')


if __name__ == '__main__':
    write_bank()
