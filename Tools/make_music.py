"""Region music for Arpeggio. Written with a generative AI tool. Every sound is computed here: no samples, no soundfonts.

Each piece is 72 seconds at 80 beats per minute and loops without a seam.
  first half   the region's own theme
  second half  the same instruments, quietly, over the chords of Beliz's lullaby, so that the voices the player has
               brought home (the Stem files) can sing above it.

python Tools/make_music.py <folder for wav files>        then encode them with ffmpeg -c:a libvorbis -q:a 4
"""
import sys, wave, zlib
from multiprocessing import Pool
import numpy as np
from scipy.signal import fftconvolve, butter, sosfilt

SR, BEAT = 44100, 0.75
HALF = 48 * BEAT
TOTAL = int(2 * HALF * SR)
NAMES = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}


def midi(n):
    s = 1 if '#' in n else 0
    return 12 * (int(n[-1]) + 1) + NAMES[n[0]] + s


def hz(m): return 440.0 * 2 ** ((m - 69) / 12)


CHORDS = {'C': (0, [0, 4, 7]), 'G': (7, [0, 4, 7]), 'Am': (9, [0, 3, 7]), 'Em': (4, [0, 3, 7]), 'F': (5, [0, 4, 7]), 'Dm': (2, [0, 3, 7]), 'E': (4, [0, 4, 7])}
LULLABY = 'Am F C Em Dm G C E Am Em F Am'.split()


def tones(ch, low, count):
    """The first notes of a chord from a height upwards."""
    root, iv = CHORDS[ch]
    pcs = {(root + i) % 12 for i in iv}
    out, m = [], low
    while len(out) < count:
        if m % 12 in pcs: out.append(m)
        m += 1
    return out


def bass(ch, low=36):
    m = low
    while m % 12 != CHORDS[ch][0]: m += 1
    return m


# ------------------------------------------------------------------ instruments (mono, one note each)
def env(n, a, r):
    e = np.ones(n); k = max(1, int(a * SR)); e[:k] = np.linspace(0, 1, k) ** 0.7
    q = min(n, max(1, int(r * SR))); e[n - q:] *= np.cos(np.linspace(0, np.pi / 2, q)) ** 2
    return e


def struck(f, dur, parts, rng, knock=0.0, knock_hz=2500):
    """Anything plucked or hit: (ratio, level, decay time) for each partial."""
    n = int(dur * SR); t = np.arange(n) / SR; y = np.zeros(n)
    for ratio, level, decay in parts:
        q = f * ratio
        if q < 15000: y += level * np.sin(2 * np.pi * q * t + rng.uniform(0, 0.6)) * np.exp(-t / decay)
    if knock > 0:
        k = int(0.03 * SR); z = rng.standard_normal(k) * np.exp(-np.arange(k) / (0.005 * SR)); z = sosfilt(butter(2, [knock_hz * 0.5, knock_hz * 1.6], 'band', fs=SR, output='sos'), z); y[:k] += knock * z
    k = int(0.0015 * SR); y[:k] *= np.linspace(0, 1, k); q = int(min(0.08, dur * 0.3) * SR); y[n - q:] *= np.linspace(1, 0, q)
    return y


def string_parts(f, at, bright, length, stiff=0.00012, count=22):
    return [(k * np.sqrt(1 + stiff * k * k), np.sin(np.pi * k * at) / k ** bright, length / (1 + 0.34 * (k - 1)) * (220 / f) ** 0.35) for k in range(1, count)]


