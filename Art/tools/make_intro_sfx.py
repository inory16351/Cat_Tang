#!/usr/bin/env python3
"""보스 등장 효과음(intro_*) 8개를 새로 만듦 (2026-12-24: 귀가 아프다는 의견).
예전 파일은 생성에 실패해 처음부터 끝까지 최대 음량 잡음이었음. 게임에 있는 소리 + 합성한 저음으로 만들고 2~6kHz를 깎음.
실행: python3 Art/tools/make_intro_sfx.py   (ffmpeg · numpy 필요, 같은 이름의 .ogg를 덮어씀)"""
import os, subprocess, numpy as np
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Game/Assets/Resources/Audio/Sfx/")
SR = 48000
rng = np.random.default_rng(1159)
T = lambda s: np.arange(int(s * SR)) / SR

def filt(x, lo=0, hi=20000, k=4):
    f = np.fft.rfftfreq(len(x) * 2, 1 / SR); g = 1 / np.sqrt(1 + (f / hi) ** (2 * k))
    if lo: g = g / np.sqrt(1 + (lo / np.maximum(f, 1)) ** (2 * k))
    return np.fft.irfft(np.fft.rfft(x, len(x) * 2) * g)[:len(x)]

def load(n, hi=20000, pitch=1.0):
    p = next(D + n + e for e in (".ogg", ".wav") if os.path.exists(D + n + e))
    x = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", p, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout, np.float32).astype(float)
    if pitch != 1: x = np.interp(np.arange(0, len(x), pitch), np.arange(len(x)), x)
    return filt(x / np.abs(x).max(), 0, hi)

def mix(dur, *parts):
    y = np.zeros(int(dur * SR))
    for t, x, v in parts:
        i = int(t * SR); x = x[:max(0, len(y) - i)]; y[i:i + len(x)] += x * v
    return y

def drop(dur, f0, f1, decay):                          # 저음 '쿵': 음이 내려가며 사라짐
    t = T(dur); f = f1 + (f0 - f1) * np.exp(-t * 9); return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / decay) * np.minimum(1, t / .004)

def sweep(dur, freqs, env):                            # 바람 소리: 지나가는 대역 잡음
    n = rng.standard_normal(int(dur * SR)); y = np.zeros(len(n)); w = 2048; h = w // 2; win = np.hanning(w); f = np.fft.rfftfreq(w, 1 / SR)
    for i in range(0, len(n) - w, h):
        c = np.interp(i / len(n), np.linspace(0, 1, len(freqs)), freqs)
        y[i:i + w] += np.fft.irfft(np.fft.rfft(n[i:i + w] * win) * np.exp(-(np.log(np.maximum(f, 1) / c) / .45) ** 2)) * win
    return y / np.abs(y).max() * env(np.linspace(0, 1, len(y)))

def pluck(f, dur, damp=.996):                          # 기타 줄 (Karplus-Strong)
    n = int(SR / f); buf = filt(rng.uniform(-1, 1, n), 0, 2600); out = np.empty(int(dur * SR))
    for i in range(0, len(out), n):
        m = min(n, len(out) - i); out[i:i + m] = buf[:m]; buf = damp * .5 * (buf + np.roll(buf, 1))
    return out

def chord(dur, fs, hi, att, rel, vib=0):               # 낮은 관악 · 합창 느낌의 화음
    t = T(dur); y = sum(np.sin(2 * np.pi * f * h * t * d + vib * np.sin(2 * np.pi * 4.6 * t + j)) / h for j, f in enumerate(fs) for h in range(1, 7) for d in (1, 1.003))
    return filt(y / np.abs(y).max(), 0, hi) * np.minimum(1, t / att) * np.clip((dur - t) / rel, 0, 1) ** 1.5

def aweight_max(y):                                    # 사람 귀 기준 가장 큰 순간 (50ms)
    f = np.fft.rfftfreq(len(y), 1 / SR); f2 = f * f
    a = 1.26 * 12194 ** 2 * f2 ** 2 / ((f2 + 20.6 ** 2) * np.sqrt((f2 + 107.7 ** 2) * (f2 + 737.9 ** 2)) * (f2 + 12194 ** 2))
    z = np.fft.irfft(np.fft.rfft(y) * a, len(y)); return 20 * np.log10(np.sqrt(np.convolve(z * z, np.ones(2400) / 2400, "same").max()) + 1e-9)

def save(name, y, target):
    y = y - y.mean(); n = int(.05 * SR); y[-n:] *= np.linspace(1, 0, n); y = y * 10 ** ((target - aweight_max(y)) / 20)
    pk = np.abs(y).max()
    if pk > .7: y = np.tanh(y / .7) * .7               # 저음 꼭대기만 부드럽게 눌러 찢어지지 않게
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-ac", "2", "-c:a", "libvorbis", "-q:a", "6", D + name + ".ogg"], input=y.astype(np.float32).tobytes(), check=True)
    print(f"{name}: {len(y)/SR:.2f}s 귀 기준 {aweight_max(y):.1f} dB, 최고 {20*np.log10(np.abs(y).max()):.1f} dBFS")

if __name__ == "__main__":
    tick = load("e4_tick_1", 4500)
    save("intro_impact", mix(1.6, (0, drop(1.6, 95, 40, .42), 1), (0, load("explosion_1", 1500), .8), (0, load("e_slam_1", 2200), .6), (.03, tick, .12)), -18)
    ticks = [(1.7 * (1 - (1 - i / 9) ** 1.6), tick, .1 + .02 * i) for i in range(9)]
    save("intro_riser", mix(1.8, (0, sweep(1.8, [180, 300, 850], lambda u: u ** 1.8 * np.clip((1 - u) / .06, 0, 1)), 1), (0, chord(1.8, [55, 82.4], 400, 1.5, .15), .5), *ticks), -22)
    save("intro_whoosh_1", mix(.6, (0, sweep(.55, [350, 1100, 420], lambda u: np.sin(np.pi * u) ** 2), 1)), -23)
    save("intro_whoosh_2", mix(.6, (0, sweep(.5, [900, 600, 260], lambda u: np.sin(np.pi * u ** .8) ** 2), 1)), -23)
    save("intro_stinger_1", mix(2.2, *[(i * .035, pluck(f, 2.1), .7) for i, f in enumerate((82.4, 123.5, 164.8, 196, 246.9))], (0, load("e4_clank", 2200), .15), (0, drop(1, 80, 41, .3), .6)), -19)
    save("intro_stinger_2", mix(2.2, (.02, chord(1.9, [98, 116.5, 146.8, 196], 900, .09, .9), 1), (.05, load("e_steam", 1500), .2), (0, load("e_slam_2", 1800), .6)), -19)
    save("intro_stinger_5", mix(2.8, (0, load("e5b_bell", 1300, .72), .8), (.1, chord(2.6, [73.4, 110, 146.8, 174.6], 800, .7, 1.1, .25), .8), (0, drop(2, 70, 36.7, .6), .7)), -19)
    g = load("e4m_glitch_1", 3000)[:int(.8 * SR)]; save("intro_glitch", g * np.clip((.8 - np.arange(len(g)) / SR) / .3, 0, 1), -20)
