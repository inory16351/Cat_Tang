# 장전 HUD 위 '현재 시각' · 'Reloading' 타이포 이미지 굽기 (2026-12-02 사용자: 글 대신 타이포그래피 이미지, 금빛 앤틱, 03:00 표기)
# 결과: Game/Assets/Resources/UI/hud_time/time_01.png ~ time_12.png · reloading.png · reloading_dot.png
# 모양: 금빛 세로 그라데이션 채움 + 위쪽 빛 · 아래쪽 그늘 (양각) + 짙은 갈색 외곽선(맨 바깥, 장전 HUD 테두리와 같게) + 오른쪽 아래 그림자
# 2026-12-02 사용자: 바깥 금 테 빼고 HUD 그림자 · 비네트에 맞춤 → backdrop.png = 글자 뒤 은은한 어두운 타원 비네트
# 글꼴: Black Han Sans (게임 글꼴, OFL) — 꼬리 없는 굵은 고딕 (2026-12-02 사용자: 세리프 말고 꼬리 없는 폰트)
# 실행: python Art/tools/ui_bake_hud_time.py
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Game", "Assets", "Resources", "UI", "hud_time")
FONT = os.path.join(ROOT, "Game", "Assets", "Resources", "Fonts", "BlackHanSans-Regular.ttf")

SS = 2                    # 크게 그린 뒤 줄여서 테두리를 매끈하게
SIZE = 132 * SS           # 글자 크기 (줄인 뒤 높이 약 120px)
RIM = 0                   # 바깥 금 테 없음 (HUD처럼 짙은 외곽선이 맨 바깥)
LINE = 12 * SS            # 짙은 갈색 외곽선 두께
PAD = 26 * SS

GOLD_TOP = (255, 246, 205)
GOLD_MID = (244, 196, 84)
GOLD_LOW = (168, 98, 22)
OUTLINE = (43, 22, 8)
RIM_COL = (222, 168, 70)


def mask_text(text, font, stroke=0):
    l, t, r, b = font.getbbox(text, stroke_width=stroke)
    w, h = r - l + PAD * 2, b - t + PAD * 2
    return w, h, (PAD - l, PAD - t)


def gradient(w, h, top, bottom_band):
    """위 → 가운데 → 아래 세 색 세로 그라데이션 (글자 높이 기준 band = (y0, y1))"""
    y0, y1 = bottom_band
    g = Image.new("RGB", (w, h))
    px = g.load()
    for y in range(h):
        u = min(1, max(0, (y - y0) / max(1, (y1 - y0))))
        if u < 0.48:
            k = u / 0.48
            c = tuple(int(GOLD_TOP[i] + (GOLD_MID[i] - GOLD_TOP[i]) * k) for i in range(3))
        else:
            k = (u - 0.48) / 0.52
            c = tuple(int(GOLD_MID[i] + (GOLD_LOW[i] - GOLD_MID[i]) * k) for i in range(3))
        for x in range(w):
            px[x, y] = c
    return g


