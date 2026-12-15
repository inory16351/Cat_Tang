# 육중한 리볼버 총소리 (2026-12-16 사용자: 총 쏘는 효과음 훨씬 무겁게 — 육중한 리볼버 느낌이 약함)
#   audio_revolver_shot.py(11-30판)의 후속. 그 판은 에너지 75%가 20~80Hz 사인이라 노트북 · 일반 스피커에선
#   거의 안 들려 가볍게 느껴졌음 → 들리는 대역을 채움:
#   ① 공이 딸깍  ② 파열 크랙 (예전 원본 shot_N 앞부분 + 1~5kHz 노이즈 버스트)
#   ③ 노이즈 폭발 (110~2600Hz, 두 단계 감쇠)  ④ 저역 폭압 (180Hz 이하 노이즈 + 28ms 60Hz 펀치)
#   ⑥ 금속 잔향 (비조화 사인 — 실린더 · 총열 울림, 짧게)  — 1차판의 음정 있는 몸통 · 붐 사인은 북처럼 들려 뺌
#   ⑦ 서부 협곡 메아리 3번 (고역을 깎아 점점 작게)  → 강한 포화 · 압축 → 피크 −1dBFS
#   "C:/Project/audio-studio-mcp/.venv/Scripts/python.exe" -I Art/tools/audio_revolver_heavy.py
#   입력: Art/audio/old_shot/shot_N.ogg   출력: Game/Assets/Resources/Audio/Sfx/shot_1~3.wav (직전 판은 Art/audio/old_shot/v2_shot_N.wav로 보관)
import os, shutil
import numpy as np, soundfile as sf

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SFX = os.path.join(ROOT, "Game", "Assets", "Resources", "Audio", "Sfx")
OLD = os.path.join(ROOT, "Art", "audio", "old_shot")
SR = 48000
# 층별 음량 (저역 비중 · 평균 음량을 보며 맞춤)
G = dict(crack=1.3, burst=1.6, blast=1.8, low=0.9, ring=0.1, verb=0.3)


def load(p):
    x, sr = sf.read(p)
    x = (x.mean(1) if x.ndim > 1 else x).astype(np.float64)
    if sr != SR:
        t = np.arange(int(len(x) * SR / sr)) / SR
        x = np.interp(t, np.arange(len(x)) / sr, x)
    return x


def biquad(x, kind, f0, q=0.707):
    # RBJ 쿡북 2차 필터 (audio-studio venv에 scipy가 없어 직접)
    w = 2 * np.pi * f0 / SR; c, al = np.cos(w), np.sin(w) / (2 * q)
    if kind == "lowpass": b = [(1 - c) / 2, 1 - c, (1 - c) / 2]
    elif kind == "highpass": b = [(1 + c) / 2, -(1 + c), (1 + c) / 2]
    else: b = [al, 0, -al]                                   # bandpass (피크 0dB)
    a0, a1, a2 = 1 + al, -2 * c, 1 - al
    b0, b1, b2 = (v / a0 for v in b); a1 /= a0; a2 /= a0
    y = np.empty_like(x); x1 = x2 = y1 = y2 = 0.0
    for i, v in enumerate(x):
        o = b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, v, y1, o; y[i] = o
    return y


