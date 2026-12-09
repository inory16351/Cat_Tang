# 4장 중간 보스 기로틴 '끊어진 추' 기믹 추 (2026-12-09, 시안 Art/tools/specs/fx_boss_polish_1209_concept.jpg 4번)
# 예전: 회색 구 하나 → 흑백 느와르 추(톱니 테 + 검은 판 + 빨간 다이아 + 은 고리)와 위로 이어진 끊어진 쇠사슬
# 실행: "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_kit_ch4_weight.py
# 결과: Game/Assets/Art/Characters/Ch4/Kit_BrokenWeight.fbx (원점 = 바닥 가운데, 추 가운데 높이 ≈ 1.1m, 사슬 끝 ≈ 4.2m, 앞뒤 대칭)
#  → Unity 메뉴 CatTang/4장 끊어진 추만 만들기 → Resources/Kit/Ch4/BrokenWeight.prefab (Ch4MidBoss.Weights가 띄워 흔듦)
# 재질 = blender_kit_ch4_props.py와 같은 역할 이름(회색) → ModelPalette.Ch4가 색을 입힘
import math
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy  # noqa: E402
import blender_kit_ch4_props as K  # noqa: E402

TAU = math.tau
BOB_Z = 1.1          # 추 가운데 높이 (예전 구와 같은 자리)
BOB_R = .82


def bob():
    """추 몸통: 원판을 xy에 만들고 세움(축 z → 앞뒤 y). 앞뒤 대칭이라 어느 쪽에서 봐도 같음"""
    start = len(K.PARTS)
    K.gear('Porcelain toothed rim', .70, BOB_R, .56, .30, 16, 'porcelain')
    K.ring('Dark iron rim lip', .72, .05, -.17, .34, 'iron_dark', n=48)
    K.cylinder('Black lacquer face', (0, 0, 0), .58, .24, 'night_sky', n=40)
    for side in (-1, 1):
        K.ring('Silver inner ring', .50, .055, side * .12 - .02, .04, 'silver', n=40)
        K.box('Red diamond backing', (0, -.04, side * .135), (.36, .36, .03), 'red_dark', rot=(0, 0, math.pi / 4))
        K.box('Red diamond jewel', (0, -.04, side * .155), (.26, .26, .03), 'gem_red', rot=(0, 0, math.pi / 4))
        K.box('Silver pointer', (0, .28, side * .14), (.06, .30, .025), 'silver', bevel=False)
        K.cylinder('Silver hub', (0, 0, side * .15), .07, .03, 'silver', n=12)
        for j in range(8):
            a = TAU * (j + .5) / 8
            K.cylinder('Rim rivet', (.64 * math.cos(a), .64 * math.sin(a), side * .16), .03, .03, 'silver', n=8)
    # 위쪽 매달이 (은 멍에 + 양쪽 소용돌이 뿔)
    K.box('Silver hanger yoke', (0, BOB_R + .08, 0), (.26, .22, .22), 'silver')
    for s in (-1, 1):
        K.ring('Scroll horn', .1, .035, -.05, .1, 'silver', n=16, loc=(s * .2, BOB_R + .12, 0))
    K.box('Iron eye post', (0, BOB_R + .26, 0), (.08, .18, .08), 'iron', bevel=False)
    # 세움: 원판 축(z)을 앞뒤(y)로
    for obj in K.PARTS[start:]:
        K.place(obj, (0, 0, BOB_Z), (math.pi / 2, 0, 0))


def chain():
    """추 위로 이어진 쇠사슬. 고리가 번갈아 90° 돌아가며 위로. 맨 위는 끊겨 비스듬히 벌어진 반쪽 고리"""
    z = BOB_Z + BOB_R + .42
    pitch = .2
    i = 0
    rnd = random.Random(1209)
    while z < 4.0:
        role = 'iron' if i % 2 == 0 else 'steel_dark'
        sway = .012 * math.sin(i * 1.7)
        # 세로로 선 고리 (x축 또는 y축을 바라봄)
        rot = (math.pi / 2, 0, 0) if i % 2 == 0 else (math.pi / 2, 0, math.pi / 2)
        K.ring('Chain link', .085, .03, -.025, .05, role, n=12, loc=(sway, 0, z), rot=rot)
        z += pitch
        i += 1
    # 끊긴 끝: 벌어진 고리 조각 두 개 + 튀어나간 파편
    K.box('Snapped link half', (.05, 0, z + .02), (.05, .05, .16), 'steel_dark', rot=(0, .5, 0), bevel=False)
    K.box('Snapped link half', (-.06, 0, z + .08), (.05, .05, .14), 'iron', rot=(0, -.7, 0), bevel=False)
    for k in range(3):
        K.box('Chain spark fragment', (rnd.uniform(-.18, .18), rnd.uniform(-.05, .05), z + .18 + k * .06),
              (.04, .04, .04), 'silver', rot=(rnd.uniform(0, 3), rnd.uniform(0, 3), 0), bevel=False)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1
    K.materials()
    K.OUTPUT.mkdir(parents=True, exist_ok=True)
    K.PARTS = []
    bob()
    chain()
    # 바닥(0)부터 재도록 아래에 보이지 않는 받침 없이: 추 아래 끝 = BOB_Z - BOB_R
    low = BOB_Z - BOB_R
    for obj in K.PARTS:
        for v in obj.data.vertices:
            v.co.z -= low
    xs = [v.co.x for o in K.PARTS for v in o.data.vertices]
    ys = [v.co.y for o in K.PARTS for v in o.data.vertices]
    zs = [v.co.z for o in K.PARTS for v in o.data.vertices]
    dims = (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))     # 실제 크기 그대로 (finish가 늘리지 않게)
    print('DIMS', dims, flush=True)
    K.finish('BrokenWeight', dims, 9000)
    print('DONE', flush=True)


main()
