"""Compile the authored Sculta modules to Unity Mesh assets. Unit scale: one metre."""
import argparse
import json
import os
import shutil
from pathlib import Path
import struct
import subprocess
from string import Template
from tempfile import TemporaryDirectory
import uuid

import numpy as np


HERE = Path(__file__).resolve().parent
PROJECT = HERE.parent
SOURCE = HERE / "Sculta"
MATERIALS = json.loads((HERE / "Surfaces.json").read_text())
MESH = Template((HERE / "Mesh.template").read_text())
VERTEX = np.dtype([("position", "<3f"), ("normal", "<3f"), ("colour", "4u1"), ("finish", "<2f")])
TYPES = {5121: "u1", 5123: "<u2", 5125: "<u4", 5126: "<f4"}
CHANNELS = {"SCALAR": 1, "VEC3": 3}


def create_meta(path, kind):
    meta = path.with_name(path.name + ".meta")
    if meta.exists():
        return
    key = path.relative_to(PROJECT).as_posix()
    identity = uuid.uuid5(uuid.NAMESPACE_URL, "landing:nine:" + key).hex
    meta.write_text(f"fileFormatVersion: 2\nguid: {identity}\n{kind}\n")


def write_file(path, data):
    if path.exists() and path.read_text() == data:
        return
    path.write_text(data)


def matrix(node):
    if "matrix" in node:
        return np.array(node["matrix"]).reshape(4, 4).T
    x, y, z, w = node.get("rotation", [0, 0, 0, 1])
    transform = np.array([
        [1 - 2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w), 0],
        [2*(x*y+z*w), 1 - 2*(x*x+z*z), 2*(y*z-x*w), 0],
        [2*(x*z-y*w), 2*(y*z+x*w), 1 - 2*(x*x+y*y), 0],
        [0, 0, 0, 1.0]
    ])
    transform[:3, :3] *= np.array(node.get("scale", [1, 1, 1]))
    transform[:3, 3] = node.get("translation", [0, 0, 0])
    return transform


def read_glb(path):
    data = path.read_bytes()
    signature, version, length, size, kind = struct.unpack_from("<4sIII4s", data)
    if signature != b"glTF" or version != 2 or length != len(data) or kind != b"JSON":
        raise ValueError(f"Expected a binary glTF 2 scene: {path}")
    tree = json.loads(data[20:20+size])
    start = 28 + size
    objects = []
    triangles = []
    count = 0

    def attribute(index):
        info = tree["accessors"][index]
        view = tree["bufferViews"][info["bufferView"]]
        offset = start + view.get("byteOffset", 0) + info.get("byteOffset", 0)
        dtype = np.dtype(TYPES[info["componentType"]])
        width = CHANNELS[info["type"]]
        return np.ndarray((info["count"], width), dtype, data, offset,
                          (view.get("byteStride", dtype.itemsize * width), dtype.itemsize))

    def visit(index, parent):
        nonlocal count
        node = tree["nodes"][index]
        transform = parent @ matrix(node)
        for child in node.get("children", []):
            visit(child, transform)
        if "mesh" not in node:
            return
        mesh = tree["meshes"][node["mesh"]]
        linear = transform[:3, :3]
        normal_transform = np.linalg.inv(linear)
        flip = np.linalg.det(linear) < 0
        for primitive in mesh["primitives"]:
            attributes = primitive["attributes"]
            pos = attribute(attributes["POSITION"])
            normal = attribute(attributes["NORMAL"]) @ normal_transform
            vertices = np.empty(len(pos), dtype=VERTEX)
            vertices["position"] = pos @ linear.T + transform[:3, 3]
            vertices["normal"] = normal / np.maximum(np.linalg.norm(normal, axis=1, keepdims=True), 1e-8)
            material = tree["materials"][primitive["material"]]["name"]
            shade, surface, ageing = MATERIALS[material]
            vertices["colour"] = [*bytes.fromhex(shade), 255]
            vertices["finish"] = [surface, ageing]
            indices = attribute(primitive["indices"]).reshape(-1, 3).astype("<u4")
            if flip:
                indices = indices[:, [0, 2, 1]]
            triangles.append(indices + count)
            objects.append(vertices)
            count += len(vertices)

    for index in tree["scenes"][tree.get("scene", 0)]["nodes"]:
        visit(index, np.diag([1, 1, -1, 1]))
    vertices = np.concatenate(objects)
    indices = np.concatenate(triangles)
    if not np.isfinite(vertices["position"]).all() or indices.max() >= len(vertices):
        raise ValueError(f"Invalid positions or indices in {path.name}")
    return vertices, indices


