# 기억의 방 노드 아이콘: ChatGPT 그림(마젠타 바탕) → 바탕 빼기 · 여백 맞춰 256² (기존 icon_*.png와 같은 크기)
#   python Art/tools/ui_memory_icon_cut.py Art/source/memory/icon_7014_raw.png Game/Assets/Resources/UI/Memory/icon_7014.png
import sys
from PIL import Image

src, dst = sys.argv[1], sys.argv[2]
im = Image.open(src).convert("RGB")
w, h = im.size
px = im.load()
out = Image.new("RGBA", (w, h))
op = out.load()
for y in range(h):
    for x in range(w):
        r, g, b = px[x, y]
        m = min(r, b) - g                       # 마젠타 정도 (바탕 ≈ 245, 검정 외곽선 ≈ 0)
        a = 1.0 if m < 70 else 0.0 if m > 170 else 1 - (m - 70) / 100
        if 0 < a < 1:                           # 가장자리 마젠타 번짐 빼기
            k = min(r, b) - g
            r, b = max(0, int(r - k * (1 - a))), max(0, int(b - k * (1 - a)))
        op[x, y] = (r, g, b, int(a * 255))
bb = out.getbbox()
out = out.crop(bb)
side = int(max(out.size) / 0.9)                 # 기존 아이콘처럼 가장자리 여백 약 5%
canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
canvas.alpha_composite(out, ((side - out.width) // 2, (side - out.height) // 2))
canvas = canvas.resize((256, 256), Image.LANCZOS)
canvas.save(dst)
print(dst, canvas.size)
