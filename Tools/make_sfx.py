"""Builds every combat and movement sound of Arpeggio from scratch (numpy + scipy, no samples).

Taiko, koto, steel, air and glass are modelled one by one, tuned to the lullaby's scale (C D E G A)
and placed in the same small wooden hall, so that blows sound like part of the music.

    python Tools/make_sfx.py            writes Assets/Resources/Sfx/*.wav
"""
import os, sys
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io import wavfile

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Sfx")
C, D, E, G, A = 261.626, 293.665, 329.628, 391.995, 440.0
SCALE = [C, D, E, G, A]


def rng(seed): return np.random.default_rng(seed)
def T(sec): return np.arange(int(SR * sec)) / SR
def noise(sec, seed): return rng(seed).standard_normal(int(SR * sec))


def band(x, lo=None, hi=None, order=2):
    if lo and hi: s = butter(order, [lo, hi], "bandpass", fs=SR, output="sos")
    elif lo: s = butter(order, lo, "highpass", fs=SR, output="sos")
    else: s = butter(order, hi, "lowpass", fs=SR, output="sos")
    return sosfilt(s, x)


def env(sec, attack, decay, power=1.0):
    t = T(sec); a = np.clip(t / max(attack, 1e-4), 0, 1); a = a * a * (3 - 2 * a)
    return a * np.exp(-np.maximum(t - attack, 0) / decay) ** power


def mix(sec, *parts):
    """parts: (signal, start seconds, gain)"""
    out = np.zeros(int(SR * sec))
    for sig, at, g in parts:
        i = int(SR * at); n = min(len(sig), len(out) - i)
        if n <= 0: continue
        part = sig[:n] * g; f = min(n // 3, int(SR * 0.035)); part[-f:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, f)); out[i:i + n] += part  # no part may end with a click
    return out


def sweep_noise(sec, seed, f0, f1, f2, q=1.6, peak=0.45):
    """Air moved by a blade: noise through a band that rises and falls (state variable filter)."""
    x = noise(sec, seed); n = len(x); u = np.arange(n) / n
    f = np.where(u < peak, f0 * (f1 / f0) ** (u / peak), f1 * (f2 / f1) ** ((u - peak) / (1 - peak)))
    k = 2 * np.sin(np.pi * np.clip(f, 40, 9000) / SR); damp = 1 / q
    low = bandv = 0.0; out = np.empty(n)
    for i in range(n):
        low += k[i] * bandv; high = x[i] - low - damp * bandv; bandv += k[i] * high; out[i] = bandv
    return band(out, hi=6500, order=1)


def koto(freq, sec=1.4, seed=1, bright=0.5, pick=0.13, decay=0.9965):
    """Plucked silk string (Karplus-Strong with a pick position, a tuned delay and a wooden body)."""
    n = int(SR * sec); period = SR / freq - 0.5; N = int(period); frac = period - N
    ex = rng(seed).uniform(-1, 1, N); ex = band(np.tile(ex, 3), hi=1500 + 7500 * bright, order=1)[N:2 * N]
    p = max(1, int(N * pick)); ex = ex - np.roll(ex, p); ex -= ex.mean(); ex /= np.abs(ex).max()
    buf = np.zeros(n + N + 2); buf[:N] = ex
    d = decay ** (220.0 / freq)
    for i in range(N, n):
        a = buf[i - N] * (1 - frac) + buf[i - N - 1] * frac if i > N else buf[0]
        b = buf[i - N - 1] * (1 - frac) + buf[i - N - 2] * frac if i > N + 1 else a
        buf[i] = d * (0.5 * (a + b))
    s = buf[:n]; body = band(s, 180, 520) * 0.7 + band(s, 900, 1900) * 0.25
    s = s + body; s *= np.clip(np.arange(n)[::-1] / (0.05 * SR), 0, 1)
    click = band(noise(0.012, seed + 9), 1800, 7000) * env(0.012, 0.0005, 0.003) * 0.22
    s[:len(click)] += click
    return s / np.abs(s).max()


def taiko(freq=78, sec=1.0, seed=3, tight=1.0, stick=0.5):
    """Drum skin: membrane modes with a falling pitch, plus the stick on the head."""
    t = T(sec); out = np.zeros_like(t)
    for ratio, g, dec in [(1, 1, .34), (1.594, .5, .19), (2.136, .32, .14), (2.296, .2, .11), (2.653, .16, .09), (2.918, .12, .07), (3.6, .08, .05)]:
        f = freq * ratio * (1 + 0.55 * np.exp(-t / 0.022)); out += g * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / (dec * tight))
    out *= np.clip(t / 0.0012, 0, 1)
    hit = band(noise(0.05, seed), 500, 3800) * env(0.05, 0.0006, 0.009) * stick; out[:len(hit)] += hit
    return np.tanh(out * 1.15) / 1.0