def koto(f, d, v, rng): return v * struck(f, min(3.2, d + 2.2), string_parts(f, 0.14, 1.05, 1.15), rng, 0.30, 3200)
def shamisen(f, d, v, rng): return v * 0.8 * struck(f, min(1.6, d + 0.9), string_parts(f, 0.08, 0.75, 0.50), rng, 0.75, 2100)
def harp(f, d, v, rng): return v * struck(f, min(4.0, d + 3.0), string_parts(f, 0.42, 1.55, 1.7), rng, 0.05, 1500)
def musicbox(f, d, v, rng): return v * 0.8 * struck(f, 3.0, [(1, 1, 1.25), (2.0, 0.16, 0.7), (5.4, 0.20, 0.22), (8.9, 0.06, 0.10)], rng, 0.10, 6000)
def kalimba(f, d, v, rng): return v * struck(f, 1.9, [(1, 1, 0.65), (2.0, 0.10, 0.35), (5.9, 0.13, 0.08), (3.0, 0.07, 0.25)], rng, 0.16, 1800)
def glass(f, d, v, rng): return v * 0.8 * struck(f, 5.0, [(1, 1, 2.2), (1.003, 0.6, 2.4), (2.76, 0.22, 0.9), (5.40, 0.09, 0.35)], rng, 0.02, 5000)
def bell(f, d, v, rng): return v * 0.7 * struck(f, 6.0, [(0.5, 0.55, 3.2), (1, 1, 2.4), (1.19, 0.45, 1.8), (1.5, 0.28, 1.4), (2.0, 0.40, 1.1), (2.74, 0.18, 0.6), (3.76, 0.10, 0.35)], rng, 0.10, 1600)


def flute(f, d, v, rng):
    """Bamboo flute: a soft attack from just under the note, breath, and a vibrato that comes late."""
    dur = d * 0.98 + 0.12; n = int(dur * SR); t = np.arange(n) / SR
    vib = np.clip((t - 0.35) / 0.6, 0, 1) * 0.0055 * np.sin(2 * np.pi * (4.7 + rng.uniform(-0.2, 0.2)) * t); scoop = -0.028 * np.exp(-t / 0.045)
    ph = 2 * np.pi * np.cumsum(f * (1 + vib + scoop)) / SR; y = np.zeros(n); blow = env(n, 0.07, 0.16) * (1 + 0.10 * np.sin(2 * np.pi * 4.7 * t) * np.clip((t - 0.35) / 0.6, 0, 1))
    for k, a in ((1, 1.0), (2, 0.30), (3, 0.13), (4, 0.045), (5, 0.02)): y += a * np.sin(k * ph) * blow ** (1 + 0.25 * k)
    z = rng.standard_normal(n); z = sosfilt(butter(2, [max(300, f * 0.8), min(9000, f * 3.2)], 'band', fs=SR, output='sos'), z); y += z * (0.045 + 0.20 * np.exp(-t / 0.05)) * blow
    return v * 0.62 * y


def bowed(f, d, v, rng, voices=5, soft=2.0, attack=0.35, top=1.0, formant=None):
    dur = d + 0.45; n = int(dur * SR); t = np.arange(n) / SR; y = np.zeros(n)
    count = max(3, min(14, int(4200 * top / f)))
    for _ in range(voices):
        det = 1 + rng.uniform(-0.0035, 0.0035) * (voices > 1); vib = 0.0035 * np.sin(2 * np.pi * rng.uniform(4.6, 5.6) * t + rng.uniform(0, 6.28)) * np.clip(t / 0.7, 0, 1)
        ph = 2 * np.pi * np.cumsum(f * det * (1 + vib)) / SR + rng.uniform(0, 6.28)
        for k in range(1, count + 1):
            a = 1 / k ** soft * np.exp(-(k * f / (3000 * top)) ** 2)
            if formant: a = (1 / k ** 0.6) * sum(g * np.exp(-((k * f - c) / w) ** 2) for c, w, g in formant) + (0.35 if k == 1 else 0)
            if a > 0.002: y += a * np.sin(k * ph)
    return v * y / voices ** 0.7 * env(n, min(attack, d * 0.5), 0.45)


def strings(f, d, v, rng): return bowed(f, d, v * 0.55, rng, 5, 1.35, 0.30)
def pad(f, d, v, rng): return bowed(f, d, v * 0.55, rng, 5, 2.1, 0.9, 0.6)
def cello(f, d, v, rng): return bowed(f, d, v * 0.60, rng, 2, 1.25, 0.16, 0.5)
def choir(f, d, v, rng): return bowed(f, d, v * 0.55, rng, 6, 1, 0.7, 1, [(420, 170, 1.0), (850, 200, 0.45), (2500, 350, 0.06)])


def taiko(v, rng, low=58, long=0.55):
    n = int((long * 3) * SR); t = np.arange(n) / SR; f = low * (1 + 1.1 * np.exp(-t / 0.028)); y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / long) + 0.35 * np.sin(2 * np.pi * np.cumsum(f * 1.59) / SR) * np.exp(-t / (long * 0.45))
    z = sosfilt(butter(2, [250, 1500], 'band', fs=SR, output='sos'), rng.standard_normal(n)) * np.exp(-t / 0.022); e = np.ones(n); e[-2000:] = np.linspace(1, 0, 2000); return v * (y + 0.55 * z) * e


