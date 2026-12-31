"""Verify assembly boundaries, Unity GUIDs, Sculta mesh coverage, material maps and sprite cuts."""
from pathlib import Path
import json
import re
import struct
import sys


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
GAME = ASSETS / "Game"
PURE = {
    "Survival": set(),
    "Behaviour": set(),
    "Combat": {"Survival"},
    "Application": {"Survival", "Behaviour", "Combat"},
}
LAYERS = {
    **PURE,
    "Audio": set(),
    "World": set(PURE) | {"Audio"},
    "Presentation": set(PURE) | {"World", "Audio"},
    "Entry": set(PURE) | {"Audio", "World", "Presentation"},
}


def check_modules():
    for name, allowed in LAYERS.items():
        path = GAME / name / f"Landing.{name}.asmdef"
        module = json.loads(path.read_text())
        if module["name"] != f"Landing.{name}":
            raise ValueError(f"{path} has a different assembly name")
        local = {s[8:] for s in module["references"] if s.startswith("Landing.")}
        if local - allowed:
            raise ValueError(f"Forbidden dependency from {name} to {local - allowed}")
        if name in PURE:
            if not module.get("noEngineReferences") or not module.get("overrideReferences"):
                raise ValueError(f"{name} must not reference the game engine")
            if len(local) != len(module["references"]) or module.get("precompiledReferences"):
                raise ValueError(f"{name} must have only pure project dependencies")
        if not any(path.parent.rglob("*.cs")):
            raise ValueError(f"No sources in {name}")
    print(f"{len(LAYERS)} runtime assemblies, {len(PURE)} independent of Unity")


def check_guids():
    guids = {}
    for asset in ASSETS.rglob("*"):
        if asset.name.startswith(".") or asset.name.startswith("InitTestScene"):
            continue
        if asset.suffix != ".meta":
            if not Path(str(asset) + ".meta").exists():
                raise ValueError(f"Missing meta for {asset.relative_to(ROOT)}")
            continue
        if not asset.with_suffix("").exists():
            raise ValueError(f"Orphan meta {asset.relative_to(ROOT)}")
        found = re.search(r"^guid: ([a-f0-9]{32})$", asset.read_text(), re.M)
        if not found or found[1] in guids:
            raise ValueError(f"Invalid or duplicate GUID in {asset.relative_to(ROOT)}")
        guids[found[1]] = asset.with_suffix("").relative_to(ROOT).as_posix()
    settings = (ROOT / "ProjectSettings" / "EditorBuildSettings.asset").read_text()
    enabled = re.findall(r"- enabled: 1\s+path: (.+)\n\s+guid: ([a-f0-9]{32})", settings)
    order = ["Assets/Scenes/Prologue.unity", "Assets/Scenes/Playground.unity"]
    if [p for p, _ in enabled][:2] != order:
        raise ValueError("Prologue and Playground must be the first two enabled scenes")
    for path, guid in enabled:
        if guids.get(guid) != path:
            raise ValueError(f"Bad scene GUID for {path}")
    print(f"{len(guids)} distinct GUIDs, {len(enabled)} enabled scenes")
    return guids


