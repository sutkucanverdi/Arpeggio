"""The five voices coming home: one rising phrase for as long as the player listens, and the chord it opens into.

Everything is synthesized with the instruments of make_music.py. No samples are used.
    python Tools/make_voices.py Assets/Resources/Sfx
"""
import sys, wave
import numpy as np
from make_music import SR, BEAT, Song, midi, flute, bowed, strings, harp, koto, musicbox, glass, bell, pad, choir, taiko

LONG = 3.0                                                # seconds of listening, the same as VoiceSong.Seconds
STEPS = [0.0, 0.5, 0.95, 1.35, 1.7, 2.0, 2.28, 2.54, 2.78]  # the phrase hurries towards its end: VoiceSong.Steps


def viola(f, d, v, rng): return bowed(f, d, v * 0.62, rng, 2, 1.2, 0.10, 0.8)
def quick_strings(f, d, v, rng): return bowed(f, d, v * 0.55, rng, 5, 1.35, 0.09)


VOICES = {  # instrument, its phrase, the note itself, the chord under it
    'do': (koto, 'C4 E4 G4 A4 C5 D5 E5 G5 A5', 'C6', 'C3 G3 C4 E4 G4'),
    're': (flute, 'D4 A4 C5 D5 E5 G5 A5 C6 A5', 'D6', 'D3 A3 D4 F4 A4'),
    'mi': (viola, 'E3 A3 C4 E4 G4 A4 C5 D5 C5', 'E5', 'A2 E3 A3 C4 E4'),
    'sol': (quick_strings, 'G3 C4 E4 G4 A4 C5 D5 E5 D5', 'G5', 'C3 G3 C4 E4 G4'),
    'la': (harp, 'A3 C4 E4 A4 C5 E5 G5 A5 G5', 'A5', 'A2 E3 A3 C4 E4'),
}


def cut(song, seconds, fade, level, name, folder):
    x = song.finish()[:, :int(seconds * SR)]; k = int(fade * SR); x[:, -k:] *= np.cos(np.linspace(0, np.pi / 2, k)) ** 2; x[:, :60] *= np.linspace(0, 1, 60); x *= level / np.abs(x).max()
    with wave.open(f'{folder}/{name}.wav', 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x.T * 32767).astype('<i2').tobytes())
    print(f'{name}: {x.shape[1] / SR:.2f} s, level {np.sqrt((x ** 2).mean()):.3f}')


def build(folder):
    for name, (inst, phrase, home, chord) in VOICES.items():
        at = lambda sec: sec / BEAT
        s = Song('listen_' + name, 2.0, 0.34, int(9 * SR)); notes = phrase.split()
        for i, n in enumerate(notes):
            gap = (STEPS + [LONG])[i + 1] - STEPS[i]; hold = max(gap * 1.15, 0.30)
            s.note(inst, midi(n), at(STEPS[i]), at(hold), 0.55 + 0.06 * i, (-1) ** i * 0.18)
            s.note(musicbox, midi(n) + 12, at(STEPS[i]), at(0.6), 0.07 + 0.022 * i, (-1) ** i * -0.45, 1.4)
        for i, n in enumerate(chord.split()): # the chord fades in under it, one voice after another
            t0 = i * 0.42; d = LONG - t0; y = pad(440 * 2 ** ((midi(n) - 69) / 12), d, 0.30, s.rng); y *= np.clip(np.linspace(0, 1.25, len(y)), 0, 1) ** 1.6; s.put(y, at(t0), (i - 2) * 0.3)
        cut(s, LONG, 0.05, 0.62, 'listen_' + name, folder)

        b = Song('bloom_' + name, 2.6, 0.42, int(12 * SR)); ch = [midi(n) for n in chord.split()]; h = midi(home)
        b.put(taiko(0.55, b.rng, 52, 0.60), 0, 0, 0.8)
        for i, m in enumerate(ch): b.note(choir, m + 12, 0, at(2.2), 0.20, (i - 2) * 0.32); b.note(pad, m, 0, at(2.6), 0.26, (2 - i) * 0.3)
        for i, m in enumerate([m + 12 * o for o in (1, 2, 3) for m in ch[2:]]): b.note(harp, m, at(0.02 + i * 0.045), at(1.2), 0.34 - 0.012 * i, -0.6 + 0.15 * i, 1.2)
        b.note(inst, h, 0, at(1.9), 0.80); b.note(inst, h - 12, 0, at(1.9), 0.46); b.note(bell, h, 0, at(3), 0.20, 0.2, 1.3); b.note(glass, h + 12, at(0.42), at(3), 0.12, -0.35, 1.5); b.note(glass, h + 7 if name != 'mi' else h + 8, at(0.62), at(3), 0.07, 0.4, 1.5)
        cut(b, 4.2, 1.6, 0.80, 'bloom_' + name, folder)


if __name__ == '__main__': build(sys.argv[1])
