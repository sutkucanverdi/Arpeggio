"""The voices the player brings home, written into every region's own theme. Written with a generative AI tool.
Uses the instruments of make_music.py; no samples, no soundfonts.

The first half of each region's 72 seconds gets four parts of its own, over that region's chords and out of the way of its
melody: Re a flute, Mi a viola, Sol strings, La a harp. The second half stays empty, there the Stem files sing.
Do is a drum and small bells without any chord, so it fits everywhere (12 seconds).

python Tools/make_layers.py <folder for wav files>        then encode them with ffmpeg -c:a libvorbis -q:a 2
"""
import sys, wave
from multiprocessing import Pool
import numpy as np
import make_music as mm
from make_music import Song, SR, BEAT, midi, tones, koto, flute, bowed, strings, harp, glass, bell, taiko, wood, shaker, CHORDS

PLACES = dict(Courtyard=mm.courtyard, Elder=mm.elder, Koi=mm.koi, Tower=mm.tower, Falls=mm.falls, Caves=mm.caves, Bamboo=mm.bamboo, Pillow=mm.pillow, Moon=mm.moon)


def read(place):
    """The chords and the melody of a region, taken from its own function."""
    got = {}; keep = mm.bars, mm.Song

    class Ear:
        def __init__(self, *a, **k): self.rng = np.random.default_rng(1)
        def note(self, *a, **k): pass
        def put(self, *a, **k): pass
        def line(self, inst, text, at, v, *a, **k):
            if 'tune' in got: return
            b, tune = at, []
            for w in text.replace('|', ' ').split():
                n, d = w.split(':'); d = float(d)
                if n != 'r': tune.append((b, b + d, midi(n)))
                b += d
            got['tune'] = tune
    def bars(first): got['chords'] = first.split(); return keep[0](first)
    mm.bars, mm.Song = bars, Ear
    try: PLACES[place]()
    finally: mm.bars, mm.Song = keep
    return got['chords'], got['tune']


class Hand:
    """Leads one voice: near the last note, on the chord, and never rubbing against the melody."""
    def __init__(self, tune, lo, hi, start): self.tune, self.lo, self.hi, self.last = tune, lo, hi, start
    def pick(self, chord, b, d, free=False):
        root, iv = CHORDS[chord]; pcs = {(root + i) % 12 for i in iv}; best = None
        for m in range(self.lo, self.hi + 1):
            inside = m % 12 in pcs
            if not inside and not (free and m % 12 in (0, 2, 4, 7, 9)): continue
            cost = abs(m - self.last) * 0.55 + (2.2 if m == self.last else 0) + (0 if inside else 1.6)
            for x0, x1, t in self.tune:
                over = min(b + d, x1) - max(b, x0)
                if over > 0.05: gap = (m - t) % 12; cost += over * (7 if gap in (1, 11) else 4 if gap in (2, 10) else 0.8 if gap == 0 else 0)
            if best is None or cost < best[0]: best = (cost, m)
        self.last = best[1]; return best[1]


def viola(f, d, v, rng): return bowed(f, d, v * 0.62, rng, 2, 1.30, 0.14, 0.75)


def part(place, voice):
    chords, tune = read(place); s = Song(f'{place}_{voice}', 2.4, 0.32)
    if voice == 0:
        h = Hand(tune, 74, 88, 79); shapes = [((0, 1.5), (1.5, .5), (2, 2)), ((0.5, 1), (1.5, .5), (2, 1.5)), ((0, 1), (1, 1), (2, 2)), ((0, 3),)]
        for i, c in enumerate(chords):
            for b, d in shapes[i % 4]: s.note(flute, h.pick(c, i * 4 + b, d, b % 2 != 0), i * 4 + b, d, 0.30, -0.25)
    elif voice == 1:
        h = Hand(tune, 55, 71, 62)
        for i, c in enumerate(chords):
            for b, d in ((0, 2), (2, 1), (3, 1)) if i % 2 else ((0, 1.5), (1.5, .5), (2, 2)): s.note(viola, h.pick(c, i * 4 + b, d, b % 2 != 0), i * 4 + b, d, 0.30, 0.30)
    elif voice == 2:
        for i, c in enumerate(chords):
            t = tones(c, 64, 3)
            for b, d, v in ((0, 1.6, 1), (1.5, .5, .7), (2, 2, .9)): [s.note(strings, x, i * 4 + b, d, 0.13 * v, -0.4 + 0.4 * k) for k, x in enumerate(t)]
            s.note(strings, t[0] - 12, i * 4, 4, 0.12, 0)
    else:
        for i, c in enumerate(chords):
            t = tones(c, 60, 9); run = [0, 2, 4, 6, 8, 7, 5, 3] if i % 2 == 0 else [8, 6, 4, 2, 1, 3, 5, 7]
            for k in range(16): s.note(harp, t[run[k % 8]], i * 4 + k * 0.25, 0.25, 0.20 if k % 4 == 0 else 0.14, -0.55 + 0.15 * (k % 8))
    x = s.finish(); half = x.shape[1] // 2; x *= 0.105 / np.sqrt((x[:, :half] ** 2).mean()); return np.where(np.abs(x) > 0.6, np.sign(x) * (0.6 + 0.26 * np.tanh((np.abs(x) - 0.6) / 0.26)), x)


def drum():
    s = Song('voice_do', 1.8, 0.28, int(16 * BEAT * SR)); r = s.rng
    for bar in range(4):
        b = bar * 4
        for h, v, f in ((0, 0.40, 56), (1.5, 0.20, 56), (2, 0.30, 70), (3.5, 0.18, 70)): s.put(taiko(v, r, f, 0.40), b + h, 0, 0.6)
        for h in (1, 3): s.put(wood(0.11, r, 820), b + h, 0.35)
        for k in range(8): s.put(shaker(0.05 if k % 2 else 0.03, r), b + k * 0.5, -0.4, 0.4)
        s.note(glass, 81 if bar % 2 == 0 else 88, b, 3, 0.10, 0.3)
    return s.finish()


def render(job):
    name, folder = job
    x = drum() if name == 'Voice_Do' else part(name.split('_')[1], int(name.split('_')[2]))
    d = (np.clip(x.T, -1, 1) * 32767).astype('<i2')
    with wave.open(f'{folder}/{name}.wav', 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
    return f'{name}: {x.shape[1] / SR:.1f} s, peak {np.abs(x).max():.2f}, seam {np.abs(x[:, 0] - x[:, -1]).max():.4f}'


if __name__ == '__main__':
    jobs = ['Voice_Do'] + [f'Voice_{p}_{v}' for p in PLACES for v in range(4)]
    with Pool(6) as p:
        for line in p.imap(render, [(n, sys.argv[1]) for n in jobs]): print(line, flush=True)
