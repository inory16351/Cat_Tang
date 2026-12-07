# 보관함 적정 칸 수 계산 (2026-12-02): 한 판에 보관함으로 들어오는 탄 · 연산을 장별로 몬테카를로
#   python Art/tools/storage_sim.py
# 들어오는 것 (게임 코드 · 표 그대로):
#   - 레벨 업: 장 끝 레벨 17 / 25 / 32 / 38 / 43 (밸런스 봇 기록 bot_mid_*), 선택지 3개 = RunManagerXp 가중치
#   - 스테이지 문 보상: 장마다 3번 (스테이지 1 · 2(중간 보스 뒤) · 3), 문 2~3개 = RunManager.SpawnDoors 가중치
#   - 보스 보상: 강한 총탄 · 총 · 조각 중 하나
#   - 상인: 방 비울 때 15% (장당 방 약 17개) + 스테이지 2 보장 → 들르면 탄 1 · 연산 0.6개 삼
#   - 가진 총탄은 칸을 안 쓰고 +1 강화 (BulletLevel), 해금 탄 = 46종 (Bullet.csv − 탄약 공방 묶음 6)
# 나가는 것 (보통 플레이어 가정):
#   - 실린더 12칸: 처음 12발은 기본 '탄환' → 새 탄이 기본 탄을 밀어내면 기본 탄은 버림
#   - 기본 탄이 다 빠진 뒤 새 탄이 들어오면 밀려난 탄은 50%만 보관 (시각 조건 맞추려고 남겨 둠), 나머지 판매 · 버림
#   - 연산: 실린더 탄의 빈 연산 칸에 끼움 (탄 평균 연산 칸 = Bullet.csv), 남는 연산은 들고 다님
import csv, os, random, statistics

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TAB = os.path.join(ROOT, "Game", "Assets", "Data", "Tables")

bullets = [r for r in csv.DictReader(open(os.path.join(TAB, "Bullet.csv"), encoding="utf-8-sig"))]
locked = set()
for r in csv.DictReader(open(os.path.join(TAB, "Unlock.csv"), encoding="utf-8-sig")):
    if r["Facility:enum"] == "Ammo":
        locked |= {int(x) for x in r["Items:string"].split("|")}
POOL = [(int(b["Id:int"]), b["Grade:enum"], int(b["OpSlots:int"])) for b in bullets if int(b["Id:int"]) != 1000 and int(b["Id:int"]) not in locked]
GW = {"Common": 60, "Rare": 28, "Epic": 9, "Legendary": 3}
SLOTS = {i: s for i, g, s in POOL}

LEVEL_END = [17, 25, 32, 38, 43]
LV_W = {"Heal": 1.2, "Gold": 1.4, "Shard": 1.2, "Bullet": 2.8, "Gun": 1.8, "Armor": 0.9, "Op": 2.6}
DOOR_W = {"Gold": 3, "Bullet": 3.2, "Op": 2.5, "Shard": 2, "Gun": 1.3, "Armor": 1.8}
ITEM_PREF = {"Bullet": 1.6, "Op": 1.4, "Gun": 1.2}       # 고를 때 아이템 쪽을 조금 더 고름


def pick_k(w, n):
    pool = dict(w); out = []
    while len(out) < n and pool:
        t = sum(pool.values()); r = random.random() * t
        for k, v in pool.items():
            r -= v
            if r <= 0: out.append(k); del pool[k]; break
        else:
            k = next(iter(pool)); out.append(k); del pool[k]
    return out


def choose(opts):
    ws = [ITEM_PREF.get(o, 1.0) for o in opts]
    return random.choices(opts, ws)[0]


def rand_bullet(owned_lv):
    pool = [(i, g) for i, g, s in POOL if owned_lv.get(i, 0) < 5]
    t = sum(GW[g] for i, g in pool); r = random.random() * t
    for i, g in pool:
        r -= GW[g]
        if r <= 0: return i
    return pool[0][0]


def run(keep=0.5, sells=True):
    owned = {}                 # 총탄 id → 강화 단계
    cyl = [None] * 12          # None = 기본 탄
    store_b, store_ops, attached = 0, 0, 0
    peaks = []

    def gain(kind):
        nonlocal store_b, store_ops, attached
        if kind == "Bullet":
            b = rand_bullet(owned)
            if b in owned: owned[b] += 1; return
            owned[b] = 0
            if None in cyl: cyl[cyl.index(None)] = b                          # 기본 탄 자리에 → 기본 탄 버림
            else:
                cyl[random.randrange(12)] = b                                  # 약한 탄을 밀어냄
                if random.random() < keep: store_b += 1                         # 밀려난 탄을 남겨 둠
        elif kind == "Op":
            free = sum(SLOTS[b] for b in cyl if b is not None) - attached
            if free > 0 and random.random() < 0.8: attached += 1
            else: store_ops += 1

    prev = 1
    for ch in range(5):
        lvups = LEVEL_END[ch] - prev; prev = LEVEL_END[ch]
        events = ["lv"] * lvups + ["door"] * 3 + ["merchant"] * (1 if random.random() < 0.9 else 0) + ["merchant"] * sum(random.random() < 0.15 for _ in range(16)) + ["boss"]
        random.shuffle(events); events.remove("boss"); events.append("boss")
        for e in events:
            if e == "lv": gain(choose(pick_k(LV_W, 3)))
            elif e == "door": gain(choose(pick_k(DOOR_W, random.choice([2, 3]))))
            elif e == "merchant":
                gain("Bullet")
                if random.random() < 0.6: gain("Op")
                # 상인에서 남는 연산 · 탄을 조금 팖 (보관함이 차면 더 팖)
                held = store_b + store_ops
                sell = 1 if sells and held > 8 else 0
                if sell and store_b: store_b -= 1
                elif sell and store_ops: store_ops -= 1
            elif e == "boss":
                gain(random.choice(["Bullet", "Bullet", "Gun"]))
        peaks.append(store_b + store_ops)
    return peaks


def table(title, **kw):
    random.seed(7)
    res = [run(**kw) for _ in range(4000)]
    print(title)
    print("장   평균   중앙   75%   90%   최대")
    for ch in range(5):
        xs = sorted(r[ch] for r in res)
        q = lambda p: xs[int(p * (len(xs) - 1))]
        print(f"{ch + 1}장  {statistics.mean(xs):5.1f}  {q(.5):4}  {q(.75):4}  {q(.9):4}  {xs[-1]:4}")
    print()


table("[보통] 밀려난 탄 50% 남김 · 상인에서 조금 팖", keep=0.5, sells=True)
table("[모으는 편] 밀려난 탄 80% 남김 · 안 팖", keep=0.8, sells=False)
table("[다 모음] 밀려난 탄 전부 남김 · 안 팖", keep=1.0, sells=False)