def steel(freq, sec=0.9, seed=5, hard=1.0, decay=0.30):
    """Struck blade or plate: stretched, slightly split partials that die at their own speed."""
    t = T(sec); r = rng(seed); out = np.zeros_like(t)
    for k, ratio in enumerate([1, 1.506, 2.0, 2.756, 3.41, 4.07, 5.404, 6.79, 8.21, 9.62]):
        f = freq * ratio * (1 + r.uniform(-.004, .004))
        if f > 15000: break
        g = (0.9 ** k) * r.uniform(.5, 1) / (1 + 0.16 * k); dec = decay / (1 + 0.42 * k)
        out += g * (np.sin(2 * np.pi * f * t + r.uniform(0, 6)) + 0.6 * np.sin(2 * np.pi * f * 1.0035 * t)) * np.exp(-t / dec)
    out *= np.clip(t / 0.0006, 0, 1); hit = band(noise(0.03, seed + 1), 2500, 11000) * env(0.03, 0.0004, 0.005) * hard
    out[:len(hit)] += hit
    return out / np.abs(out).max()


def glass(freq, sec=1.2, decay=0.35, attack=0.002):
    t = T(sec); out = np.zeros_like(t)
    for ratio, g, d in [(1, 1, 1), (2.0, .34, .7), (2.99, .20, .45), (4.17, .11, .3), (5.43, .06, .2)]: out += g * np.sin(2 * np.pi * freq * ratio * t) * np.exp(-t / (decay * d))
    return out * np.clip(t / attack, 0, 1) / 1.5


def breath(freq, sec, seed, vib=5.2):
    """Shakuhachi: a tone that sits inside its own air."""
    t = T(sec); f = freq * (1 + 0.012 * np.sin(2 * np.pi * vib * t) * np.clip(t / 0.12, 0, 1) - 0.05 * np.exp(-t / 0.03)); ph = 2 * np.pi * np.cumsum(f) / SR
    tone = np.sin(ph) + 0.28 * np.sin(2 * ph) + 0.10 * np.sin(3 * ph); air = band(noise(sec, seed), freq * .8, freq * 3.2) * 0.55
    return tone * 0.6 + air


def debris(sec, seed, count=26, lo=900, hi=5200):
    r = rng(seed); out = np.zeros(int(SR * sec))
    for _ in range(count):
        at = r.exponential(sec * 0.22); d = r.uniform(.006, .03)
        if at + d * 5 >= sec: continue
        f = r.uniform(lo, hi); g = band(r.standard_normal(int(SR * d * 5)), f * .8, f * 1.25) * env(d * 5, .0008, d) * r.uniform(.2, 1) * np.exp(-at / (sec * .4)); i = int(at * SR); out[i:i + len(g)] += g[:len(out) - i]
    return out / max(1e-6, np.abs(out).max())


def shamisen(freq, sec=1.4, seed=1):
    """A silk string struck with the big plectrum: skin, slap and the buzz of the sawari."""
    k = koto(freq, sec, seed, .95, .07, .9955); buzz = band(np.tanh(k * 5), 1400, 6000); buzz /= np.abs(buzz).max(); t = T(sec)[:len(k)]
    slap = taiko(205, .16, seed + 3, .35, 1.0); x = k + buzz * .30 * np.exp(-t / .28); x[:len(slap)] += slap * .55
    return x / np.abs(x).max()


def blade(sec, freq, seed, ring=1.2):
    """A sword that leaves or enters its sheath: steel rubbing on wood, and the blade that begins to sing."""
    n, m = int(SR * sec), int(SR * (sec + ring)); u = np.linspace(0, 1, n); rub = sweep_noise(sec, seed, freq * .9, freq * 2.2, freq * 3.2, 1.3, .8)[:n]; grain = .72 + .28 * np.sin(2 * np.pi * 63 * sec * u ** 1.3)
    rub = rub / np.abs(rub).max() * u ** 1.4 * grain * np.clip((1 - u) / .04, 0, 1); t = np.arange(m) / SR; song = np.zeros(m); r = rng(seed + 1)
    for k, ratio in enumerate([1, 1.483, 2.09, 2.76, 3.52, 4.41]):
        if freq * ratio > 14000: break
        song += np.sin(2 * np.pi * freq * ratio * t + r.uniform(0, 6)) * (1 + .3 * np.sin(2 * np.pi * (4 + k) * t)) * .78 ** k * np.where(t < sec, (t / sec) ** 3, np.exp(-(t - sec) / (.42 / (1 + .3 * k))))
    out = song / np.abs(song).max() * .55; out[:n] += rub * .8
    return out / np.abs(out).max()


