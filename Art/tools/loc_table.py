# -*- coding: utf-8 -*-
"""11:59 번역 스트링 테이블 (2026-12-08 사용자: 번역용 스트링 테이블 따로 빼서 · 유저에게 보이는 글 한 곳에 정리)

표 하나 = Game/Assets/Resources/Lang/StringTable.csv  (UTF-8 BOM — 엑셀 · 구글 시트에서 바로 열림)
  열: id, category, status, ko, en, zh, ja, fr, de, ru, ar, source, note
    id       분류 머리말 + 번호 (UI_0001 …). 한 번 붙으면 안 바뀜 — 번역가 · 검수 소통용
    category 어디에 나오는 글인지 (UI · 스토리 · 전투 · 총탄 · 총 · 특성 …)
    status   ok = 영어 · 중국어 다 있음 / todo = 번역 필요 / unused = 코드 · 표에서 더는 안 뽑힘 (확인 뒤 지워도 됨)
    ko       원문 = 코드 · 표에 쓰인 한국어 그대로 (게임이 이 글로 찾음 → 고치지 말 것. 원문을 바꾸려면 코드 · 표를 고치고 sync)
    {0} {1}  실행 중에 값이 들어갈 자리 — 번역에도 같은 번호가 다 있어야 함. <color> <b> <size> 태그도 같은 짝으로
    source   처음 나오는 파일:줄 (맥락 보기용), 여러 곳이면 ' 외 n곳'
  게임은 Loc.cs가 이 표를 읽고 지금 언어 열을 씀 (빈 칸 = 한국어 그대로 보임)

사용:
  python Art/tools/loc_table.py sync    코드 · 표에서 한국어를 다시 뽑아(loc_extract.py) 표에 합침
                                         — 새 글 = todo 줄 추가 · 없어진 글 = unused · 번역 · id · 메모는 그대로
  python Art/tools/loc_table.py check   번역 칸 검사 (자리 표시 · 태그 짝 · 줄바꿈 · 앞뒤 공백 · 한글 남음 · 말줄임)
  python Art/tools/loc_table.py stats   분류 · 언어별 채움 현황
  python Art/tools/loc_table.py xlsx    표 → docs/data/StringTable.xlsx (번역 · 검수용 엑셀: 머리줄 고정 · 거르기 · 상태 색 · '안내' 시트)
  python Art/tools/loc_table.py fromxlsx [엑셀 경로]   번역된 엑셀 → 표 (id로 맞춰 언어 열 · note만 가져옴, ko는 절대 안 바꿈 · ko가 다르면 건너뜀)
처음 한 번: 표가 없으면 예전 사전 Resources/Lang/<언어>.json 번역을 가져와 만듦
"""
import csv
import io
import json
import os
import re
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ASSETS = os.path.join(ROOT, "Game", "Assets")
TABLE = os.path.join(ASSETS, "Resources", "Lang", "StringTable.csv")
XLSX = os.path.join(ROOT, "docs", "data", "StringTable.xlsx")
SOURCES = os.path.join(ROOT, "Art", "tools", "specs", "loc_sources.json")
EXTRACT = os.path.join(ROOT, "Art", "tools", "loc_extract.py")
LANGS = ["en", "zh", "ja", "fr", "de", "ru", "ar"]
REQUIRED = ["en", "zh"]          # 출시 언어 (status ok 기준)
COLS = ["id", "category", "status", "ko"] + LANGS + ["source", "note"]

HANGUL = re.compile(r"[가-힣]")
HOLE = re.compile(r"\{(\d+)\}")
TAG = re.compile(r"</?([a-zA-Z]+)(=[^>]*)?>")

# 분류: (머리말, 이름, 파일 맞춤) — 위에서부터 처음 맞는 것
STORY_FILES = ("StoryRun", "DreamCuts", "VillageStory", "Quest", "Story", "ClockQuest", "Ch5Ending", "BossIntro",
               "Bosses", "Ch4Twins", "Ch5MidBoss", "MirrorPeek", "TailorDelivery")
