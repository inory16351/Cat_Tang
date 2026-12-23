// 11:59 마케팅 기획 가이드 Ver06 (2026-12-18)
// Ver05 → Ver06: 업무 7개별 목차 표지(ChatGPT 생성 그림) · 업무 설명 장 추가 · 문장 정리
//               · 꽉 채움 이미지를 미리 잘라 넣어 비율 깨짐 수정(이전 판은 srcRect 0으로 늘어나 있었음)
// 실행: NODE_PATH=<pptxgenjs@3.12 · image-size@1 있는 node_modules> node docs/tools/build_marketing_guide_ver06.js
// 사례 이미지: docs/마케팅/가이드_assets (원문 페이지 캡처, 확인일 2026-12-18)
// 목차 표지 그림: docs/마케팅/가이드_assets/gpt_src (ChatGPT 생성, 키아트 · 2장 보스 그림 참고)
// 업무 설명 내용: docs/마케팅/1159_마케팅_계획서_20261218_Ver03.md 기준, 홍보 후킹은 VFX · 보스 · 화풍으로 수정
const fs = require("fs");
const path = require("path");
const { execFileSync } = require("child_process");
const pptxgen = require("pptxgenjs");
const sizeOf = require("image-size");

const DOCS = path.resolve(__dirname, "..");
const ASSET = path.join(DOCS, "마케팅", "가이드_assets");
const A = (f) => path.join(ASSET, f);
const G = (f) => path.join(ASSET, "gpt_src", f);
const IMG = (f) => path.join(DOCS, "images", f);
const CROP = path.join(ASSET, "_crop");
const OUT = path.join(DOCS, "마케팅", "1159_마케팅_가이드_20261218_Ver06.pptx");

const FONT = "Noto Sans KR";
const C = {
  cream: "FAF6EE", cream2: "F1E9DB", creamRow: "FBF8F2",
  night: "211A27", night2: "2C2433", night3: "3A3042",
  ink: "241C28", inkSoft: "5E5560", line: "D9CFC0",
  snow: "F3EDE2", snowSoft: "B9AFC0", lineDark: "4A3F52",
  red: "B5412F", gold: "F0B04A",
};

const TASKS = [
  { name: "커뮤니티 마케팅", img: "div1_community.png", sub: "데모를 해 볼 사람을 모으고 플레이 의견을 받는다." },
  { name: "PV 제작", img: "div2_pv.png", sub: "처음 보는 사람이 해 보고 싶어지는 홍보 영상을 만든다." },
  { name: "스토어 페이지 구성", img: "div3_store.png", sub: "Steam 상점의 이미지 · 영상 · 소개 문구를 준비한다." },
  { name: "로비용 미니게임 기획", img: "div4_minigame.png", sub: "마을 로비에서 즐길 미니게임을 기획한다." },
  { name: "퍼블리셔 접촉", img: "div5_publisher.png", sub: "퍼블리셔에 〈11:59〉를 제안하고 지원 조건을 비교한다." },
  { name: "SNS 관리", img: "div6_sns.png", sub: "개발 일지 · IP 홍보 · 인스타툰 계정을 운영한다." },
  { name: "텀블벅", img: "div7_tumblbug.png", sub: "굿즈 수요를 확인하고 펀딩을 준비한다." },
];
// 업무별 장 수(표지 · 설명 포함) — 목차 쪽수 계산용
const COUNTS = [5, 4, 3, 4, 4, 5, 5];
const FRONT = 5; // 표지 · 목차 · 공통 3장
const START = [];
COUNTS.reduce((p, n, i) => (START[i] = p + 1, p + n), FRONT);
const range = (i) => `${String(START[i]).padStart(2, "0")}–${String(START[i] + COUNTS[i] - 1).padStart(2, "0")}`;

const pres = new pptxgen();
pres.layout = "LAYOUT_WIDE";
pres.author = "정승운";
pres.title = "11:59 마케팅 기획 가이드";

const W = 13.333, H = 7.5, M = 0.6;
const TOP = 1.8, BOTTOM = 6.72;
let page = 0;
const lowRes = [];

const theme = (dark) => dark
  ? { bg: C.night, fg: C.snow, soft: C.snowSoft, acc: C.gold, line: C.lineDark, panel: C.night2, row: C.night3 }
  : { bg: C.cream, fg: C.ink, soft: C.inkSoft, acc: C.red, line: C.line, panel: C.cream2, row: C.creamRow };
const T = (o) => Object.assign({ fontFace: FONT, margin: 0 }, o);
const pad = (n) => String(n).padStart(2, "0");

function footer(s, t, numX = W - M - 1) {
  s.addText("11:59 마케팅 기획 가이드", T({ x: M, y: 7.02, w: 5, h: 0.24, fontSize: 9, color: t.soft }));
  s.addText(pad(page), T({ x: numX, y: 7.02, w: 1, h: 0.24, fontSize: 9, color: t.soft, align: "right" }));
}

function nav(s, t, task) {
  const bw = 0.3, gap = 0.07, x0 = W - M - (bw * 7 + gap * 6);
  for (let i = 0; i < 7; i++) {
    const on = i + 1 === task;
    s.addText(String(i + 1), T({
      x: x0 + i * (bw + gap), y: 0.42, w: bw, h: 0.28, fontSize: 10, bold: true, align: "center", valign: "middle",
      color: on ? (t.bg === C.night ? C.night : C.snow) : t.soft,
      fill: { color: on ? t.acc : t.bg }, line: { color: on ? t.acc : t.line, width: 0.75 },
    }));
  }
}

function base({ dark = false, task, kicker, title, sub, notes }) {
  page += 1;
  const t = theme(dark);
  const s = pres.addSlide();
  s.background = { color: t.bg };
  const k = task ? `업무 ${task} · ${TASKS[task - 1].name}${kicker ? "  |  " + kicker : ""}` : kicker;
  if (k) s.addText(k, T({ x: M, y: 0.42, w: 9.2, h: 0.3, fontSize: 12, bold: true, color: t.acc }));
  if (task) nav(s, t, task);
  if (title) s.addText(title, T({ x: M, y: 0.76, w: W - 2 * M, h: 0.62, fontSize: 26, bold: true, color: t.fg, valign: "top" }));
  if (sub) s.addText(sub, T({ x: M, y: 1.4, w: W - 2 * M, h: 0.34, fontSize: 13.5, color: t.soft }));
  footer(s, t);
  if (notes) s.addNotes(notes);
  return { s, t };
}

function checkRes(file, d, wIn, hIn) {
  const ppi = Math.min(d.width / wIn, d.height / hIn);
  if (ppi < 110) lowRes.push(`${path.basename(file)} ${Math.round(ppi)}ppi (p${page})`);
}

// 비율 유지 배치 — 원본 해상도보다 크게 늘리지 않음(110ppi 상한)
function fitImage(s, file, box, { align = "left", valign = "top", border = null } = {}) {
  const d = sizeOf(file);
  const r = Math.min(box.w / d.width, box.h / d.height, 1 / 110);
  const w = d.width * r, h = d.height * r;
  const x = align === "center" ? box.x + (box.w - w) / 2 : align === "right" ? box.x + box.w - w : box.x;
  const y = valign === "middle" ? box.y + (box.h - h) / 2 : box.y;
  s.addImage({ path: file, x, y, w, h, altText: path.basename(file) });
  checkRes(file, d, w, h);
  if (border) s.addShape(pres.ShapeType.rect, { x, y, w, h, fill: { type: "none" }, line: { color: border, width: 0.75 } });
  return { x, y, w, h };
}

