// 창업공모전 10분 발표 (2026-12-17) — 핵심 재미 · 차별점 중심 재구성
// 실행: NODE_PATH=<pptxgenjs 설치 폴더>/node_modules node docs/tools/build_pitch10_ppt.js <pptx 스킬 scripts/apply_theme.js>
// 이미지: docs/창업공모전/발표_10분_assets (prep_pitch10_assets.py · Game/Assets/Editor/PitchShots.cs)
const path = require("path");
const fs = require("fs");
const pptxgen = require("pptxgenjs");
const { applyTheme } = require(process.argv[2]);

const DOCS = path.resolve(__dirname, "..");
const A = (f) => path.join(DOCS, "창업공모전", "발표_10분_assets", f);
const OUT = path.join(DOCS, "창업공모전", "1159_창업공모전_발표_10분_20261217_정승운_Ver01.pptx");

const THEME = {
  name: "11:59 Pitch",
  headFontFace: "Noto Sans KR",
  bodyFontFace: "Noto Sans KR",
  colors: {
    dk1: "131217", lt1: "FFFFFF", dk2: "25232C", lt2: "B8B2A8",
    accent1: "F2B33D", accent2: "E0483A", accent3: "8E7CF2", accent4: "57C4B8",
    accent5: "3A3742", accent6: "F3E6CC", hlink: "F2B33D", folHlink: "B8B2A8",
  },
};
const HEX = THEME.colors;

const pres = new pptxgen();
pres.layout = "LAYOUT_WIDE"; // 13.333 x 7.5
pres.author = "정승운";
pres.title = "11:59 창업 아이디어 공모전 발표";
pres.theme = { headFontFace: THEME.headFontFace, bodyFontFace: THEME.bodyFontFace };
const C = pres.SchemeColor;
const WHITE = C.background1, MUTED = C.background2, AMBER = C.accent1, RED = C.accent2, CARD = C.text2, LINE = C.accent5, CREAM = C.accent6;

// ---------- 레이아웃 ----------
pres.defineSlideMaster({
  title: "CONTENT",
  background: { color: HEX.dk1 },
  objects: [
    { placeholder: { options: { name: "kicker", type: "body", x: 0.6, y: 0.32, w: 9, h: 0.36, fontSize: 13, bold: true, color: AMBER, margin: 0, valign: "middle" }, text: "" } },
    { placeholder: { options: { name: "title", type: "title", x: 0.6, y: 0.7, w: 11.0, h: 0.75, fontSize: 30, bold: true, color: WHITE, margin: 0, valign: "middle", align: "left" }, text: "" } },
    { placeholder: { options: { name: "clock", type: "body", x: 11.25, y: 0.3, w: 1.5, h: 0.45, fontSize: 18, bold: true, color: AMBER, align: "right", margin: 0, valign: "middle" }, text: "" } },
    { text: { text: "11:59  ·  기맞기획 11기 정승운", options: { x: 0.6, y: 7.0, w: 5, h: 0.3, fontSize: 10, color: MUTED, margin: 0 } } },
  ],
  slideNumber: { x: 12.25, y: 7.0, w: 0.5, h: 0.3, fontSize: 10, color: MUTED, align: "right" },
});
pres.defineSlideMaster({ title: "FULL", background: { color: HEX.dk1 }, objects: [] });

// ---------- 도우미 ----------
let n = 0;
function content(section, kicker, title, clock) {
  const s = pres.addSlide({ masterName: "CONTENT", sectionTitle: section });
  s.addText(kicker, { placeholder: "kicker", bullet: false });
  s.addText(title, { placeholder: "title" });
  s.addText(clock, { placeholder: "clock", bullet: false });
  return s;
}
const T = (s, text, o) => s.addText(text, Object.assign({ isTextBox: true, margin: 0, fontSize: 15, color: WHITE, valign: "top" }, o));
const card = (s, x, y, w, h, o = {}) => s.addShape(pres.shapes.ROUNDED_RECTANGLE, Object.assign({ x, y, w, h, rectRadius: 0.08, fill: { color: CARD }, line: { color: LINE, width: 0.75 } }, o));
const img = (s, f, x, y, w, h, o = {}) => s.addImage(Object.assign({ path: A(f), x, y, w, h, shadow: { type: "outer", color: "000000", opacity: 0.45, blur: 10, offset: 3, angle: 90 } }, o));
const badge = (s, x, y, d, label, o = {}) => {
  s.addShape(pres.shapes.OVAL, { x, y, w: d, h: d, fill: { color: o.fill || AMBER }, line: { color: o.fill || AMBER, width: 0 } });
  T(s, label, { x, y, w: d, h: d, fontSize: o.size || 18, bold: true, color: o.color || C.text1, align: "center", valign: "middle" });
};
const arrow = (s, x, y, w, color = AMBER) => s.addShape(pres.shapes.RIGHT_ARROW, { x, y, w, h: 0.32, fill: { color }, line: { color, width: 0 } });
const notes = (s, t) => s.addNotes(t.trim());

// =====================================================================
// 1. 표지
pres.addSection({ title: "도입" });
{
  const s = pres.addSlide({ masterName: "FULL", sectionTitle: "도입" });
  s.addImage({ path: A("cover_keyart.jpg"), x: 5.8, y: 0, w: 7.533, h: 7.5 });
  T(s, "2026 수료생 창업 아이디어 공모전", { x: 0.7, y: 0.7, w: 4.8, h: 0.35, fontSize: 13, color: MUTED });
  T(s, "11:59", { x: 0.7, y: 1.35, w: 4.9, h: 1.5, fontSize: 88, bold: true, color: AMBER, valign: "middle" });
  T(s, "탄창이 시계판인\n쌍권총 고양이 로그라이크", { x: 0.7, y: 3.05, w: 4.9, h: 1.25, fontSize: 26, bold: true, color: WHITE, lineSpacingMultiple: 1.1 });
  T(s, "PC 액션 로그라이크  ·  2027년 6월 Steam 출시 목표", { x: 0.7, y: 4.5, w: 4.9, h: 0.4, fontSize: 14, color: MUTED });
  T(s, "기맞기획 11기  정승운  ·  1인 개발", { x: 0.7, y: 6.35, w: 4.9, h: 0.4, fontSize: 15, bold: true, color: WHITE });
  notes(s, `
[0:00–0:20]
안녕하세요. 〈11:59〉를 혼자 만들고 있는 기맞기획 11기 정승운입니다.
10분 동안 하나만 기억해 주셨으면 합니다. 이 게임은 총알을 새로 얻는 것보다, 이미 가진 총알을 어디에, 어떤 순서로 넣느냐가 더 중요한 게임입니다.`);
}