def check_scenery(guids):
    source = ROOT / "ModelSource/Sculta"
    folders = {source: ASSETS / "Structures", source / "Runtime": ASSETS / "Content/Resources/Structures"}
    models = set()
    for inputs, outputs in folders.items():
        required = {p.stem for p in inputs.glob("*.sculta")}
        available = {p.stem for p in outputs.glob("*.asset")}
        if not required or available != required:
            problem = ", ".join(sorted(required ^ available))
            raise ValueError(f"Unmatched Sculta meshes in {outputs.name}: {problem}")
        if models & required:
            raise ValueError(f"Ambiguous module name: {models & required}")
        models |= required
        for mesh in outputs.glob("*.asset"):
            with mesh.open() as file:
                header = file.read(480)
            if "--- !u!43 &4300000" not in header or f"m_Name: {mesh.stem}\n" not in header:
                raise ValueError(f"Wrong native mesh header in {mesh.name}")

    authored = {m.relative_to(ROOT).as_posix() for m in folders[source].glob("*.asset")}
    scenes = ASSETS / "Scenes"
    used = set()
    for name in ("Prologue", "Playground"):
        scene = (scenes / f"{name}.unity").read_text()
        filters = re.findall(r"^MeshFilter:$", scene, re.M)
        references = re.findall(r"^  m_Mesh: \{fileID: 4300000, guid: (\w+), type: 2\}$", scene, re.M)
        if not filters or len(filters) != len(references) or len(filters) != scene.count("\nMeshRenderer:\n"):
            raise ValueError(f"Unbound mesh or built-in primitive in {name}")
        if "\nSpriteRenderer:\n" in scene:
            raise ValueError(f"Unexpected sprite in static scenery of {name}")
        for guid in references:
            if guids.get(guid) not in authored:
                raise ValueError(f"Unexpected scene mesh in {name}: {guid}")
            used.add(guids[guid])
        print(f"{name}: {len(references)} model placements using {len(set(references))} Sculta meshes")
    if used != authored:
        raise ValueError(f"Unused scene meshes: {authored - used}")

    maps = {}
    for guid, path in guids.items():
        if path.startswith("Assets/Scenery/") and path.endswith(".jpg"):
            match = re.fullmatch(r"(.+)_(diff|arm|nor_gl)_1k", Path(path).stem)
            if not match:
                raise ValueError(f"Invalid surface map name: {path}")
            maps.setdefault(match[1], {})[match[2]] = guid
    if not maps or any(set(channels) != {"diff", "arm", "nor_gl"} for channels in maps.values()):
        raise ValueError("Incomplete surface maps")
    materials = [ASSETS / "Materials" / f"{name}.mat" for name in ("Staircase", "Concrete")]
    materials.extend(folders[source / "Runtime"] / f"{name}.mat" for name in ("Selected", "Fixtures"))
    for material in materials:
        contents = material.read_text()
        for surface, channels in maps.items():
            if not all(guid in contents for guid in channels.values()):
                raise ValueError(f"{material.stem} is missing {surface} maps")
    print(f"{len(models)} matched Sculta modules, {len(maps)} complete surface map sets")


def check_atlas():
    directory = ASSETS / "Content/Resources/Frames"
    sizes = {}
    sprites = set()
    for path in directory.glob("*.png"):
        with path.open("rb") as file:
            header = file.read(24)
        if not header.startswith(b"\x89PNG\r\n\x1a\n"):
            raise ValueError(f"Invalid PNG in {path}")
        sizes[path.stem] = struct.unpack(">II", header[16:24])
    inputs = set()
    for line in (directory / "Atlas.txt").read_text().splitlines():
        sheet, key, *values = line.split()
        if len(values) not in (5, 6, 7):
            raise ValueError(f"Unknown frame format {line}")
        left, bottom, width, height, pivot = map(int, values[:5])
        if len(values) > 5 and not 0 <= int(values[5]) < width:
            raise ValueError(f"Frame pivot outside the image {line}")
        if len(values) > 6:
            if not 0 < int(values[6]) < height:
                raise ValueError(f"Weak point outside the image {line}")
            importer = (directory / f"{sheet}.png.meta").read_text()
            if "isReadable: 1" not in importer:
                raise ValueError(f"Unreadable hit mask for {key}")
        if key in sprites or sheet not in sizes or pivot not in (0, 1):
            raise ValueError(f"Invalid frame registration {line}")
        x, y = sizes[sheet]
        if min(width, height) <= 0 or min(left, bottom) < 0 or left + width > x or bottom + height > y:
            raise ValueError(f"Frame out of bounds {line}")
        inputs.add(sheet)
        sprites.add(key)
    if inputs != set(sizes):
        raise ValueError(f"Unregistered sheets {set(sizes) - inputs}")
    print(f"{len(sprites)} sprite definitions checked on {len(sizes)} sheets")