def wood(v, rng, f=980):
    n = int(0.16 * SR); t = np.arange(n) / SR; return v * (np.sin(2 * np.pi * f * t) * np.exp(-t / 0.022) + 0.5 * np.sin(2 * np.pi * f * 2.42 * t) * np.exp(-t / 0.010))


def shaker(v, rng):
    n = int(0.10 * SR); t = np.arange(n) / SR; z = sosfilt(butter(2, [5200, 12000], 'band', fs=SR, output='sos'), rng.standard_normal(n)); return v * z * np.clip(t / 0.018, 0, 1) * np.exp(-t / 0.028)


def drop(v, rng):
    n = int(0.22 * SR); t = np.arange(n) / SR; f = rng.uniform(900, 1700) * (1 + 0.5 * np.clip(t / 0.05, 0, 1)); return v * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.035) * np.clip(t / 0.002, 0, 1)


# ------------------------------------------------------------------ the desk
class Song:
    def __init__(self, name, room=2.2, wet=0.30, total=TOTAL):
        self.rng = np.random.default_rng(zlib.crc32(name.encode())); self.n = total; self.dry = np.zeros((2, total)); self.send = np.zeros((2, total)); self.lead = np.zeros((2, 2, total)); self.leading = False; self.room, self.wet = room, wet

    def put(self, y, beat, pan=0.0, send=1.0):
        """Whatever rings past the end comes back at the beginning, so the loop has no seam."""
        i = int(round(beat * BEAT * SR + self.rng.uniform(-0.004, 0.006) * SR)) % self.n; a = (pan + 1) * np.pi / 4
        dry, wet = (self.lead[0], self.lead[1]) if self.leading else (self.dry, self.send)
        for c, g in ((0, np.cos(a)), (1, np.sin(a))): self._add(dry[c], i, y * g); self._add(wet[c], i, y * g * send)

    def _add(self, to, i, y):
        k = min(len(y), self.n - i); to[i:i + k] += y[:k]
        if k < len(y): to[:len(y) - k] += y[k:]

    def note(self, inst, m, beat, beats, v, pan=0.0, send=1.0): self.put(inst(hz(m), beats * BEAT, v * self.rng.uniform(0.92, 1.05), self.rng), beat, pan, send)

    def line(self, inst, text, at, v, pan=0.0, up=0, send=1.0):
        """'E5:1 G5:.5 r:1' : note and length in beats."""
        b = at; self.leading = True
        for w in text.replace('|', ' ').split():
            n, d = w.split(':'); d = float(d)
            if n != 'r': self.note(inst, midi(n) + up, b, d, v * (1.06 if (b - at) % 4 == 0 else 1), pan, send)
            b += d
        assert abs(b - at - 48) < 1e-6, (b - at, text)
        self.leading = False

    def balance(self, ratio=1.15):
        """The tune has to stand in front of its accompaniment, whatever the instruments are."""
        if not self.lead.any(): return
        sos = butter(2, 280, 'high', fs=SR, output='sos'); half = self.n // 2; level = lambda x: np.sqrt((sosfilt(sos, x[:, :half]) ** 2).mean()); k = np.clip(ratio * level(self.dry) / level(self.lead[0]), 0.4, 4); self.dry += self.lead[0] * k; self.send += self.lead[1] * k

    def finish(self):
        self.balance()
        n = int(self.room * 1.6 * SR); t = np.arange(n) / SR; out = np.zeros((2, self.n))
        for c in range(2):
            r = self.rng.standard_normal(n); lo = sosfilt(butter(2, 900, 'low', fs=SR, output='sos'), r) * np.exp(-6.9 * t / self.room); mid = sosfilt(butter(2, [900, 4200], 'band', fs=SR, output='sos'), r) * np.exp(-6.9 * t / (self.room * 0.7)); ir = np.concatenate([np.zeros(int(0.022 * SR)), (lo + mid * 0.8) * np.clip(t / 0.012, 0, 1)]); ir /= np.sqrt((ir ** 2).sum())
            w = sosfilt(butter(1, 160, 'high', fs=SR, output='sos'), self.send[c]); full = fftconvolve(w, ir); ring = np.zeros(self.n)
            for s in range(0, len(full), self.n): part = full[s:s + self.n]; ring[:len(part)] += part
            out[c] = self.dry[c] + self.wet * ring
        sos = butter(1, 38, 'high', fs=SR, output='sos'); out = np.array([sosfilt(sos, np.concatenate([x[-SR:], x]))[SR:] for x in out])
        out *= 0.105 / np.sqrt((out ** 2).mean()); peak = 0.86
        return np.where(np.abs(out) > 0.6, np.sign(out) * (0.6 + (peak - 0.6) * np.tanh((np.abs(out) - 0.6) / (peak - 0.6))), out)


