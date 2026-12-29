"""The song on the summit: the piece the player performs on the great flute. Written with a generative AI tool.
Uses the instruments of make_music.py; no samples, no soundfonts. 120 beats a minute, forty bars, five parts of eight bars.

The score below is the only place where the melody is written down: the lead track and the chart the player sees both
come from it, so what is pressed is always what is heard.

python Tools/make_concert.py <folder for wav files> <chart file>      then encode with ffmpeg -c:a libvorbis -q:a 4
"""
import sys, wave
from multiprocessing import Pool
import numpy as np
import make_music as mm
from make_music import Song, SR, midi, tones, bass, koto, flute, bowed, strings, harp, shamisen, pad, cello, choir, bell, taiko, wood, shaker

COUNT_IN = 8  # beats before the first note
PARTS = [  # name, chords, melody. '~' = hold, '+' = two holes together, "'" = an ornament: heard in the melody, but nobody has to press it
    ('Do', 'Am F C G Am F G Am', "A4:1 C5:1 E5:2 | C5:1 A4:1 C5:2 | E5:1 G5:1 E5:2 | D5:4~ | A4:1 C5:1 E5:1 G5:1 | A5:2 G5:1 E5:1 | D5:1 E5:1 D5:1 C5:1 | A4:3~ r:1"),
    ('Re', 'F G Am Em F G C Em', "A5:1 G5:.5 E5:.5' D5:1 C5:1 | D5:1 E5:.5 G5:.5' D5:2 | C5:.5 D5:.5' E5:1 A4:1 C5:1 | E5:1 D5:1 E5:2 | A5:1 G5:.5 E5:.5 C5:1 A4:1 | D5:1 G5:1 D5:1 E5:1 | G5:1 E5:.5 D5:.5 C5:1 D5:1 | E5:3~ r:1"),
    ('Mi', 'Am Em F C Dm Am F G', "E5:3~ D5:1 | G5:3~ E5:1 | A5:2~ G5:1 E5:1 | C5+G5:2 D5:1 E5:1 | D5:3~ E5:1 | C5:2~ A4:1 C5:1 | A4+C5:1 A4+C5:1 D5:1 E5:1 | G5:2~ D5:1 r:1"),
    ('Sol', 'Am C G Am F G Am Am', "A4:.5 C5:.5 E5:1 A4:.5 C5:.5 E5:1 | G4:.5 C5:.5 E5:1 D5:.5 C5:.5' G4:1 | D5:.5 E5:.5' G5:1 D5:.5 E5:.5' G5:1 | A5:.5 G5:.5 E5:1 C5:2~ | A4:.5 C5:.5 A5:1 G5:.5 E5:.5' C5:1 | D5:.5 E5:.5 D5:.5 C5:.5' G4:1 D5:1 | E5:.5 D5:.5' C5:1 A4:.5 C5:.5 E5:1 | A4+E5:3~ r:1"),
    ('La', 'F G Am C F G Am Am', "A5+C5:1 G5:.5 E5:.5' C5:.5 D5:.5 E5:1 | G5:1 E5:.5 D5:.5' G4:.5 A4:.5 D5:1 | E5:.5 G5:.5 A5:.5 G5:.5' E5:1 C5+E5:1 | G5:2~ E5:1 D5:1 | C5:.5 D5:.5 E5:.5 G5:.5' A5:1 A4+C5:1 | G5:1 G5:1 E5:.5 D5:.5 C5:1 | A4:.5 C5:.5 D5:.5 E5:.5' G5:.5 E5:.5 D5:.5 C5:.5' | A4+E5:4~"),
]
LANE = {0: 0, 2: 1, 4: 2, 7: 3, 9: 4}  # one hole of the flute for every voice: Do Re Mi Sol La
BEATS = COUNT_IN + 160 + 12
mm.BEAT = 0.5


def score():
    """(part, beat, [midi], beats, hold, does the player press it)"""
    for p, (_, _, text) in enumerate(PARTS):
        b = COUNT_IN + p * 32
        for w in text.replace('|', ' ').split():
            n, d = w.split(':'); free = d.endswith("'"); d = d.rstrip("'"); hold = d.endswith('~'); d = float(d.rstrip('~'))
            if n != 'r': yield p, b, [midi(x) for x in n.split('+')], d, hold, not free
            b += d
        assert abs(b - COUNT_IN - (p + 1) * 32) < 1e-6, (PARTS[p][0], b)