TABLE_CATS = {
    "Bullet": ("BUL", "총탄"), "Gun": ("GUN", "총"), "Trait": ("TRT", "특성"), "TraitTier": ("TRT", "특성"),
    "Effect": ("EFF", "효과 설명"), "Skill": ("SKL", "총 스킬"), "Memory": ("MEM", "추억"), "Costume": ("CST", "코스튬"),
    "Chapter": ("CHP", "장"), "Unlock": ("UNL", "해금"), "Enum": ("TRM", "용어"), "Grade": ("TRM", "용어"), "Op": ("OPS", "연산"),
}
CAT_ORDER = ["UI", "전투", "스토리", "총탄", "총", "총 스킬", "특성", "연산", "효과 설명", "추억", "코스튬", "장", "해금", "용어", "기타"]
CAT_PREFIX = {"UI": "UI", "전투": "BTL", "스토리": "STY", "기타": "ETC"}


def category(src):
    f = src.split(":")[0]
    name = os.path.splitext(os.path.basename(f))[0]
    if f.startswith("Data/Tables/"):
        return TABLE_CATS.get(name, ("ETC", "기타"))
    if f.startswith("Scripts/UI/") or name in ("KeyBinds", "Meta", "GameSettings"):
        return ("UI", "UI")
    if any(k in name for k in STORY_FILES):
        return ("STY", "스토리")
    if f.startswith("Scripts/"):
        return ("BTL", "전투")
    return ("ETC", "기타")


def read_table():
    if not os.path.exists(TABLE):
        return None
    with io.open(TABLE, encoding="utf-8-sig", newline="") as f:
        return [dict(r) for r in csv.DictReader(f)]


def write_table(rows):
    with io.open(TABLE, "w", encoding="utf-8-sig", newline="") as f:
        w = csv.DictWriter(f, fieldnames=COLS, quoting=csv.QUOTE_MINIMAL, lineterminator="\n")
        w.writeheader()
        for r in rows:
            w.writerow({c: r.get(c, "") or "" for c in COLS})


def legacy_rows():
    """예전 사전 json(<언어>.json {"entries":[{"ko","en",...}]})에서 번역 가져오기"""
    tr = {}
    for code in LANGS:
        p = os.path.join(ASSETS, "Resources", "Lang", code + ".json")
        if not os.path.exists(p):
            continue
        for e in json.load(io.open(p, encoding="utf-8"))["entries"]:
            ko = e.get("ko")
            if ko and e.get(code):
                tr.setdefault(ko, {})[code] = e[code]
    return tr


def status(r, used):
    if not used:
        return "unused"
    return "ok" if all((r.get(c) or "").strip() for c in REQUIRED) else "todo"


def sync():
    subprocess.run([sys.executable, EXTRACT], check=True)
    found = json.load(io.open(SOURCES, encoding="utf-8"))          # {ko: ["파일:줄", ...]} 파일 · 줄 순서
    old = read_table()
    by_ko = {}
    if old is None:
        for ko, t in legacy_rows().items():
            by_ko[ko] = dict(t, ko=ko)
        print("표 새로 만듦 (예전 사전 %d개 번역 가져옴)" % len(by_ko))
    else:
        for r in old:
            by_ko[r["ko"]] = r
    # id 번호: 머리말마다 지금까지 쓴 가장 큰 번호 다음부터
    top = {}
    for r in by_ko.values():
        m = re.match(r"^([A-Z]+)_(\d+)$", r.get("id") or "")
        if m:
            top[m.group(1)] = max(top.get(m.group(1), 0), int(m.group(2)))
    rows, added = [], 0
    for ko, srcs in found.items():
        pre, cat = category(srcs[0])
        r = by_ko.pop(ko, None) or {"ko": ko}
        if not r.get("id"):
            top[pre] = top.get(pre, 0) + 1
            r["id"] = "%s_%04d" % (pre, top[pre])
            added += 1
        r["category"] = cat
        r["source"] = srcs[0] + (" 외 %d곳" % (len(srcs) - 1) if len(srcs) > 1 else "")
        r["status"] = status(r, True)
        rows.append(r)
    unused = []
    for ko, r in by_ko.items():          # 코드 · 표에서 더는 안 뽑힌 글: 지우지 않고 unused로 (실행 중에 조립되는 글일 수 있음)
        if not r.get("id"):
            top["ETC"] = top.get("ETC", 0) + 1
            r["id"] = "ETC_%04d" % top["ETC"]
        r.setdefault("category", "기타")
        r["status"] = "unused"
        unused.append(r)
    order = {c: i for i, c in enumerate(CAT_ORDER)}
    rows.sort(key=lambda r: order.get(r["category"], len(order)))      # 분류 안에서는 파일 · 줄 순서 그대로 (안정 정렬)
    rows += sorted(unused, key=lambda r: r["id"])
    write_table(rows)
    n = {s: sum(1 for r in rows if r["status"] == s) for s in ("ok", "todo", "unused")}
    print("표 %d줄 → %s  (새 id %d · ok %d · todo %d · unused %d)" % (len(rows), os.path.relpath(TABLE, ROOT), added, n["ok"], n["todo"], n["unused"]))


