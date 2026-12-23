# 총 스킬 아이콘 (Codex 아스트라, 남색 바탕 #1B1726) → 256×256 투명
#  skill_icons_a.png 3×2 = 6009~6014 · skill_icons_b.png 2×2 = 6015~6018 (프롬프트 prompts/skill_icons_{a,b}.txt)
# 실행: python docs/tools/ui_skill_cut.py <출력 폴더>   (게임 = Game/Assets/Resources/Icons/skills)
import os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from icon_toon import bg_alpha  # noqa: E402

SRC = os.path.join(HERE, '..', 'images', 'ui_src')
SHEETS = [('skill_icons_a.png', 3, 2, 6009), ('skill_icons_b.png', 2, 2, 6015)]
SIZE, PAD = 256, 8

def soul_blue(rgb):
    hsv = np.asarray(Image.fromarray(rgb.astype(np.uint8)).convert('HSV')).copy()
    teal = (hsv[..., 0] > 95) & (hsv[..., 0] < 140) & (hsv[..., 1] > 60)
    hsv[..., 0][teal] = 164
    hsv[..., 1][teal] = np.minimum(255, hsv[..., 1][teal].astype(int) * 5 // 4)
    return np.asarray(Image.fromarray(hsv, 'HSV').convert('RGB'), np.float32)


if __name__ == '__main__':
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for name, cols, rows, first in SHEETS:
        im = Image.open(os.path.join(SRC, name)).convert('RGB')
        cw, ch = im.width // cols, im.height // rows
        for i in range(cols * rows):
            x, y = i % cols * cw, i // cols * ch
            rgb = np.asarray(im.crop((x, y, x + cw, y + ch)), np.float32)
            bg = np.median(np.concatenate([rgb[:6].reshape(-1, 3), rgb[-6:].reshape(-1, 3)]), axis=0)   # 실제로 그려진 바탕색
            a = bg_alpha(rgb, bg=bg)
            if first + i == 6018:                              # 진혼곡: 혼불을 실제 이펙트 색(청보라)으로
                rgb = soul_blue(rgb)
            cell = Image.fromarray(np.dstack([rgb, a * 255]).clip(0, 255).astype(np.uint8), 'RGBA')
            box = cell.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox()
            cell = cell.crop(box)
            cell.thumbnail((SIZE - PAD * 2, SIZE - PAD * 2), Image.LANCZOS)
            dst = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
            dst.paste(cell, ((SIZE - cell.width) // 2, (SIZE - cell.height) // 2))
            dst.save(os.path.join(out, f'skill_{first + i}.png'))
            print(first + i, box)