// 영역을 꽉 채우는 이미지 — 영역 비율로 미리 잘라서 넣는다(늘어남 방지)
function coverImage(s, file, box, focusX = 0.5, shade = 0) {
  if (!fs.existsSync(CROP)) fs.mkdirSync(CROP, { recursive: true });
  const d = sizeOf(file);
  const ratio = box.w / box.h;
  const out = path.join(CROP, `${path.parse(file).name}_${ratio.toFixed(3)}_${focusX}_${shade}.png`);
  if (!fs.existsSync(out)) {
    execFileSync("python", ["-c", `
import sys
from PIL import Image
src, dst, ratio, fx, shade = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5])
im = Image.open(src).convert("RGB"); w, h = im.size
if w / h > ratio:
    nw = round(h * ratio); x = round((w - nw) * fx); im = im.crop((x, 0, x + nw, h))
else:
    nh = round(w / ratio); y = (h - nh) // 2; im = im.crop((0, y, w, y + nh))
if shade > 0:
    W2, H2 = im.size; m = Image.new("L", (W2, H2))
    row = [int(255 * shade * (1.0 if x < W2 * 0.34 else max(0.0, 1 - (x - W2 * 0.34) / (W2 * 0.3)) ** 1.5)) for x in range(W2)]
    m.putdata(row * H2)
    im = Image.composite(Image.new("RGB", im.size, (0x21, 0x1A, 0x27)), im, m)
im.save(dst)
`, file, out, String(ratio), String(focusX), String(shade)]);
  }
  const c = sizeOf(out);
  s.addImage({ path: out, ...box, altText: path.basename(file) });
  checkRes(file, c, box.w, box.h);
}

function caption(s, t, text, x, y, w) {
  s.addText(text, T({ x, y, w, h: 0.26, fontSize: 9.5, color: t.soft, valign: "top" }));
}

const LABELS = ["사례 내용", "〈11:59〉에 적용", "기획안에 쓸 것"];
const RX = 7.95, RW = W - M - RX;
function blocks(s, t, bodies, labels = LABELS) {
  const n = bodies.length, gap = 0.22;
  const h = (BOTTOM - TOP - gap * (n - 1)) / n;
  bodies.forEach((body, i) => {
    const y = TOP + i * (h + gap);
    s.addShape(pres.ShapeType.rect, { x: RX, y: y + 0.05, w: 0.05, h: 0.24, fill: { color: t.acc }, line: { color: t.acc, width: 0 } });
    s.addText(labels[i], T({ x: RX + 0.17, y, w: RW - 0.17, h: 0.34, fontSize: 12.5, bold: true, color: t.acc, valign: "top" }));
    s.addText(body, T({ x: RX + 0.17, y: y + 0.42, w: RW - 0.17, h: h - 0.42, fontSize: 12.5, color: t.fg, valign: "top", lineSpacingMultiple: 1.2 }));
  });
}

function rowBlocks(s, t, items, y, h = BOTTOM - y) {
  const n = items.length, gap = 0.35, w = (W - 2 * M - gap * (n - 1)) / n;
  items.forEach(([label, body], i) => {
    const x = M + i * (w + gap);
    s.addShape(pres.ShapeType.rect, { x, y: y + 0.05, w: 0.05, h: 0.24, fill: { color: t.acc }, line: { color: t.acc, width: 0 } });
    s.addText(label, T({ x: x + 0.17, y, w: w - 0.17, h: 0.34, fontSize: 12.5, bold: true, color: t.acc, valign: "top" }));
    s.addText(body, T({ x: x + 0.17, y: y + 0.42, w: w - 0.17, h: h - 0.42, fontSize: 12.5, color: t.fg, valign: "top", lineSpacingMultiple: 1.2 }));
  });
}

const LBOX = { x: M, y: TOP, w: 6.95, h: 4.5 };

function caseSlide({ dark, task, kicker, title, img, cap, items, notes, imgBox = LBOX, border }) {
  const { s, t } = base({ dark, task, kicker, title, notes });
  const r = fitImage(s, img, imgBox, { border: border === undefined ? t.line : border });
  caption(s, t, cap, imgBox.x, r.y + r.h + 0.12, imgBox.w);
  blocks(s, t, items);
  return { s, t, r };
}

function caseSlideMulti({ dark, task, kicker, title, imgs, cap, items, notes, h = 2.3, note }) {
  const { s, t } = base({ dark, task, kicker, title, notes });
  const n = imgs.length, gap = 0.2;
  const cw = (LBOX.w - gap * (n - 1)) / n;
  let bottom = TOP;
  imgs.forEach(([file, label], i) => {
    const r = fitImage(s, file, { x: M + i * (cw + gap), y: TOP, w: cw, h }, { border: t.line });
    s.addText(label, T({ x: r.x, y: r.y + r.h + 0.1, w: cw, h: 0.3, fontSize: 11.5, bold: true, color: t.fg }));
    bottom = Math.max(bottom, r.y + r.h + 0.42);
  });
  if (note) s.addText(note, T({ x: M, y: bottom + 0.12, w: LBOX.w, h: 0.8, fontSize: 12.5, color: t.fg, valign: "top", lineSpacingMultiple: 1.2 }));
  caption(s, t, cap, M, note ? bottom + 1.0 : bottom + 0.12, LBOX.w);
  blocks(s, t, items);
  return { s, t };
}

function table(s, t, rows, { x = M, y = TOP, w = W - 2 * M, colW, rowH = 0.56, fontSize = 12.5, firstBold = true, softCol = -1 }) {
  const data = rows.map((r, ri) => r.map((cell, ci) => ({
    text: cell,
    options: {
      fontFace: FONT, fontSize: ri === 0 ? 11.5 : fontSize, bold: ri === 0 || (firstBold && ci === 0),
      color: ri === 0 ? C.snow : ci === softCol ? t.soft : t.fg,
      fill: { color: ri === 0 ? C.night : (ri % 2 ? t.panel : t.row) },
      valign: "middle", margin: [0, 0.12, 0, 0.12],
    },
  })));
  s.addTable(data, { x, y, w, colW, rowH, border: { type: "solid", color: t.line, pt: 0.75 } });
}

function lead(s, t, label, text, y, w = W - 2 * M, x = M) {
  s.addText([{ text: label + "    ", options: { bold: true, color: t.acc } }, { text, options: { bold: true, color: t.fg } }],
    T({ x, y, w, h: 0.5, fontSize: 13.5, valign: "top" }));
}

// 업무 표지 — 생성 그림 전체 배경, 왼쪽 어두운 영역에 제목과 이 업무의 장 목록
function divider(task, contents) {
  page += 1;
  const s = pres.addSlide();
  const t = theme(true);
  s.background = { color: C.night };
  coverImage(s, G(TASKS[task - 1].img), { x: 0, y: 0, w: W, h: H }, 0.5, 0.82);
  s.addText(`업무 ${pad(task)}`, T({ x: M, y: 1.35, w: 5, h: 0.4, fontSize: 15, bold: true, color: C.gold }));
  s.addText(TASKS[task - 1].name, T({ x: M, y: 1.8, w: 5.0, h: 1.3, fontSize: 32, bold: true, color: C.snow, valign: "top" }));
  s.addText(TASKS[task - 1].sub, T({ x: M, y: 3.1, w: 5.0, h: 0.75, fontSize: 13.5, color: C.snow, valign: "top", lineSpacingMultiple: 1.25 }));
  s.addShape(pres.ShapeType.line, { x: M, y: 4.05, w: 4.5, h: 0, line: { color: C.gold, width: 1 } });
  contents.forEach((c, i) => {
    s.addText(pad(page + 1 + i), T({ x: M, y: 4.25 + i * 0.42, w: 0.5, h: 0.32, fontSize: 11.5, bold: true, color: C.gold }));
    s.addText(c, T({ x: M + 0.55, y: 4.25 + i * 0.42, w: 4.3, h: 0.32, fontSize: 11.5, color: C.snow }));
  });
  footer(s, t);
  s.addNotes(`표지 그림: ChatGPT 생성(2026-12-18), 원본 ${TASKS[task - 1].img}`);
}

