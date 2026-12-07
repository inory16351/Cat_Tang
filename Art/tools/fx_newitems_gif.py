# 추가 해금(2026-12-07) 이펙트 확인 GIF: 프레임 폴더 → GIF (30fps, 끝 0.4초 멈춤)
#   python Art/tools/fx_newitems_gif.py <프레임 상위 폴더> [이름...]   → <상위 폴더>/<이름>.gif
#   편집 모드 촬영: Art/compare/fx_newitems/<이름>/ · 게임 시연(NewItemsDemo): Art/compare/fx_newitems_game/<이름>/ (폭 640으로 줄임)
import os, sys, glob
from PIL import Image, ImageDraw

ROOT = sys.argv[1]
FPS = 30
names = sys.argv[2:] or sorted(os.path.basename(p) for p in glob.glob(os.path.join(ROOT, "*")) if os.path.isdir(p))
for n in names:
    fs = sorted(glob.glob(os.path.join(ROOT, n, "f_*.png")))
    if not fs:
        print("no frames", n); continue
    ims = []
    for i, f in enumerate(fs):
        im = Image.open(f).convert("RGB")
        if im.width > 640: im = im.resize((640, round(im.height * 640 / im.width)), Image.LANCZOS)
        ImageDraw.Draw(im).text((8, 6), f"{n}  {i / FPS:0.2f}s", fill=(200, 205, 215))
        ims.append(im.convert("P", palette=Image.ADAPTIVE, colors=200))
    durs = [round(1000 / FPS)] * len(ims)
    durs[-1] += 400
    out = os.path.join(ROOT, n + ".gif")
    ims[0].save(out, save_all=True, append_images=ims[1:], duration=durs, loop=0, disposal=2)
    print("GIF", out, len(ims))