def bake(text, path, tracking=0):
    font = ImageFont.truetype(FONT, SIZE)
    w, h, org = mask_text(text, font, RIM + LINE)
    w += tracking * len(text)

    def draw_mask(stroke):
        m = Image.new("L", (w, h), 0)
        d = ImageDraw.Draw(m)
        if tracking == 0:
            d.text(org, text, font=font, fill=255, stroke_width=stroke, stroke_fill=255)
        else:
            x = org[0]
            for ch in text:
                d.text((x, org[1]), ch, font=font, fill=255, stroke_width=stroke, stroke_fill=255)
                x += font.getlength(ch) + tracking
        return m

    fill = draw_mask(0)
    line = draw_mask(LINE)
    rim = draw_mask(LINE + RIM)

    bb = fill.getbbox()
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    # 그림자 (바깥 테 모양을 아래로 내려 흐림)
    sh = rim.filter(ImageFilter.GaussianBlur(2.5 * SS))       # HUD 그림자처럼 오른쪽 아래로 또렷하게
    sh_layer = Image.new("RGBA", (w, h), (13, 8, 20, 0))
    sh_layer.putalpha(sh.point(lambda v: int(v * 0.8)))
    img.alpha_composite(sh_layer, (6 * SS, 7 * SS))

    # 바깥 금 테 (RIM > 0일 때만)
    if RIM > 0:
      rim_col = gradient(w, h, None, (bb[1] - RIM, bb[3] + RIM)).point(lambda v: v)
      rim_layer = Image.new("RGBA", (w, h))
      rim_layer.paste(Image.blend(rim_col, Image.new("RGB", (w, h), RIM_COL), 0.55), (0, 0))
      rim_layer.putalpha(rim)
      img.alpha_composite(rim_layer)

    # 짙은 갈색 외곽선
    ol = Image.new("RGBA", (w, h), OUTLINE + (0,))
    ol.putalpha(line)
    img.alpha_composite(ol)

    # 금빛 채움
    g = gradient(w, h, None, (bb[1], bb[3]))
    fl = Image.new("RGBA", (w, h))
    fl.paste(g, (0, 0))
    fl.putalpha(fill)
    img.alpha_composite(fl)

    # 양각: 위쪽 가장자리 빛 · 아래쪽 가장자리 그늘 (채움 안쪽만)
    off = 4 * SS
    down = ImageChops.offset(fill, 0, off)
    up = ImageChops.offset(fill, 0, -off)
    hi = ImageChops.subtract(fill, down).filter(ImageFilter.GaussianBlur(1.2 * SS))
    lo = ImageChops.subtract(fill, up).filter(ImageFilter.GaussianBlur(1.2 * SS))
    hi = ImageChops.multiply(hi, fill)
    lo = ImageChops.multiply(lo, fill)
    hl = Image.new("RGBA", (w, h), (255, 252, 235, 0)); hl.putalpha(hi.point(lambda v: int(v * 0.85)))
    sl = Image.new("RGBA", (w, h), (90, 45, 8, 0)); sl.putalpha(lo.point(lambda v: int(v * 0.6)))
    img.alpha_composite(hl)
    img.alpha_composite(sl)

    # 가운데 가로 광택 띠 (금속 느낌)
    band = Image.new("L", (w, h), 0)
    bd = ImageDraw.Draw(band)
    cy = bb[1] + (bb[3] - bb[1]) * 0.36
    bd.rectangle([0, cy - 3 * SS, w, cy + 3 * SS], fill=110)
    band = ImageChops.multiply(band.filter(ImageFilter.GaussianBlur(3 * SS)), fill)
    gl = Image.new("RGBA", (w, h), (255, 255, 240, 0)); gl.putalpha(band)
    img.alpha_composite(gl)

    img = img.crop(img.getbbox())
    img = img.resize((img.width // SS, img.height // SS), Image.LANCZOS)
    img.save(path)
    print(path, img.size)


def bake_backdrop(path, w=640, h=200):
    """글자 뒤 비네트: 가운데가 가장 짙고 가장자리로 사라지는 납작한 타원 (밝은 바닥 위에서도 글자가 떠 보이지 않게)"""
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()
    for y in range(h):
        for x in range(w):
            dx, dy = (x - w / 2) / (w / 2), (y - h / 2) / (h / 2)
            r = (dx * dx + dy * dy) ** 0.5
            a = max(0.0, 1 - r) ** 1.7 * 0.62
            px[x, y] = (18, 10, 14, int(a * 255))
    img.save(path)
    print(path, img.size)


def main():
    os.makedirs(OUT, exist_ok=True)
    for h in range(1, 13):
        bake(f"{h:02d}:00", os.path.join(OUT, f"time_{h:02d}.png"))
    bake("Reloading", os.path.join(OUT, "reloading.png"))
    bake(".", os.path.join(OUT, "reloading_dot.png"))
    bake_backdrop(os.path.join(OUT, "backdrop.png"))


if __name__ == "__main__":
    main()