def check_mila_layers():
    root = ASSETS / "Content/Resources"
    atlas = character_drawings(root)
    sizes = {}
    pivots = {}
    for entry in (root / "Frames/Atlas.txt").read_text().splitlines():
        _, label, _, _, width, height, _, *offset = entry.split()
        sizes[label] = int(width), int(height)
        pivots[label] = int(offset[0]) if offset else int(width) / 2
    profile = root / "Paper"
    for name, grid, image_size in (
        ("MilaEquipment", "384 384", (1536, 1536)),
        ("MilaGestures", "256 256", (1536, 1536)),
        ("MilaLining", "480 416", (1920, 1664)),
        ("MilaKnee", "576 512", (1728, 1536)),
    ):
        gear = profile / f"{name}.png"
        with gear.open("rb") as file:
            header = file.read(26)
        master = ROOT / f"Tools/{name}.svg"
        meta = gear.with_suffix(".png.meta").read_text()
        if (len(header) != 26 or header[:8] != bytes.fromhex("89504e470d0a1a0a") or header[25] != 6 or
                struct.unpack(">II", header[16:24]) != image_size or
                f'viewBox="0 0 {grid}"' not in master.read_text() or
                "alphaIsTransparency: 1" not in meta or "enableMipMap: 1" not in meta):
            raise ValueError(f"{gear}: check RGBA atlas, source drawing, mipmaps and transparency")
    sections = {}
    for block in (profile / "MilaPieces.txt").read_text().split("@ "):
        if not block.strip():
            continue
        labels, *lines = block.strip().splitlines()
        layers = {"Torso"}
        edges = 0
        for line in lines:
            if not line.strip():
                continue
            slot, *points = line.split()
            if "Jersey" in layers or slot in layers or len(points) < 8 or len(points) % 2:
                raise ValueError(f"{labels}: check the outline and joint for {slot}")
            layers.add(slot)
            edges += len(points) // 2 - 1
            xs = list(map(int, points[::2]))
            ys = list(map(int, points[1::2]))
            for label in labels.split():
                width = atlas[label] * 500
                if xs[0] > width or max(xs) > width + 5 or min(xs + ys) < 0 or max(ys) > 500:
                    raise ValueError(f"{label}: {slot} outside the source sprite")
        if "Head" not in layers or len(layers) > 14 or edges > 512:
            raise ValueError(f"{labels}: invalid Mila layers or contour budget")
        for label in labels.split():
            if label in sections:
                raise ValueError(f"{label}: duplicate sprite pattern")
            sections[label] = layers

    if sections.keys() != atlas.keys():
        raise ValueError(f"Check Mila sprite coverage for {sorted(sections.keys() ^ atlas.keys())}")

    crowns = {}
    for line in (profile / "MilaHems.txt").read_text().splitlines():
        label, *values = line.split()
        x, y, scale, crown, *outline = map(int, values)
        horizontal, vertical = outline[::2], outline[1::2]
        w, h = sizes[label]
        if (label in crowns or label not in sections or len(outline) < 4 or len(outline) % 2 or
                not 0 < x < w or not 0 < y < h or not 0 < crown < w or scale <= 0 or
                horizontal != sorted(set(horizontal)) or min(outline) < 0 or
                max(horizontal) > w + 1 or max(vertical) > h):
            raise ValueError(f"{label}: invalid belt, head or garment contour")
        crowns[label] = (crown - pivots[label]) * scale / h

    for stems, limit in (
            (("Front", "Near", "Walk", "Far", "Away", "RunNear", "Sprint", "RunFar"), 21),
            (("RunFront", "RunBack"), 32),
            (("ProwlNear", "ProwlFront", "ProwlBack", "ProwlFar", "Sneak"), 62)):
        for stem in stems:
            drift = [crowns[f"{stem}{phase}"] for phase in range(1, 5)]
            if max(drift) - min(drift) > limit:
                raise ValueError(f"{stem}: check horizontal pivots across the stride, head positions {drift}")

    legs = (profile / "MilaSteps.txt").read_text().splitlines()
    if len(legs) != 5:
        raise ValueError("Mila needs the front, two diagonals, side and back foot profiles")
    for line in legs:
        shoe, pivot, left, right, lining, *centres, x0, y0, x1, y1 = line.split()
        if (shoe not in crowns or lining not in sections or len(centres) != 4 or
                not 0 <= int(left) < int(pivot) < int(right) <= sizes[shoe][0] or
                not 0 <= int(x0) < int(x1) <= atlas[lining] * 500 or not 0 <= int(y1) < int(y0) <= 500 or
                any(not 0 < int(c) < atlas[lining] * 500 for c in centres)):
            raise ValueError(f"{shoe}: check shoe crop and leg samples")
    for name in (stem + view for stem in ("Reload", "ReloadRifle") for view in ("", "Front", "Side", "Far")):
        if not {"Item", "Magazine", "Support", "Grip"} <= sections[name]:
            raise ValueError(f"{name}: reload needs distinct weapon, magazine and wrists")
    cuts = sum(map(len, sections.values()))
    print(f"{cuts} sprite parts across {len(sections)} drawings, {len(crowns)} walking contours")