// 2. 문제
{
  const s = content("도입", "왜 이 게임인가", "지면 보통은, 좋은 장비가 나오길 기다립니다", "11:45");
  img(s, "kneel.jpg", 9.05, 1.75, 3.68, 5.1);
  const rows = [
    { y: 1.85, label: "흔한 재도전", steps: ["보스전 패배", "처음부터 다시", "원하는 장비가\n나올 때까지 반복"], hi: false },
    { y: 4.4, label: "11:59의 재도전", steps: ["보스전 패배", "가진 탄의 자리 ·\n계산 순서 변경", "다음 전투에서\n바로 새 조합 시험"], hi: true },
  ];
  for (const r of rows) {
    card(s, 0.6, r.y, 8.1, 2.3, r.hi ? { line: { color: AMBER, width: 1.5 } } : {});
    T(s, r.label, { x: 0.9, y: r.y + 0.22, w: 6, h: 0.4, fontSize: 17, bold: true, color: r.hi ? AMBER : MUTED });
    r.steps.forEach((t, i) => {
      const x = 0.9 + i * 2.6;
      s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y: r.y + 0.85, w: 2.15, h: 1.1, rectRadius: 0.06, fill: { color: r.hi && i > 0 ? "3A2E17" : HEX.dk1 }, line: { color: r.hi && i > 0 ? AMBER : LINE, width: 0.75 } });
      T(s, t, { x: x + 0.12, y: r.y + 0.85, w: 1.91, h: 1.1, fontSize: 14, bold: i === 2, color: r.hi && i > 0 ? WHITE : (i === 2 ? WHITE : MUTED), align: "center", valign: "middle" });
      if (i < 2) arrow(s, x + 2.2, r.y + 1.24, 0.35, r.hi ? AMBER : LINE);
    });
  }
  notes(s, `
[0:20–1:00]
로그라이크 해 보신 분들은 아실 텐데요. 보스한테 지면 보통 "이번엔 좋은 거 좀 나와라" 하면서 다시 들어갑니다.
원하는 장비가 안 나오면 같은 구간을 또 돌아야 하고요. 저도 이 반복에서 게임을 꽤 자주 껐습니다.
그래서 질문을 바꿔 봤습니다. 새 장비를 기다리지 않고, 지금 가방에 있는 걸로 공략을 바꿀 수는 없을까.
아래 줄이 〈11:59〉가 택한 방법입니다. 진 다음에 바꾸는 건 장비가 아니라, 가진 탄의 자리와 계산 순서입니다.`);
}

// 3. 답: 세 가지 선택
pres.addSection({ title: "핵심 재미" });
{
  const s = content("핵심 재미", "핵심 재미 한눈에", "11:59는 가진 탄의 자리와 순서를 바꿉니다", "11:46");
  img(s, "gpt_clock_cylinder.jpg", 0.6, 1.85, 5.25, 3.5);
  T(s, "가진 탄은 그대로, 고민은 세 겹", { x: 0.6, y: 5.6, w: 5.25, h: 0.5, fontSize: 20, bold: true, color: AMBER, valign: "middle" });
  T(s, "탄창 = 열두 칸 시계판 (컨셉 일러스트)", { x: 0.6, y: 6.15, w: 5.25, h: 0.3, fontSize: 10, color: MUTED });
  const rows = [
    ["①", "자리", "열두 칸 시계판 중 몇 시에 넣을까", "탄마다 원하는 시각이 있어 맞는 칸에서만 효과 발동"],
    ["②", "순서", "연산을 어떤 순서로 붙일까", "같은 칸, 같은 연산도 계산 순서에 따라 효과가 켜지고 꺼짐"],
    ["③", "시간", "쓰러지면 몇 초를 돌려받을까", "장전해 둔 특수탄의 눈금 합만큼 마을의 모래시계 회복"],
  ];
  rows.forEach((r, i) => {
    const y = 1.85 + i * 1.7;
    card(s, 6.15, y, 6.58, 1.45);
    badge(s, 6.38, y + 0.37, 0.7, r[0], { size: 20 });
    T(s, r[1], { x: 7.3, y: y + 0.18, w: 0.95, h: 0.5, fontSize: 22, bold: true, color: AMBER, valign: "middle" });
    T(s, r[2], { x: 8.25, y: y + 0.18, w: 4.35, h: 0.5, fontSize: 17, bold: true, color: WHITE, valign: "middle" });
    T(s, r[3], { x: 7.3, y: y + 0.75, w: 5.3, h: 0.6, fontSize: 14, color: MUTED, valign: "middle" });
  });
  notes(s, `
[1:00–1:30]
〈11:59〉의 주인공은 멈춘 시간에 갇힌 쌍권총 고양이입니다. 이 고양이의 탄창이 열두 칸짜리 시계판이에요.
여기서 고민이 세 겹으로 생깁니다. 탄을 몇 시에 넣을지, 계산을 어떤 순서로 할지, 그리고 그 선택이 쓰러졌을 때 돌려받는 시간까지 정한다는 것.
하나씩 실제 화면으로 보여드리겠습니다.`);
}

// 4. ① 자리
{
  const s = content("핵심 재미", "핵심 재미 ①  자리", "탄창이 곧 열두 칸짜리 시계판", "11:47");
  img(s, "ingame_inv.jpg", 0.6, 1.75, 7.6, 4.275);
  ["총탄 85종", "총 18종", "연산 아이템 10종"].forEach((t, i) => {
    s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.6 + i * 2.0, y: 6.25, w: 1.85, h: 0.5, rectRadius: 0.25, fill: { color: CARD }, line: { color: LINE, width: 0.75 } });
    T(s, t, { x: 0.6 + i * 2.0, y: 6.25, w: 1.85, h: 0.5, fontSize: 14, bold: true, color: AMBER, align: "center", valign: "middle" });
  });
  T(s, "실제 인벤토리 화면 · 2026. 12. 17. 개발 빌드 배치모드 촬영", { x: 8.6, y: 6.4, w: 4.13, h: 0.3, fontSize: 10, color: MUTED });
  const items = [
    ["1시부터 12시까지 차례로 발사", "한 바퀴를 다 쏘면 장전"],
    ["홀수 칸은 오른손, 짝수 칸은 왼손", "두 자루 총이 각자 맡은 칸을 발사"],
    ["탄마다 원하는 시각이 있음", "맞는 칸에서만 효과 · 특성 발동\n켜진 칸은 금빛"],
    ["전투 사이 다음 방에 맞춰 재배치", "장착 전에 바뀔 판정을 미리 보여 줌"],
  ];
  items.forEach((it, i) => {
    const y = 1.8 + i * 1.22;
    badge(s, 8.6, y + 0.05, 0.42, String(i + 1), { size: 14 });
    T(s, it[0], { x: 9.2, y, w: 3.55, h: 0.5, fontSize: 16, bold: true, color: WHITE, valign: "middle" });
    T(s, it[1], { x: 9.2, y: y + 0.5, w: 3.55, h: 0.6, fontSize: 14, color: MUTED });
  });
  notes(s, `
[1:30–2:15]
왼쪽이 실제 인벤토리입니다. 시계판 열두 칸에 탄을 넣으면 1시부터 12시까지 차례로 나갑니다. 홀수 칸은 오른손 총, 짝수 칸은 왼손 총이 쏘고요.
중요한 건 탄마다 좋아하는 시각이 있다는 겁니다. 그 시각에 맞는 칸에 있어야 효과가 켜지고, 켜진 칸은 금빛으로 바뀝니다.
그러니까 좋은 탄을 주웠다고 끝이 아니라, 그때부터 어디에 꽂을지 고민이 시작됩니다. 방 하나를 넘길 때마다 다음 방 적에 맞춰 다시 짤 수 있습니다.`);
}