def viola(f, d, v, rng): return bowed(f, d, v * 0.62, rng, 2, 1.30, 0.10, 0.8)


def fue(f, d, v, rng):
    """The cat's own bamboo flute, close to the ear: a puff of air, a tone that slides up into place, breath that never stops, and a vibrato of the head that grows."""
    dur = d * 0.97 + 0.13; n = int(dur * SR); t = np.arange(n) / SR; late = np.clip((t - 0.22) / 0.55, 0, 1); rate = 4.9 + rng.uniform(-0.25, 0.25); swing = np.sin(2 * np.pi * rate * t + rng.uniform(-0.4, 0.4))
    drift = np.interp(t, np.linspace(0, dur, 9), rng.uniform(-0.0014, 0.0014, 9)); bend = 1 + 0.0085 * late * swing + drift - 0.042 * np.exp(-t / 0.030); ph = 2 * np.pi * np.cumsum(f * bend) / SR
    a = np.clip(t / 0.045, 0, 1); a = a * a * (3 - 2 * a); r = np.clip((dur - t) / 0.12, 0, 1); blow = a * r * (0.86 + 0.14 * np.exp(-t / 0.10)) * (1 + 0.17 * late * swing); y = np.zeros(n)
    for k, g in ((1, 1.0), (2, 0.42), (3, 0.24), (4, 0.085), (5, 0.05), (6, 0.02)): y += g * np.sin(k * ph + rng.uniform(0, 0.6)) * blow ** (0.9 + 0.42 * k)
    w = rng.standard_normal(n); air = mm.sosfilt(mm.butter(2, [max(500, f * 1.4), min(11000, f * 6)], 'band', fs=SR, output='sos'), w); tube = mm.sosfilt(mm.butter(2, [f * 0.96, f * 1.05], 'band', fs=SR, output='sos'), w)
    y += air * (0.050 * blow + 0.34 * np.exp(-t / 0.022) * np.clip(t / 0.003, 0, 1)) + tube * 0.55 * blow
    return v * 0.62 * y


def lead():
    s = Song('concert_lead', 1.9, 0.26, int(BEATS * 0.5 * SR))
    for p, b, ms, d, hold, _ in score():
        for i, m in enumerate(sorted(ms, reverse=True)):
            v = 0.40 / len(ms) ** 0.5; s.note(fue, m, b, d, v, -0.05 if i == 0 else 0.28)
            s.note(koto, m, b, d, v * 0.20, 0.12)  # the smallest pluck, so that the moment stays sharp
            if p == 2: s.note(viola, m, b, d, v * 0.34, 0.2)
            if p >= 3: s.note(strings, m, b, d, v * 0.30, 0.1)
            if p == 4: s.note(fue, m + 12, b, d, v * 0.16, 0.3); s.note(harp, m + 12, b, d, v * 0.20, -0.25)
    return s