def check_turn_guides():
    root = ASSETS / "Content/Resources"
    atlas = {}
    for entry in (root / "Frames/Atlas.txt").read_text().splitlines():
        _, name, _, _, width, height, *_ = entry.split()
        atlas[name] = int(width) / int(height)
    data = (root / "Paper/TurnGuides.bytes").read_bytes()
    signature, w, h, across, count = struct.unpack_from("<4s4H", data)
    if signature != b"ARC1" or (w, h) != (49, 97) or min(across, count) < 1:
        raise ValueError("Invalid turning guide layout")
    offset = 12
    names = []
    for _ in range(count):
        size = data[offset]
        key = data[offset + 1:offset + 1 + size].decode("ascii")
        if not key or key not in atlas or key in names:
            raise ValueError(f"Unknown or duplicate turn guide {key}")
        names.append(key)
        offset += size + 1
    slots = (count + across - 1) // across * across
    if offset + 4 * w * h * slots != len(data):
        raise ValueError("Truncated or oversized turning data")
    stride = across * w * 4
    for i, name in enumerate(names):
        start = offset + i // across * h * stride + i % across * w * 4
        stretch = .79
        if name in {"Side", "Turn120"}:
            stretch = .89
        cell = atlas[name] * 1000 / (w - 1), 1000 / (h - 1)
        previous = {}
        max_x = atlas[name] * 1000 / (w - 1) * stretch + 1
        for y in range(h):
            row = data[start + y*stride:start + y*stride + w*4]
            for channel in (0, 2):
                dx, dy = row[channel::4], row[channel+1::4]
                if max(abs(a - b) for a, b in zip(dx, dx[1:])) > max_x:
                    raise ValueError(f"{name}: stretch or fold at row {y}")
                if y == 0 and (len(set(dy)) != 1 or dy[0] != 128):
                    raise ValueError(f"{name}: floating or tilted ground plane")
                if max(abs(a - b) for a, b in zip(dy,dy[1:])) > cell[0] + 1:
                    raise ValueError(f"{name}: excess shear across the silhouette")
                if y > 0:
                    old_x, old_y = previous[channel]
                    if any(abs(a - b) > 12 for a, b in zip(dy,old_y)):
                        raise ValueError(f"{name}: discontinuous vertical movement")
                    # At full excursion even the narrowest of the two opposite
                    # corners must retain a positive area after the bend.
                    for x in range(w - 1):
                        for side, ix, iy in ((x, old_x, old_y), (x+1, dx, dy)):
                            ux = 1 + .585 * (ix[x+1] - ix[x]) / cell[0]
                            uy = .2925 * (iy[x+1] - iy[x]) / cell[0]
                            vx = .585 * (dx[side] - old_x[side]) / cell[1]
                            vy = 1 + .2925 * (dy[side] - old_y[side]) / cell[1]
                            if ux * vy - uy * vx < .235:
                                raise ValueError(f"{name}: folded cell ({x},{y})")
                previous[channel] = dx,dy
    print(f"{count} turn guides, {count * w * h} control points checked")


def character_drawings(root):
    atlas = {}
    for entry in (root / "Frames/Atlas.txt").read_text().splitlines():
        page, name, _, _, width, height, *_ = entry.split()
        if page in {"Mila", "MilaTurn", "MilaLow", "MilaStride", "MilaPass", "MilaGuard", "AimAngles", "AimLine", "ReloadAngles", "ReloadLine", "BraceAngles", "BraceLine", "Talk", "Armed",
                    "Step", "Stride", "DashInk", "Cover", "Partner", "Reflex", "Rations", "Remedies", "FirstAid",
                    "Passage", "Balustrade", "SprintForward", "RunArc", "SprintBack", "RushAxis",
                    "RushReturn", "RushSwing", "CrossRun", "ProwlCross", "ProwlNear", "ProwlFar", "ProwlReturn", "ProwlAxis", "FootPlant"}:
            atlas[name] = int(width)/int(height)
    return atlas


def threat_drawings(root):
    atlas = {}
    for entry in (root / "Frames/Atlas.txt").read_text().splitlines():
        page, name, _, _, width, height, *_ = entry.split()
        if page in {"Hook", "Heave", "Howl", "Lumber", "Sway", "Broken", "ThroatFall", "Charge"}:
            atlas[name] = int(width)/int(height)
    return atlas