// 5. ② 순서
{
  const s = content("핵심 재미", "핵심 재미 ②  순서", "계산 순서만 바꿔도 다른 탄이 됩니다", "11:48");
  T(s, [
    { text: "‘티 타임’ ", options: { bold: true, color: AMBER } },
    { text: "판정 시각이 홀수일 때 적을 밀어내는 총탄. 둘 다 2시 칸, 같은 연산 두 개.", options: { color: MUTED } },
  ], { x: 0.6, y: 1.6, w: 12.1, h: 0.4, fontSize: 15, valign: "middle" });
  const sides = [
    { x: 0.6, f: "ingame_tune_A.jpg", tag: "A", head: "더하기 먼저", eq: "(2 + 1) × 2 = 6", res: "짝수 → 밀어내기 꺼짐 · 쓰러지면 6초 회복", hi: false },
    { x: 6.83, f: "ingame_tune_B.jpg", tag: "B", head: "곱하기 먼저", eq: "(2 × 2) + 1 = 5", res: "홀수 → 적을 밀어냄 · 쓰러지면 5초 회복", hi: true },
  ];
  for (const d of sides) {
    img(s, d.f, d.x, 2.15, 5.9, 3.62, d.hi ? { line: { color: HEX.accent1, width: 2 } } : {});
    badge(s, d.x, 5.95, 0.5, d.tag, { size: 16, fill: d.hi ? AMBER : LINE, color: d.hi ? C.text1 : WHITE });
    T(s, d.head, { x: d.x + 0.65, y: 5.95, w: 1.6, h: 0.5, fontSize: 15, bold: true, color: d.hi ? AMBER : MUTED, valign: "middle" });
    T(s, d.eq, { x: d.x + 2.25, y: 5.92, w: 3.65, h: 0.55, fontSize: 24, bold: true, color: d.hi ? AMBER : WHITE, valign: "middle" });
    T(s, d.res, { x: d.x + 0.65, y: 6.48, w: 5.25, h: 0.4, fontSize: 14, color: d.hi ? WHITE : MUTED, valign: "middle" });
  }
  notes(s, `
[2:15–3:05]
'티 타임'이라는 탄입니다. 판정 시각이 홀수면 적을 밀어내요.
2시 칸에 넣고 +1, ×2 연산을 붙이면 3에 2를 곱해서 6. 짝수라 효과가 꺼집니다. 왼쪽 화면이 그 상태고요.
순서만 바꿔서 ×2를 먼저 하면 4에 1을 더해 5. 홀수니까 켜집니다. 오른쪽이고요.
아이템을 새로 얻은 것도 아니고 칸을 옮긴 것도 아닌데 탄의 성격이 바뀝니다. 적에게 포위돼서 졌다면, 다음 판엔 이 순서부터 바꿔 보면 되는 거죠.
계산이 부담스럽지 않게 사칙연산 우선순위 대신 붙인 순서대로 계산하고, 장착하기 전에 조율판 바늘로 결과를 미리 보여 줍니다.
그리고 아래 회복 시간을 봐 주세요. 6초냐 5초냐, 이 1초가 다음다음 장의 이야기입니다.`);
}

// 6. 전투로 확인
{
  const s = content("핵심 재미", "짠 조합은 손으로 확인", "직접 조준하고 피하는 쌍권총 액션", "11:49");
  s.addMedia({ type: "video", path: A("demo_30s.mp4"), cover: "data:image/jpeg;base64," + fs.readFileSync(A("video_poster.jpg")).toString("base64"), x: 0.6, y: 1.75, w: 8.0, h: 4.5 });
  T(s, "시연 영상 30초 · 1장 · 3장 다수 적 전투와 4장 시계탑 보스 · 2026. 12. 14. 베타 · 실제 게임 속도", { x: 0.6, y: 6.35, w: 8.0, h: 0.35, fontSize: 10, color: MUTED });
  const items = [
    ["쌍권총 양손 사격", "마우스로 조준하고\n오른손 · 왼손이 맡은 칸의 탄 발사"],
    ["극한 회피", "공격 직전에 피하면\n잠깐 시간이 느려지고 치명타 보정"],
    ["불릿 파티", "열기 3칸을 채우면 장전한 12발을\n건카타로 연속 발사, 효과 모두 적용"],
  ];
  items.forEach((it, i) => {
    const y = 1.75 + i * 1.55;
    card(s, 8.95, y, 3.78, 1.38);
    T(s, it[0], { x: 9.15, y: y + 0.14, w: 3.4, h: 0.42, fontSize: 17, bold: true, color: AMBER, valign: "middle" });
    T(s, it[1], { x: 9.15, y: y + 0.58, w: 3.45, h: 0.75, fontSize: 13.5, color: WHITE });
  });
  notes(s, `
[3:05–3:50] (영상 재생)
이렇게 짠 조합은 전투에서 손맛으로 돌아옵니다. 지금 나오는 게 실제 플레이 화면입니다.
마우스로 조준하면서 양손 총을 쏘고, 적 공격을 아슬아슬하게 피하면 잠깐 시간이 느려집니다.
명중으로 게이지를 채우면 장전한 열두 발을 건카타로 한꺼번에 쏟아붓는데, 이때 켜 둔 효과가 같이 터지기 때문에 배치를 잘 했는지가 눈으로 바로 보입니다.
퍼즐로 짜고, 액션으로 확인하는 구조입니다.`);
}

