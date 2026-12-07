# 밸런스 측정 기록(Art/balance/*.csv)을 장 · 구간별로 묶어 요약 (2026-11-30)
#   "C:/Project/audio-studio-mcp/.venv/Scripts/python.exe" -I Art/tools/balance_analyze.py [파일 패턴]
# 출력: 장별 방 평균 시간 · 중간 보스 · 보스 시간, 방당 받은 피해(최대 체력 대비 %), 초당 피해, 한 발 평균, 골드 번 것 · 쓴 것, 조각
import csv, glob, os, sys, json
from collections import defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
pat = sys.argv[1] if len(sys.argv) > 1 else "bot_*.csv"
files = sorted(glob.glob(os.path.join(ROOT, "Art", "balance", pat)))
rows = []
for f in files:
    with open(f, encoding="utf-8-sig") as fh:
        for r in csv.DictReader(fh):
            r["_file"] = os.path.basename(f)
            rows.append(r)

def avg(xs):
    xs = [x for x in xs if x is not None]
    return sum(xs) / len(xs) if xs else None

out = {}
by = defaultdict(list)
for r in rows:
    by[(int(r["chapter"]), r["kind"])].append(r)
for ch in range(1, 6):
    rec = {}
    for kind in ("room", "mid", "boss"):
        rs = by.get((ch, kind), [])
        if not rs:
            continue
        rec[kind] = {
            "n": len(rs),
            "t": avg([float(r["t_sec"]) for r in rs]),
            "spawned": avg([float(r["spawned"]) for r in rs]),
            "taken_pct": avg([100 * float(r["taken"]) / max(1, float(r["maxhp"])) for r in rs]),
            "dps": avg([float(r["dps"]) for r in rs]),
            "shot": avg([float(r["shot_avg"]) for r in rs]),
            "died": sum(int(r["died"]) for r in rs),
            "level_end": max(int(r["level"]) for r in rs),
            "gold_earned_end": max(int(r["gold_earned"]) for r in rs),
            "gold_spent_end": max(int(r["gold_spent"]) for r in rs),
            "shards_end": max(int(r["shards_run"]) for r in rs),
        }
    if rec:
        out[ch] = rec
print(json.dumps(out, ensure_ascii=False, indent=1))
print("files:", [os.path.basename(f) for f in files])