// 업무 설명 — 왼쪽 목표 · 제출물 · 확인 기준, 오른쪽 할 일 목록
function brief(task, { goal, todo, deliver, check, note }) {
  const { s, t } = base({ task, kicker: "업무 설명", title: `${TASKS[task - 1].name}에서 할 일` });
  const lw = 4.55;
  let y = TOP;
  [["목표", goal, 1.05], ["제출물", deliver, 1.55], ["확인 지표 (예시)", check, 1.6]].forEach(([label, body, h]) => {
    s.addShape(pres.ShapeType.rect, { x: M, y, w: lw, h, fill: { color: t.panel }, line: { color: t.panel, width: 0 } });
    s.addText(label, T({ x: M + 0.2, y: y + 0.14, w: lw - 0.4, h: 0.3, fontSize: 12, bold: true, color: t.acc }));
    s.addText(body, T({ x: M + 0.2, y: y + 0.48, w: lw - 0.4, h: h - 0.58, fontSize: 12, color: t.fg, valign: "top", lineSpacingMultiple: 1.2 }));
    y += h + 0.18;
  });
  s.addText("숫자 · 일정 · 주기는 예시다. 실제 값은 담당자가 정해 기획안에 적는다.", T({ x: M, y: y - 0.06, w: lw, h: 0.26, fontSize: 9.5, color: t.soft }));
  const rx = M + lw + 0.45, rw = W - M - rx;
  s.addText("할 일", T({ x: rx, y: TOP, w: rw, h: 0.3, fontSize: 12, bold: true, color: t.acc }));
  const rowH = Math.min(0.78, (BOTTOM - TOP - 0.45 - (note ? 0.5 : 0)) / todo.length);
  todo.forEach((item, i) => {
    const yy = TOP + 0.45 + i * rowH;
    s.addShape(pres.ShapeType.line, { x: rx, y: yy, w: rw, h: 0, line: { color: t.line, width: 0.75 } });
    s.addText(pad(i + 1), T({ x: rx, y: yy + 0.1, w: 0.45, h: 0.3, fontSize: 12, bold: true, color: t.acc }));
    s.addText(item, T({ x: rx + 0.5, y: yy + 0.1, w: rw - 0.5, h: rowH - 0.14, fontSize: 12, color: t.fg, valign: "top", lineSpacingMultiple: 1.15 }));
  });
  if (note) s.addText(note, T({ x: rx, y: BOTTOM - 0.4, w: rw, h: 0.3, fontSize: 10.5, color: t.soft }));
  s.addNotes("내용 근거: docs/마케팅/1159_마케팅_계획서_20261218_Ver03.md. 홍보 장면은 VFX · 보스 연출 · 화풍 기준(2026-12-18 결정)으로 수정.");
}

// ═════════════════════════ 01 표지
{
  page += 1;
  const s = pres.addSlide();
  s.background = { color: C.night };
  // 표지 그림: ChatGPT 생성(16:9, 왼쪽 밤하늘을 비운 구도). 기존 01_keyart.png는 가운데 가로 이음매가 있어 쓰지 않는다.
  coverImage(s, G("cover_keyart.png"), { x: 0, y: 0, w: W, h: H }, 0.5, 0.4);
  s.addText("11:59", T({ x: 0.75, y: 0.95, w: 5.2, h: 1.2, fontSize: 66, bold: true, color: C.gold }));
  s.addText("마케팅 기획 가이드", T({ x: 0.75, y: 2.2, w: 5.2, h: 0.7, fontSize: 30, bold: true, color: C.snow }));
  s.addText("마케팅 담당자 업무 7가지와 참고 사례", T({ x: 0.78, y: 3.0, w: 5.2, h: 0.4, fontSize: 15, color: C.snowSoft }));
  s.addText("2026.12.18 · Ver06 · 정승운", T({ x: 0.78, y: 6.6, w: 5.2, h: 0.3, fontSize: 10.5, color: C.snowSoft }));
  s.addNotes("Ver05 → Ver06: 업무별 목차 표지(ChatGPT 그림) · 업무 설명 장 추가, 문장 정리, 꽉 채움 이미지 비율 수정.");
}

// ═════════════════════════ 02 목차
{
  const { s, t } = base({ kicker: "목차", title: "업무 7가지" });
  const cols = 4, gap = 0.25, tw = (W - 2 * M - gap * (cols - 1)) / cols, ih = tw * 9 / 16;
  const tiles = TASKS.map((tk, i) => [G(tk.img), `${pad(i + 1)}  ${tk.name}`, `${range(i)}쪽`]);
  tiles.push([A("own_boss_cards.jpg"), "공통  홍보 기준 · 기획안", "03–05쪽"]);
  tiles.forEach(([img, name, pg], i) => {
    const x = M + (i % cols) * (tw + gap), y = TOP - 0.05 + Math.floor(i / cols) * (ih + 0.95);
    coverImage(s, img, { x, y, w: tw, h: ih });
    s.addText(name, T({ x, y: y + ih + 0.1, w: tw, h: 0.32, fontSize: 13, bold: true, color: t.fg }));
    s.addText(pg, T({ x, y: y + ih + 0.44, w: tw, h: 0.26, fontSize: 10.5, color: t.soft }));
  });
}

// ═════════════════════════ 03 홍보 기준
{
  const { s, t } = base({ dark: true, kicker: "공통 · 홍보 기준", title: "홍보 첫 장면에 넣을 것과 뺄 것" });
  const r = fitImage(s, A("own_boss_cards.jpg"), { x: M, y: TOP - 0.05, w: W - 2 * M, h: 3.0 }, { align: "center" });
  caption(s, t, "〈11:59〉 게임 내 보스 등장 카드 — 1장 달리오스 · 2장 로코모스 · 2장 중간 보스 컨덕터 반 · 4장 크로노 & 템포 · 5장 시간의 주인", M, r.y + r.h + 0.08, W - 2 * M);
  rowBlocks(s, t, [
    ["화려한 VFX", "탄막 · 폭발 · 피격처럼 소리 없이 봐도 눈에 띄는 장면. 영상 첫 3초와 첫 스크린샷에 쓴다."],
    ["보스 연출", "보스 등장 카드와 거대한 보스의 공격 패턴. 한 컷으로 싸울 상대를 보여준다."],
    ["독특한 화풍", "시계 · 기차 · 서부를 섞은 보스와 고양이 사수. 썸네일 크기에서도 알아볼 수 있는 실루엣과 색."],
  ], 5.12, 1.2);
  lead(s, t, "뺄 것", "아이템 · 탄 배치 같은 복잡한 규칙 설명. 첫 화면과 첫 3초에는 넣지 않는다.", 6.38);
}