// 7. ③ 시간
{
  const s = content("핵심 재미", "핵심 재미 ③  시간", "쓰러지면, 장전해 둔 탄이 시간을 되돌립니다", "11:50");
  img(s, "hourglass.jpg", 7.45, 1.75, 5.28, 4.5);
  T(s, "마을 광장의 모래시계 · 실제 게임 화면", { x: 7.45, y: 6.35, w: 5.28, h: 0.3, fontSize: 10, color: MUTED, align: "right" });
  T(s, "예시  장전한 특수탄의 눈금 합이 42일 때", { x: 0.6, y: 1.8, w: 6.5, h: 0.35, fontSize: 14, color: MUTED });
  T(s, [
    { text: "04:56", options: { color: WHITE } },
    { text: "  +  42초", options: { color: AMBER } },
  ], { x: 0.6, y: 2.2, w: 6.5, h: 0.9, fontSize: 44, bold: true, valign: "middle" });
  T(s, "→  05:38", { x: 0.6, y: 3.05, w: 6.5, h: 0.95, fontSize: 54, bold: true, color: AMBER, valign: "middle" });
  T(s, [
    { text: "마을에 있는 동안 모래가 줄어들고, 다 떨어지면 이야기가 처음부터 다시 시작 (영구 강화 · 복원한 추억은 유지)", options: { bullet: true, breakLine: true, paraSpaceAfter: 6 } },
    { text: "쓰러지면 기본탄을 뺀 특수탄의 최종 눈금을 모두 더해 되돌림. 효과가 꺼진 탄도 포함", options: { bullet: true } },
  ], { x: 0.6, y: 4.15, w: 6.5, h: 1.3, fontSize: 14, color: MUTED });
  card(s, 0.6, 5.6, 6.5, 0.95, { fill: { color: "3A2E17" }, line: { color: AMBER, width: 1.25 } });
  T(s, "5시로 맞춰 적을 밀어낼까, 6시로 두고 1초를 더 받을까", { x: 0.85, y: 5.6, w: 6.1, h: 0.95, fontSize: 16, bold: true, color: WHITE, valign: "middle" });
  notes(s, `
[3:50–4:35]
세 번째가 이 게임에서 제일 아끼는 부분입니다.
마을에 머무는 동안 광장 모래시계의 모래가 계속 줄어듭니다. 다 떨어지면 이야기가 처음부터 다시 시작돼요. 영구 강화와 되찾은 추억은 남고요.
그런데 전투에서 쓰러지면, 장전해 둔 특수탄의 최종 눈금을 전부 더한 만큼 모래가 거꾸로 올라갑니다. 효과가 꺼진 탄도 셉니다. 합이 42면 4분 56초에서 5분 38초로 돌아가는 식입니다.
그래서 아까 그 1초가 의미가 생깁니다. 5시로 맞춰서 이번 전투를 편하게 갈지, 6시로 두고 혹시 질 때를 대비해 1초를 더 챙길지.
지는 것까지 빌드의 일부로 계산하게 되는 겁니다.`);
}

// 8. 추억
{
  const s = content("핵심 재미", "계속 맞추고 싶어지는 이유", "조건을 처음 맞추면, 탄에 담긴 추억이 열립니다", "11:51");
  img(s, "memory_hand.jpg", 0.6, 1.75, 4.9, 4.54);
  T(s, "‘티 타임’의 추억", { x: 6.0, y: 1.85, w: 6.7, h: 0.4, fontSize: 14, bold: true, color: AMBER });
  T(s, "“혼자 마시는 차에도\n한동안 설탕을 두 개 넣었다.”", { x: 6.0, y: 2.3, w: 6.7, h: 1.45, fontSize: 28, bold: true, italic: true, color: CREAM, lineSpacingMultiple: 1.15 });
  card(s, 6.0, 4.15, 2.6, 2.1);
  T(s, "84", { x: 6.0, y: 4.3, w: 2.6, h: 1.0, fontSize: 54, bold: true, color: AMBER, align: "center", valign: "middle" });
  T(s, "탄환 추억", { x: 6.0, y: 5.35, w: 2.6, h: 0.4, fontSize: 15, bold: true, color: WHITE, align: "center" });
  T(s, "조건을 맞춘 순간 기록\n인벤토리에서 다시 열람", { x: 8.95, y: 4.2, w: 3.8, h: 0.8, fontSize: 14, color: MUTED });
  T(s, "모을수록 드러나는 사실\n이 고양이는 병상의 노인 시계공이\n어릴 적 동경한 서부극 영웅", { x: 8.95, y: 5.1, w: 3.8, h: 1.15, fontSize: 14, bold: true, color: WHITE });
  notes(s, `
[4:35–5:05]
퍼즐을 푸는 이유를 숫자만으로 두고 싶지 않았습니다.
어떤 탄의 조건을 처음 맞추면, 그 탄에 담긴 짧은 기억이 하나 열립니다. 티 타임이라면 "혼자 마시는 차에도 한동안 설탕을 두 개 넣었다." 같은 문장이요.
이런 추억이 84개 있고, 따라가다 보면 이 고양이가 사실 병상에 누운 노인 시계공이 어릴 적 좋아하던 서부극 영웅이라는 걸 알게 됩니다.`);
}

// 9. 루프
{
  const s = content("핵심 재미", "한 판의 흐름", "지는 순간이 다음 빌드의 설계로 이어집니다", "11:52");
  const steps = [
    ["배치", "시계판에 탄 배치\n연산 순서 결정"],
    ["전투", "쌍권총 · 회피\n불릿 파티로 확인"],
    ["결과", "이기면 보상 3개 중 1개\n지면 눈금만큼 시간 회복"],
    ["마을", "새 총탄 · 총 해금\n추억 열람 · 능력치 강화"],
  ];
  steps.forEach((st, i) => {
    const x = 0.6 + i * 3.13;
    card(s, x, 2.0, 2.75, 2.2, i === 2 ? { line: { color: AMBER, width: 1.5 } } : {});
    badge(s, x + 0.25, 2.25, 0.55, String(i + 1), { size: 16 });
    T(s, st[0], { x: x + 0.95, y: 2.25, w: 1.7, h: 0.55, fontSize: 22, bold: true, color: AMBER, valign: "middle" });
    T(s, st[1], { x: x + 0.25, y: 3.05, w: 2.4, h: 1.0, fontSize: 16, color: WHITE, lineSpacingMultiple: 1.15 });
    if (i < 3) arrow(s, x + 2.8, 3.1, 0.3);
  });
  // 되돌아오는 화살표: 마을 → 배치
  s.addShape(pres.shapes.LINE, { x: 11.36, y: 4.2, w: 0, h: 0.6, line: { color: AMBER, width: 2 } });
  s.addShape(pres.shapes.LINE, { x: 1.98, y: 4.8, w: 9.38, h: 0, line: { color: AMBER, width: 2 } });
  s.addShape(pres.shapes.LINE, { x: 1.98, y: 4.25, w: 0, h: 0.55, line: { color: AMBER, width: 2, endArrowType: "triangle" }, flipV: true });
  T(s, "새 장비가 없어도, 가진 탄으로 다시 짜서 재도전", { x: 2.5, y: 5.0, w: 8.4, h: 0.5, fontSize: 20, bold: true, color: AMBER, align: "center", valign: "middle" });
  T(s, "판 안: 방마다 보상 선택 · 레벨 업 · 상인      판 밖: 시간의 조각으로 능력치 강화 · 새 총탄 · 총 · 코스튬 해금", { x: 0.6, y: 5.95, w: 12.1, h: 0.4, fontSize: 14, color: MUTED, align: "center" });
  notes(s, `
[5:05–5:35]
한 판의 흐름으로 정리하면 이렇습니다. 시계판에 배치하고, 싸워서 확인하고, 이기면 보상을 고르고, 지면 장전한 탄만큼 시간을 돌려받습니다.
마을에서 새 탄과 총을 열고 추억을 읽은 다음, 다시 배치로 돌아갑니다.
여기서 핵심은 아래 화살표입니다. 졌을 때 손에 남는 게 "다음엔 이렇게 짜 봐야지"라는 구체적인 수정안이라는 점입니다.`);
}

