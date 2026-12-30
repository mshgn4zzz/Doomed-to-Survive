"""Blender in background mode. Bake a knotted Soviet market bag for carrying loose supplies."""
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector

if not bpy.app.background:
    raise RuntimeError("Run as a Blender background job")

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
import Forge as forge

forge.palette.update({
    "linen": ("d0ac72", .057), "knot": ("a5744a", .042), "thread": ("ebce93", .117),
    "stripe": ("397169", .082), "cover": ("99613d", .13), "scarlet": ("ae4c31", .071),
    "worn": ("eac797", .112), "old": ("7b5538", .046), "belt": ("36605b", .142),
    "sateen": ("464843", .046), "selvedge": ("998366", .073), "hem": ("805343", .05)
})
forge.target = here.parent / "Assets/Content/Resources/Paper/Parcel.bytes"


def cable(points, width, colour, facets=6, closed=False):
    """Sweep a strand through every knot. Use parallel frames even on the hanging handles."""
    first = Vector((0, 0, 1))
    vertices, faces = [], []
    path = list(map(Vector, points))
    count = len(path)
    for i, point in enumerate(path):
        start = i - 1
        end = (i + 1) % count
        if not closed:
            start = max(start, 0)
            end = min(i + 1, count - 1)
        tangent = (path[end] - path[start]).normalized()
        normal = tangent.cross(first)
        if normal.length_squared < .000001:
            normal = tangent.cross(Vector((1, 0, 0)))
        normal.normalize()
        first = normal.cross(tangent).normalized()
        radius = width(i / (count - 1)) if callable(width) else width
        for j in range(facets):
            a = math.tau * j / facets
            vertices.append(point + (first * math.sin(a) + normal * math.cos(a)) * radius)
        if i or closed:
            base = (i - 1) % count
            for j in range(facets):
                k = (j + 1) % facets
                faces.append((base * facets + j, base * facets + k, i * facets + k, i * facets + j))
    if not closed:
        faces.extend([tuple(reversed(range(facets))), tuple(range(len(vertices) - facets, len(vertices)))])
    mesh = forge.surface(vertices, faces, colour)
    mesh["smooth_skin"] = True


def lining():
    """Crushed cotton under the provisions with a striped, turned-over hem."""
    pieces = 80

    def fold(a, t):
        k = math.cos(8*a + 3*t) + .64*math.cos(13*a - t) + .48*math.sin(5*a + 2*t)
        p = .0047*math.sin(3*a + .4) + .0036*math.cos(7*a + .7)
        w = .123 + .042*t + .011*math.sin(math.pi*t)
        d = .056 + .024*t + .005*math.sin(math.pi*t)
        return w + .0037*k, d + .0022*k, -.081 + t*(.145 + .68*p + .004*math.sin(a))

    def band(a, t, seam=0):
        w, d, z = fold(a, t)
        return (w + seam)*math.cos(a), (d + seam)*math.sin(a), z

    def crown(a, r):
        w, d, z = fold(a, 1)
        x, y = math.cos(a), math.sin(a)
        wrinkle = .006*math.cos(15*y*r + .8*x) + .006*math.sin(14*x*r - y)
        level = .06 + .009*r*y + .83*wrinkle
        return r*w*x, r*d*y, z*r**5 + level*(1-r**5)

    rings = []
    angles = [i*math.tau/pieces for i in range(pieces)]
    for t in (0, .13, .32, .55, .81, .94, 1):
        rings.append([band(a, t) for a in angles])
    for r in (.94, .8, .59, .43, .29, .12, .046):
        rings.append([crown(a, r) for a in angles])
    faces = [tuple(reversed(range(pieces)))]
    for row in range(len(rings)-1):
        lo = row*pieces
        for i in range(pieces):
            j = (i+1) % pieces
            faces.append((lo+i, lo+j, lo+j+pieces, lo+i+pieces))
    lo = (len(rings)-1)*pieces
    faces.append(tuple(range(lo, lo+pieces)))
    forge.surface([v for row in rings for v in row], faces, "sateen")["smooth_skin"] = True
    for t, w, ink in ((1, .0032, "hem"), (.902, .0017, "selvedge"), (.852, .0009, "selvedge")):
        cable([band(a, t, .001) for a in angles], w, ink, 5, True)


