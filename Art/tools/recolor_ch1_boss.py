# 1장 보스 · 중간보스 텍스처 색 정리 (2026-12-28): 셰이더 색 바꾸기는 갈색 · 금색까지 얼룩지게 해서 끄고, 텍스처에서 바꿈
#   빨강 천 → 보라, 자줏빛 어두운 몸 → 차가운 남보라, 탁한 갈색 쇠 → 금색. 원본은 git 기록에 있음. 실행: python3 Art/tools/recolor_ch1_boss.py <원본 폴더> <출력 폴더>
import sys, numpy as np
from PIL import Image
def hsv(a):
    mx, mn = a.max(-1), a.min(-1); d = mx - mn + 1e-9; r, g, b = a[..., 0], a[..., 1], a[..., 2]
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) / 6; return h, d / (mx + 1e-9), mx
def rgb(h, s, v):
    k = (np.stack([5 + h * 6, 3 + h * 6, 1 + h * 6], -1)) % 6; return v[..., None] * (1 - s[..., None] * np.clip(np.minimum(k, 4 - k), 0, 1))
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
for n in ('Ch1_MidBoss', 'Ch1_Boss'):
    a = np.asarray(Image.open(f'{sys.argv[1]}/{n}_basecolor.jpg').convert('RGB')).astype(np.float32) / 255; h, s, v = hsv(a); dh = np.abs((h - .97 + .5) % 1 - .5); warm = np.abs(h - .10)
    red = (1 - ss(.045, .075, dh)) * ss(.52, .66, s); dark = (1 - ss(.17, .20, np.abs((h - .87 + .5) % 1 - .5))) * (1 - ss(.38, .46, v)) * ss(.06, .14, s); brown = (1 - ss(.05, .075, warm)) * ss(.45, .6, s) * (1 - ss(.62, .78, v))
    out = a; mix = lambda o, w, c: o + (c - o) * w[..., None]
    out = mix(out, red, rgb(np.full_like(h, .735), np.clip(s * .44, 0, 1), np.clip(v * 1.0, 0, 1)))
    out = mix(out, dark * (1 - red), rgb(np.full_like(h, .70), np.clip(.30 + s * .12, 0, 1), np.clip(v * 1.15, 0, 1)))
    out = mix(out, brown * (1 - red), rgb(np.full_like(h, .115), np.clip(s * .98, 0, 1), np.clip(v * 1.28 + .05, 0, .85)))
    Image.fromarray((np.clip(out, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{sys.argv[2]}/{n}_basecolor.jpg', quality=93, subsampling=0); print(n)
