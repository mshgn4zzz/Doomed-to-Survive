"""Report RGB change over the twelve sector transitions in the Playground preview.

Set MILA_CONTACTS=1 when running Tools/RunTests.sh. Use the same camera, lights,
crop and graphics backend in both runs. These are discontinuities at the cuts,
not a perceptual quality rating.
"""
from argparse import ArgumentParser
from pathlib import Path
import numpy as np
from PIL import Image


def read(folder, degrees):
    path = folder / f"arc-{degrees % 360:03d}.jpg"
    with Image.open(path) as capture:
        if capture.size != (448, 976):
            raise ValueError(f"{path}: unexpected resolution {capture.size}")
        return np.asarray(capture.convert("RGB"), dtype=float)[172:825, 108:341]


def change(before, after):
    delta = np.abs(after - before).mean(axis=-1)
    return [delta.mean(), np.count_nonzero(delta > 20), delta[:164].mean(), delta[165:355].mean(),
            delta[355:].mean()]


def measure(folder):
    cuts, motion = [], []
    for angle in range(0, 360, 30):
        a,b,c,d,e,f = [read(folder, angle + step) for step in (0, 9, 17, 18, 22, 30)]
        cuts.append(change(c, d))
        motion.extend(np.array([change(a,b), change(b,c), change(d,e), change(e,f)]) /
                      np.array([9., 8., 4., 8.])[:,None])
    return np.mean(cuts, axis=0), np.mean(motion, axis=0)


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("frames", type=Path, help="directory with the sixty arc captures")
    parser.add_argument("--against", type=Path, help="frames from an earlier run")
    options = parser.parse_args()
    np.set_printoptions(precision=2, suppress=True)
    print("Mean RGB change (0-255), pixels over 20, head, torso, legs")
    current, between = measure(options.frames)
    print("At the one-degree cuts:", current)
    print("Between cuts per degree:", between)
    if options.against:
        earlier, _ = measure(options.against)
        print("Previous one-degree cuts:", earlier)
        print("Change (%):", 100 * (current / np.maximum(.001, earlier) - 1))