// ═════════════════════════ 04 목표별 확인 방법
{
  const { s, t } = base({ kicker: "공통 · 기획안 검토", title: "목표별 콘텐츠와 확인 방법" });
  table(s, t, [
    ["목표", "콘텐츠", "담당자가 정할 것", "확인할 행동"],
    ["알리기", "쇼츠 · 커뮤니티 영상 · PV", "첫 3초에 넣을 VFX · 보스 장면", "데모 · 상점 페이지 방문"],
    ["해 보게 하기", "데모 안내 · 테스트 모집", "실행 전에 알려줄 정보", "데모 실행, 첫 보스전 도달"],
    ["개발 과정 보여주기", "개발 일지 · 수정 전후 비교", "전후를 같은 조건으로 찍는 방법", "어느 부분이 나아졌는지 댓글 · 후기"],
    ["팬 만들기", "캐릭터 연재 · 참여 행사 · 펀딩", "매번 반복할 캐릭터 특징", "저장 · 공유 · 다음 편 반응"],
  ], { colW: [2.1, 3.3, 3.4, 3.33], rowH: 0.62 });
  s.addText("비교할 사례는 게시 기간과 대상이 비슷한 것으로 고른다.\n조회 수가 많아도 방문 · 실행 · 저장으로 이어졌는지 따로 확인한다.", T({ x: M, y: 5.4, w: W - 2 * M, h: 0.9, fontSize: 13.5, bold: true, color: t.fg, valign: "top", lineSpacingMultiple: 1.3 }));
}

// ═════════════════════════ 05 기획안 작성 순서
{
  const { s, t } = base({ dark: true, kicker: "공통 · 기획안 한 장", title: "기획안 한 장 작성 순서" });
  [
    ["01", "대상과 목적", "누가 어떤 상황에서 보고, 본 뒤에 무엇을 하길 바라는지 적는다."],
    ["02", "사례와 근거", "실제 사례 화면을 붙이고, 화면에 보이는 사실과 내 해석을 나눠 적는다."],
    ["03", "〈11:59〉 장면", "VFX · 보스 · 화풍이 잘 보이는 장면 두 개를 고르고 하나를 추천한다."],
    ["04", "확인 방법", "반응을 볼 기간과 숫자를 정한다. 예상과 다를 때 바꿀 부분도 적는다."],
  ].forEach(([n, h, b], i) => {
    const y = TOP + 0.1 + i * 1.0;
    s.addShape(pres.ShapeType.line, { x: M, y: y + 0.82, w: W - 2 * M, h: 0, line: { color: t.line, width: 0.75 } });
    s.addText(n, T({ x: M, y, w: 0.7, h: 0.5, fontSize: 18, bold: true, color: t.acc }));
    s.addText(h, T({ x: M + 0.8, y, w: 2.6, h: 0.5, fontSize: 16.5, bold: true, color: t.acc }));
    s.addText(b, T({ x: M + 3.5, y: y + 0.03, w: W - 2 * M - 3.5, h: 0.6, fontSize: 14.5, color: t.fg, valign: "top" }));
  });
  lead(s, t, "검토 기준", "다른 사람이 기획안만 읽고 무엇을 촬영할지 알 수 있는가", 6.15);
}

// ═════════════════════════ 업무 1 · 커뮤니티 마케팅
divider(1, ["커뮤니티 마케팅에서 할 일", "팬이 캐릭터로 직접 만들어 올리는 행사", "테스트 참가자에게 확인할 내용 알리기", "체험판 페이지 구성"]);
brief(1, {
  goal: "무료 데모(1장 ~ 2장 보스 로코모스) 체험자를 모으고 플레이 의견을 받는다.",
  todo: [
    "게시 채널: 디시인사이드 인디게임 갤러리 · 인디 게임 개발 갤러리 · Reddit r/playmygame · itch.io 개발일지",
    "채널마다 게시 규칙, 데모 링크 허용 여부, AI 활용 고지 방식을 먼저 확인한다.",
    "국내 글과 영문 글은 하루 이상 간격을 둔다. 첫 글의 설치 문제를 해결한 뒤 다음 채널에 올린다.",
    "게시 당일에는 실행 오류 답변을 먼저 하고, 일주일 뒤 같은 글에 바뀐 점과 버전을 추가한다.",
    "글에 넣는 이미지 · 움짤은 보스전과 VFX 장면으로 고른다.",
  ],
  deliver: "채널별 게시 일정표\n국내 · 영문 게시글 초안\n받은 의견 정리표",
  check: "데모 공개 후 8주 동안\nitch.io 다운로드 100회\n유효 후기 10건(도달 구간 포함, 1인 1건)",
});
caseSlide({
  dark: true, task: 1, kicker: "Cult of the Lamb",
  title: "팬이 캐릭터로 직접 만들어 올리는 행사",
  img: A("cotl_lantern_contest.png"), border: null,
  cap: "Massive Monster  /  Steam 공지 「Lambert-O'-Lantern Contest」 2023.10",
  items: [
    "게임 속 캐릭터 모양으로 호박을 꾸미는 콘테스트. Reddit이나 공식 Discord에 사진을 올리고, 1인 1작품, 10월 31일 마감. 개발사 심사상과 커뮤니티 투표상을 따로 줬다.",
    "고양이 사수나 보스처럼 따라 그리기 쉬운 대상을 주제로 정한다. 게임 규칙을 알아야 참여할 수 있는 주제는 쓰지 않는다.",
    "참가 방법, 준비물, 게시 장소, 운영에 드는 시간. 참가작을 다시 소개할 때 받을 동의 절차.",
  ],
  notes: "출처 https://store.steampowered.com/news/app/1313140/view/5779865497735076268 (확인 2026-12-18).",
});
caseSlide({
  task: 1, kicker: "Hades II",
  title: "테스트 참가자에게 확인할 내용 알리기",
  img: A("hades2_techtest_post.png"),
  cap: "Supergiant Games  /  「HADES II Technical Test Update」 2024.04",
  items: [
    "Steam '접근 요청'으로 신청을 받고 소수부터 초대했다. 문제를 고친 뒤 인원을 늘렸다. 공지에 첫 지역만 포함되고 저장 데이터가 본편으로 넘어가지 않는다고 적었다.",
    "데모 범위(2장까지), 데모가 끝났을 때 나오는 안내, 저장 분리를 공지 첫 화면에 같은 순서로 적는다. 국내 커뮤니티와 Reddit에서 물어볼 질문을 나눈다.",
    "참가 조건, 플레이 구간, 관찰할 행동, 답변 양식. 받은 답에 따라 무엇을 고칠지.",
  ],
  notes: "출처 https://www.supergiantgames.com/blog/hades2-tech-test-sign-up/ (확인 2026-12-18).",
});
caseSlide({
  task: 1, kicker: "Backpack Hero",
  title: "체험판 페이지 구성",
  img: A("backpackhero_itch.png"),
  cap: "Backpack Hero  /  itch.io 페이지 — 브라우저 실행 버튼 아래 Steam 찜 위젯",
  items: [
    "페이지 맨 위에서 바로 실행할 수 있다. 본문 첫 줄에 Steam 찜 요청을 두고, 그 아래 조작법 · Discord 피드백 링크 · 개발 로그를 붙였다.",
    "페이지 첫 화면에 보스전 영상이나 VFX 스크린샷을 둔다. 실행 전에 필요한 정보와 플레이 후 안내를 나눠 적는다.",
    "방문 → 실행 → 후기 작성까지의 화면 순서. 중간에 그만둔 사람도 의견을 남길 수 있는 경로.",
  ],
  notes: "출처 https://thejaspel.itch.io/backpack-hero (확인 2026-12-18).",
});

