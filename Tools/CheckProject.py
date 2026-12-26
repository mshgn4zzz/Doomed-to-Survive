"""Verify the runtime assembly boundaries, scene registrations, Unity GUIDs and sprite manifest."""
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
        left, bottom, width, height, pivot = map(int, values)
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


def main():
    check_modules()
    check_guids()
    check_atlas()


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError) as error:
        sys.exit(str(error))