def check_body_forms(file="MilaForms", catalog=character_drawings):
    root = ASSETS / "Content/Resources"
    atlas = catalog(root)
    data = (root / f"Paper/{file}.bytes").read_bytes()
    signature, w, h, across, count = struct.unpack_from("<4s4H", data)
    if signature != b"FRM1" or (w, h) != (81, 185) or across < 1 or count < 1:
        raise ValueError("Invalid surface control grid")
    offset, keys = 12, []
    for _ in range(count):
        size = data[offset]
        key = data[offset+1:offset+1+size].decode("ascii")
        if key in keys or key not in atlas:
            raise ValueError(f"{key}: unknown or repeated relief")
        keys.append(key)
        offset += size + 1
    if set(keys) != set(atlas) or offset + w*h*2*(count + (-count)%across) != len(data):
        raise ValueError("Missing or incomplete relief controls")
    line = struct.Struct(f"<{w}H")
    for index,key in enumerate(keys):
        start = offset + 2*w*(index//across*h*across+index%across)
        max_slope = 1.4 * 5 * 65535 * atlas[key] / (w-1) + 2
        peak = 0
        previous = None
        for row in range(h):
            strip = line.unpack_from(data, start + row * 2 * w * across)
            peak = max(peak,max(strip))
            if max(abs(a-b) for a,b in zip(strip,strip[1:])) > max_slope:
                raise ValueError(f"{key}: surface discontinuity at row {row}")
            if previous and max(abs(a-b) for a,b in zip(previous,strip)) > 2700:
                raise ValueError(f"{key}: vertical discontinuity at row {row}")
            previous = strip
        if peak < 16000 or peak > 57345:
            raise ValueError(f"{key}: body surface out of bounds")
    print(f"{file}: {count} pose surfaces, {count*w*h} height samples checked")


def check_shadow_volumes(is_threat=False):
    root = ASSETS / "Content/Resources"
    atlas = set(threat_drawings(root) if is_threat else character_drawings(root))
    bank = "ThreatShadows" if is_threat else "MilaShadows"
    data = memoryview((root / f"Paper/{bank}.bytes").read_bytes())
    signature, count = struct.unpack_from("<4sH", data)
    if signature != b"UMB1" or count < 8:
        raise ValueError(f"Invalid silhouette bank {bank}")
    offset = 6
    names = set()
    for _ in range(count):
        size = data[offset]
        key = bytes(data[offset+1:offset+1+size]).decode("ascii")
        if key in names or key not in atlas:
            raise ValueError(f"{key}: unknown or repeated shadow")
        names.add(key)
        offset += size + 1
        vertices, tris = struct.unpack_from("<HI", data, offset)
        offset += 6
        stop = offset + 6 * vertices
        end = stop + 6 * tris
        if not (4 < vertices < 65535 and 4 < tris < 30000 and end <= len(data)):
            raise ValueError(f"{key}: shadow geometry is corrupt")
        points = list(struct.iter_unpack("<3h", data[offset:stop]))
        x, y, z = zip(*points)
        if (min(y), max(y)) != (0, 16000) or min(max(x)-min(x), max(z)-min(z)) < 1000:
            raise ValueError(f"{key}: tilted ground, flattened silhouette or wrong shadow scale")
        for a,b,c in struct.iter_unpack("<3H", data[stop:end]):
            if max(a,b,c) >= vertices or a == b or a == c or b == c:
                raise ValueError(f"{key}: bad shadow triangle")
        offset = end
    if offset != len(data):
        raise ValueError("Surplus silhouette data")
    if is_threat:
        if names != atlas:
            raise ValueError(f"Unmatched shadows {names ^ atlas}")
        print(f"{count} separate volumes checked for {len(atlas)} drawings of enemies")
        return
    groups = {"Idle", "LowFront", "Ready", "WatchRifle", "Front1", "Front2", "Front3", "Front4"}
    # A full row shares one shadow as the viewer changes bearing.
    turns = (root / "Paper/TurnGuides.bytes").read_bytes()
    rows = struct.unpack_from("<H", turns, 10)[0]
    offset = 12
    for _ in range(rows):
        n = turns[offset]
        atlas.remove(turns[offset+1:offset+n+1].decode("ascii"))
        offset += n+1
    groups.update(prefix + str(n) for prefix in ("RunFront", "ProwlFront") for n in range(1, 5))
    groups.update(("LandFront1", "LandFront2", "AimFront", "AimRifleFront", "ReloadFront", "ReloadRifleFront", "BraceFront", "BraceRifleFront"))
    expected = atlas | groups
    if names != expected:
        raise ValueError(f"Unmatched shadows {names ^ expected}")
    print(f"{count} volumes checked for {rows + len(atlas)} drawings of Mila")


def check_hand_models():
    old_arms = {"MilaUpper", "MilaForearm", "MilaTrigger", "MilaBrace", "MilaSupport", "MilaMagazine",
                "MilaOpen", "MilaClasp", "MilaPinch", "MilaSoft", "MilaTense", "MilaPoint"}
    parts = set()
    totals = 0
    for name in ("Props", "Handling", "Opening", "Partner", "Parcel"):
        source = ASSETS / "Content/Resources/Paper" / (name + ".bytes")
        data = memoryview(source.read_bytes())
        if data[:4] != b"L9PM":
            raise ValueError(f"{name}: unknown model bank signature")
        count = struct.unpack_from("<I", data, 4)[0]
        offset = 8
        for _ in range(count):
            if offset >= len(data):
                raise ValueError(f"{name}: truncated mesh bank")
            n = data[offset]
            key = bytes(data[offset+1:offset+n+1]).decode("ascii")
            offset += n + 1
            if key in parts or not key or offset + 8 > len(data):
                raise ValueError(f"Unknown, duplicate or incomplete prop {key}")
            if key in old_arms:
                raise ValueError(f"{key}: Mila uses illustrated poses, remove 3D body parts from {name}")
            parts.add(key)
            vertices, indices = struct.unpack_from("<II", data, offset)
            offset += 8
            end = offset + 28 * vertices
            stop = end + 2 * indices
            if vertices < 3 or vertices >= 65535 or indices < 3 or indices % 3 or stop > len(data):
                raise ValueError(f"{key}: corrupt geometry")
            for x, y, z, nx, ny, nz in struct.iter_unpack("<6f4x", data[offset:end]):
                length = nx * nx + ny * ny + nz * nz
                if not (.99 < length < 1.01 and -4 < x < 4 and -4 < y < 4 and -4 < z < 4):
                    raise ValueError(f"{key}: non-unit normal, invalid position or incorrect export scale")
            if max(data[end:stop].cast("H")) >= vertices:
                raise ValueError(f"{key}: index outside mesh")
            offset = stop
            totals += indices // 3
        if offset != len(data):
            raise ValueError(f"{name}: trailing mesh data")
    required = {"StringBag", "BagLoops", "WaterBottle", "BottleCap", "MedicineLid", "MedicineBox", "BandageRoll",
                "DiningSpoon", "SleepingRoll", "Cradle", "ThreadGrip", "Pinch", "OpenPalm", "Touch",
                "Pistol", "Carbine", "Pump", "Knife", "Hatchet", "Pipe", "Sleeve",
                "Pistol.Mag", "Pistol.Slide", "Carbine.Mag", "Carbine.Bolt", "Pump.Guard", "Pump.Shell",
                "LooseBandage", "DressingRoll", "DressingClasp", "Fastener", "PocketTorch", "Switch", "Indicator", "Rattle",
                "StewTin", "PullTop", "MilkTin", "MilkTop", "BrothCup", "SweetCup", "Blister", "RollStraps",
                "Fist", "TriggerPalm", "MagazineGrip", "FeedShell", "Support", "PaperPalm", "PaperThumb",
                "PistolBox", "RifleBox", "PumpBox", "SlingHook", "SlingStrip", "SidePocket",
                "MessMug", "WaterFill", "SoupFill", "MilkFill", "DrinkingFilter", "PourStream", "PipeWater",
                "HomeGrip", "HomeSleeve", "HomePack", "HomeLid", "Ember", "SmokeGrip", "HaltPalm"}
    if (ASSETS / "Content/Resources/Paper/Armholes.bytes").exists():
        raise ValueError("A shoulder mask would remove the original arms from the drawings")
    if required - parts:
        raise ValueError(f"Missing hand models: {sorted(required - parts)}")
    print(f"{len(parts)} hand and equipment meshes with {totals} triangles")


def main():
    check_modules()
    guids = check_guids()
    check_scenery(guids)
    check_atlas()
    check_mila_layers()
    check_turn_guides()
    check_body_forms()
    check_body_forms("ThreatForms", threat_drawings)
    check_shadow_volumes()
    check_shadow_volumes(True)
    check_hand_models()


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError) as error:
        sys.exit(str(error))