def check():
    rows = read_table() or []
    errs = 0
    seen = set()
    for r in rows:
        ko = r["ko"]
        if ko in seen:
            print("%s 원문 중복: %r" % (r["id"], ko)); errs += 1
        seen.add(ko)
        for c in LANGS:
            t = r.get(c) or ""
            if not t:
                continue
            bad = []
            if set(HOLE.findall(ko)) != set(HOLE.findall(t)):
                bad.append("자리 표시 다름")
            if sorted(m.group(0) for m in TAG.finditer(ko)) != sorted(m.group(0) for m in TAG.finditer(t)):
                bad.append("태그 다름")
            if "\n" in t and "\n" not in ko:
                bad.append("줄바꿈 생김")
            if t != t.strip() and ko == ko.strip():
                bad.append("앞뒤 공백")
            if HANGUL.search(t):
                bad.append("한글 남음")
            if "..." in ko and "..." not in t and "…" not in t and c in ("en", "fr", "de", "ru"):
                bad.append("말줄임 빠짐")
            if bad:
                errs += 1
                print("%s [%s] %s: %r → %r" % (r["id"], c, " · ".join(bad), ko, t))
    print("검사 %d줄 · 문제 %d" % (len(rows), errs))
    return 1 if errs else 0


def stats():
    rows = read_table() or []
    cats = {}
    for r in rows:
        cats.setdefault(r["category"], []).append(r)
    print("%-8s %5s %5s %5s %5s" % ("분류", "줄", "todo", "unused", "en"))
    for c in CAT_ORDER:
        rs = cats.get(c)
        if not rs:
            continue
        print("%-8s %5d %5d %5d %5d" % (c, len(rs), sum(r["status"] == "todo" for r in rs), sum(r["status"] == "unused" for r in rs), sum(bool(r.get("en")) for r in rs)))
    print("언어별 채움:", " · ".join("%s %d" % (c, sum(bool(r.get(c)) for r in rows)) for c in LANGS))


LANG_NAMES = {"ko": "한국어 (원문)", "en": "English", "zh": "简体中文", "ja": "日本語", "fr": "Français", "de": "Deutsch", "ru": "Русский", "ar": "العربية"}
GUIDE = [
    "11:59 번역 스트링 테이블 — 유저에게 보이는 글 전부 (코드 · 데이터 표에서 뽑음)",
    "",
    "열",
    "  id        고정 번호 (분류 머리말 + 번호). 바꾸지 말 것",
    "  category  어디에 나오는 글인지 (UI · 전투 · 스토리 · 총탄 · 총 · 총 스킬 · 특성 · 연산 · 효과 설명 · 추억 · 코스튬 · 장 · 해금 · 용어 · 기타)",
    "  status    ok = 영어 · 중국어 있음 / todo = 번역 필요 / unused = 코드에서 더는 안 쓰는 것 같음 (번역 안 해도 됨)",
    "  ko        원문 (게임이 이 글로 번역을 찾음 — 절대 고치지 말 것)",
    "  en ~ ar   언어별 번역 칸 (비우면 그 언어에서 한국어 그대로 보임)",
    "  source    처음 나오는 파일:줄 (맥락용)",
    "  note      메모 (자유)",
    "",
    "규칙",
    "  {0} {1} …  실행 중에 숫자 · 이름이 들어갈 자리 — 번역에도 같은 번호를 빠짐없이 (순서는 바꿔도 됨)",
    "  <color=…> <b> <size=…> 같은 태그 — 같은 짝 그대로, 감싼 범위만 맞게",
    "  한 칸 = 한 줄. 줄바꿈을 새로 넣지 말 것. 앞뒤 공백 없이",
    "  대사 말줄임은 온점 ... (원문에 ... 이 있으면 번역에도)",
    "  고유명사(11:59 · 사람 이름)는 그대로",
    "",
    "돌려받은 뒤: python Art/tools/loc_table.py fromxlsx → python Art/tools/loc_table.py check",
]