def bars(first):
    """(bar number, chord, quiet?) for both halves."""
    a = first.split(); assert len(a) == 12, first
    return [(i, c, False) for i, c in enumerate(a)] + [(12 + i, c, True) for i, c in enumerate(LULLABY)]


# ------------------------------------------------------------------ the places
def courtyard():
    s = Song('courtyard', 1.9, 0.26)
    for i, c, q in bars('C G Am Em F C Dm G C G F C'):
        b = i * 4; g = 0.6 if q else 1; t = tones(c, 55, 5)
        for k, x in enumerate([0, 2, 3, 1, 4, 2, 3, 1]): s.note(harp, t[x], b + k * 0.5, 0.5, 0.17 * g, -0.35 + 0.10 * (k % 4))
        s.note(cello, bass(c), b, 3.8, 0.20 * g, 0.1, 0.5)
        for x in tones(c, 60, 3): s.note(pad, x, b, 4, 0.055, 0.0)
        if not q: s.put(wood(0.035, s.rng, 760), b + 1, 0.4); s.put(wood(0.028, s.rng, 940), b + 3, 0.4)
    m = 'E5:1 G5:1 A5:1 G5:1 | D5:2 G5:1 E5:1 | C5:1 D5:1 E5:1.5 D5:.5 | B4:3 r:1 | A4:1 C5:1 F5:1 E5:1 | G5:2 E5:1 C5:1 | D5:1 F5:1 A5:1 G5:1 | D5:3 G5:.5 A5:.5 | C6:1 A5:1 G5:1 E5:1 | D5:1 G5:1 B5:1 G5:1 | A5:1 G5:.5 E5:.5 D5:1 B4:1 | C5:4'
    s.line(koto, m, 0, 0.30, 0.15); s.line(flute, m, 0, 0.10, -0.1); return s


def elder():
    s = Song('elder', 3.4, 0.42)
    for i, c, q in bars('Am G F C Dm Am F E Am G F Am'):
        b = i * 4; g = 0.65 if q else 1; t = tones(c, 52, 6)
        for k, x in enumerate([0, 1, 2, 3, 4, 5, 4, 2]): s.note(harp, t[x], b + k * 0.5, 0.5, 0.15 * g, -0.4 + 0.11 * x)
        for x in tones(c, 57, 3): s.note(choir, x, b, 4, 0.10 * g, 0.2 if x % 2 else -0.2)
        s.note(cello, bass(c), b, 4, 0.18 * g, 0, 0.6)
        if i % 4 == 0: s.note(glass, tones(c, 81, 1)[0], b + 2, 2, 0.05, 0.5)
    s.line(flute, 'A4:2 E5:2 | D5:1.5 E5:.5 B4:2 | C5:2 A4:1 C5:1 | G4:4 | F5:2 D5:2 | E5:3 C5:1 | A4:1 C5:1 F5:1 E5:1 | E5:2 G#4:2 | A5:2 E5:2 | G5:1.5 D5:.5 B4:2 | C5:1 F5:1 E5:1 C5:1 | A4:4', 0, 0.26, 0.05); return s


