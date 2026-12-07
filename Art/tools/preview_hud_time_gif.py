# 장전 HUD 시각 전환 연출 미리보기 GIF (GameUI.UpdateTimeHud와 같은 식으로 그림)
# 결과: Art/compare/hud_time_transition.gif
# 순서: 01:00 → 02:00 → 03:00 → 04:00 (한 발씩) → Reloading 점 늘어남 → 01:00 튀어 오름
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Game", "Assets", "Resources", "UI", "hud_time")
OUT = os.path.join(ROOT, "Art", "compare", "hud_time_transition.gif")

SCALE = 2.0                       # GIF를 보기 좋게 HUD 크기의 2배로
TIME_H, RELOAD_H, DUR = 50 * SCALE, 44 * SCALE, 0.22
W, H = 520, 260
FPS = 50
BG = (34, 30, 40)

imgs = {h: Image.open(os.path.join(SRC, f"time_{h:02d}.png")).convert("RGBA") for h in range(1, 13)}
reload_img = Image.open(os.path.join(SRC, "reloading.png")).convert("RGBA")
dot_img = Image.open(os.path.join(SRC, "reloading_dot.png")).convert("RGBA")


def fit(img, h):
    return img.resize((max(1, round(img.width * h / img.height)), max(1, round(h))), Image.LANCZOS)


def out_back(u):
    return 1 + 2.2 * (u - 1) ** 3 + 1.2 * (u - 1) ** 2


def paste(canvas, img, cx, cy, sx, sy, alpha):
    if alpha <= 0.01 or sx <= 0 or sy <= 0:
        return
    w, h = max(1, round(img.width * sx)), max(1, round(img.height * sy))
    im = img.resize((w, h), Image.LANCZOS)
    if alpha < 1:
        a = im.getchannel("A").point(lambda v: int(v * alpha))
        im.putalpha(a)
    canvas.alpha_composite(im, (round(cx - w / 2), round(cy - h / 2)))


def time_frames(prev, cur, hold):
    frames = []
    inn, out = fit(imgs[cur], TIME_H), fit(imgs[prev], TIME_H) if prev else None
    n = int((DUR + hold) * FPS)
    for f in range(n):
        u = min(1, f / FPS / DUR)
        c = Image.new("RGBA", (W, H), BG + (255,))
        cx, cy = W / 2, H / 2
        if out is not None and u < 1:
            e = u * u
            paste(c, out, cx, cy - TIME_H * 0.6 * e, 1 + 0.08 * e, 1 - 0.5 * e, 1 - min(1, u * 1.6))
        b = out_back(u)
        paste(c, inn, cx, cy - (-TIME_H * 0.55 + TIME_H * 0.55 * b), 1, 0.55 + 0.45 * b, min(1, u * 2.2))
        frames.append(c)
    return frames


def reload_frames(sec):
    frames = []
    rw = fit(reload_img, RELOAD_H)
    dot = RELOAD_H * dot_img.height / reload_img.height
    d = fit(dot_img, dot)
    step = dot * 0.8
    total = rw.width + 4 * SCALE + step * 4 + dot
    x0 = W / 2 - total / 2
    for f in range(int(sec * FPS)):
        t = f / FPS
        c = Image.new("RGBA", (W, H), BG + (255,))
        c.alpha_composite(rw, (round(x0), round(H / 2 - rw.height / 2)))
        n = int(t * 6) % 6
        for k in range(n):
            px = x0 + rw.width + 4 * SCALE + dot / 2 + step * k
            py = H / 2 + RELOAD_H * 0.215
            c.alpha_composite(d, (round(px - d.width / 2), round(py - d.height / 2)))
        frames.append(c)
    return frames


def main():
    frames = []
    frames += time_frames(None, 1, 0.5)
    frames += time_frames(1, 2, 0.45)
    frames += time_frames(2, 3, 0.45)
    frames += time_frames(3, 4, 0.12)      # 빠르게 쏠 때
    frames += time_frames(4, 5, 0.12)
    frames += time_frames(5, 6, 0.5)
    frames += reload_frames(1.2)
    frames += time_frames(None, 1, 0.8)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    pal = [f.convert("RGB").quantize(colors=128, method=Image.MEDIANCUT, dither=Image.NONE) for f in frames]
    pal[0].save(OUT, save_all=True, append_images=pal[1:], duration=int(1000 / FPS), loop=0, optimize=False)
    print(OUT, len(frames), "frames")


if __name__ == "__main__":
    main()
