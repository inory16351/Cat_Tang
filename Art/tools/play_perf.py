#!/usr/bin/env python3
# 플레이봇 렉 점검 정리: python3 Art/tools/play_perf.py <PlayPerf csv> [...]   (Editor/PlayPerf.cs가 적은 파일)
import csv, sys, collections
def q(l, p): l = sorted(l); return l[min(len(l) - 1, int(len(l) * p))] if l else 0
rows = []
for f in sys.argv[1:]:
    r = [x for x in csv.DictReader(open(f)) if x.get('awake')]
    for i, x in enumerate(r):
        if x['own'] == '1' or (i and r[i-1]['own'] == '1'): x['skip'] = 1     # 재는 쪽이 끼어든 프레임과 그 다음(값이 한 프레임 늦음)
    rows += r
st = {'fight': '전투', 'boss': '보스', 'walk': '이동', 'screen': '창', 'intro': '연출'}
def show(name, l):
    k = [x for x in l if 'skip' not in x]
    if not k: return
    w = [float(x['wall']) for x in k]; s = [float(x['script']) for x in k]; g = [float(x['gcKB']) for x in k]
    d = [int(x['setpass']) for x in l if x['own'] == '1' and int(x['setpass'])]
    print(f"{name:12}{len(k):7}{sum(w)/len(w):7.1f}{q(w,.95):7.1f}{q(w,.99):7.1f}{max(w):8.0f} |{sum(s)/len(s):6.2f}{q(s,.99):7.1f} |{sum(x > 16.7 for x in w):5}{sum(x > 33 for x in w):5}{sum(x > 100 for x in w):5} |{sum(g)/len(g):7.1f}{sum(int(x['collect']) for x in k):5} |{(sum(d)/len(d) if d else 0):6.0f}{(max(d) if d else 0):6} |{max(int(x['enemies']) for x in k):4}{max(int(x['fx']) for x in k):5}{max(int(x['awake']) for x in k):4}")
print(f"{'':12}{'프레임':>5}{'평균':>6}{'95%':>7}{'99%':>7}{'최악ms':>6} |{'스크립트':>4}{'99%':>6} |{'>16':>5}{'>33':>5}{'>100':>5} |{'쓰레기KB':>5}{'수거':>4} |{'재질평균':>4}{'최대':>4} |{'적':>3}{'조각':>3}{'탄':>3}")
g = collections.OrderedDict()
for x in rows: g.setdefault((x['chapter'], x['state']), []).append(x)
for (c, s), l in sorted(g.items()): show(f"{c}장 {st.get(s, s)}", l)
show('전투 전부', [x for x in rows if x['state'] in ('fight', 'boss')]); show('전부', rows)