// 10. 차별점
pres.addSection({ title: "차별점과 근거" });
{
  const s = content("차별점과 근거", "경쟁작과 무엇이 다른가", "비슷해 보이는 게임과 다른 지점 세 가지", "11:53");
  const rows = [
    ["하데스", "신의 축복을 골라 공격과 회피 강화", "받은 총탄을 몇 시에 쓸지 결정"],
    ["스컬", "머리를 바꿔 공격 방식 변경", "두 자루 총을 고르고 발사 순서대로 탄 배치"],
    ["세피리아", "인벤토리 안 아이템 배치로 효과 연결", "같은 칸에서도 연산 순서로 효과 활성화 결정"],
  ];
  T(s, "비교 작품", { x: 0.6, y: 1.7, w: 1.6, h: 0.35, fontSize: 12, bold: true, color: MUTED });
  T(s, "그 게임에서 조합을 바꾸는 방법", { x: 2.3, y: 1.7, w: 4.9, h: 0.35, fontSize: 12, bold: true, color: MUTED });
  T(s, "11:59에서 달라지는 선택", { x: 7.3, y: 1.7, w: 5.4, h: 0.35, fontSize: 12, bold: true, color: AMBER });
  rows.forEach((r, i) => {
    const y = 2.1 + i * 0.6;
    s.addShape(pres.shapes.RECTANGLE, { x: 0.6, y, w: 12.13, h: 0.52, fill: { color: i % 2 ? HEX.dk1 : CARD }, line: { color: i % 2 ? HEX.dk1 : CARD, width: 0 } });
    T(s, r[0], { x: 0.75, y, w: 1.5, h: 0.52, fontSize: 15, bold: true, color: WHITE, valign: "middle" });
    T(s, r[1], { x: 2.3, y, w: 4.9, h: 0.52, fontSize: 14, color: MUTED, valign: "middle" });
    T(s, r[2], { x: 7.3, y, w: 5.35, h: 0.52, fontSize: 14, bold: true, color: WHITE, valign: "middle" });
  });
  const cards = [
    ["배치 퍼즐 +\n손으로 하는 슈팅", "세피리아식 배치를 좋아하면서도 직접 조준하고 피하는 전투를 원하는 이용자를 겨냥"],
    ["빌드가 재도전\n시간까지 결정", "이번 전투의 강한 효과와, 졌을 때 돌려받을 시간을 같은 탄 한 발로 맞바꿈"],
    ["규칙이 곧 주제", "시계판 탄창 · 모래시계 · 탄환 추억이 전부 ‘시간’ 하나로 연결되어 설명이 짧음"],
  ];
  cards.forEach((c, i) => {
    const x = 0.6 + i * 4.11;
    card(s, x, 4.15, 3.9, 2.45, { line: { color: AMBER, width: 1.25 } });
    badge(s, x + 0.25, 4.45, 0.55, String(i + 1), { size: 16 });
    T(s, c[0], { x: x + 0.95, y: 4.32, w: 2.8, h: 0.8, fontSize: 17, bold: true, color: AMBER, valign: "middle" });
    T(s, c[1], { x: x + 0.25, y: 5.3, w: 3.45, h: 1.2, fontSize: 14, color: WHITE, lineSpacingMultiple: 1.1 });
  });
  notes(s, `
[5:35–6:35]
비교 대상은 세 작품입니다. 하데스는 축복을 고르고, 스컬은 머리를 바꾸고, 세피리아는 가방 안에서 아이템 위치를 맞춥니다. 저희와 가장 가까운 건 세피리아고, 주요 경쟁작으로 보고 있습니다.
차이는 세 가지입니다.
첫째, 배치 퍼즐을 하면서도 손으로 직접 쏘고 피합니다. 배치를 좋아하지만 슈팅 손맛도 원하는 분들이 저희 고객입니다.
둘째, 빌드가 패배 이후까지 결정합니다. 같은 탄 한 발로 이번 전투의 힘과 다음 도전의 여유를 맞바꾸는 구조는 비교작들에서 보지 못했습니다.
셋째, 규칙이 곧 주제입니다. 탄창이 시계판이고, 목숨이 모래시계고, 탄마다 추억이 들어 있어서, 처음 보는 사람에게도 "시간을 다루는 게임"이라는 한 줄로 설명이 끝납니다.`);
}