// ═════════════════════════ 업무 2 · PV 제작
divider(2, ["PV 제작에서 할 일", "상점 첫 영상은 애니메이션 트레일러", "〈11:59〉 보스 등장 장면"]);
brief(2, {
  goal: "Steam 상점과 SNS에 쓸 홍보 영상을 만든다. 처음 보는 사람이 첫 3초 안에 해 보고 싶어지게 한다.",
  todo: [
    "첫 3초에 보스 등장이나 화려한 VFX 장면을 넣는다. 탄 배치 같은 규칙 설명은 넣지 않는다.",
    "데모 범위인 1 · 2장 장면만 쓴다. 로코모스의 최후와 고양이의 정체는 공개하지 않는다.",
    "게임 화면은 실제 시점 · 속도 · HUD를 그대로 쓴다. 추가 합성은 장면 전환과 타이틀에만 쓴다.",
    "원본은 16:9 · 1080p 이상 · 60fps로 녹화하고, 효과음 · 배경음 · 자막을 따로 받는다.",
    "기존 발표용 30초 영상은 3 · 4장 장면이 있어 쓰지 않고 새로 녹화한다.",
  ],
  deliver: "콘티와 컷별 게임 장면 목록\nSteam 첫 영상(예: 35초)\nShorts · Reels(예: 15초)\n커뮤니티용 반복 영상(예: 6초)",
  check: "첫 3초 유지율\n끝까지 본 비율\n영상을 보고 데모 · 상점 페이지에 들어온 수",
});
caseSlide({
  dark: true, task: 2, kicker: "Hades",
  title: "상점 첫 영상은 애니메이션 트레일러",
  img: A("hades_steam_store.png"),
  cap: "Hades  /  Steam 상점 상단 — 첫 영상 1:25 애니메이션 트레일러, 둘째 영상 플레이",
  items: [
    "Steam 상점 첫 영상은 1분 25초짜리 애니메이션 트레일러이고, 두 번째가 플레이 영상이다. 그 뒤 스크린샷은 모두 실제 전투 화면이다.",
    "PV 첫 장면에 보스 등장이나 화려한 VFX를 넣는다. 첫 3초 안에 고양이 사수와 보스가 나와야 한다.",
    "콘티와 컷별 게임 장면 목록. 상점 영상과 SNS 15초 영상에 함께 쓸 컷 표시.",
  ],
  notes: "출처 https://store.steampowered.com/app/1145360/Hades/ (확인 2026-12-18).",
});
{
  const { s, t } = base({ dark: true, task: 2, kicker: "〈11:59〉", title: "〈11:59〉 보스 등장 장면" });
  const r = fitImage(s, IMG("boss_intro/strip_ch2_boss.jpg"), { x: M, y: TOP, w: W - 2 * M, h: 2.2 }, { align: "center" });
  const fw = r.w / 4;
  ["멀리서 보이는 실루엣", "증기와 함께 다가옴", "이름 카드", "카드가 빠지고 전투 시작"].forEach((l, i) =>
    s.addText(l, T({ x: r.x + i * fw, y: r.y + r.h + 0.1, w: fw, h: 0.3, fontSize: 11.5, bold: true, color: t.fg, align: "center" })));
  caption(s, t, "〈11:59〉 2장 보스 로코모스 등장 — 게임 내 캡처 4컷", M, r.y + r.h + 0.48, W - 2 * M);
  rowBlocks(s, t, [
    ["장면 구성", "멀리서 보스 실루엣이 보이고, 증기와 함께 가까워진 뒤 이름 카드가 지나가고 전투가 시작된다."],
    ["PV에서 정할 것", "보스 등장을 넣을 시점, 1 · 2장 보스(달리오스 · 컨덕터 반 · 로코모스) 중 쓸 보스."],
    ["기획안에 쓸 것", "컷 순서와 길이, 효과음 위치. 게임 화면을 그대로 쓸 컷과 다시 녹화할 컷."],
  ], 4.75, 1.95);
}

// ═════════════════════════ 업무 3 · 스토어 페이지 구성
divider(3, ["스토어 페이지 구성에서 할 일", "스크린샷 대부분을 전투 장면으로 채운 상점 페이지"]);
brief(3, {
  goal: "Steam 출시 예정 페이지를 열고 데모 버튼을 연결한다.",
  todo: [
    "캡슐 이미지 4종: 헤더 920×430 · 소형 462×174 · 메인 1232×706 · 세로 748×896. 소형은 모자 실루엣과 로고만 넣는다.",
    "미디어 순서: 35초 플레이 영상 → PV → 스크린샷. 첫 영상 앞부분에 긴 암전이나 글자 화면을 넣지 않는다.",
    "스크린샷은 실제 게임 화면 1920×1080 이상. 앞쪽은 보스전과 VFX 장면으로 채운다.",
    "짧은 소개는 국문 · 영문으로 쓰고, 지원 언어와 기능은 실제로 지원하는 것만 표시한다.",
    "최종 빌드에 들어간 AI 활용 범위(원화 · 3D · 음원 · 번역)를 Steam 콘텐츠 설문에 반영한다.",
  ],
  deliver: "캡슐 이미지 시안 4종\n스크린샷 순서표\n국문 · 영문 짧은 소개",
  check: "추적 링크 방문 수 대비 찜 추가 수\n방문이 0건이면 판단하지 않는다.",
  note: "규격 출처: partner.steamgames.com/doc/store/assets/standard",
});
{
  const { s, t } = base({ task: 3, kicker: "Enter the Gungeon", title: "스크린샷 대부분을 전투 장면으로 채운 상점 페이지" });
  const gw = (W - 2 * M - 0.25) / 2;
  const a = fitImage(s, A("gungeon_vfx.png"), { x: M, y: TOP, w: gw, h: 3.4 }, { border: t.line });
  fitImage(s, A("gungeon_boss.png"), { x: M + gw + 0.25, y: TOP, w: gw, h: 3.4 }, { border: t.line });
  caption(s, t, "Enter the Gungeon  /  Steam 상점 스크린샷 2장(왼쪽 탄막 VFX · 오른쪽 보스전) · Dodge Roll 개발, Devolver Digital 배급 (2016)", M, a.y + a.h + 0.1, W - 2 * M);
  rowBlocks(s, t, [
    [LABELS[0], "Steam 상점 스크린샷 34장 중 대부분이 탄막 · 폭발 · 보스전이다. 상점이나 대화 화면은 몇 장 되지 않는다."],
    [LABELS[1], "앞쪽 스크린샷 4장은 보스전과 VFX 장면으로 채운다. 인벤토리 · 장전 화면은 뒤에 둔다."],
    [LABELS[2], "스크린샷 순서와 장면별 촬영 조건(보스 · 구도 · 효과). 작게 줄였을 때도 알아볼 수 있는지 확인."],
  ], 5.55, 1.2);
  s.addNotes("출처 https://store.steampowered.com/app/311690/Enter_the_Gungeon/ (확인 2026-12-18).");
}