def koi():
    s = Song('koi', 1.6, 0.24)
    for i, c, q in bars('Dm G C Am Dm G C C F G Em Am'):
        b = i * 4; g = 0.55 if q else 1; t = tones(c, 57, 3)
        for h in (0.5, 1.5, 2.5, 3.5): [s.note(shamisen, x, b + h, 0.4, 0.085 * g, 0.35) for x in t[:2 if h % 2 > 1 else 3]]
        s.note(harp, bass(c, 40), b, 1.5, 0.21 * g, -0.1, 0.4); s.note(harp, bass(c, 40) + 7, b + 2, 1.5, 0.16 * g, -0.1, 0.4)
        for x in tones(c, 60, 3): s.note(pad, x, b, 4, 0.050, -0.2)
        for h in range(8): s.put(shaker((0.05 if h % 2 else 0.028) * g, s.rng), b + h * 0.5, -0.45, 0.4)
        s.put(taiko(0.11 * g, s.rng, 70, 0.28), b, 0, 0.5); s.put(wood(0.05 * g, s.rng, 880), b + 1, 0.5); s.put(wood(0.05 * g, s.rng, 880), b + 2.5, 0.5); s.put(wood(0.04 * g, s.rng, 1180), b + 3, 0.5)
    s.line(koto, 'D5:.5 F5:.5 A5:1 G5:.5 F5:.5 D5:1 | G5:.5 A5:.5 B5:1 G5:1 D5:1 | E5:.5 G5:.5 C6:1 B5:.5 G5:.5 E5:1 | A5:1.5 G5:.5 E5:2 | D5:.5 F5:.5 A5:1 C6:.5 A5:.5 F5:1 | B5:1 A5:.5 G5:.5 D5:1 G5:1 | E5:1 G5:.5 E5:.5 D5:1 E5:1 | C5:3 r:1 | A5:1 C6:1 A5:.5 G5:.5 F5:1 | G5:1 B5:1 D6:1 B5:1 | G5:.5 E5:.5 B4:1 E5:1 G5:1 | A5:3 r:1', 0, 0.34, -0.12); return s


def tower():
    s = Song('tower', 2.0, 0.28)
    for i, c, q in bars('Am F C G Am F G E F G Am Am'):
        b = i * 4; g = 0.6 if q else 1; t = tones(c, 57, 6)
        for k in range(8): s.note(kalimba, t[[0, 2, 1, 3, 2, 4, 3, 5][k]], b + k * 0.5, 0.5, 0.20 * g, -0.45 + 0.13 * k)
        s.note(cello, bass(c), b, 1.8, 0.20 * g, 0, 0.4); s.note(cello, bass(c) + 7, b + 2, 1.8, 0.15 * g, 0, 0.4)
        for x in tones(c, 60, 3): s.note(pad, x, b, 4, 0.055, 0.2)
        s.put(taiko(0.15 * g, s.rng, 64, 0.35), b, 0, 0.6); s.put(taiko(0.09 * g, s.rng, 92, 0.2), b + 2.5, 0.2, 0.6)
        if i % 4 == 0: s.note(bell, tones(c, 69, 1)[0], b, 4, 0.10 * g, 0.3)
    s.line(shamisen, 'E5:1 A5:1 C6:1 B5:1 | A5:2 F5:1 A5:1 | G5:1 C6:1 E6:1 D6:1 | B5:3 r:1 | C6:1 B5:1 A5:1 E5:1 | F5:1 A5:1 C6:2 | D6:1 B5:1 G5:1 B5:1 | G#5:2 E5:2 | A5:1 C6:1 F6:1.5 E6:.5 | D6:1 B5:1 G5:1 D6:1 | C6:2 E6:1 B5:1 | A5:4', 0, 0.26, 0.1); return s


def falls():
    s = Song('falls', 2.8, 0.36)
    for i, c, q in bars('F C G Am F C G G Dm Am E Am'):
        b = i * 4; g = 0.55 if q else 1; t = tones(c, 55, 8)
        for k in range(16): x = [0, 2, 4, 6, 7, 5, 3, 1][k % 8]; s.note(harp, t[x], b + k * 0.25, 0.25, (0.105 if k % 4 else 0.14) * g, -0.6 + 0.17 * x)
        s.note(cello, bass(c), b, 4, 0.20 * g, 0, 0.5)
        for x in tones(c, 62, 3): s.note(pad, x, b, 4, 0.060, 0.15)
        if i % 2 == 0: s.note(glass, tones(c, 84, 1)[0], b + 1.5, 2, 0.045 * g, 0.6)
    m = 'A5:3 G5:1 | E5:3 G5:1 | D5:2 B5:2 | C6:2 A5:2 | A5:1 C6:1 F6:2 | E6:2 G5:2 | B5:1.5 A5:.5 G5:2 | D5:3 E5:1 | F5:2 A5:2 | E5:2 C6:2 | B5:2 G#5:2 | A5:4'
    s.line(strings, m, 0, 0.20, -0.1, -12); s.line(flute, m, 0, 0.17, 0.15); return s