def vector(values):
    return "{" + ", ".join(f"{key}: {value:.8g}" for key, value in zip("xyz", values)) + "}"


def bake(destination, vertices, triangles):
    low = np.min(vertices["position"], axis=0)
    high = np.max(vertices["position"], axis=0)
    wide = len(vertices) > 65534
    indices = triangles if wide else triangles.astype("<u2")
    data = MESH.substitute(
        m_Name=destination.stem, indexCount=indices.size, vertexCount=len(vertices),
        m_VertexCount=len(vertices), m_IndexFormat=int(wide),
        m_Center=vector((low+high)*.5), m_Extent=vector((high-low)*.5),
        m_DataSize=vertices.nbytes, _typelessdata=vertices.tobytes().hex(), m_IndexBuffer=indices.tobytes().hex())
    write_file(destination, data)
    if destination.is_relative_to(PROJECT):
        create_meta(destination, "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 4300000")


def compile_module(engine, path, temporary, check, glb_dir):
    dynamic = path.parent.name == "Runtime"
    assets = PROJECT / "Assets"
    if dynamic:
        assets = assets / "Content/Resources"
    folder = assets / "Structures"
    target = folder / (path.stem + ".asset")
    output = temporary / (path.stem + ".glb")
    result = subprocess.run([engine, "eval", path, "--scene", "--strict", "-o", output],
                            capture_output=True, text=True)
    if result.returncode:
        raise SystemExit(f"{path.name}\n{result.stderr}\n{result.stdout[-500:]}")
    vertices, triangles = read_glb(output)
    if glb_dir:
        shutil.copyfile(output, glb_dir / output.name)
    print(f"{path.stem:20} {len(vertices):8d} vertices {len(triangles):8d} triangles")
    if check:
        candidate = temporary / target.name
        bake(candidate, vertices, triangles)
        if candidate.read_bytes() != target.read_bytes():
            raise SystemExit(f"Out of date mesh: {target.name}")
        return
    folder.mkdir(exist_ok=True)
    create_meta(folder, "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}")
    bake(target, vertices, triangles)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    local_tool = PROJECT / "Artifacts/Toolchain/sculta"
    fallback = str(local_tool) if local_tool.is_file() else "sculta"
    parser.add_argument("--sculta", default=os.environ.get("SCULTA", fallback),
                        help="Path to the Sculta CLI (default SCULTA, local toolchain or PATH)")
    parser.add_argument("--glb-dir", type=Path, help="Keep the intermediate GLBs in this directory")
    parser.add_argument("--check", action="store_true", help="Compare meshes without changing the Unity project")
    parser.add_argument("modules", nargs="*", help="Module names like Balcony Flight, or all if omitted")
    options = parser.parse_args()
    paths = {}
    for path in sorted(SOURCE.rglob("*.sculta")):
        if path.stem in paths:
            parser.error(f"Duplicate module {path.stem}. Mesh names must be unique.")
        paths[path.stem] = path
    for name in options.modules:
        if name not in paths:
            parser.error(f"Unknown module {name}. Specify a file name without the extension.")
    if not shutil.which(options.sculta):
        parser.error("Install Sculta CLI v0.5.1 or set SCULTA to the path of its executable.")
    version = subprocess.check_output([options.sculta, "--version"], text=True).strip()
    if version != "sculta 0.5.1":
        parser.error(f"Expected sculta 0.5.1 for reproducible meshes, got {version}.")
    if options.glb_dir:
        if options.glb_dir.resolve().is_relative_to(PROJECT / "Assets"):
            parser.error("Keep intermediate GLBs outside Assets to avoid importing duplicate meshes.")
        options.glb_dir.mkdir(exist_ok=True, parents=True)
    names = options.modules or paths
    with TemporaryDirectory() as work:
        for name in names:
            compile_module(options.sculta, paths[name], Path(work), options.check, options.glb_dir)
    print(f"{version} | {len(names)} modules | {'verified' if options.check else 'compiled'}")


if __name__ == "__main__":
    main()