// ═════════════════════════ 업무 4 · 로비용 미니게임 기획
divider(4, ["로비용 미니게임 기획에서 할 일", "거점 미니게임 참고 사례 3종", "마을 지도에 놀이 시설을 표시한 공식 사이트"]);
brief(4, {
  goal: "마을 로비에서 한 판 더 하고 싶어지는 미니게임 1종을 기획한다.",
  todo: [
    "참고 게임 3종(스플래툰 · 별의 커비 디스커버리 · 파이널 판타지 VII 리메이크)의 거점 미니게임을 직접 확인한다.",
    "조작 방식이 서로 다른 후보 3종을 정리한다.",
    "추천안 1종의 진입 · 조작 · 판정 · 보상 · 복귀 규칙을 정한다.",
    "홍보 영상에 쓸 15초 장면을 고른다.",
  ],
  deliver: "첫 주 제출\n후보 3종 비교표\n추천안 1종 상세 기획서\n15초 영상 콘티",
  check: "설명 없이 플레이 방법을 알 수 있는가\n한 판이 끝난 뒤 다시 하고 싶은 이유가 있는가",
  note: "상세 의뢰서: docs/마케팅/1159_로비_미니게임_기획_의뢰.md",
});
{
  const { s, t } = base({ task: 4, kicker: "참고 게임 3종", title: "거점 미니게임 참고 사례 3종", sub: "기존 게임이 마을이나 거점에 미니게임을 어떻게 넣었는지 비교한다." });
  const imgW = 3.3;
  const r = fitImage(s, A("splatoon_squidjump.png"), { x: W - M - imgW, y: 2.05, w: imgW, h: 2.4 }, { border: t.line });
  caption(s, t, "스플래툰 · 광장의 Squid Jump 오락기", r.x, r.y + r.h + 0.1, imgW);
  const tw = W - 2 * M - imgW - 0.3;
  table(s, t, [
    ["참고 게임", "거점에서 하는 행동", "살펴볼 점"],
    ["스플래툰", "오락기 버튼을 누른 만큼 점프", "입력 한 번의 결과가 바로 보인다"],
    ["별의 커비 디스커버리", "마을 카페에서 주문 처리", "진행할수록 마을 시설이 늘어난다"],
    ["파이널 판타지 VII 리메이크", "주점에서 다트 던지기", "점수가 다시 도전할 이유가 된다"],
  ], { y: 2.05, w: tw, colW: [2.55, 2.6, tw - 5.15], rowH: 0.66, fontSize: 12 });
  lead(s, t, "기획 과제", "조작 방식이 다른 후보 3종을 비교하고, 후보마다 홍보에 쓸 장면을 고른다.", 5.35);
  s.addNotes("출처 splatoon.nintendo.com/base/en/world/inkopolis/squid-jump/ · nintendo.com/sg/switch/arzg/town/ · FF7R 다트는 7번가 세븐스 헤븐 주점(3장) 미니게임.");
}
caseSlide({
  task: 4, kicker: "별의 커비 디스커버리",
  title: "마을 지도에 놀이 시설을 표시한 공식 사이트",
  img: A("kirby_waddledee_town.png"),
  cap: "Nintendo  /  공식 사이트 「와들디 마을」 — 시설마다 핀 표시",
  items: [
    "와들디를 구할수록 마을 시설이 늘어난다. 공식 사이트는 마을 전경 위에 시설 위치를 핀으로 표시하고 하나씩 소개한다.",
    "마을에서 미니게임을 둘 장소를 정한다. 처음 보는 사람이 조작과 결과를 한 번에 볼 수 있는 장면을 찾는다.",
    "추천안 1종의 진입 · 조작 · 판정 · 보상 · 복귀 규칙과 15초 콘티. 설명 없이 플레이 방법을 알 수 있는지 확인.",
  ],
  notes: "출처 https://www.nintendo.com/sg/switch/arzg/town/index.html (확인 2026-12-18).",
});

// ═════════════════════════ 업무 5 · 퍼블리셔 접촉
divider(5, ["퍼블리셔 접촉에서 할 일", "국내 후보 3곳", "해외 후보 2곳"]);
brief(5, {
  goal: "퍼블리셔의 지원 조건을 받아 Steam 직접 출시와 비교한다.",
  todo: [
    "우선 제안 대상: 국내 Enter the Game, 해외 Pretty Soon. 순서는 제안 순서이고 계약 가능성과는 관계없다.",
    "1월(예시): 보스전 · VFX 중심 플레이 영상과 한 · 영 소개서 한 장을 만든다.",
    "2월(예시): 데모를 처음 해 보는 사람(예: 10명)의 플레이를 관찰하고 빌드 버전을 기록한다.",
    "3월(예시): 두 회사의 접수 상태를 다시 확인한 뒤 제안한다.",
    "조건 비교 항목: 홍보 지역 · 번역 · QA · 비용과 선회수 · 매출 배분 · 계약 기간 · 캐릭터 · 굿즈 권리 · 할인 결정권",
  ],
  deliver: "회사별 제안 메일과 소개서\n플레이 관찰 기록\n조건 비교표",
  check: "정한 날짜(예: 4월 말)까지 출시 일정과 지원 범위가 정해지지 않으면 Steam 직접 출시를 이어간다.\n공개되지 않은 계약 조건은 '미정'으로 적는다.",
});
{
  const { s, t } = base({ task: 5, kicker: "국내 3곳 · 2026.12.18 조사", title: "국내 후보 3곳", sub: "Enter the Game에 먼저 제안한다. 빌드나 영상만으로 지원할 수 있고, 로그라이크 · 로그라이트를 관심 장르로 밝혔다." });
  table(s, t, [
    ["국내 후보", "관련 작품", "〈11:59〉 제안 방법"],
    ["Enter the Game", "Starward Protocol · 탄막 슈팅", "문의 양식에 보스전 · VFX 중심 플레이 영상 첨부"],
    ["레드브릭하우스", "Badassgard · 2027년 출시 예정", "1 · 2장 빌드로 해외 시연 협업 문의"],
    ["사이코플럭스", "Frantic Dimension · 트윈 스틱 슈팅", "이메일로 신규 접수 여부와 번역 지원 범위 확인"],
  ], { y: 2.05, colW: [2.6, 4.2, 5.33], rowH: 0.66 });
  lead(s, t, "공개 조건", "계약금 2,000달러(선지급, 출시 후 개발사 몫에서 차감) · 수익 8:2(개발사 8) · 상점 페이지 · Steamworks 계정 · 사업자 등록 없이 지원 가능", 5.05);
  s.addNotes("출처 https://www.enterthegamestudio.com/ FAQ (확인 2026-12-18).");
}
{
  const { s, t } = base({ task: 5, kicker: "해외 2곳 · 2026.12.18 조사", title: "해외 후보 2곳", sub: "Pretty Soon에 먼저 제안한다. Jaspel의 〈Backpack Hero〉 · 〈Moon Watch〉를 배급했다." });
  table(s, t, [
    ["비교 항목", "Pretty Soon", "IndieArk"],
    ["검토 이유", "1인 개발자와 소규모 팀 지원, 100% 선회수 없음", "〈Peglin〉 · 〈Backpack Hero〉 공동 배급"],
    ["요청할 협업", "영문 데모 홍보와 튜토리얼 번역 검수", "중국어권 홍보와 현지화"],
    ["제안 메일", "publishing@prettysoon.games", "pitch@indieark.com"],
  ], { y: 2.05, colW: [2.2, 5.0, 4.93], rowH: 0.66 });
  lead(s, t, "제안 영상", "보스 등장과 탄막 전투로 시작하고, 규칙 설명은 뒤에 둔다.", 5.05);
  s.addNotes("출처 https://prettysoon.games/about/ · https://indieark.com/ · Steam 상점 배급사 표기 (확인 2026-12-18).");
}

