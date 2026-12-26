"""Check source audio without opening a playback device."""
import collections
import math
from pathlib import Path
import re
import struct
import subprocess
import sys


def analyze(path: Path) -> tuple[float, float, float]:
    result = subprocess.run(
        [
            "ffmpeg", "-nostdin", "-v", "error", "-i", str(path),
            "-ac", "1", "-ar", "12000", "-f", "f32le", "-"
        ],
        check=True, stdout=subprocess.PIPE,
    )
    samples = memoryview(result.stdout)
    count = len(samples) // 4
    if count < 1200:
        raise ValueError(f"{path.name} has less than 100 ms of sound")
    peak = 0.0
    energy = 0.0
    for (sample,) in struct.iter_unpack("<f", samples):
        peak = max(peak, abs(sample))
        energy += sample * sample
    return count / 12000, db(peak), db(math.sqrt(energy / count))


def db(value: float) -> float:
    return 20 * math.log10(max(1e-8, value))


def check() -> int:
    project = Path(__file__).resolve().parents[1]
    bank = project / "Assets/Content/Resources/Sound"
    clips = sorted(p for p in bank.iterdir() if p.suffix in {".ogg", ".wav"})
    by_name = collections.Counter(p.stem for p in clips)
    if not clips or any(count != 1 for count in by_name.values()):
        raise ValueError("Sound bank is empty or has duplicate names")
    errors = []
    code = "\n".join(f.read_text() for f in (project / "Assets/Game").rglob("*.cs"))
    usage = re.findall(r'_(?:audio|voice)\.(?:Play|At|Voice)\("([^"]+)"', code)
    for name in usage:
        if name != "Step" and name not in by_name:
            errors.append(f"{name} cannot be resolved")
    for clip in clips:
        seconds, peak, rms = analyze(clip)
        if peak < -39 or rms < -53 or not math.isfinite(rms):
            errors.append(f"{clip.name} has insufficient signal")
        print(f"{clip.name:30s} {seconds:7.3f}s  peak {peak:5.1f}  RMS {rms:5.1f} dBFS")
    for error in errors:
        print(error, file=sys.stderr)
    print(f"{len(clips)} clips checked. {len(errors)} errors.")
    return int(bool(errors))


if __name__ == "__main__":
    sys.exit(check())