def bake(seed=42, density=22, rows=8):
    if not (16 <= density <= 30 and 6 <= rows <= 11):
        raise ValueError("Density must be 16 to 30. Use six to eleven rows.")
    rnd = random.Random(seed)
    tau = math.tau

    def point(a, t, offset=0):
        weight = math.sin(math.pi * t)
        width = .136 + .047 * t + .025 * weight + offset
        depth = .067 + .031 * t + .014 * weight + offset
        wear = math.sin(a * 13 + t * 1.4) * .0014
        x = (width + wear) * math.cos(a) + .0021 * math.sin(a * 4 + t * 8)
        y = (depth + wear) * math.sin(a)
        z = -.083 + .161 * t + (.016 * abs(math.cos(a)) - .008) * (t * t)
        z += .0031 * math.cos(5 * a + t) + .002 * math.sin(2 * a + .2)
        return x, y, z

    def rim(t, colour, thickness, offset=0):
        cable([point(tau * j / 88, t, offset) for j in range(88)], thickness, colour, 7, True)

    forge.part("StringBag")
    loops = [(-.107, .044, .02), (-.102, .105, .055), (-.094, .132, .066),
             (-.078, .14, .071), (-.083, .135, .065), (-.097, .103, .052)]
    faces, verts = [], []
    for z, x, y in loops:
        for i in range(60):
            a = tau * i / 60
            crease = 1 + .014 * math.cos(6 * a)
            verts.append((x * crease * math.cos(a), y * crease * math.sin(a), z + .002 * math.sin(a * 8)))
    for i in range(len(loops) - 1):
        for j in range(60):
            lo = i * 60
            k = (j + 1) % 60
            faces.append((lo + j, lo + k, lo + k + 60, lo + j + 60))
    faces.extend([tuple(reversed(range(60))), tuple(range(len(verts) - 60, len(verts)))])
    forge.surface(verts, faces, "cover")["smooth_skin"] = True

    for start in range(density):
        base = start * tau / density
        for side in (-1, 1):
            path = []
            for j in range(rows * 2 + 1):
                a = base + side * tau * j / (4 * density)
                t = j / (rows * 2)
                offset = side * .00115 * math.cos(math.pi * .5 * j)
                path.append(point(a, t, offset))
            colour = rnd.choice(["linen", "linen", "thread", "worn"])
            cable(path, .00203, colour, 5)
        for j in range(1, rows):
            a = base + tau * (j % 2) / (2 * density)
            x, y, z = point(a, j / rows)
            r = .003 + rnd.uniform(0, .0007)
            verts = [(x + r, y, z), (x, y + r, z), (x - r, y, z), (x, y - r, z),
                     (x, y, z - r * 1.32), (x, y, z + r * 1.32)]
            faces = [(4 + s, j, (j + 1) % 4) for s in (0, 1) for j in range(4)]
            forge.surface(verts, faces, "knot")["smooth_skin"] = True
    rim(.014, "knot", .0048)
    rim(.048, "stripe", .0028, .001)
    rim(.953, "belt", .0038)
    rim(.986, "linen", .0049)
    rim(1.02, "scarlet", .0028)
    rim(1.045, "worn", .0031)
    for i in range(density * 2):
        a = i * tau / (density * 2)
        cable([point(a + j * .004, .938 + .12 * j / 4, .005 * math.sin(math.pi * j / 4)) for j in range(5)],
              .00127, "thread", 5)

    lining()
    forge.part("BagLoops")
    for side in (-1, 1):
        def loop(t, s=side):
            a = math.pi * t
            end = point(.89, 1)
            x = end[0] * math.cos(a) * (1 + .279 * math.sin(a))
            y = s * (.079 + .039 * math.sin(a)**.46 + .0035 * math.sin(4 * a))
            return x, y, end[2] - .144 * math.sin(a) + .008 * math.sin(3 * a) - .076
        cable([loop(i / 48) for i in range(49)], .0063, "stripe", 8)
        for direction in (-1, 1):
            line = []
            for i in range(65):
                t = i / 64
                x, y, z = loop(t)
                angle = t * tau * 9 * direction
                line.append((x + .0047 * math.cos(angle), y + side * (.004 + .002 * math.cos(angle)),
                             z + .0047 * math.sin(angle)))
            cable(line, .0013, "worn", 5)
        for edge in (0, 1):
            x, y, z = loop(edge)
            cable([(x, y * .93, z - .008), (x, y * .963, z + .007), (x, y, z + .011),
                   (x, y * 1.089, z + .006), (x, y * 1.129, z - .016)], .0065, "old", 7)
            for i in range(3):
                cable([(x-.0065, y * 1.109, z-.004*i), (x, y * 1.161, z-.004*i),
                       (x+.0065, y * 1.109, z-.004*i)], .00174, "thread", 5)
    return sum(len(ob.data.polygons) for objects in forge.groups.values() for ob, _ in objects)


if __name__ == "__main__":
    if "--check" in sys.argv:
        for test in [(0, 16, 6), (9999, 30, 11)]:
            count = bake(*test)
            print("Basket test", test, count, "faces")
            assert 5000 < count < 27000
            bpy.ops.wm.read_factory_settings(use_empty=True)
            forge.groups.clear()
    bake()
    forge.export()