// 11. 실행력
{
  const s = content("차별점과 근거", "아이디어가 아니라 플레이 가능한 게임", "혼자서 한 달, 5개 챕터와 엔딩까지", "11:54");
  img(s, "boss_clocktower.jpg", 0.6, 1.75, 6.4, 3.6);
  T(s, "4장 시계탑 보스전 · 실제 게임 화면", { x: 0.6, y: 5.42, w: 6.4, h: 0.3, fontSize: 10, color: MUTED });
  const tl = [["11. 13", "기획 착수"], ["11. 15", "첫 플레이 버전"], ["12. 14", "엔딩까지 진행 가능한 베타"]];
  s.addShape(pres.shapes.LINE, { x: 0.85, y: 6.2, w: 5.9, h: 0, line: { color: LINE, width: 2 } });
  tl.forEach((t, i) => {
    const x = 0.85 + i * 2.9;
    s.addShape(pres.shapes.OVAL, { x: x - 0.11, y: 6.09, w: 0.22, h: 0.22, fill: { color: AMBER }, line: { color: AMBER, width: 0 } });
    T(s, t[0], i === 2 ? { x: x - 1.0, y: 5.75, w: 1.2, h: 0.3, fontSize: 13, bold: true, color: AMBER, align: "right" } : { x: i === 0 ? x - 0.25 : x - 0.6, y: 5.75, w: 1.2, h: 0.3, fontSize: 13, bold: true, color: AMBER, align: i === 0 ? "left" : "center" });
    T(s, t[1], i === 2 ? { x: x - 2.2, y: 6.38, w: 2.4, h: 0.3, fontSize: 12, color: WHITE, align: "right" } : { x: i === 0 ? x - 0.25 : x - 1.2, y: 6.38, w: 2.4, h: 0.3, fontSize: 12, color: WHITE, align: i === 0 ? "left" : "center" });
  });
  const stats = [["5", "챕터 · 장마다 스테이지 4 + 보스"], ["85", "총탄 (총 18 · 연산 10)"], ["52", "적"], ["27", "배경 음악 (효과음 141)"], ["8", "언어 · 문구 2,121 항목"], ["2", "Windows · macOS 빌드"]];
  stats.forEach((st, i) => {
    const x = 7.4 + (i % 2) * 2.7, y = 1.75 + Math.floor(i / 2) * 1.32;
    card(s, x, y, 2.55, 1.18);
    T(s, st[0], { x: x + 0.2, y: y + 0.08, w: 2.2, h: 0.6, fontSize: 30, bold: true, color: AMBER, valign: "middle" });
    T(s, st[1], { x: x + 0.2, y: y + 0.68, w: 2.25, h: 0.42, fontSize: 12, color: WHITE, valign: "middle" });
  });
  T(s, "구현 보조  Claude Code · Codex\n원화 · 3D  OpenAI 이미지 · Tripo     음원  Stable Audio · Gemini\n총탄 조건 · 수치 설계, Blender 모델 수정, 동작 검수는 직접", { x: 7.4, y: 5.8, w: 5.35, h: 0.9, fontSize: 11, color: MUTED });
  notes(s, `
[6:35–7:15]
이건 아이디어 단계가 아니라 지금 플레이할 수 있는 게임입니다.
11월 13일에 기획을 시작해서 이틀 뒤 첫 플레이 버전을 만들었고, 12월 14일 기준으로 마을에서 출발해 다섯 챕터 보스를 넘고 엔딩까지 가는 베타가 있습니다. 총탄 85종, 적 52종, 8개 언어까지 들어가 있습니다.
혼자 이 속도를 낼 수 있었던 건 구현 보조와 원화, 음원에 AI 도구를 썼기 때문입니다. 대신 탄 조건과 수치는 제가 정하고, 모델은 Blender에서 다시 손보고, 게임 안에서 직접 검수했습니다.`);
}

// 12. 시장
pres.addSection({ title: "사업 계획" });
{
  const s = content("사업 계획", "시장과 첫 고객", "시장은 커졌지만, 눈에 띄기는 더 어렵습니다", "11:55");
  const st = [["약 4억 달러", "2025년 Steam 로그라이크 매출 · 전년 대비 80% 증가 [1]"], ["20,282개", "2025년 Steam 전체 신작 [2]"], ["약 3%", "리뷰 1,000개 이상 받은 신작 608개 [2]"]];
  st.forEach((x, i) => {
    const X = 0.6 + i * 4.11;
    card(s, X, 1.75, 3.9, 1.9);
    T(s, x[0], { x: X + 0.3, y: 1.95, w: 3.4, h: 0.85, fontSize: 36, bold: true, color: AMBER, valign: "middle" });
    T(s, x[1], { x: X + 0.3, y: 2.85, w: 3.4, h: 0.65, fontSize: 13, color: WHITE });
  });
  card(s, 0.6, 3.95, 5.95, 2.55);
  T(s, "누구에게 먼저", { x: 0.9, y: 4.15, w: 5.4, h: 0.4, fontSize: 17, bold: true, color: AMBER });
  T(s, "최근 6개월 안에 Steam에서\n액션 로그라이크를 산 20~30대 중\n보스전에서 진 뒤 조합을 바꿔\n다시 도전하는 이용자", { x: 0.9, y: 4.65, w: 5.4, h: 1.6, fontSize: 15, color: WHITE, lineSpacingMultiple: 1.15 });
  card(s, 6.78, 3.95, 5.95, 2.55, { line: { color: AMBER, width: 1.25 } });
  T(s, "그래서 이렇게 알립니다", { x: 7.08, y: 4.15, w: 5.4, h: 0.4, fontSize: 17, bold: true, color: AMBER });
  T(s, [
    { text: "출시 4개월 전 무료 데모 공개", options: { bullet: true, breakLine: true, paraSpaceAfter: 6 } },
    { text: "조합 영상 · 보스전 영상 따로 게시", options: { bullet: true, breakLine: true, paraSpaceAfter: 6 } },
    { text: "방문이 많은 쪽을 상점 첫 영상으로", options: { bullet: true, breakLine: true, paraSpaceAfter: 6 } },
    { text: "광고는 데모 방문 1건당 비용으로 비교", options: { bullet: true } },
  ], { x: 7.08, y: 4.65, w: 5.45, h: 1.75, fontSize: 14, color: WHITE });
  T(s, "[1] Alinea Analytics, Slay the Spire 2: One of the best indie Steam launches of all time (2026)   [2] Chris Zukowski, What the hell happened in 2025? (2026. 1. 27.)", { x: 0.6, y: 6.6, w: 12.1, h: 0.3, fontSize: 9, color: MUTED });
  notes(s, `
[7:15–7:50]
시장 얘기를 짧게 드리겠습니다. 작년 Steam 로그라이크 매출은 약 4억 달러로 1년 사이 80% 늘었습니다. 대신 신작이 2만 개가 넘고, 리뷰 천 개를 넘긴 건 3% 정도입니다. 커지는 시장이지만 눈에 띄기는 어렵다는 뜻이죠.
그래서 처음부터 넓게 가지 않고, 보스한테 지면 조합을 바꿔서 다시 들어가는 분들부터 찾겠습니다.
광고비가 적으니까 출시 4개월 전에 데모를 먼저 풀고, 조합 영상과 보스전 영상 중 어느 쪽이 사람을 더 데려오는지 숫자로 보고 상점 첫 영상을 정하겠습니다.`);
}