def caves():
    s = Song('caves', 4.6, 0.60)
    for i, c, q in bars('Am Am F F Dm Dm E E F G Am Am'):
        b = i * 4; g = 0.7 if q else 1
        s.note(cello, bass(c, 33), b, 4, 0.17 * g, 0, 0.6); s.note(choir, tones(c, 57, 2)[1], b, 4, 0.10 * g, -0.3); s.note(choir, tones(c, 60, 2)[0], b, 4, 0.08 * g, 0.3)
        t = tones(c, 69, 4)
        for k, h in enumerate((0, 1.5, 3)): s.note(kalimba, t[(k + i) % 4], b + h, 1, 0.12 * g, [-0.6, 0.6, 0][k]); s.note(kalimba, t[(k + i) % 4], b + h + 0.75, 1, 0.05 * g, [0.6, -0.6, 0.3][k])
        for _ in range(2): s.put(drop(0.05, s.rng), b + s.rng.integers(0, 16) * 0.25, s.rng.uniform(-0.8, 0.8), 2.2)
        if i % 4 == 0: s.put(taiko(0.13 * g, s.rng, 46, 0.9), b, 0, 1.2)
    s.line(glass, 'A5:3 E6:1 | C6:4 | r:1 A5:1 C6:2 | F5:4 | D6:3 A5:1 | F5:4 | r:1 E5:1 G#5:1 B5:1 | E6:4 | C6:3 A5:1 | B5:3 G5:1 | A5:4 | r:4', 0, 0.22, 0.1); return s


def bamboo():
    s = Song('bamboo', 2.2, 0.32)
    for i, c, q in bars('Em Am Em Am G Am Em Em F G Am Am'):
        b = i * 4; g = 0.6 if q else 1; t = tones(c, 52, 5)
        for h, x in ((0, 0), (0.75, 2), (1.5, 3), (2, 1), (2.75, 4), (3.5, 2)): s.note(koto, t[x], b + h, 0.5, 0.19 * g, -0.3)
        s.note(cello, bass(c), b, 3.6, 0.17 * g, 0, 0.5)
        for x in tones(c, 59, 3): s.note(pad, x, b, 4, 0.050, 0.25)
        s.put(taiko(0.20 * g, s.rng, 60, 0.42), b, 0, 0.6); s.put(taiko(0.10 * g, s.rng, 84, 0.24), b + 1.5, 0.15, 0.6); s.put(taiko(0.13 * g, s.rng, 84, 0.24), b + 2.5, -0.15, 0.6)
        for h in (1, 3): s.put(wood(0.055 * g, s.rng, 620), b + h, 0.5)
    s.line(flute, 'E5:1.5 G5:.5 A5:2 | C6:1 A5:1 G5:.5 E5:.5 A5:1 | B5:2 G5:1 E5:1 | A5:4 | D6:1.5 B5:.5 G5:2 | C6:1 A5:1 E5:2 | G5:1 B5:.5 A5:.5 G5:1 E5:1 | E5:3 r:1 | A5:1 C6:1 F6:1 E6:1 | D6:1.5 B5:.5 G5:1 B5:1 | A5:2 E6:1 C6:1 | A5:4', 0, 0.27, 0.1); return s


def pillow():
    s = Song('pillow', 2.6, 0.34)
    for i, c, q in bars('C Am F G C Em F G F G C C'):
        b = i * 4; g = 0.6 if q else 1; t = tones(c, 60, 4)
        for h, x in ((0, 0), (1, 2), (1.5, 3), (2, 1), (3, 2), (3.5, 3)): s.note(kalimba, t[x], b + h, 0.5, 0.15 * g, 0.35 - 0.2 * x)
        s.note(harp, bass(c, 43), b, 3, 0.24 * g, 0, 0.6)
        for x in tones(c, 64, 3): s.note(choir, x, b, 4, 0.055 * g, 0.2 if x % 2 else -0.2)
        for x in tones(c, 55, 3): s.note(pad, x, b, 4, 0.055, 0)
    s.line(musicbox, 'G5:1 E5:.5 G5:.5 C6:2 | A5:1 E5:.5 A5:.5 C6:2 | A5:1 F5:.5 A5:.5 D6:1 C6:1 | B5:3 r:1 | E6:1 C6:.5 E6:.5 G5:2 | B5:1 G5:.5 B5:.5 E5:2 | A5:1 C6:1 F5:1 A5:1 | G5:2 D5:2 | A5:1 C6:1 F6:1 E6:1 | D6:1 B5:1 G5:1 B5:1 | C6:2 G5:1 E5:1 | C5:4', 0, 0.26, -0.05); return s


