# 성장 곡선 측정(bot_curve_survey_*.csv)을 장별 중앙값 곡선으로 묶음 (2026-12-02)
#   python Art/tools/balance_curve.py            → 표 출력 + Art/balance/curve_summary.json
# 방 시간이 600초를 넘거나 봇이 막혀 강제로 넘긴(forced) 구간은 이상치로 빼고 따로 셈
import csv, glob, json, os, statistics, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PROF = next((a.split("=",1)[1] for a in sys.argv[1:] if a.startswith("--prof=")), "curve")  # --prof=max → 전부 해금 판
sys.argv = [a for a in sys.argv if not a.startswith("--prof=")]
files = sorted(glob.glob(os.path.join(ROOT, "Art", "balance", f"bot_{PROF}_survey_*.csv")))
files = [f for f in files if not f.endswith("_dmg.csv")]
if len(sys.argv) > 1: files = [f for f in files if any(a in os.path.basename(f) for a in sys.argv[1:])]  # 이름 일부로 판 고르기
STUCK = 600.0

def med(xs):
    xs = [x for x in xs if x is not None]
    return round(statistics.median(xs), 1) if xs else None

per = {ch: {"room_t": [], "room_taken": [], "room_dps": [], "mid_t": [], "mid_taken": [], "boss_t": [], "boss_taken": [], "boss_dps": [], "lv_end": [], "maxhp": [], "stuck": 0, "runs": 0} for ch in range(1, 6)}
for f in files:
    rows = list(csv.DictReader(open(f, encoding="utf-8-sig")))
    if not rows or "t_sec" not in rows[0]: continue  # 다른 형식(예전 판)
    seen = set()
    for r in rows:
        ch = int(r["chapter"]); d = per[ch]
        if ch not in seen: d["runs"] += 1; seen.add(ch)
        t = float(r["t_sec"]); taken = 100 * float(r["taken"]) / max(1, float(r["maxhp"]))
        if t > STUCK or r.get("forced") == "1": d["stuck"] += 1; continue
        k = r["kind"]
        if k == "room": d["room_t"].append(t); d["room_taken"].append(taken); d["room_dps"].append(float(r["dps"]))
        elif k == "mid": d["mid_t"].append(t); d["mid_taken"].append(taken)
        elif k == "boss": d["boss_t"].append(t); d["boss_taken"].append(taken); d["boss_dps"].append(float(r["dps"])); d["lv_end"].append(int(r["level"]))
        d["maxhp"].append(float(r["maxhp"]))

out = {}
print("장 | 판 | 방 시간 | 방 피해% | 방 DPS | 중보 시간 | 중보 피해% | 보스 시간 | 보스 피해% | 보스 DPS | 끝 레벨 | 최대 체력 | 막힘")
for ch in range(1, 6):
    d = per[ch]
    if not d["runs"]: continue
    o = {k: med(v) if isinstance(v, list) else v for k, v in d.items()}
    o["n_boss"] = len(d["boss_t"]); o["n_mid"] = len(d["mid_t"])
    out[ch] = o
    print(f"{ch} | {d['runs']} | {o['room_t']} | {o['room_taken']} | {o['room_dps']} | {o['mid_t']} ({o['n_mid']}) | {o['mid_taken']} | {o['boss_t']} ({o['n_boss']}) | {o['boss_taken']} | {o['boss_dps']} | {o['lv_end']} | {o['maxhp']} | {d['stuck']}")
json.dump(out, open(os.path.join(ROOT, "Art", "balance", "curve_summary.json" if PROF == "curve" else f"{PROF}_summary.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("files:", [os.path.basename(f) for f in files])
