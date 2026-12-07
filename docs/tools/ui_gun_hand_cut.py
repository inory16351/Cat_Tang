# 총 교체 창 그림 (Codex, 마젠타 바탕) → Resources/UI (2026-12-07)
#  gun_hand_clock.png → UI/gun_hand_clock.png (손마다 쏘는 칸을 칠할 미니 시계판, 내용 상자로 자름)
#  gun_hand_paw.png   → UI/gun_hand_paw.png   (총 든 앞발, 오른손 기준 — 왼손은 게임에서 좌우 반전)
# 실행: python docs/tools/ui_gun_hand_cut.py docs/images/ui_src
import os, sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from fx_sheet_cut import key_magenta  # noqa: E402

OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Game', 'Assets', 'Resources', 'UI')


def keyed(path):
    return Image.fromarray(key_magenta(np.array(Image.open(path).convert('RGBA'))))


if __name__ == '__main__':
    src = sys.argv[1]
    for name, size in (('gun_hand_clock', 512), ('gun_hand_paw', 256)):
        path = os.path.join(src, name + '.png')
        if not os.path.exists(path):
            print('없음', path)
            continue
        im = keyed(path)
        im = im.crop(im.getbbox())
        if name == 'gun_hand_clock':                      # 정사각으로 (시계판은 원이라 가로세로 같게)
            side = max(im.size)
            sq = Image.new('RGBA', (side, side), (0, 0, 0, 0))
            sq.alpha_composite(im, ((side - im.width) // 2, (side - im.height) // 2))
            im = sq
        im.thumbnail((size, size), Image.LANCZOS)
        im.save(os.path.join(OUT, name + '.png'))
        print(name, im.size)