def moon():
    s = Song('moon', 3.0, 0.36)
    for i, c, q in bars('Am F Dm E Am C F E Dm F E Am'):
        b = i * 4; g = 0.6 if q else 1; t = tones(c, 57, 4)
        for k in range(8): s.note(harp, t[[0, 2, 3, 2, 1, 2, 3, 2][k]], b + k * 0.5, 0.5, 0.12 * g, 0.4)
        s.note(cello, bass(c), b, 4, 0.22 * g, 0, 0.5); s.note(cello, bass(c) + 12, b, 4, 0.10 * g, -0.1, 0.5)
        for x in t[:3]: s.note(strings, x, b, 4, 0.070 * g, -0.3 + 0.3 * (x % 3)); s.note(choir, x + 12, b, 4, 0.045 * g, 0.3 - 0.3 * (x % 3))
        s.put(taiko(0.24 * g, s.rng, 50, 0.7), b, 0, 0.8); s.put(taiko(0.13 * g, s.rng, 50, 0.5), b + 1.5, 0, 0.8); s.put(taiko(0.15 * g, s.rng, 72, 0.3), b + 3, 0.2, 0.8)
        if i % 4 == 0: s.note(bell, tones(c, 57, 1)[0], b, 4, 0.13 * g, -0.4)
    m = 'A4:2 C5:1 E5:1 | F5:3 E5:1 | D5:2 A4:1 D5:1 | E5:4 | A5:2 E5:1 A5:1 | G5:2 E5:2 | F5:1.5 E5:.5 C5:1 A4:1 | B4:4 | D5:1 E5:1 F5:1 A5:1 | C6:2 A5:1 F5:1 | E5:2 G#5:2 | A5:4'
    s.line(strings, m, 0, 0.24, 0.05); s.line(flute, m, 0, 0.11, 0.2); return s


def battle():
    """Only drums: comes in under any region while raiders are after the cat. 12 seconds."""
    s = Song('battle', 1.4, 0.22, int(16 * BEAT * SR))
    for bar in range(4):
        b = bar * 4
        for h, v, f in ((0, 0.42, 54), (0.75, 0.22, 54), (1.5, 0.30, 54), (2.5, 0.36, 54), (3.25, 0.20, 66), (3.5, 0.26, 66)): s.put(taiko(v, s.rng, f, 0.42), b + h, 0, 0.6)
        for k in range(16): s.put(taiko((0.13 if k % 4 == 2 else 0.06), s.rng, 190, 0.07), b + k * 0.25, 0.35, 0.5)
        for h in (1, 3): s.put(wood(0.10, s.rng, 700), b + h, -0.4)
        if bar == 3: [s.put(taiko(0.12 + 0.05 * k, s.rng, 84, 0.2), b + 3 + k * 0.25, -0.2, 0.6) for k in range(4)]
    return s


SONGS = dict(Region_Courtyard=courtyard, Region_Elder=elder, Region_Koi=koi, Region_Tower=tower, Region_Falls=falls, Region_Caves=caves, Region_Bamboo=bamboo, Region_Pillow=pillow, Region_Moon=moon, Layer_Battle=battle)


def render(job):
    name, folder = job; x = SONGS[name]().finish(); d = (np.clip(x.T, -1, 1) * 32767).astype('<i2')
    with wave.open(f'{folder}/{name}.wav', 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
    return f'{name}: {x.shape[1] / SR:.1f} s, level {np.sqrt((x ** 2).mean()):.3f}, peak {np.abs(x).max():.2f}, seam {np.abs(x[:, 0] - x[:, -1]).max():.4f}'


if __name__ == '__main__':
    with Pool(8) as p:
        for line in p.imap(render, [(n, sys.argv[1]) for n in SONGS]): print(line, flush=True)
