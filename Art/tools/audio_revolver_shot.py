# 고양이 리볼버 총소리 (2026-11-30 사용자: 더 리볼버의 감각이 느껴지는 소리 — 지금 효과음이 맥빠짐)
#   예전 shot_1~3 = 짧고 가는 '딱' 소리 (고음 65% · 저음 4% · 0.2초에 사라짐) → 겹쳐 만들기:
#   ① 공이 딸깍 (짧은 금속 클릭, 아주 작게)  ② 날카로운 크랙 (예전 shot_N의 앞부분 = 빠른 어택)
#   ③ 묵직한 붐 (120→45Hz로 떨어지는 사인 + 저역 노이즈)  ④ 금속 울림 · 꼬리 (Stable Audio 3 후보의 피크 뒤 부분)
#   ⑤ 나무 건물에 튕기는 짧은 메아리 (110ms 뒤, 고역을 깎아 작게)  → 살짝 포화 · 피크 −1dBFS · 짧은 페이드
#   "C:/Project/audio-studio-mcp/.venv/Scripts/python.exe" -I Art/tools/audio_revolver_shot.py
#   입력: old/shot_N.ogg (원본 보관) + C:/Project/audio-studio-mcp/outputs/revolver_shot_v3.wav (꼬리)
#   출력: Game/Assets/Resources/Audio/Sfx/shot_1~3.wav (세 벌 = 음높이 · 붐 길이를 조금씩 다르게, Sfx가 번갈아 씀)
import os, sys
import numpy as np, soundfile as sf

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SFX = os.path.join(ROOT, "Game", "Assets", "Resources", "Audio", "Sfx")
OLD = os.path.join(ROOT, "Art", "audio", "old_shot")
TAIL = r"C:/Project/audio-studio-mcp/outputs/revolver_shot_v3.wav"
SR = 48000


def mono(x):
    return x.mean(1) if x.ndim > 1 else x


def load(p):
    x, sr = sf.read(p)
    x = mono(x).astype(np.float64)
    if sr != SR:                                  # 선형 보간 리샘플 (짧은 효과음이라 충분)
        t = np.arange(int(len(x) * SR / sr)) / SR
        x = np.interp(t, np.arange(len(x)) / sr, x)
    return x


def onepole_lp(x, fc):
    a = np.exp(-2 * np.pi * fc / SR); y = np.zeros_like(x); s = 0.0
    for i, v in enumerate(x):
        s = (1 - a) * v + a * s; y[i] = s
    return y


def onepole_hp(x, fc):
    return x - onepole_lp(x, fc)


def norm(x, peak=1.0):
    m = np.abs(x).max()
    return x * (peak / m) if m > 0 else x


def place(buf, x, at, gain):
    i = int(at * SR); n = min(len(x), len(buf) - i)
    if n > 0: buf[i:i + n] += x[:n] * gain


def make(k, crack, tail, rng):
    L = int(0.9 * SR)
    out = np.zeros(L)
    pitch = [1.0, 0.94, 1.06][k]
    t0 = 0.012                                      # 공이 클릭 뒤 발사 (12ms — 쏘는 느낌은 그대로)
    # ① 공이 딸깍
    n = int(0.0025 * SR)
    click = onepole_hp(rng.standard_normal(n) * np.exp(-np.arange(n) / (0.0006 * SR)), 3500)
    place(out, norm(click), 0.0, 0.10)
    # ② 크랙: 예전 소리의 피크 앞 3ms부터 60ms
    pi = int(np.abs(crack).argmax()); s = max(0, pi - int(0.003 * SR))
    cr = crack[s:s + int(0.06 * SR)].copy()
    cr *= np.minimum(1, np.linspace(1.6, 0, len(cr)))   # 뒤를 빨리 줄임
    place(out, norm(cr), t0, 1.2)
    # ③ 붐
    tt = np.arange(int(0.45 * SR)) / SR
    f = (45 + (120 - 45) * np.exp(-tt / 0.03)) * pitch
    ph = 2 * np.pi * np.cumsum(f) / SR
    dec = [0.17, 0.2, 0.15][k]
    boom = np.sin(ph) * np.exp(-tt / dec) * np.minimum(1, tt / 0.002)
    rumble = onepole_lp(onepole_lp(rng.standard_normal(len(tt)), 260), 260) * np.exp(-tt / 0.09)
    place(out, norm(boom) * 0.9 + norm(rumble) * 0.45, t0, 0.75)
    # ④ 금속 울림 · 꼬리: 후보의 피크 뒤 0.5초, 저역은 붐이 맡으니 깎음
    ti = int(np.abs(tail).argmax())
    tl = onepole_hp(tail[ti:ti + int(0.5 * SR)], 180)
    tl *= np.exp(-np.arange(len(tl)) / (0.16 * SR)) * np.minimum(1, np.arange(len(tl)) / (0.004 * SR))
    place(out, norm(tl), t0 + 0.004, 0.42)
    # ⑤ 메아리
    dry = out.copy()
    place(out, onepole_lp(dry, 2200), 0.11 + 0.01 * k, 0.22)
    place(out, onepole_lp(dry, 1400), 0.23 + 0.015 * k, 0.09)
    # 살짝 포화 (펀치) → 피크 −1dBFS → 끝 페이드
    out = np.tanh(out * 1.3) / np.tanh(1.3)
    out = norm(out, 10 ** (-4 / 20))          # 예전 소리와 비슷한 크기로 (다른 효과음을 덮지 않게)
    fade = int(0.12 * SR); out[-fade:] *= np.linspace(1, 0, fade)
    return out


def main():
    rng = np.random.default_rng(1159)
    tail = load(TAIL)
    os.makedirs(OLD, exist_ok=True)
    for k in range(3):
        src = os.path.join(OLD, f"shot_{k + 1}.ogg")
        if not os.path.exists(src):
            print("원본 없음:", src); sys.exit(1)
        y = make(k, load(src), tail, rng)
        p = os.path.join(SFX, f"shot_{k + 1}.wav")
        sf.write(p, y.astype(np.float32), SR, subtype="PCM_16")
        print("WROTE", p, f"{len(y) / SR:.2f}s")


if __name__ == "__main__":
    main()