def oak(freq, seed, d=.012):
    """Two blocks of oak on a board."""
    x = np.sin(2 * np.pi * freq * T(.12)) * env(.12, .0004, d) + .55 * np.sin(2 * np.pi * freq * 1.83 * T(.12)) * env(.12, .0004, d * .6) + .5 * band(noise(.12, seed), 1000, 6000) * env(.12, .0004, .005) + .5 * taiko(190, .12, seed + 1, .25, .4)
    return x / np.abs(x).max()


def hall(sec, seed, dark):
    t = T(sec); x = noise(sec, seed) * np.exp(-t * 6.9 / sec) * np.clip(t / 0.004, 0, 1); x = band(x, 160, dark, 1)
    r = rng(seed + 50)
    for _ in range(7): i = int(r.uniform(.006, .045) * SR); x[i] += r.uniform(-1, 1) * 5
    return x / np.sqrt((x ** 2).sum())


ROOM = {False: (hall(0.9, 101, 5200), hall(0.9, 202, 5200)), True: (hall(1.9, 303, 4200), hall(1.9, 404, 4200))}
REPORT = []


def save(name, x, wet=0.16, big=False, peak=0.80, width=0.0, tail=0.6, low=45):
    """Room, gentle glue, clean ends, 16 bit stereo."""
    x = band(np.concatenate([x, np.zeros(int(SR * (tail + (0.7 if big else 0))))]), lo=low)
    x = x / np.abs(x).max(); ch = []
    for k in range(2):
        w = fftconvolve(x, ROOM[big][k])[:len(x)]; s = x + w * wet * 2.2
        if width: d = int(SR * 0.011 * width * (k + .3)); s = s + np.concatenate([np.zeros(d), x[:len(x) - d]]) * 0.25
        ch.append(s)
    y = np.stack(ch, 1); y = np.tanh(y / np.abs(y).max() * 1.35); y = y / np.abs(y).max() * peak
    loud = np.abs(y).max(1) > 0.0012; last = len(loud) - np.argmax(loud[::-1]); y = y[:min(len(y), last + 400)]
    f = min(len(y), int(SR * 0.03)); y[-f:] *= np.linspace(1, 0, f)[:, None]
    os.makedirs(OUT, exist_ok=True); wavfile.write(os.path.join(OUT, name + ".wav"), SR, (y * 32767).astype(np.int16)); REPORT.append((name, y))


