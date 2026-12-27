"""Cut nonverbal vocal cues from mvVoiceActing's CC0 voice recordings. No playback device."""
import argparse
from hashlib import sha256
from pathlib import Path
import subprocess
import wave
import numpy as np


RATE = 44100
SOURCES = {
    368383: '15799e729477e0305147059585865f18b46ff8fab7ac91b7c34d66bac79d2352',
    368384: '1b3a72c00e89e47ba38853cb2e42758937e7f0eac14a34c2f65ec321550a2c27',
    368386: '9341682ab02468e12d6b753dbbc9a63f73df9b47a8506b8e4df694972ce79ca0',
    855460: 'ce834bc7c0755ec0b73dc3c93d38eddf7f51fd10b852be5e42ba4a6ae243ef7c',
    855463: '608ec40ed1e59317d062db6858b8b34da8cd000eee60776aea803b865979cfb7',
    855464: '3a726d7bde88c84f7600736cca8feac62770fd691bb313a43d712d35d9de8c14',
}


def read(folder, key):
    filename = folder / f'{key}.mp3'
    if sha256(filename.read_bytes()).hexdigest() != SOURCES[key]:
        raise ValueError(f'Unexpected recording for {key}')
    command = ['ffmpeg', '-v', 'error', '-nostdin', '-i', str(filename), '-ac', '1',
               '-ar', str(RATE), '-f', 'f32le', '-']
    return np.frombuffer(subprocess.check_output(command), dtype='<f4').astype(np.float64)


def shape(t):
    return .5 - .5 * np.cos(np.pi * np.clip(t, 0, 1))


def vowel(takes, key, center_ms, length_ms, pitch, tone=1740, attack=16, release=39):
    n = round(length_ms * RATE / 1000)
    ms = np.arange(n) * (1000.0 / RATE)
    rate = np.interp(ms, np.linspace(0, length_ms, len(pitch)), pitch)
    positions = np.cumsum(rate)
    positions += center_ms * RATE / 1000 - positions[n // 2]
    first = int(positions[0]) - 1
    last = int(positions[-1]) + 3
    segment = takes[key][first:last]
    data = np.interp(positions - first, np.arange(segment.size), segment)
    data = (data - np.mean(data)) * shape(ms / attack) * shape((length_ms - ms) / release)
    spectrum = np.fft.rfft(data)
    hz = np.fft.rfftfreq(len(data), 1 / RATE)
    resonances = .57 + .58 * np.exp(-((hz - 345) / 160) ** 2) + .36 * np.exp(-((hz - 930) / 270) ** 2)
    band = (1 - np.exp(-(hz / 159) ** 6)) / (1 + (hz / tone) ** 3)
    result = np.fft.irfft(spectrum * band * resonances, n=n)
    weight = np.max(np.abs(result))
    if weight < 1e-5:
        raise ValueError(f'Missing vowel from {key} at {center_ms} ms')
    return np.tanh(1.33 * result / weight) * shape(ms / 5) * shape((length_ms - ms) / 7)


def join(left, pause, right):
    return np.concatenate([left, np.zeros(round(RATE * pause / 1000)), right])


def render(takes):
    return {
        'MilaMm': vowel(takes, 368386, 5952, 128, [1.01, 1.09, 1.08, .95], 1280, 22, 38),
        'MilaOh': vowel(takes, 368383, 593, 111, [.95, 1.05, 1.12], 1650),
        'MilaEh': vowel(takes, 368386, 3086, 116, [1.06, 1.20, 1.17, 1.11], 1950),
        'MilaUh': vowel(takes, 368384, 1844, 109, [1.12, 1.15, 1.01], 1500),
        'MilaAh': vowel(takes, 368386, 1967, 114, [.93, 1.01, .98, .92], 1860),
        'MilaIh': vowel(takes, 368384, 12220, 105, [.92, .91, .99], 1830),
        'MilaWarm': vowel(takes, 855464, 2883, 172, [.91, 1.02, .99, .90], 2300, 19, 51),
        'MilaBreath': vowel(takes, 855463, 3844, 292, [1.04, 1, .95, .89], 3250, 38, 89),
        'MilaPain': vowel(takes, 855460, 3534, 212, [.94, 1.03, .86, .73], 3460, 5, 58),
        'MilaAlarm': join(vowel(takes, 368386, 8060, 114, [.84, 1, 1.08], 3150, 7, 24), 42,
                          vowel(takes, 368386, 4698, 151, [1.23, 1.21, 1.12, .94], 2830, 6, 43)),
        'MilaCall': join(vowel(takes, 368384, 5450, 120, [.97, 1.14, 1.26], 2160, 12, 32) * .78, 71,
                         vowel(takes, 368386, 1982, 202, [1.18, 1.2, 1.14, .94], 2750, 13, 61))
    }


def save(path, audio, level):
    peak, rms = abs(audio).max(), np.sqrt(np.mean(audio**2))
    audio *= min(.60 / peak, level / rms)
    frames = np.rint(audio * 32767).astype('<i2')
    with wave.open(str(path), 'wb') as out:
        out.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        out.writeframes(frames.tobytes())
    print(f'{path.name:20s} {frames.size/RATE:5.3f}s  peak {20*np.log10(abs(audio).max()):5.1f}'
          f'  RMS {10*np.log10(np.mean(audio**2)):5.1f} dBFS')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path, help='Local CC0 Freesound previews named by ID, see Documentation/Sound.md')
    parser.add_argument('destination', type=Path)
    args = parser.parse_args()
    args.destination.mkdir(parents=True, exist_ok=True)
    sounds = render({key: read(args.source, key) for key in SOURCES})
    for name, cue in sounds.items():
        level = .135 if name in ('MilaCall', 'MilaAlarm', 'MilaPain') else .106
        save(args.destination / f'{name}.wav', cue, level)


if __name__ == '__main__':
    main()
