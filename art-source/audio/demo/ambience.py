"""Render the two quiet village loops. Run with the original recording (see source.md) and an output directory."""
from array import array
from hashlib import sha256
from math import exp, pi, sin, tanh
from pathlib import Path
import subprocess
import sys

RATE = 32000


def render(recording, folder, name, offset, start, notes):
    # 48 seconds with a two-second wrap crossfade. Keep the air but soften sharp calls.
    decoded = subprocess.check_output([
        "ffmpeg", "-v", "error", "-ss", str(offset), "-i", recording, "-t", "50",
        "-af", "highpass=f=340,lowpass=f=3900,lowpass=f=4900", "-ar", str(RATE), "-ac", "1", "-f", "f32le", "-"])
    birds = array("f", decoded)
    length = 48 * RATE
    if len(birds) < length + 2 * RATE:
        raise ValueError("Incomplete recording")
    level = (sum(x*x for x in birds) / len(birds)) ** .5
    for i in range(RATE * 2):
        t = i / (RATE * 2)
        birds[i] = birds[i] * t + birds[i + length] * (1-t)
    mix = array("f", (.026 * tanh(.15 * x / level) for x in birds[:length]))
    # Slow pentatonic figures with space for the field recording and foreground cues.
    for beat, note in notes:
        omega = 2 * pi * 440 * 2 ** ((note - 69) / 12)
        for i in range(4 * RATE):
            t = i / RATE
            env = (1 - exp(-t * 24)) * exp(-1.6 * t) * min(1., 4*(4-t))
            tone = sin(omega * t) + .22 * sin(2.001 * omega * t) + .06 * sin(3 * omega * t)
            mix[(int(beat * RATE) + i) % length] += .015 * env * tone
    # Rotate the complete loop so a bird call starts immediately without a seam.
    cut = int(start * RATE)
    mix = mix[cut:] + mix[:cut]
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "1",
                    "-i", "-", "-c:a", "libvorbis", "-q:a", "4", folder / (name + ".ogg")],
                   input=mix.tobytes(), check=True)


if __name__ == "__main__":
    source, dest = map(Path, sys.argv[1:])
    if sha256(source.read_bytes()).hexdigest() != "18dde37fcbd85f3d70f140c104e7715af87c5cd6f67549c20ee8c9943de68155":
        raise ValueError("Expected Birdsong morning 01.ogg")
    dest.mkdir(exist_ok=True, parents=True)
    render(source, dest, "VanKhe", 8, 3.38, [(2,62),(3,69),(5,71),(8,66),(16,64),(18,66),(20,62),
                                        (27,57),(29,64),(30,66),(33,69),(39,71),(40,69),(43,62)])
    render(source, dest, "ThanhTruc", 274, 3.85, [(4,59),(6,66),(7,71),(10,69),(17,64),(19,62),
                                            (24,54),(26,62),(28,66),(35,69),(37,64),(41,59)])
