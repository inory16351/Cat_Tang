#!/usr/bin/env python3
# 미리 읽을 목록 만들기: python3 Art/tools/preload_list.py <PlayPerf csv.load ...>  → Game/Assets/Resources/Preload.txt   (Game/Preload.cs가 읽음)
#   이름에 장 표시(Ch3 · c4 …)가 있으면 그 장, 없으면 공통(0). 봇이 먼저 쓴 것부터
import re, sys, os
OK = {'Texture2D', 'Sprite', 'GameObject', 'Material', 'AudioClip', 'Mesh', 'AnimationClip', 'Shader'}
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Game/Assets'); out = os.path.join(root, 'Resources/Preload.txt')
seen = {}
for f in sys.argv[1:]:
    base = {}
    for line in open(f, encoding='utf-8'):
        c = line.rstrip('\n').split('\t')
        if len(c) < 8 or c[7] or c[6] not in OK: continue
        fr, ch, path, t = int(c[0]), int(c[1]), c[5], c[6]
        m = re.search(r'(?:^|[/_])[Cc][Hh]?([1-5])(?=[_/a-z]|$)', path)
        k = int(m.group(1)) if m else 0
        r = fr - base.setdefault(ch, fr)                                    # 그 장에 들어선 뒤 몇 프레임째에 처음 썼나
        rank = (0 if '/' in path and path.startswith(('Enemies/', 'Kit/')) else 1, r)
        if (path, t) not in seen or rank < seen[(path, t)][1]: seen[(path, t)] = (k, rank)
# 이펙트 그림 묶음은 봇이 못 본 것도 다 넣음 (734장 · 60MB 안팎)
import glob
for f in sorted(glob.glob(root + '/Resources/FX/anim/*.png')):
    p = 'FX/anim/' + os.path.basename(f)[:-4]; m = re.search(r'_c([1-5])', p)
    seen.setdefault((p, 'Texture2D'), (int(m.group(1)) if m else 0, (2, 0)))
for f in sorted(glob.glob(root + '/Resources/Icons/*/*.png')):                 # 총탄 · 총 · 특성 · 스킬 그림 (창을 여는 순간 읽던 것)
    seen.setdefault(('Icons/' + os.path.basename(os.path.dirname(f)) + '/' + os.path.basename(f)[:-4], 'Texture2D'), (0, (2, 1)))
l = sorted([(k, r, p, t) for (p, t), (k, r) in seen.items()] +
           [(5, (9, 0), p, 'GameObject') for p in ('Enemies/Ch1_Boss', 'Enemies/Ch2_Boss', 'Kit/Ch3/Ch3_Whale', 'Enemies/Ch4_Knight')])   # 5장 보스가 부르는 옛 보스 환영 (앞 장 것은 그때 이미 놓아 줌)
open(out, 'w', encoding='utf-8').write(''.join(f'{k}\t{p}\t{t}\n' for k, r, p, t in l))
for c in range(6): print(c, sum(x[0] == c for x in l))