def band():
    s = Song('concert_band', 1.9, 0.26, int(BEATS * 0.5 * SR)); r = s.rng
    for k in range(4): s.put(wood(0.30, r, 1180 if k == 0 else 900), 4 + k, 0, 0.5)
    for k in range(6): s.put(taiko(0.10 + 0.04 * k, r, 84, 0.22), 6.5 + k * 0.25, 0, 0.5)
    for p, (_, chords, _) in enumerate(PARTS):
        for i, c in enumerate(chords.split()):
            b = COUNT_IN + p * 32 + i * 4; low = bass(c); mid = tones(c, 57, 4); last = p == 4 and i == 7
            for x in tones(c, 55, 3): s.note(pad, x, b, 4, 0.055, 0)
            for h in (0, 1.5, 2, 3.5) if p != 2 else (0, 2): s.note(koto, low + 12, b + h, 0.5, 0.22, -0.15, 0.4)
            s.note(cello, low, b, 3.8, 0.20 if p != 2 else 0.26, 0.1, 0.5)
            if last: s.put(taiko(0.5, r, 50, 0.9), b, 0, 0.8); s.note(bell, tones(c, 69, 1)[0], b, 4, 0.16, 0.2); [s.note(harp, m, b + k * 0.125, 1, 0.13, -0.4 + 0.08 * k) for k, m in enumerate(tones(c, 57, 10))]; continue
            # drums
            s.put(taiko(0.40 if p != 2 else 0.22, r, 54, 0.45), b, 0, 0.6)
            if p != 2: s.put(taiko(0.24, r, 54, 0.4), b + 2.5, 0, 0.6); s.put(wood(0.09, r, 760), b + 1, 0.4); s.put(wood(0.09, r, 760), b + 3, 0.4)
            if p >= 3: s.put(taiko(0.30, r, 54, 0.4), b + 1.5, 0, 0.6); s.put(taiko(0.17, r, 84, 0.24), b + 3.25, 0.2, 0.6); s.put(taiko(0.22, r, 84, 0.24), b + 3.5, -0.2, 0.6)
            for k in range(8 if p < 3 else 16): s.put(shaker((0.05 if k % 2 else 0.03) * (0.6 if p == 2 else 1), r), b + k * (0.5 if p < 3 else 0.25), -0.45, 0.4)
            if i % 4 == 3: [s.put(taiko(0.12 + 0.05 * k, r, 92, 0.2), b + 3 + k * 0.25, 0.15, 0.6) for k in range(4)]
            # the voices, one more in every part
            if p in (1, 3, 4): [s.note(shamisen, x, b + h, 0.4, 0.07, 0.4) for h in (0.5, 1.5, 2.5, 3.5) for x in mid[:3]]
            if p == 2: [s.note(choir, x, b, 4, 0.10, -0.2 + 0.2 * k) for k, x in enumerate(tones(c, 57, 3))]; [s.note(harp, mid[x], b + k, 1, 0.10, 0.3) for k, x in enumerate((0, 2, 3, 1))]
            if p >= 3: [s.note(strings, x, b + h, d, 0.085, -0.25 + 0.25 * k) for h, d in ((0, 1.2), (1.5, 0.4), (2, 1.8)) for k, x in enumerate(tones(c, 60, 3))]
            if p == 4:
                t = tones(c, 60, 7)
                for k in range(16): s.note(harp, t[[0, 2, 4, 6, 5, 3, 1, 3][k % 8]], b + k * 0.25, 0.25, 0.10, -0.5 + 0.14 * (k % 8))
                for x in tones(c, 64, 3): s.note(choir, x, b, 4, 0.06, 0)
            if i == 0: s.note(bell, tones(c, 69, 1)[0], b, 4, 0.12, 0.3)
    return s


def render(job):
    name, folder = job; x = dict(Concert_Lead=lead, Concert_Band=band)[name]().finish(); d = (np.clip(x.T, -1, 1) * 32767).astype('<i2')
    with wave.open(f'{folder}/{name}.wav', 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
    return f'{name}: {x.shape[1] / SR:.1f} s, level {np.sqrt((x ** 2).mean()):.3f}, peak {np.abs(x).max():.2f}'


if __name__ == '__main__':
    with open(sys.argv[2], 'w', encoding='utf-8', newline='\n') as f:
        f.write(f'# made by Tools/make_concert.py: part, beat, string, beats held (0 = a tap)\n'); n = 0
        for p, b, ms, d, hold, press in score():
            for m in sorted(ms, key=lambda m: LANE[m % 12]) if press else ():
                f.write(f'{p} {b:g} {LANE[m % 12]} {d - 0.25 if hold else 0:g}\n'); n += 1
    print(n, 'notes')
    for i, m in enumerate(('C5', 'D5', 'E5', 'G5', 'A5')):  # one tone for every hole, to try the flute before the song
        rng = np.random.default_rng(40 + i); y = np.concatenate([fue(mm.hz(midi(m)), 0.75, 0.5, rng), np.zeros(SR // 2)]); wet = y.copy()
        for at, g in ((0.031, 0.26), (0.047, 0.22), (0.071, 0.17), (0.103, 0.12), (0.149, 0.08), (0.211, 0.05)): k = int(at * SR); wet[k:] += y[:-k] * g
        with wave.open(f'{sys.argv[1]}/fue_{i}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(wet / np.abs(wet).max() * 0.6, -1, 1) * 32767).astype('<i2').tobytes())
    with Pool(2) as pool:
        for line in pool.imap(render, [(n, sys.argv[1]) for n in ('Concert_Lead', 'Concert_Band')]): print(line, flush=True)