// ═════════════════════════ 업무 6 · SNS 관리
divider(6, ["SNS 관리에서 할 일", "한 편에 질문 하나씩 다루는 개발 일지", "같은 주인공으로 이어 가는 짧은 애니메이션", "게임을 모르는 독자도 읽을 수 있는 인스타툰"]);
brief(6, {
  goal: "개발 과정을 꾸준히 보여주고, 게임을 모르는 사람에게 고양이 사수와 보스를 알린다.",
  todo: [
    "계정 두 개로 나눈다. YouTube Shorts는 개발 일지, Instagram은 IP 홍보와 인스타툰.",
    "개발 일지: 예) 화 · 금 주 2회, 15~30초. 주제는 보스 패턴 · VFX 제작처럼 전후 차이가 큰 것.",
    "IP 홍보: 예) 목요일 주 1회. 인스타툰은 몇 편(예: 4편)을 먼저 시험 연재한다.",
    "고정 게시물: 개발 일지 계정은 게임 소개 영상과 최신 데모 안내, IP 계정은 인물 소개 · 첫 만화 · 대표 PV.",
  ],
  deliver: "첫 4주 편성표\n인스타툰 시험 연재분 콘티\n계정별 고정 게시물",
  check: "개발 일지: 첫 3초 유지율 · 끝까지 본 비율 · 프로필 방문\nIP 홍보: 도달 대비 저장 · 공유 · 프로필 방문",
});
caseSlide({
  task: 6, kicker: "개발 일지 · Game Maker's Toolkit",
  title: "한 편에 질문 하나씩 다루는 개발 일지",
  img: A("gmtk_developing_list.png"),
  cap: "Game Maker's Toolkit  /  「Developing」 연재 중 3편 (Mind Over Magnet 제작기)",
  items: [
    "한 게임의 제작 과정을 연재하면서 편마다 질문 하나만 다룬다. 퍼즐 만드는 법, 설계 결정이 어려운 이유, 게임 전체를 바꾼 이유.",
    "보스 패턴 · VFX 제작처럼 전후 차이가 큰 주제를 고른다.",
    "실제로 불편했던 점, 바꾼 이유, 다시 확인할 행동을 한 줄씩. 결과를 아직 모르면 확인 방법.",
  ],
  notes: "출처 https://www.youtube.com/watch?v=akeVPZLZejY 외 (확인 2026-12-18).",
});
caseSlideMulti({
  dark: true, task: 6, kicker: "IP 홍보 · Cult of the Lamb",
  title: "같은 주인공으로 이어 가는 짧은 애니메이션",
  imgs: [[A("cotl_short1.png"), "Hook, Lamb and Sinker"], [A("cotl_short2.png"), "Leshy's Kitchen Nightmare"], [A("cotl_short3.png"), "Hide and Sheep!"]],
  h: 1.7,
  note: "세 썸네일 모두 양 · 제목 띠 · 분홍 보라 색은 그대로 두고, 상황과 조연만 바꿨다.",
  cap: "Massive Monster  /  공식 YouTube 애니메이션 단편 3편 썸네일",
  items: [
    "세 편 모두 양이 주인공이고 낚시 · 요리 · 숨바꼭질로 상황만 바뀐다. 게임을 몰라도 표정과 배경으로 내용을 알 수 있다.",
    "고양이 사수의 성격 중 매번 반복할 것과 회마다 바꿀 상황을 정한다. 보스를 조연으로 넣을지도 정한다.",
    "반복할 특징 한 가지와 회마다 바꿀 상황 후보.",
  ],
  notes: "출처 Massive Monster YouTube: suj0HVsGG_U / Jm8ydafSU4g / YJXw0iSlSjU (확인 2026-12-18).",
});
caseSlide({
  task: 6, kicker: "인스타툰 · 키키캐키캡 (이게게개임)",
  title: "게임을 모르는 독자도 읽을 수 있는 인스타툰",
  img: A("kikicaps_instatoon_grid.png"),
  cap: "이게게개임 공식 Instagram @igegegaeim  /  게시물 64 · 팔로워 1,315 (2026.12.18)",
  items: [
    "텀블벅 484%를 달성한 국내 인디팀. 개발 만화 「이건 게임 개발 만화임」 42화와 '개발 일지' 카드를 번갈아 올린다. 표지 양식이 일정해서 목록에서 바로 구분된다.",
    "고양이가 원하는 것과 이를 막는 일을 먼저 정한다. 탄 배치처럼 규칙을 알아야 이해되는 소재는 쓰지 않는다.",
    "첫 독자에게 필요한 배경 설명, 그림으로 보여줄 감정, 마지막 컷. 표지 양식과 제목 규칙.",
  ],
  notes: "출처 https://www.instagram.com/igegegaeim/ (확인 2026-12-18).",
});