// 13. 일정과 검증
{
  const s = content("사업 계획", "출시 일정과 검증 기준", "2월 무료 데모로 확인하고, 6월에 출시합니다", "11:56");
  const months = [
    ["1월", "쇼츠 · 인스타그램에\n조합 · 보스전 영상"],
    ["2월", "itch.io 1~2장 무료 데모\n커뮤니티 두 곳 모집"],
    ["3월", "Steam 상점 공개\n데모에 찜하기 링크"],
    ["4월", "8주 의견 검토\n본편 가격 의견"],
    ["5월", "저장 · 번역 점검\n출시 빌드 심사"],
    ["6월", "5개 챕터와 결말\n일괄 판매"],
  ];
  s.addShape(pres.shapes.LINE, { x: 0.9, y: 2.12, w: 11.5, h: 0, line: { color: LINE, width: 2 } });
  months.forEach((m, i) => {
    const x = 0.6 + i * 2.03;
    const last = i === 5, demo = i === 1;
    s.addShape(pres.shapes.OVAL, { x: x + 0.2, y: 1.97, w: 0.3, h: 0.3, fill: { color: last || demo ? AMBER : CARD }, line: { color: AMBER, width: 1.25 } });
    T(s, m[0], { x: x + 0.55, y: 1.9, w: 0.75, h: 0.42, fill: { color: HEX.dk1 }, align: "center", fontSize: 18, bold: true, color: last || demo ? AMBER : WHITE, valign: "middle" });
    T(s, m[1], { x: x + 0.1, y: 2.5, w: 1.88, h: 0.95, fontSize: 13, color: last || demo ? WHITE : MUTED, lineSpacingMultiple: 1.1 });
  });
  T(s, "데모 공개 후 8주, 이 숫자로 판단합니다", { x: 0.6, y: 3.75, w: 12, h: 0.4, fontSize: 17, bold: true, color: WHITE });
  const m = [
    ["100회 · 10건", "다운로드와 유효 후기", "도달 구간 · 사용 조합을 적은 후기만 1인 1건"],
    ["10명 중 7명", "도움 없이 탄 효과를 켠 사람", "미만이면 튜토리얼 수정 후 재시험"],
    ["13,000원", "2장을 끝낸 사람에게 가격 제시", "즉시 구매 · 할인 대기 · 보류 이유까지 조사"],
  ];
  m.forEach((x, i) => {
    const X = 0.6 + i * 4.11;
    card(s, X, 4.3, 3.9, 2.0);
    T(s, x[0], { x: X + 0.25, y: 4.45, w: 3.4, h: 0.65, fontSize: 28, bold: true, color: AMBER, valign: "middle" });
    T(s, x[1], { x: X + 0.25, y: 5.15, w: 3.4, h: 0.4, fontSize: 15, bold: true, color: WHITE });
    T(s, x[2], { x: X + 0.25, y: 5.6, w: 3.45, h: 0.6, fontSize: 13, color: MUTED });
  });
  T(s, "저장 데이터 불러오기 · 다음 챕터 진입에 문제가 남으면 출시를 미룸", { x: 0.6, y: 6.45, w: 12.1, h: 0.35, fontSize: 12, color: MUTED });
  notes(s, `
[7:50–8:35]
1월에 영상으로 먼저 반응을 보고, 2월에 itch.io에 1장과 2장을 무료로 풉니다. 3월에 Steam 상점을 열고, 5월에 저장과 번역을 점검해서 6월에 다섯 챕터를 한 번에 팝니다.
데모를 연 뒤 8주 동안은 숫자 세 개를 봅니다. 다운로드 100회와 쓸 만한 후기 10건.
처음 해 본 사람 열 명 중 일곱 명이 도움 없이 탄 효과를 켜는지. 일곱 명이 안 되면 튜토리얼을 다시 고칩니다. 오늘 보여드린 재미가 설명 없이 전달되는지가 제일 중요하니까요.
그리고 2장을 끝낸 분께 만 삼천 원을 보여 주고, 바로 살지, 할인을 기다릴지, 안 살지, 이유까지 묻겠습니다.
저장이나 다음 챕터 진입에 문제가 남아 있으면 출시는 미룹니다.`);
}

// 14. 수익
{
  const s = content("사업 계획", "수익 계획", "첫해 1,000장 목표, 73장이면 검증비를 회수합니다", "11:57");
  const big = [["13,000원", "국내 잠정 정가"], ["약 8,273원", "장당 예상 수령액"], ["약 827만 원", "1,000장 판매 시 수령액"]];
  big.forEach((b, i) => {
    const X = 0.6 + i * 2.35;
    T(s, b[0], { x: X, y: 1.75, w: 2.3, h: 0.7, fontSize: i === 2 ? 26 : 26, bold: true, color: AMBER, valign: "middle" });
    T(s, b[1], { x: X, y: 2.45, w: 2.3, h: 0.35, fontSize: 13, color: WHITE });
  });
  s.addChart(pres.charts.BAR, [{ name: "예상 수령액(만 원)", labels: ["소규모 100장", "1차 목표 1,000장", "추가 목표 3,000장"], values: [83, 827, 2482] }], {
    x: 0.6, y: 3.0, w: 6.9, h: 3.55, barDir: "bar",
    chartColors: [HEX.accent5, HEX.accent1, HEX.accent5],
    showValue: true, dataLabelPosition: "outEnd", dataLabelFormatCode: '#,##0"만 원"', dataLabelColor: HEX.lt1, dataLabelFontSize: 12, dataLabelFontFace: "+mn-lt",
    catAxisLabelColor: HEX.lt1, catAxisLabelFontSize: 12, catAxisLabelFontFace: "+mn-lt", catAxisOrientation: "maxMin",
    valAxisHidden: true, valGridLine: { style: "none" }, catGridLine: { style: "none" }, valAxisMaxVal: 3200,
    showLegend: false, showTitle: true, title: "출시 후 1년 예상 수령액", titleColor: HEX.lt2, titleFontSize: 12, titleFontFace: "+mn-lt",
    varyColors: true, catAxisLineShow: false,
  });
  const be = [
    ["73장", "초기 검증비 60만 원 회수"],
    ["1,524장", "검증비 + 대표 인건비 6개월(월 200만 원)\n합계 1,260만 원 회수"],
    ["월 83~84장", "첫해 1,000장에 필요한 월평균 판매량"],
  ];
  be.forEach((b, i) => {
    const y = 1.85 + i * 1.5;
    card(s, 7.9, y, 4.83, 1.3, i === 0 ? { line: { color: AMBER, width: 1.25 } } : {});
    T(s, b[0], { x: 8.15, y: y + 0.12, w: 4.4, h: 0.55, fontSize: 24, bold: true, color: AMBER, valign: "middle" });
    T(s, b[1], { x: 8.15, y: y + 0.68, w: 4.45, h: 0.55, fontSize: 13, color: WHITE });
  });
  T(s, "국내 정가 기준 · 부가세 10% 제외 후 플랫폼 수수료 30% 가정 · 등록비 · 구독료 별도 · 할인 · 환불 · 국가별 가격에 따라 변동 · 캐릭터 상품 매출은 제외", { x: 0.6, y: 6.6, w: 12.1, h: 0.3, fontSize: 10, color: MUTED });
  notes(s, `
[8:35–9:10]
가격은 국내 기준 만 삼천 원으로 잡았습니다. 부가세와 플랫폼 수수료를 빼면 한 장에 약 8,273원이 남습니다.
첫해 목표 천 장을 팔면 약 827만 원이고, 한 달에 83장 정도씩 팔면 됩니다.
데모와 출시 준비에 쓰는 검증비 60만 원은 73장이면 돌려받습니다. 다만 제 인건비를 여섯 달, 월 200만 원으로 잡으면 1,524장이 필요합니다. 그래서 지금은 다른 일과 병행하고, 출시 후 실제 정산액을 보고 전업을 정하겠습니다.
캐릭터 상품은 예약 수량으로 비용이 회수될 때만 만들고, 여기 매출에는 넣지 않았습니다.`);
}