def build():
    # ---- the cat's sword: air first, a hint of steel behind it
    for i, (sec, f0, f1, f2) in enumerate([(.24, 500, 3300, 900), (.22, 620, 3900, 1100), (.31, 380, 3000, 560)]):
        a = sweep_noise(sec, 10 + i, f0, f1, f2, 1.5, .42) * np.sin(np.pi * np.linspace(0, 1, int(SR * sec))) ** 1.6; a /= np.abs(a).max()
        lowair = band(noise(sec, 40 + i), 150, 620) * np.sin(np.pi * np.linspace(0, 1, int(SR * sec))) ** 2; lowair /= np.abs(lowair).max()
        save(f"slash_{i}", mix(.6, (a, 0, .9), (lowair, 0, .28), (steel([G, A, E][i] * 8, .5, 60 + i, .1, .16), sec * .38, .055)), .10, tail=.3, peak=.62)
    # ---- blows that land: skin, cloth and a small drum. The note on top is played separately, so that it can climb.
    for i in range(4):
        cut = band(noise(.09, 70 + i), 1300, 7500) * env(.09, .0008, .014); cut /= np.abs(cut).max(); thud = taiko([118, 104, 126, 111][i], .4, 80 + i, .45, .35)
        crunch = band(noise(.14, 90 + i), 300, 1500) * env(.14, .002, .03); crunch /= np.abs(crunch).max()
        save(f"hit_{i}", mix(.5, (cut, 0, .55), (thud, .003, .85), (crunch, .004, .38)), .09, tail=.25, peak=.78)
    heavy = mix(.9, (taiko(74, .9, 120, .8, .6), 0, 1), (band(noise(.16, 121), 700, 6000) * env(.16, .0008, .026), 0, .30), (steel(A * 2, .6, 122, .4, .2), .004, .10)); save("hit_heavy", heavy, .16, peak=.86)
    # ---- koto notes for combos, bells for the bright moments
    for i, f in enumerate(SCALE): save(f"koto_{i}", koto(f * 2, 1.3, 130 + i, .55), .20, tail=.4, peak=.62)
    for i, f in enumerate(SCALE): save(f"echo_{i}", mix(.8, (glass(f * 4, .7, .16), 0, .8), (glass(f * 8, .4, .07), .02, .22)), .26, tail=.4, peak=.45)
    save("crit", mix(1.7, (koto(A * 2, 1.4, 141, .8), 0, .7), (koto(C * 4, 1.3, 142, .8), .035, .7), (koto(E * 4, 1.3, 143, .8), .07, .75), (glass(A * 8, .9, .22), .07, .20), (taiko(96, .5, 144, .5, .5), 0, .6)), .26, True, .76)
    # ---- a raider lets go of the silence: low drum, then the air opens upwards
    for i, (a, b, c) in enumerate([(A, C * 2, E * 2), (G, D * 2, G * 2), (E, A, C * 2)]):
        rise = sweep_noise(.7, 150 + i, 300, 2600, 5200, 1.1, .7) * np.linspace(0, 1, int(SR * .7)) ** .6 * np.linspace(1, 0, int(SR * .7)) ** 1.3; rise /= np.abs(rise).max()
        save(f"fall_{i}", mix(1.9, (taiko(66, 1.0, 160 + i, 1, .5), 0, 1), (rise, .05, .20), (koto(a * 2, 1.4, 170 + i, .5), .05, .34), (koto(b * 2, 1.4, 180 + i, .5), .14, .34), (koto(c * 2, 1.4, 190 + i, .5), .23, .36), (glass(c * 4, 1.0, .3), .24, .10)), .28, True, .84)
    # ---- steel
    for i, f in enumerate([E * 2, D * 2, G * 2]): save(f"block_{i}", mix(.9, (steel(f, .8, 200 + i, 1.0, .22), 0, .8), (taiko(150, .25, 205 + i, .3, .6), 0, .45)), .18, peak=.70)
    save("break", mix(1.6, (steel(A, 1.2, 210, 1.0, .40), 0, .55), (debris(.9, 211, 44, 1800, 9000), .01, .40), (taiko(62, 1.0, 212, 1, .7), 0, 1), (koto(A * 2, 1.2, 213, .7), .06, .30), (koto(E * 2, 1.2, 214, .7), .10, .30)), .26, True, .88)
    save("deflect", mix(1.2, (steel(A * 4, .9, 220, .9, .30), 0, .55), (glass(E * 8, .8, .22), .01, .30), (koto(E * 4, 1.0, 221, .8), .02, .55), (taiko(140, .25, 222, .35, .5), 0, .45)), .24, True, .76)
    # ---- the cat's skills
    d = sweep_noise(.42, 230, 420, 2600, 700, 1.3, .30) * np.sin(np.pi * np.linspace(0, 1, int(SR * .42)) ** .7) ** 1.4; d /= np.abs(d).max(); b = breath(A * 2, .40, 231) * env(.40, .03, .11)
    save("dash", mix(.7, (d, 0, .85), (b / np.abs(b).max(), 0, .22), (band(noise(.3, 232), 90, 260) * env(.3, .01, .07) * 3, 0, .30)), .16, peak=.66)
    up = np.sin(2 * np.pi * np.cumsum(np.linspace(E * 2, A * 4, int(SR * .22))) / SR) * env(.22, .01, .07)
    save("arc", mix(1.2, (koto(A * 2, 1.1, 240, .9), 0, .75), (koto(E * 4, .9, 241, .9), .03, .45), (up, 0, .16), (sweep_noise(.35, 242, 900, 5200, 2600, 1.4, .3) * env(.35, .01, .09) * .5, 0, .5)), .24, True, .66)
    save("smash", mix(2.0, (taiko(52, 1.4, 250, 1.35, .8), 0, 1.0), (taiko(104, .6, 251, .7, .5), .004, .40), *[(koto(f, 1.6, 252 + i, .7, .1, .998), .012 * i, .34) for i, f in enumerate([A / 2, E, A, C * 2, E * 2, A * 2])], (debris(.7, 260, 24, 600, 3000), .03, .14)), .28, True, .92, low=32)
    # ---- movement
    save("jump", mix(.4, (sweep_noise(.16, 270, 300, 1300, 700, 1.0, .4) * env(.16, .015, .05), 0, .5), (koto(E * 2, .5, 271, .25), 0, .30)), .12, tail=.3, peak=.36)
    save("jump_2", mix(.6, (sweep_noise(.22, 272, 500, 2600, 1300, 1.2, .4) * env(.22, .02, .07), 0, .5), (koto(A * 2, .6, 273, .4), 0, .34), (koto(E * 4, .6, 274, .4), .05, .30)), .18, tail=.3, peak=.44)
    save("land", mix(.3, (taiko(92, .22, 280, .3, .12), 0, .8), (band(noise(.12, 281), 300, 1700) * env(.12, .003, .025), 0, .45)), .07, tail=.2, peak=.40)
    for i in range(4): save(f"step_{i}", mix(.16, (band(noise(.09, 290 + i), 500 + 90 * i, 2600) * env(.09, .004, .016), 0, .7), (taiko(120 + 9 * i, .1, 295 + i, .2, .05), 0, .35)), .05, tail=.12, peak=.20)
    # ---- raiders
    k = band(noise(.05, 300), 1100, 3200) * env(.05, .0004, .006); wood = np.sin(2 * np.pi * 1180 * T(.12)) * env(.12, .0005, .018) + .5 * np.sin(2 * np.pi * 1980 * T(.12)) * env(.12, .0005, .011); k /= np.abs(k).max()
    save("alert", mix(.5, (wood, 0, .8), (k, 0, .4), (wood, .11, 1), (k, .11, .5)), .22, tail=.4, peak=.50)   # hyoshigi, the wooden clappers of the theatre
    for name, f, sec, s in [("ready", A * 2, .42, 310), ("ready_low", A / 2, .62, 311)]:
        u = np.linspace(0, 1, int(SR * sec)); sh = sum(np.sin(2 * np.pi * f * r * T(sec)[:len(u)]) * g for r, g in [(1, 1), (1.5, .5), (2.01, .4), (3.01, .2)]); air = sweep_noise(sec, s, f, f * 3, f * 5, 1.2, .8)
        x = (sh * .30 + air / np.abs(air).max() * .55) * u ** 2.2 * np.clip((1 - u) / .06, 0, 1); save(name, x, .10, tail=.25, peak=.46)
    for i, (f0, f1, f2, sec) in enumerate([(300, 1900, 420, .26), (420, 2500, 600, .20)]):
        a = sweep_noise(sec, 320 + i, f0, f1, f2, 1.3, .4) * np.sin(np.pi * np.linspace(0, 1, int(SR * sec))) ** 1.4; save(f"raider_{i}", mix(.4, (a / np.abs(a).max(), 0, .9), (steel(D * 6, .35, 325 + i, .1, .1), sec * .4, .06)), .10, tail=.25, peak=.60)
    save("slam", mix(1.7, (taiko(46, 1.4, 330, 1.2, .9), 0, 1), (debris(1.0, 331, 60, 300, 2600), .01, .42), (band(noise(.4, 332), 80, 480) * env(.4, .002, .09) * 2.5, 0, .45), (steel(D, .6, 333, .5, .15), 0, .14)), .22, True, .92, low=32)
    save("bow", mix(.7, (koto(D, .5, 340, .75, .3, .985), 0, .75), (sweep_noise(.28, 341, 700, 3600, 1800, 1.5, .25) * env(.28, .004, .07) * .6, .005, .75), (wood[:2000], 0, .18)), .12, tail=.3, peak=.62)
    save("arrow_hit", mix(.4, (taiko(170, .18, 350, .25, .9), 0, .8), (band(noise(.05, 351), 900, 4200) * env(.05, .0006, .009), 0, .45)), .10, tail=.2, peak=.52)
    # ---- the hollow dragon: a throat of rubbing low tones, shaped by three openings, over a chest like a big drum
    def roar(sec, seed):
        r = rng(seed); t = T(sec); n = len(t); wob = np.interp(t, np.linspace(0, sec, 40), r.uniform(-1, 1, 40)); f = np.interp(t, [0, .18, .7, sec], [52, 88, 70, 34]) * (1 + .05 * wob); ph = 2 * np.pi * np.cumsum(f) / SR
        voice = sum(np.sin(k * ph + r.uniform(0, 6)) / k ** .7 for k in range(1, 26)); rough = .55 + .45 * np.sin(2 * np.pi * np.cumsum(23 + 6 * wob) / SR) ** 2; voice = voice * rough + .9 * noise(sec, seed + 1)[:n] * rough
        open_ = np.interp(t, [0, .2, .8, sec], [.3, 1, .8, .2]); y = band(voice, 150, 420) * 1.0 + band(voice, 480, 900) * .8 * open_ + band(voice, 1100, 2100) * .5 * open_ ** 2 + band(voice, 40, 140) * 1.2
        return y / np.abs(y).max() * np.interp(t, [0, .10, .55, sec * .8, sec], [0, 1, .85, .30, 0])
    save("roar", mix(2.4, (np.tanh(roar(2.1, 500) * 2.2), 0, .95), (roar(1.9, 503), .05, .5), (taiko(41, 1.4, 505, 1.3, .1), .02, .7), (sweep_noise(1.6, 506, 300, 900, 200, 1.0, .3) * env(1.6, .12, .5), 0, .35)), .30, True, .92, low=30)
    clack = np.sin(2 * np.pi * 820 * T(.09)) * env(.09, .0004, .012) + .6 * np.sin(2 * np.pi * 1510 * T(.09)) * env(.09, .0004, .008)
    save("snap", mix(.6, (clack, 0, .9), (clack, .016, .6), (taiko(120, .3, 510, .4, 1.0), 0, .9), (band(noise(.08, 511), 700, 3800) * env(.08, .0005, .012), 0, .7)), .14, tail=.3, peak=.72)
    # ---- stakes that break: many short cracks of dry wood, one gust, one drum
    r = rng(520); cracks = [(np.sin(2 * np.pi * h * T(.10)) * env(.10, .0004, d) + .5 * band(noise(.10, 530 + i), 500, 3500) * env(.10, .0004, d * .7), at, g) for i, (h, d, at, g) in enumerate(zip(r.uniform(260, 1100, 22), r.uniform(.006, .022, 22), np.sort(r.beta(1.1, 3.2, 22)) * .8, r.uniform(.3, .9, 22)))]
    save("splinter", mix(1.8, (taiko(66, 1.0, 521, 1, .8), 0, 1), *cracks, (sweep_noise(.5, 522, 500, 3200, 900, 1.2, .25) * env(.5, .02, .14), 0, .8), (debris(1.1, 523, 40, 250, 1500), .12, .40)), .22, True, .90, low=36)
    # ---- the great drum of the caves, the wheel of wood under it, a lever with its rope, and the five sounding boards of the bridge
    for i, f in enumerate([55, 65.4, 82.4]): save(f"taiko_{i}", mix(2.2, (taiko(f, 1.7, 540 + i, 1.35, .75), 0, 1), (taiko(f * 2, .6, 545 + i, .7, .3), .003, .30), (band(noise(.05, 548 + i), 900, 4200) * env(.05, .0005, .008), 0, .30)), .34, True, .92, low=32)
    r = rng(560); t = T(1.0); knocks = [(taiko(r.uniform(60, 96), .22, 561 + i, .35, .25), .085 * i + r.uniform(0, .03), r.uniform(.35, .9)) for i in range(10)]; low = band(noise(1.0, 575), 45, 240) * 4 * np.sin(np.pi * t) ** .7; grit = band(noise(1.0, 576), 300, 1300) * np.sin(np.pi * t) * (.4 + .6 * np.abs(np.sin(2 * np.pi * 5.5 * t)))
    save("rumble", mix(1.2, (low / np.abs(low).max(), 0, .8), (grit / np.abs(grit).max(), 0, .16), *knocks), .16, tail=.3, peak=.60, low=36)
    clicks = [(np.sin(2 * np.pi * h * T(.05)) * env(.05, .0004, .007) + .4 * band(noise(.05, 580 + i), 900, 5000) * env(.05, .0004, .006), .045 * i + .002 * i * i, .55) for i, h in enumerate(np.linspace(620, 980, 9))]
    save("lever", mix(1.6, *clicks, (taiko(88, .5, 590, .7, 1.0), .42, 1), (sweep_noise(.9, 591, 250, 900, 400, 1.2, .4) * env(.9, .05, .30), .40, .6)), .22, tail=.5, peak=.74)
    for i, f in enumerate(SCALE):
        t = T(1.1); bar = sum(g * np.sin(2 * np.pi * f * 2 * m * t) * np.exp(-t / d) for m, g, d in [(1, 1, .26), (3.93, .34, .07), (9.2, .12, .025)]) * np.clip(t / .0015, 0, 1); save(f"board_{i}", mix(1.3, (bar, 0, .9), (taiko(140 + 12 * i, .16, 595 + i, .25, .8), 0, .35)), .24, tail=.45, peak=.66)
    # ---- the cat is hurt: a muffled drum and two strings that rub against each other
    save("hurt", mix(1.0, (taiko(70, .7, 360, .7, .4), 0, 1), (koto(E, .8, 361, .30, .2, .992), .004, .34), (koto(E * 1.0595, .8, 362, .30, .2, .992), .010, .30), (band(noise(.12, 363), 400, 2400) * env(.12, .001, .024), 0, .24)), .16, peak=.80)
    # ---- the old master's one stroke: a scene of its own, from the first shiver to the string that ends it
    t = T(11.5); up = np.clip(t / 1.2, 0, 1) * (.42 + .58 * np.clip(t / 8.2, 0, 1) ** 1.5); low = sum(g * np.sin(2 * np.pi * f * t + 1.1 * np.sin(2 * np.pi * v * t)) for f, g, v in [(55, 1, .11), (82.41, .55, .17), (110.4, .30, .23), (164.8, .12, .31)]); bow = band(noise(11.5, 600), 110, 420) * 1.1
    late = np.clip((t - 3.4) / 5, 0, 1) ** 1.7; high = (np.sin(2 * np.pi * 659.3 * t + .5 * np.sin(2 * np.pi * 5.1 * t)) + .8 * np.sin(2 * np.pi * 698.5 * t + .5 * np.sin(2 * np.pi * 5.7 * t))) * (.62 + .38 * np.sin(2 * np.pi * 8.5 * t)) * late
    lone = breath(E, 2.2, 601, 4.4) * env(2.2, .35, .75); beats = [(at, .55 + .045 * i) for i, at in enumerate([.55, .86, 2.95, 3.26, 4.45, 4.74, 5.75, 6.00, 6.85, 7.08, 7.75, 8.30, 8.78, 9.20, 9.58, 9.92])]
    save("strike_bed", mix(11.5, (low / np.abs(low).max() * up, 0, .62), (bow / np.abs(bow).max() * up, 0, .16), (high / np.abs(high).max(), 0, .085), (lone / np.abs(lone).max(), .25, .20), *[(taiko(47, .8, 602 + i, .8, .06), at, g) for i, (at, g) in enumerate(beats)]), .20, True, .74, low=30)
    f = sweep_noise(.62, 620, 1500, 900, 300, 1.2, .25)[:int(SR * .62)] * np.linspace(.15, 1, int(SR * .62)) ** 1.5 * (.6 + .4 * np.sin(2 * np.pi * 17 * T(.62))); save("strike_drop", mix(.7, (f / np.abs(f).max(), 0, .9)), .14, tail=.2, peak=.52)
    r = rng(630); tiles = [(sum(np.sin(2 * np.pi * h * q * T(.14)) * env(.14, .0004, d / q) * g for q, g in [(1, 1), (2.41, .5), (4.3, .22)]), at, g) for h, d, at, g in zip(r.uniform(620, 1500, 13), r.uniform(.012, .034, 13), [0, .012, .03, .045, .07, .10, .13, .17, .23, .52, .66, .76, .83], [.6, .5, .55, .4, .42, .34, .30, .24, .2, .26, .20, .15, .11])]
    save("strike_tiles", mix(1.3, (taiko(72, .7, 631, .7, .5), 0, .95), *tiles), .22, True, .74)
    save("strike_draw", mix(1.2, (blade(.26, 1900, 640, .9), 0, .8), (taiko(60, .7, 641, .7, .1), .24, .45)), .22, True, .56)
    save("strike_floor", mix(.9, (taiko(56, .8, 650, .9, .7), 0, 1), (debris(.5, 651, 18, 500, 2600), .01, .22), (band(noise(.2, 652), 200, 1200) * env(.2, .003, .05), 0, .25)), .20, True, .78, low=34)
    save("strike_run", mix(.9, *[(oak(860 + 60 * (i % 2), 660 + i), at, .45 + .06 * i) for i, at in enumerate([0, .085, .162, .232, .296, .354, .405])], (oak(760, 670, .02), .45, 1.0), (taiko(84, .4, 671, .5, .8), .45, .7)), .24, True, .72)
    s = sweep_noise(.5, 680, 380, 2300, 800, 1.2, .4) * np.sin(np.pi * np.linspace(0, 1, int(SR * .5))) ** 1.3; save("strike_leap", mix(.6, (s / np.abs(s).max(), 0, .9), (band(noise(.4, 681), 80, 260) * env(.4, .03, .1) * 3, 0, .3)), .14, tail=.25, peak=.60)
    # Time stands still for 0.89 s: one string, the blade in the light, and all the air drawn in towards the cut.
    n = int(SR * .89); u = np.linspace(0, 1, n); suck = sweep_noise(.89, 690, 240, 2400, 5200, 1.1, .85)[:n]; suck = suck / np.abs(suck).max() * u ** 3.2; back = steel(A * 4, .89, 691, 0, .34)[:n][::-1] * u ** 1.5; deep = np.sin(2 * np.pi * np.cumsum(np.linspace(41, 74, n)) / SR) * u ** 2
    save("strike_hold", mix(.89, (shamisen(A / 2, .85, 692), 0, .85), (shamisen(E, .7, 693), .012, .35), (blade(.20, 2350, 694, .6), .05, .62), (suck, 0, .55), (back, 0, .38), (deep, 0, .45)), .16, tail=.05, peak=.80)
    # The cut: air that tears, steel, a drum below hearing, and then only the blade that goes on singing.
    t = T(1.3); sub = np.sin(2 * np.pi * np.cumsum(31 + 78 * np.exp(-t / .07)) / SR) * np.exp(-t / .38) * np.clip(t / .002, 0, 1); tear = band(noise(.22, 700), 2200, 13000) * env(.22, .0006, .034); tear /= np.abs(tear).max(); air = sweep_noise(.5, 701, 5200, 2600, 500, 1.1, .10) * env(.5, .004, .11); air /= np.abs(air).max()
    ring = steel(E * 8, 3.6, 702, 0, 2.1) * np.clip(T(3.6) / .03, 0, 1); ring2 = glass(A * 8, 3.4, 1.3, .02) + .5 * glass(E * 8 * 1.004, 3.4, 1.1, .02)
    save("strike_cut", mix(4.2, (tear, 0, 1.0), (air, .006, .65), (steel(A * 4, 1.4, 703, 1.0, .42), .004, .62), (steel(D * 4, .7, 704, .6, .14), .002, .32), (sub, 0, 1.05), (taiko(50, 1.4, 705, 1.1, .9), .004, .75), (ring, .05, .15), (ring2, .06, .09)), .30, True, .95, width=.6, low=28)
    n = int(SR * .56); u = np.linspace(0, 1, n); slide = sweep_noise(.56, 710, 6200, 4200, 2300, 1.4, .3)[:n]; slide = slide / np.abs(slide).max() * np.sin(np.pi * u ** .8) ** .8 * (.7 + .3 * np.sin(2 * np.pi * 41 * u ** .7))
    save("strike_sheathe", mix(1.3, (slide, 0, .30), (oak(1240, 711, .009), .60, .95), (steel(D * 8, .5, 712, .4, .12), .602, .26), (taiko(150, .2, 713, .3, .4), .602, .4)), .24, True, .62)
    save("strike_end", mix(2.6, (taiko(49, 1.6, 720, 1.2, .5), 0, .9), (shamisen(C / 2, 2.0, 721), .02, .62), (koto(C, 2.2, 722, .5, .13, .998), .05, .42), (koto(G, 2.0, 723, .5, .13, .998), .11, .26), (koto(C * 2, 2.0, 724, .5, .13, .998), .17, .26), (glass(C * 8, 1.6, .7), .2, .07)), .32, True, .80, low=32)
    # ---- small rewards
    save("gate", mix(3.2, *[(koto(f, 1.9, 380 + i, .6, .13, .998), .14 * i, .5) for i, f in enumerate([C, E, G, A, C * 2, E * 2])], (taiko(58, 1.2, 389, 1.2, .5), 0, .55), (glass(C * 8, 1.6, .6), .72, .16)), .34, True, .76)
    save("victory", mix(4.4, *[(koto(f, 2.3, 390 + i, .6, .13, .998), .15 * i, .5) for i, f in enumerate([C, E, G, A, C * 2, E * 2, G * 2, C * 4])], *[(taiko(58, 1.2, 400 + i, 1.2, .5), t, .55) for i, t in enumerate([0, .6, 1.05])], (glass(C * 8, 2.0, .8), 1.05, .16)), .36, True, .80)