// ═════════════════════════ 업무 7 · 텀블벅
divider(7, ["텀블벅에서 할 일", "마감 프로젝트 4건 비교", "게임 프로젝트 대표 이미지 비교", "실물 사진으로 크기와 쓰임을 보여준 굿즈"]);
brief(7, {
  goal: "고양이 사수 키링 1종으로 굿즈 수요를 확인한다. 게임 판매와 따로 운영한다.",
  todo: [
    "마감된 프로젝트의 후원자 수 · 달성률 · 1인당 약정액을 비교한다.",
    "IP 계정에서 가격(예: 배송 포함 15,000원)을 2주 동안 보여주고 참여 의향을 받는다. 기준 인원에 못 미치면 제작을 보류한다.",
    "샘플을 만든 뒤 고리 당김 · 낙하 · 인쇄 마찰을 시험하고 최종 견적을 받는다.",
    "상세 페이지 순서: 실물 사진 → 크기 · 구성(게임 키 미포함) → 예산과 일정 → 배송 · 교환 안내",
    "생성형 AI를 쓴 경우 텀블벅 지침에 따라 표시한다.",
  ],
  deliver: "마감 프로젝트 비교표\n도안 2안과 가격 조사 결과\n상세 페이지 초안",
  check: "가격을 본 뒤 '이 가격에 참여' 응답 수\n기준 인원(예: 40명) 미만이면 제작 보류",
});
{
  const { s, t } = base({ task: 7, kicker: "마감 프로젝트 비교", title: "마감 프로젝트 4건 비교" });
  const imgW = 3.4;
  const r = fitImage(s, A("kikicaps_tumblbug.png"), { x: W - M - imgW, y: TOP, w: imgW, h: 3.3 }, { border: t.line });
  caption(s, t, "키키캐키캡 텀블벅 상단 — 데모 · 찜 안내", r.x, r.y + r.h + 0.1, imgW);
  const tw = W - 2 * M - imgW - 0.3;
  table(s, t, [
    ["프로젝트", "후원자 · 달성률", "살펴볼 점"],
    ["키키캐키캡", "487명 · 484%", "소개 첫머리에 Steam 데모 링크와 찜 요청을 넣었다"],
    ["Cosmo Cat", "211명 · 332%", "첫 화면에 게임의 어떤 점을 내세웠는지"],
    ["푸딩 고양이 인형 키링", "46명 · 202%", "사진에 실물 모양과 쓰임이 보이는지"],
    ["묘신계 아크릴 키링", "10명 · 33% 무산", "목표를 채우려면 몇 명이 필요했는지"],
  ], { w: tw, colW: [2.1, 1.75, tw - 3.85], rowH: 0.62, fontSize: 12 });
  s.addText("목표액과 보상 구성이 다르면 달성률만으로 수요를 비교하기 어렵다.", T({ x: M, y: 5.35, w: tw, h: 0.4, fontSize: 13.5, bold: true, color: t.acc }));
  s.addText("〈11:59〉는 가격을 보고도 참여하겠다는 사람 수를 확인한다.", T({ x: M, y: 5.8, w: tw, h: 0.4, fontSize: 12.5, color: t.soft }));
  s.addNotes("출처 tumblbug.com/kkckc · /cosmocat · /puddingcat · /meoshin (모두 마감, 확인 2026-12-18).");
}
caseSlideMulti({
  dark: true, task: 7, kicker: "대표 이미지",
  title: "게임 프로젝트 대표 이미지 비교",
  imgs: [[A("tb_cosmocat.png"), "Cosmo Cat · 211명 · 332% 성공"], [A("tb_takemybomb.png"), "TAKE MY BOMB · 21명 · 57% 무산"]],
  h: 3.05,
  cap: "텀블벅  /  각 프로젝트의 실제 대표 이미지 (모두 비디오 게임 분류, 마감)",
  items: [
    "Cosmo Cat은 어두운 바탕에 빛나는 제목, TAKE MY BOMB은 강한 색 대비와 캐릭터를 앞세웠다. 목표액 · 보상 · 팬층이 달라서 이미지만으로 결과를 설명할 수는 없다.",
    "표지에 고양이 사수와 보스 중 무엇을 크게 넣을지 정한다. 작게 줄여도 화풍이 보이는지 확인한다.",
    "축소한 표지 후보와 선택 이유. 제목을 읽기 전에 무엇이 먼저 보였는지 주변에 물어본 결과.",
  ],
  notes: "출처 tumblbug.com/cosmocat · /takemybomb (확인 2026-12-18).",
});
caseSlide({
  task: 7, kicker: "푸딩 고양이 인형 키링",
  title: "실물 사진으로 크기와 쓰임을 보여준 굿즈",
  img: A("tb_puddingcat.png"),
  imgBox: { x: M, y: TOP, w: 6.95, h: 4.45 },
  cap: "띵히 스튜디오  /  텀블벅 대표 이미지 · 46명 · 202% (2026.07)",
  items: [
    "디저트 색과 고양이 모양을 합친 인형 키링. 사진만 봐도 크기 · 다는 방법 · 쓰임을 알 수 있다.",
    "누가 어디에 쓸 물건인지 먼저 정한다. 그다음 고양이 사수 · 보스 · 회중시계 중 상품에 넣을 요소를 고른다.",
    "쓰는 장면이 보이는 사진 목록과 수요 조사 방법. 도안 선호와 배송비 포함 가격에 대한 구매 의향을 따로 묻는다.",
  ],
  notes: "출처 https://tumblbug.com/puddingcat (확인 2026-12-18).",
});

// ═════════════════════════ 첫 회의 준비
{
  page += 1;
  const s = pres.addSlide();
  s.background = { color: C.night };
  const t = theme(true);
  const ix = 7.6;
  coverImage(s, IMG("boss_intro/card_ch2_boss.jpg"), { x: ix, y: 0, w: W - ix, h: H });
  s.addText("첫 기획 회의", T({ x: M, y: 0.42, w: 6, h: 0.3, fontSize: 12, bold: true, color: C.gold }));
  s.addText("첫 기획 회의 준비 자료", T({ x: M, y: 0.76, w: 6.8, h: 0.62, fontSize: 26, bold: true, color: C.snow }));
  [["01", "업무별 사례 비교", "사례 화면과 출처, 참고할 점과 한계"],
   ["02", "홍보 장면 목록", "VFX · 보스 · 화풍별 게임 화면 후보"],
   ["03", "업무별 추천안", "채널, 확인할 반응, 수정 기준"],
   ["04", "로비 미니게임", "후보 3종 비교표, 추천안 상세 기획서, 15초 콘티"]].forEach(([n, h, b], i) => {
    const y = 1.95 + i * 1.02;
    s.addText(n, T({ x: M, y, w: 0.7, h: 0.4, fontSize: 16, bold: true, color: C.gold }));
    s.addText(h, T({ x: M + 0.8, y, w: 6.0, h: 0.4, fontSize: 16.5, bold: true, color: C.snow }));
    s.addText(b, T({ x: M + 0.8, y: y + 0.45, w: 6.0, h: 0.34, fontSize: 12.5, color: C.snowSoft }));
  });
  lead(s, t, "회의에서 정할 것", "먼저 진행할 업무와 필요한 자료", 6.2, 6.8);
  footer(s, t, ix - 1.35);
}

// ═════════════════════════ 출처
{
  const { s, t } = base({ kicker: "참고 자료 · 확인일 2026.12.18", title: "사례 출처" });
  const p = (i, k) => pad(START[i] + k);
  const src = [
    [p(0, 2), "Cult of the Lamb · Lambert-O'-Lantern Contest", "store.steampowered.com/news/app/1313140/view/5779865497735076268"],
    [p(0, 3), "Hades II Technical Test Update", "supergiantgames.com/blog/hades2-tech-test-sign-up"],
    [p(0, 4), "Backpack Hero · itch.io", "thejaspel.itch.io/backpack-hero"],
    [p(1, 2), "Hades · Steam", "store.steampowered.com/app/1145360"],
    [p(2, 2), "Enter the Gungeon · Steam", "store.steampowered.com/app/311690"],
    [`${p(3, 2)} · ${p(3, 3)}`, "스플래툰 Squid Jump · 커비 와들디 마을", "splatoon.nintendo.com · nintendo.com/sg/switch/arzg/town"],
    [p(4, 2), "Enter the Game 공개 조건 · FAQ", "enterthegamestudio.com"],
    [p(4, 3), "Pretty Soon · IndieArk · Moon Watch · Backpack Hero", "prettysoon.games/about · indieark.com · Steam 2878030 · 1970580"],
    [p(5, 2), "Game Maker's Toolkit · Developing 9 · 3 · 13", "youtube.com/watch?v=akeVPZLZejY"],
    [p(5, 3), "Cult of the Lamb 애니메이션 단편 3편", "youtube.com/@MassiveMonster"],
    [p(5, 4), "이게게개임 Instagram", "instagram.com/igegegaeim"],
    [`${p(6, 2)}–${p(6, 4)}`, "텀블벅 키키캐키캡 · Cosmo Cat · TAKE MY BOMB · 푸딩 고양이 · 묘신계", "tumblbug.com/kkckc · /cosmocat · /takemybomb · /puddingcat · /meoshin"],
  ];
  table(s, t, [["장", "자료", "주소"], ...src], { y: 1.6, colW: [1.0, 5.0, 6.13], rowH: 0.37, fontSize: 10, softCol: 2 });
  s.addText("외부 이미지는 원문 페이지 화면을 캡처한 것으로 기획 참고용이다. 외부 공개 자료에는 쓰지 않는다. 표지와 업무 표지 그림은 ChatGPT로 생성했다.", T({ x: M, y: 6.7, w: W - 2 * M, h: 0.26, fontSize: 9.5, color: t.soft }));
}

const expected = FRONT + COUNTS.reduce((a, b) => a + b, 0) + 2;
if (page !== expected) console.log(`PAGE MISMATCH: ${page} vs expected ${expected}`);
if (lowRes.length) console.log("LOW-RES:", lowRes.join(", "));
pres.writeFile({ fileName: OUT }).then((f) => console.log("saved", f, "slides", page));