// 15. 예산과 필요한 도움
{
  const s = content("사업 계획", "예산과 요청", "검증비 60만 원, 그리고 필요한 도움 세 가지", "11:58");
  s.addChart(pres.charts.DOUGHNUT, [{ name: "초기 검증 예산", labels: ["콘텐츠 제작", "홍보", "샘플 · 배송", "예비비"], values: [10, 10, 20, 20] }], {
    x: 0.5, y: 1.8, w: 3.3, h: 3.3, holeSize: 62,
    chartColors: [HEX.accent1, HEX.accent2, HEX.accent3, HEX.lt2],
    showValue: false, showPercent: false, showLabel: false, showLegend: false, showTitle: false,
    dataBorder: { pt: 1, color: HEX.dk1 },
  });
  T(s, "60만 원", { x: 0.5, y: 3.15, w: 3.3, h: 0.6, fontSize: 22, bold: true, color: WHITE, align: "center", valign: "middle" });
  const bud = [["콘텐츠 제작", "10만 원", "전투 영상 편집 · 상점 이미지", HEX.accent1], ["홍보", "10만 원", "반응 좋은 영상 두 편에 최대 5만 원씩", HEX.accent2], ["샘플 · 배송", "20만 원", "가격 조사 후 캐릭터 상품 한 종류만", HEX.accent3], ["예비비", "20만 원", "출시 직전 오류 수정 · 추가 테스트", HEX.lt2]];
  bud.forEach((b, i) => {
    const y = 1.85 + i * 0.78;
    s.addShape(pres.shapes.OVAL, { x: 4.0, y: y + 0.12, w: 0.22, h: 0.22, fill: { color: b[3] }, line: { color: b[3], width: 0 } });
    T(s, b[0], { x: 4.35, y, w: 1.6, h: 0.45, fontSize: 14, bold: true, color: WHITE, valign: "middle" });
    T(s, b[1], { x: 5.95, y, w: 1.1, h: 0.45, fontSize: 14, bold: true, color: AMBER, valign: "middle" });
    T(s, b[2], { x: 4.35, y: y + 0.38, w: 3.0, h: 0.35, fontSize: 11.5, color: MUTED });
  });
  T(s, "Steam 등록비 100달러 별도 · 개인 자금으로 준비\n수상 시 등록비부터 집행, 자금이 모자라면 샘플과 광고를 미룸", { x: 0.6, y: 5.35, w: 6.6, h: 0.65, fontSize: 12, color: MUTED });
  const ask = [["가격과 분량", "1~2장 무료 공개 범위와\n본편 13,000원의 적정성 검토"], ["구매 의향 분석", "데모 완료자의 구매 보류 이유를\n해석하는 사업 멘토링"], ["첫 판매 준비", "사업자등록 · 해외 플랫폼 정산\n베타판으로 신청 가능한 지원사업 안내"]];
  ask.forEach((a, i) => {
    const y = 1.8 + i * 1.45;
    card(s, 7.55, y, 5.18, 1.28, { line: { color: AMBER, width: 1.25 } });
    badge(s, 7.78, y + 0.36, 0.55, String(i + 1), { size: 16 });
    T(s, a[0], { x: 8.5, y: y + 0.14, w: 4.1, h: 0.45, fontSize: 17, bold: true, color: AMBER, valign: "middle" });
    T(s, a[1], { x: 8.5, y: y + 0.6, w: 4.1, h: 0.6, fontSize: 13, color: WHITE });
  });
  notes(s, `
[9:10–9:45]
데모와 출시 준비에 쓸 돈은 60만 원입니다. 영상과 상점 이미지에 10만 원, 광고 10만 원, 상품 샘플 20만 원, 나머지 20만 원은 출시 직전 테스트용으로 남깁니다. Steam 등록비 100달러는 따로 챙겨 두고, 수상하게 되면 등록비부터 쓰겠습니다.
가장 필요한 도움은 세 가지입니다. 두 챕터를 무료로 풀고 만 삼천 원을 받는 게 맞는지, 데모를 끝낸 분이 안 산다면 가격 때문인지 분량 때문인지 읽어 내는 법, 그리고 첫 판매 전에 필요한 사업자등록과 해외 정산 절차입니다.`);
}

// 16. 마무리
{
  const s = pres.addSlide({ masterName: "FULL", sectionTitle: "사업 계획" });
  s.addImage({ path: A("sunset_walk.jpg"), x: 0, y: 0, w: 13.333, h: 7.5 });
  s.addShape(pres.shapes.RECTANGLE, { x: 0, y: 0, w: 13.333, h: 7.5, fill: { color: "000000", transparency: 45 }, line: { color: "000000", width: 0 } });
  T(s, "11:59", { x: 0.8, y: 1.3, w: 6, h: 1.4, fontSize: 80, bold: true, color: AMBER, valign: "middle" });
  T(s, "지는 순간이\n다음 판의 설계가 되는 게임", { x: 0.8, y: 2.9, w: 8, h: 1.6, fontSize: 34, bold: true, color: WHITE, lineSpacingMultiple: 1.1 });
  T(s, "2027년 2월 itch.io 무료 데모 · 6월 Steam 출시", { x: 0.8, y: 4.75, w: 8, h: 0.45, fontSize: 16, color: CREAM });
  T(s, "감사합니다  ·  기맞기획 11기 정승운", { x: 0.8, y: 6.2, w: 8, h: 0.45, fontSize: 16, bold: true, color: WHITE });
  notes(s, `
[9:45–10:00]
〈11:59〉는 지는 순간이 다음 판의 설계가 되는 게임입니다. 2월에 무료 데모로 먼저 찾아뵙겠습니다.
들어 주셔서 감사합니다. 정승운이었습니다.`);
}

(async () => {
  await pres.writeFile({ fileName: OUT });
  await applyTheme(OUT, THEME);
  console.log("written", OUT);
})();