def filt(x, kind, f, order=2):
    if kind == "bandpass":                                   # 넓은 대역 = 고역 통과 → 저역 통과
        return filt(filt(x, "highpass", f[0], order), "lowpass", f[1], order)
    for _ in range(max(1, order // 2)): x = biquad(x, kind, f)
    return x


def norm(x, peak=1.0):
    m = np.abs(x).max()
    return x * (peak / m) if m > 0 else x


def place(buf, x, at, gain):
    i = int(at * SR); n = min(len(x), len(buf) - i)
    if n <= 0: return
    x = x[:n].copy(); f = min(n, int(0.04 * SR))
    x[-f:] *= np.cos(np.linspace(0, np.pi / 2, f)) ** 2     # 층 끝을 부드럽게 (끊기면 '딱' 잡음 → 메아리로 반복됨)
    buf[i:i + n] += x * gain


def env(n, attack, decay):
    t = np.arange(n) / SR
    return np.minimum(1, t / max(attack, 1e-5)) * np.exp(-t / decay)


def compress(x, thresh=0.2, ratio=4.0, att=0.004, rel=0.15):
    a_a, a_r = np.exp(-1 / (att * SR)), np.exp(-1 / (rel * SR))
    g = np.ones_like(x); e = 0.0
    for i, v in enumerate(np.abs(x)):
        e = a_a * e + (1 - a_a) * v if v > e else a_r * e + (1 - a_r) * v
        if e > thresh: g[i] = (thresh + (e - thresh) / ratio) / e
    return x * g


def make(k, crack, rng):
    L = int(1.25 * SR)
    out = np.zeros(L)
    pitch = [1.0, 0.93, 1.07][k]
    t0 = 0.010
    # ① 공이 딸깍
    n = int(0.003 * SR)
    place(out, norm(filt(rng.standard_normal(n) * env(n, 0, 0.0006), "highpass", 3000)), 0.0, 0.12)
    # ② 크랙: 원본 피크 앞 2ms부터 45ms + 노이즈 버스트
    pi = int(np.abs(crack).argmax()); s = max(0, pi - int(0.002 * SR))
    cr = crack[s:s + int(0.045 * SR)].copy(); cr *= np.linspace(1, 0, len(cr)) ** 1.5
    n = int(0.05 * SR)
    burst = filt(rng.standard_normal(n), "bandpass", [900, 5200]) * env(n, 0.0004, 0.009)
    place(out, norm(cr), t0, G["crack"]); place(out, norm(burst), t0, G["burst"])
    # ③ 몸통: 가슴을 치는 중저역
    # 2026-12-16 2차: 음높이 있는 사인(320→160 · 95→48Hz)이 북처럼 들림 → 저역도 전부 노이즈로.
    #   총소리 = 음정 없는 폭발. 무게는 노이즈 폭발의 두께와 긴 잔향에서 옴
    n = int(0.45 * SR)
    blast = filt(rng.standard_normal(n), "bandpass", [110 * pitch, 2600 * pitch])
    blast *= env(n, 0.0003, 0.016) + 0.3 * env(n, 0.002, 0.075 + 0.015 * k)
    place(out, norm(blast), t0, G["blast"])
    # ④ 저역 폭압: 180Hz 이하 노이즈 (음정 없음) + 아주 짧은 60Hz 펀치 (울리기 전에 끝남)
    n = int(0.5 * SR)
    low = filt(rng.standard_normal(n), "lowpass", 180 * pitch, 4) * env(n, 0.0015, 0.1)
    punch = np.sin(2 * np.pi * 60 * pitch * np.arange(n) / SR) * env(n, 0.001, 0.028)
    place(out, norm(low) + norm(punch) * 0.35, t0, G["low"])
    # ⑥ 금속 잔향: 비조화 부분음
    n = int(0.5 * SR); t = np.arange(n) / SR
    ring = sum(a * np.sin(2 * np.pi * f * pitch * t + rng.uniform(0, 6.3)) * np.exp(-t / d)
               for f, a, d in [(1870, 1, .045), (2930, .7, .035), (4410, .5, .025), (6120, .3, .018)])
    place(out, norm(ring * env(n, 0.002, 1e9)), t0 + 0.006, G["ring"])
    # ⑦ 협곡 메아리: 고역을 깎아 세 번
    dry = out.copy()
    for at, lp, g in [(0.14, 2400, 0.30), (0.31, 1500, 0.17), (0.55, 900, 0.09)]:
        place(out, filt(dry, "lowpass", lp), at + 0.012 * k, g)
    # 잔향 꼬리: 감쇠 노이즈 컨볼루션 (짧은 실외 반사)
    n = int(0.9 * SR)
    ir = filt(rng.standard_normal(n), "bandpass", [140, 3200]) * env(n, 0.012, 0.22)
    wet = np.convolve(dry, norm(ir))[:L]
    out += norm(wet) * G["verb"]
    # 압축 → 포화로 첫 피크를 깎음 (평균 음량 ↑, Unity가 피크 기준으로 정규화하므로 밀도가 곧 무게)
    out = filt(out, "highpass", 30)
    out = norm(compress(norm(out)))
    out = np.tanh(out * 4.0) / np.tanh(4.0)
    out = norm(out, 10 ** (-1 / 20))
    fade = int(0.2 * SR); out[-fade:] *= np.linspace(1, 0, fade)
    return out


def main():
    rng = np.random.default_rng(1159)
    for k in range(3):
        p = os.path.join(SFX, f"shot_{k + 1}.wav")
        keep = os.path.join(OLD, f"v2_shot_{k + 1}.wav")
        if os.path.exists(p) and not os.path.exists(keep): shutil.copy(p, keep)
        y = make(k, load(os.path.join(OLD, f"shot_{k + 1}.ogg")), rng)
        sf.write(p, y.astype(np.float32), SR, subtype="PCM_16")
        print("WROTE", p, f"{len(y) / SR:.2f}s")


if __name__ == "__main__":
    main()