def to_xlsx():
    from openpyxl import Workbook
    from openpyxl.styles import Alignment, Font, PatternFill
    rows = read_table() or []
    wb = Workbook()
    ws = wb.active
    ws.title = "StringTable"
    head_fill = PatternFill("solid", fgColor="2C2440")
    head_font = Font(bold=True, color="F3EDE2")
    ws.append(COLS)
    for i, c in enumerate(COLS, 1):
        cell = ws.cell(1, i)
        cell.fill, cell.font = head_fill, head_font
        cell.alignment = Alignment(vertical="center")
    fills = {"todo": PatternFill("solid", fgColor="FFF2C4"), "unused": PatternFill("solid", fgColor="E4E4E4")}
    gray = Font(color="8A8A8A")
    wrap = Alignment(wrap_text=True, vertical="top")
    top = Alignment(vertical="top")
    for r in rows:
        ws.append([r.get(c, "") or "" for c in COLS])
        n = ws.max_row
        st = r.get("status")
        for i, c in enumerate(COLS, 1):
            cell = ws.cell(n, i)
            cell.alignment = wrap if c in ["ko"] + LANGS + ["note"] else top
            if c == "status" and st in fills:
                cell.fill = fills[st]
            if st == "unused" or c == "source":
                cell.font = gray
    widths = {"id": 11, "category": 10, "status": 8, "ko": 46, "source": 30, "note": 20}
    for i, c in enumerate(COLS, 1):
        ws.column_dimensions[ws.cell(1, i).column_letter].width = widths.get(c, 38)
    ws.freeze_panes = "E2"                                  # 머리줄 + id ~ ko 고정
    ws.auto_filter.ref = ws.dimensions
    g = wb.create_sheet("안내")
    for line in GUIDE:
        g.append([line])
    g.column_dimensions["A"].width = 120
    g["A1"].font = Font(bold=True, size=13)
    for k in ("A3", "A12"):
        g[k].font = Font(bold=True)
    os.makedirs(os.path.dirname(XLSX), exist_ok=True)
    wb.save(XLSX)
    print("엑셀 %d줄 → %s" % (len(rows), os.path.relpath(XLSX, ROOT)))


def from_xlsx(path=None):
    from openpyxl import load_workbook
    path = path or XLSX
    ws = load_workbook(path, read_only=True)["StringTable"]
    it = ws.iter_rows(values_only=True)
    head = [str(h or "").strip() for h in next(it)]
    rows = read_table() or []
    by_id = {r["id"]: r for r in rows}
    changed = skipped = 0
    for vals in it:
        x = {h: ("" if v is None else str(v)) for h, v in zip(head, vals)}
        r = by_id.get(x.get("id"))
        if not r:
            continue
        if x.get("ko") != r["ko"]:
            skipped += 1
            print("건너뜀 (ko 다름) %s: %r ≠ %r" % (r["id"], x.get("ko"), r["ko"]))
            continue
        for c in LANGS + ["note"]:
            if c in x and x[c] != (r.get(c) or ""):
                r[c] = x[c]
                changed += 1
        if r["status"] != "unused":
            r["status"] = status(r, True)
    write_table(rows)
    print("엑셀 → 표: 바뀐 칸 %d · 건너뜀 %d" % (changed, skipped))


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    cmd = sys.argv[1] if len(sys.argv) > 1 else "sync"
    arg = sys.argv[2] if len(sys.argv) > 2 else None
    fn = {"sync": sync, "check": check, "stats": stats, "xlsx": to_xlsx, "fromxlsx": lambda: from_xlsx(arg)}[cmd]
    sys.exit(fn() or 0)