build()
print(f"{'name':12} {'sec':>5} {'peak':>5} {'rms':>6} {'first ms':>8} {'bright Hz':>9}")
for n, y in REPORT:
    m = y.mean(1); f = np.abs(np.fft.rfft(m)); hz = np.fft.rfftfreq(len(m), 1 / SR); on = np.argmax(np.abs(m) > .1 * np.abs(m).max()) / SR * 1000
    loud = m[np.abs(m) > .02 * np.abs(m).max()]
    print(f"{n:12} {len(y)/SR:5.2f} {np.abs(y).max():5.2f} {20*np.log10(np.sqrt((loud**2).mean())):6.1f} {on:8.1f} {(f*hz).sum()/f.sum():9.0f}")
if "--plot" in sys.argv:
    import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
    cols = 7; rows = -(-len(REPORT) // cols); fig, ax = plt.subplots(rows, cols, figsize=(cols * 2.6, rows * 1.9)); ax = ax.ravel()
    for a in ax: a.axis("off")
    for a, (n, y) in zip(ax, REPORT): a.specgram(y.mean(1), NFFT=1024, Fs=SR, noverlap=768, vmin=-130, vmax=-40, cmap="magma"); a.set_ylim(0, 10000); a.set_title(f"{n} {len(y)/SR:.2f}s", fontsize=8)
    plt.tight_layout(); plt.savefig(sys.argv[sys.argv.index("--plot") + 1], dpi=70)
