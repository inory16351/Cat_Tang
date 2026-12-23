// 11:59 마케팅 기획 가이드 Ver05 (2026-12-18)
// Ver04 → Ver05: 마케팅 담당자에게 맡길 업무 7개 순서로 재구성 · 홍보 후킹 기준(VFX · 보스 연출 · 화풍) 추가
//               · Noto Sans KR · 저해상도 이미지 교체(표시 해상도 110ppi 미만이면 경고)
// 실행: NODE_PATH=<pptxgenjs@3.12 · image-size@1 있는 node_modules> node docs/tools/build_marketing_guide_ver05.js
// 사례 이미지: docs/마케팅/가이드_assets (크롬에서 원문 페이지 캡처, 확인일 2026-12-18)
const path = require("path");
const pptxgen = require("pptxgenjs");
const sizeOf = require("image-size");

const DOCS = path.resolve(__dirname, "..");
const A = (f) => path.join(DOCS, "마케팅", "가이드_assets", f);
const IMG = (f) => path.join(DOCS, "images", f);
const OUT = path.join(DOCS, "마케팅", "1159_마케팅_가이드_20261218_Ver05.pptx");

const FONT = "Noto Sans KR";
const C = {
  cream: "FAF6EE", cream2: "F1E9DB", cream3: "E6DCCB", creamRow: "FBF8F2",
  night: "211A27", night2: "2C2433", night3: "3A3042",
  ink: "241C28", inkSoft: "5E5560", line: "D9CFC0",
  snow: "F3EDE2", snowSoft: "B9AFC0", lineDark: "4A3F52",
  red: "B5412F", gold: "F0B04A",
};

// 업무 7개 — 사용자 지정 (2026-12-18)
const TASKS = ["커뮤니티 마케팅", "PV 제작", "스토어 페이지 구성", "로비용 미니게임 기획", "퍼블리셔 접촉", "SNS 관리", "텀블벅"];

const pres = new pptxgen();
pres.layout = "LAYOUT_WIDE"; // 13.333 x 7.5 in
pres.author = "정승운";
pres.title = "11:59 마케팅 기획 가이드";

const W = 13.333, M = 0.6;
const TOP = 1.8, BOTTOM = 6.72;
let page = 0;
const lowRes = [];

function theme(dark) {
  return dark
    ? { bg: C.night, fg: C.snow, soft: C.snowSoft, acc: C.gold, line: C.lineDark, panel: C.night2, row: C.night3 }
    : { bg: C.cream, fg: C.ink, soft: C.inkSoft, acc: C.red, line: C.line, panel: C.cream2, row: C.creamRow };
}

const T = (o) => Object.assign({ fontFace: FONT, margin: 0 }, o);

function footer(s, t, numX = W - M - 1) {
  s.addText("11:59 마케팅 기획 가이드", T({ x: M, y: 7.02, w: 5, h: 0.24, fontSize: 9, color: t.soft }));
  s.addText(String(page).padStart(2, "0"), T({ x: numX, y: 7.02, w: 1, h: 0.24, fontSize: 9, color: t.soft, align: "right" }));
}

// 상단 오른쪽 업무 번호 표시 (1~7)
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
  const k = task ? `업무 ${task} · ${TASKS[task - 1]}${kicker ? "  —  " + kicker : ""}` : kicker;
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

// 박스 안에 비율 유지로 맞춤 — 원본보다 크게 늘리지 않음(150ppi 기준)
function fitImage(s, file, box, { align = "left", valign = "top", border = null } = {}) {
  const d = sizeOf(file);
  const r = Math.min(box.w / d.width, box.h / d.height, 1 / 110);
  const w = d.width * r, h = d.height * r;
  const x = align === "center" ? box.x + (box.w - w) / 2 : align === "right" ? box.x + box.w - w : box.x;
  const y = valign === "middle" ? box.y + (box.h - h) / 2 : box.y;
  s.addImage({ path: file, x, y, w, h });
  checkRes(file, d, w, h);
  if (border) s.addShape(pres.ShapeType.rect, { x, y, w, h, fill: { type: "none" }, line: { color: border, width: 0.75 } });
  return { x, y, w, h };
}

// 영역을 꽉 채우는 이미지(잘라냄)
function coverImage(s, file, box) {
  const d = sizeOf(file);
  s.addImage({ path: file, ...box, sizing: { type: "cover", w: box.w, h: box.h } });
  const scale = Math.max(box.w / d.width, box.h / d.height);
  checkRes(file, d, d.width * scale, d.height * scale);
}

function caption(s, t, text, x, y, w) {
  s.addText(text, T({ x, y, w, h: 0.26, fontSize: 9.5, color: t.soft, valign: "top" }));
}

// 오른쪽 세로 3블록
const RX = 7.95, RW = W - M - RX;
function blocks(s, t, items) {
  const n = items.length, gap = 0.22;
  const h = (BOTTOM - TOP - gap * (n - 1)) / n;
  items.forEach(([label, body], i) => {
    const y = TOP + i * (h + gap);
    s.addShape(pres.ShapeType.rect, { x: RX, y: y + 0.05, w: 0.05, h: 0.24, fill: { color: t.acc }, line: { color: t.acc, width: 0 } });
    s.addText(label, T({ x: RX + 0.17, y, w: RW - 0.17, h: 0.34, fontSize: 12.5, bold: true, color: t.acc, valign: "top" }));
    s.addText(body, T({ x: RX + 0.17, y: y + 0.42, w: RW - 0.17, h: h - 0.42, fontSize: 12.5, color: t.fg, valign: "top", lineSpacingMultiple: 1.2 }));
  });
}

// 아래 가로 3블록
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

// 왼쪽에 이미지 여러 장 가로 배치 + 오른쪽 3블록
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
  caption(s, t, cap, M, (note ? bottom + 1.0 : bottom + 0.12), LBOX.w);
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

// ═════════════════════════ 01 표지
{
  page += 1;
  const s = pres.addSlide();
  s.background = { color: C.night };
  const kx = 6.1;
  coverImage(s, IMG("01_keyart.png"), { x: kx, y: 0, w: W - kx, h: 7.5 });
  s.addText("11:59", T({ x: 0.75, y: 1.95, w: 5.2, h: 1.2, fontSize: 66, bold: true, color: C.gold }));
  s.addText("마케팅 기획 가이드", T({ x: 0.75, y: 3.2, w: 5.2, h: 0.7, fontSize: 30, bold: true, color: C.snow }));
  s.addText("맡길 업무 7가지와 실제 사례", T({ x: 0.78, y: 4.0, w: 5.2, h: 0.4, fontSize: 15, color: C.snowSoft }));
  s.addText("2026.12.18 · Ver05 · 정승운", T({ x: 0.78, y: 6.6, w: 5.2, h: 0.3, fontSize: 10.5, color: C.snowSoft }));
  s.addNotes("Ver04 → Ver05: 업무 7개(커뮤니티 · PV · 스토어 · 로비 미니게임 · 퍼블리셔 · SNS · 텀블벅) 순서로 재구성. 홍보 후킹은 VFX · 보스 연출 · 화풍, 아이템 배치 같은 복잡한 규칙은 앞에 내세우지 않음. Noto Sans KR. 저해상도 자사 이미지(750px) 교체.");
}

// ═════════════════════════ 02 맡길 업무 7가지
{
  const { s, t } = base({ kicker: "마케팅 담당자 업무", title: "맡길 업무 7가지" });
  table(s, t, [
    ["", "업무", "범위", "가이드 사례", "장"],
    ["1", "커뮤니티 마케팅", "팬 참여 · 테스트 모집 · 데모 안내", "Cult of the Lamb · Hades II · Backpack Hero", "05–07"],
    ["2", "PV 제작", "홍보 영상 · 상점 영상", "Hades · 〈11:59〉 보스 등장", "08–09"],
    ["3", "스토어 페이지 구성", "Steam 상점 미디어 · 스크린샷", "Enter the Gungeon", "10"],
    ["4", "로비용 미니게임 기획", "마을 미니게임 후보 · 추천안", "스플래툰 · 커비 · FF7R", "11–12"],
    ["5", "퍼블리셔 접촉", "국내 · 해외 후보와 제안", "Enter the Game · Pretty Soon · IndieArk", "13–14"],
    ["6", "SNS 관리", "개발 일지 · IP 홍보 · 인스타툰", "GMTK · Cult of the Lamb · 키키캐키캡", "15–17"],
    ["7", "텀블벅", "펀딩 사례 조사 · 굿즈 수요", "키키캐키캡 · Cosmo Cat · 푸딩 고양이", "18–20"],
  ], { colW: [0.55, 2.75, 3.55, 4.4, 0.88], rowH: 0.6, fontSize: 12.5 });
}

// ═════════════════════════ 03 홍보 후킹 기준
{
  const { s, t } = base({ dark: true, kicker: "모든 업무에 공통 · 홍보 후킹", title: "해보고 싶게 만드는 장면을 앞에 둔다" });
  const img = A("own_boss_cards.jpg");
  const r = fitImage(s, img, { x: M, y: TOP - 0.05, w: W - 2 * M, h: 3.0 }, { align: "center" });
  caption(s, t, "〈11:59〉 게임 내 보스 등장 카드 — 1장 달리오스 · 2장 로코모스 · 2장 중간 보스 컨덕터 반 · 4장 크로노 & 템포 · 5장 시간의 주인", M, r.y + r.h + 0.08, W - 2 * M);
  rowBlocks(s, t, [
    ["화려한 VFX", "탄막 · 폭발 · 피격처럼 소리 없이 봐도 눈에 걸리는 장면을 첫 3초와 첫 스크린샷에 둔다."],
    ["보스 연출", "등장 카드와 거대한 보스의 패턴. 한 컷만 봐도 싸워 보고 싶은 상대를 보여준다."],
    ["독특한 화풍", "시계 · 기차 · 서부가 섞인 보스와 고양이 사수. 썸네일 크기에서도 알아보는 실루엣과 색."],
  ], 5.12, 1.2);
  lead(s, t, "뒤로 미룰 것", "아이템 · 탄 배치 같은 복잡한 규칙. 첫 화면과 첫 3초에는 넣지 않는다.", 6.38);
}

// ═════════════════════════ 04 채널별 확인 방법
{
  const { s, t } = base({ kicker: "모든 업무에 공통 · 기획안 검토", title: "목표에 따라 달라지는 콘텐츠와 확인 방법" });
  table(s, t, [
    ["목표", "기획할 콘텐츠", "담당자가 정할 것", "확인할 행동"],
    ["발견", "쇼츠 · 커뮤니티 영상 · PV", "첫 3초에 넣을 VFX · 보스 장면", "데모 · 상점 페이지 방문"],
    ["체험", "데모 안내 · 테스트 모집", "실행 전 필요한 정보", "데모 실행과 첫 보스전 도달"],
    ["이해", "개발일지 · 전후 비교", "수정 전후의 공통 조건", "어느 부분이 나아졌는지 설명"],
    ["관심", "캐릭터 연재 · 참여 글 · 펀딩", "반복해서 알아볼 특징", "저장 · 공유 · 다음 편 반응"],
  ], { colW: [1.3, 3.5, 3.6, 3.73], rowH: 0.62 });
  s.addText("비교할 때는 게시 기간과 대상이 비슷한 사례를 고른다.\n조회 수가 많아도 기대한 행동으로 이어졌는지 따로 확인한다.", T({ x: M, y: 5.4, w: W - 2 * M, h: 0.9, fontSize: 13.5, bold: true, color: t.fg, valign: "top", lineSpacingMultiple: 1.3 }));
}

// ═════════════════════════ 업무 1 · 커뮤니티 마케팅
caseSlide({
  dark: true, task: 1, kicker: "팬 참여 · Cult of the Lamb",
  title: "팬이 직접 만들고 공유할 수 있는 소재",
  img: A("cotl_lantern_contest.png"), border: null,
  cap: "Massive Monster  /  Steam 공지 「Lambert-O'-Lantern Contest」 2023.10",
  items: [
    ["사례에서 볼 점", "게임 속 캐릭터로 호박을 꾸미는 행사. Reddit 또는 공식 Discord에 제출, 1인 1작품, 10월 31일 마감, 개발사 심사와 커뮤니티 투표상."],
    ["〈11:59〉에서 정할 것", "고양이 사수와 보스처럼 그림으로 남기기 쉬운 대상을 소재로 고른다. 규칙을 알아야 하는 참여는 피한다."],
    ["기획안에 담을 내용", "참가자가 할 일, 필요한 준비물, 게시 장소와 운영 부담. 참여물을 다시 소개하려면 동의 절차도 정한다."],
  ],
  notes: "출처 https://store.steampowered.com/news/app/1313140/view/5779865497735076268 (확인 2026-12-18).",
});

caseSlide({
  task: 1, kicker: "테스트 모집 · Hades II",
  title: "테스터가 무엇을 확인하면 되는지 알려주기",
  img: A("hades2_techtest_post.png"),
  cap: "Supergiant Games  /  「HADES II Technical Test Update」 2024.04",
  items: [
    ["사례에서 볼 점", "Steam '접근 요청'으로 신청 → 소수 초대 → 문제 수정 → 대상 확대. 첫 지역만 포함, 저장은 본편으로 옮겨지지 않는다고 공지."],
    ["〈11:59〉에서 정할 것", "데모 범위(2장까지) · 완료 안내 · 저장 분리를 공지 첫 화면에 같은 순서로. 국내 커뮤니티와 Reddit에서 확인할 문제를 나눈다."],
    ["기획안에 담을 내용", "참여 조건, 플레이 구간, 관찰할 행동과 답변 형식. 어떤 답이 오면 무엇을 고칠지도 적는다."],
  ],
  notes: "출처 https://www.supergiantgames.com/blog/hades2-tech-test-sign-up/ (확인 2026-12-18).",
});

caseSlide({
  task: 1, kicker: "데모 안내 · Backpack Hero",
  title: "체험판 페이지에서 다음 행동까지 안내하기",
  img: A("backpackhero_itch.png"),
  cap: "Backpack Hero  /  itch.io 페이지 — 브라우저 실행 버튼 아래 Steam 찜 위젯",
  items: [
    ["사례에서 볼 점", "페이지 맨 위에서 바로 실행된다. 본문 첫 줄은 Steam 찜 요청, 아래에 조작법 · Discord 피드백 · 개발 로그."],
    ["〈11:59〉에서 정할 것", "페이지 첫 화면은 보스전 영상이나 VFX 스크린샷. 실행 전 필요한 정보와 플레이 뒤 안내할 내용을 나눈다."],
    ["기획안에 담을 내용", "방문부터 실행 · 후기 작성까지의 화면 순서. 중간에 그만둔 사람도 의견을 남길 경로를 표시한다."],
  ],
  notes: "출처 https://thejaspel.itch.io/backpack-hero (확인 2026-12-18).",
});

// ═════════════════════════ 업무 2 · PV 제작
caseSlide({
  dark: true, task: 2, kicker: "Hades",
  title: "화풍과 인물을 먼저, 전투는 그다음",
  img: A("hades_steam_store.png"),
  cap: "Hades  /  Steam 상점 상단 — 첫 영상 1:25 애니메이션 트레일러, 둘째 영상 플레이",
  items: [
    ["사례에서 볼 점", "상점 첫 영상은 세계관 트레일러, 두 번째는 플레이 영상이다. 그 뒤 스크린샷은 모두 실제 전투 화면."],
    ["〈11:59〉에서 정할 것", "PV 첫 장면은 보스 등장이나 화려한 VFX. 고양이 사수와 보스의 화풍이 첫 3초 안에 보이게 한다."],
    ["기획안에 담을 내용", "콘티와 컷별 게임 장면 목록. 상점 첫 영상과 SNS 15초 판에 함께 쓸 컷을 표시한다."],
  ],
  notes: "출처 https://store.steampowered.com/app/1145360/Hades/ (확인 2026-12-18).",
});

{
  const { s, t } = base({ dark: true, task: 2, kicker: "〈11:59〉 보스 등장 연출", title: "4컷만으로 크기와 위협이 전달되는 장면" });
  const r = fitImage(s, IMG("boss_intro/strip_ch2_boss.jpg"), { x: M, y: TOP, w: W - 2 * M, h: 2.2 }, { align: "center" });
  const fw = r.w / 4;
  ["원경 실루엣", "근접 · 증기", "이름 카드", "카드 퇴장"].forEach((l, i) =>
    s.addText(l, T({ x: r.x + i * fw, y: r.y + r.h + 0.1, w: fw, h: 0.3, fontSize: 11.5, bold: true, color: t.fg, align: "center" })));
  caption(s, t, "〈11:59〉 2장 보스 로코모스 등장 — 게임 내 캡처 4컷", M, r.y + r.h + 0.48, W - 2 * M);
  rowBlocks(s, t, [
    ["장면에서 볼 점", "멀리 있는 실루엣이 증기와 함께 다가오고, 이름 카드가 화면을 가로지른 뒤 전투가 시작된다."],
    ["PV에서 정할 것", "보스 등장을 PV 어느 지점에 둘지, 보스 5종 중 몇 종을 공개할지."],
    ["기획안에 담을 내용", "컷 순서와 길이, 효과음 위치. 게임 화면을 그대로 쓸 컷과 다시 촬영할 컷을 나눈다."],
  ], 4.75, 1.95);
}

// ═════════════════════════ 업무 3 · 스토어 페이지 구성
{
  const { s, t } = base({ task: 3, kicker: "Enter the Gungeon", title: "스크린샷만 넘겨 봐도 전투가 보이는 상점" });
  const gw = (W - 2 * M - 0.25) / 2;
  const a = fitImage(s, A("gungeon_vfx.png"), { x: M, y: TOP, w: gw, h: 3.4 }, { border: t.line });
  fitImage(s, A("gungeon_boss.png"), { x: M + gw + 0.25, y: TOP, w: gw, h: 3.4 }, { border: t.line });
  caption(s, t, "Enter the Gungeon  /  Steam 상점 스크린샷 2장(왼쪽 탄막 VFX · 오른쪽 보스전) · Dodge Roll 개발, Devolver Digital 배급 (2016)", M, a.y + a.h + 0.1, W - 2 * M);
  rowBlocks(s, t, [
    ["사례에서 볼 점", "상점 스크린샷 34장 대부분이 탄막 · 폭발 · 보스전이고 상점 · 대화 화면은 몇 장뿐이다."],
    ["〈11:59〉에서 정할 것", "첫 스크린샷 4장에 넣을 보스전 · VFX 장면. 인벤토리 · 장전 화면은 뒤쪽에 둔다."],
    ["기획안에 담을 내용", "스크린샷 순서와 장면별 촬영 조건(보스 · 구도 · 효과). 축소해도 알아보는지 확인한다."],
  ], 5.55, 1.2);
  s.addNotes("출처 https://store.steampowered.com/app/311690/Enter_the_Gungeon/ (확인 2026-12-18). 스크린샷 34장 원본 1920×1080 중 2장 캡처.");
}

// ═════════════════════════ 업무 4 · 로비용 미니게임 기획
{
  const { s, t } = base({ task: 4, kicker: "참고 게임 3종", title: "마을에서 한 판 더 하고 싶은 이유", sub: "기존 게임에서 거점에 놀이를 배치한 방식과 한 판의 재미를 비교한다." });
  const imgW = 3.3;
  const r = fitImage(s, A("splatoon_squidjump.png"), { x: W - M - imgW, y: 2.05, w: imgW, h: 2.4 }, { border: t.line });
  caption(s, t, "스플래툰 · 광장의 Squid Jump 오락기", r.x, r.y + r.h + 0.1, imgW);
  const tw = W - 2 * M - imgW - 0.3;
  table(s, t, [
    ["참고 게임", "거점에서 하는 행동", "기획할 때 살펴볼 점"],
    ["스플래툰", "오락기 버튼을 누른 만큼 점프", "한 번의 입력이 결과로 보이는 순간"],
    ["별의 커비 디스커버리", "마을 카페에서 주문 처리", "진행할수록 마을 시설이 늘어나는 구조"],
    ["파이널 판타지 VII 리메이크", "주점에서 다트 던지기", "점수가 다음 도전의 이유가 되는 방식"],
  ], { y: 2.05, w: tw, colW: [2.55, 2.6, tw - 5.15], rowH: 0.66, fontSize: 12 });
  lead(s, t, "기획 과제", "조작 방식이 다른 후보 3종을 비교하고, 홍보하기 좋은 장면을 각각 고른다.", 5.35);
  s.addNotes("출처 splatoon.nintendo.com/base/en/world/inkopolis/squid-jump/ · nintendo.com/sg/switch/arzg/town/ · FF7R 다트는 7번가 세븐스 헤븐 주점(3장) 미니게임. 상세: docs/마케팅/1159_로비_미니게임_기획_의뢰.md");
}

caseSlide({
  task: 4, kicker: "별의 커비 디스커버리",
  title: "장소만 봐도 어떤 놀이인지 짐작할 수 있는가",
  img: A("kirby_waddledee_town.png"),
  cap: "Nintendo  /  공식 사이트 「와들디 마을」 — 시설마다 핀 표시",
  items: [
    ["사례에서 볼 점", "구한 와들디가 늘수록 마을 시설이 늘어난다. 공식 사이트는 마을 전경에 시설을 핀으로 찍어 장소와 놀이를 함께 소개한다."],
    ["〈11:59〉에서 정할 것", "마을의 어느 장소가 놀이와 어울리는지. 처음 보는 사람이 입력과 결과를 이어서 볼 수 있는 순간을 찾는다."],
    ["기획안에 담을 내용", "추천안 한 개의 진입 · 조작 · 판정 · 보상 · 복귀 규칙과 15초 콘티. 설명 없이 알아볼 수 있는지 본다."],
  ],
  notes: "출처 https://www.nintendo.com/sg/switch/arzg/town/index.html (확인 2026-12-18).",
});

// ═════════════════════════ 업무 5 · 퍼블리셔 접촉
{
  const { s, t } = base({ task: 5, kicker: "국내 3곳 · 2026.12.18", title: "국내 첫 제안은 Enter the Game", sub: "빌드나 영상만으로 지원 가능. 로그라이크 · 로그라이트를 관심 장르로 명시했다." });
  table(s, t, [
    ["국내 후보", "관련 작품", "〈11:59〉 제안 방법"],
    ["Enter the Game", "Starward Protocol · 탄막 슈팅", "문의 양식에 보스전 · VFX 중심 플레이 영상 첨부"],
    ["레드브릭하우스", "Badassgard · 2027년 예정", "1~2장 빌드로 해외 시연 협업 문의"],
    ["사이코플럭스", "Frantic Dimension · 트윈 스틱 슈팅", "이메일로 신규 접수와 번역 범위 확인"],
  ], { y: 2.05, colW: [2.6, 4.2, 5.33], rowH: 0.66 });
  lead(s, t, "공개 조건", "계약금 2,000달러(선지급, 출시 후 개발사 몫에서 차감) · 수익 8:2(개발사 8) · 스토어 페이지 · 스팀웍스 · 사업자 없이 지원", 5.05);
  s.addNotes("출처 https://www.enterthegamestudio.com/ FAQ (확인 2026-12-18): 선지급금은 출시 후 개발자 수익에서 먼저 차감.");
}

{
  const { s, t } = base({ task: 5, kicker: "해외 2곳 · 2026.12.18", title: "해외 첫 제안은 Pretty Soon", sub: "Jaspel의 〈Backpack Hero〉 · 〈Moon Watch〉를 배급했다." });
  table(s, t, [
    ["비교 항목", "Pretty Soon", "IndieArk"],
    ["검토 이유", "1인 개발자와 소규모 팀 지원, 100% 선회수 없음", "〈Peglin〉 · 〈Backpack Hero〉 공동 배급"],
    ["협업 요청", "영문 데모 홍보와 튜토리얼 검수", "중국어권 홍보와 현지화"],
    ["제안 메일", "publishing@prettysoon.games", "pitch@indieark.com"],
  ], { y: 2.05, colW: [2.2, 5.0, 4.93], rowH: 0.66 });
  lead(s, t, "제안 영상", "보스 등장 연출과 탄막 전투로 시작한다. 규칙 설명은 뒤에 둔다.", 5.05);
  s.addNotes("출처 https://prettysoon.games/about/ · https://indieark.com/ · Steam 상점 배급사 표기(Peglin: Red Nexus Games · IndieArk / Backpack Hero: Pretty Soon · IndieArk) (확인 2026-12-18).");
}

// ═════════════════════════ 업무 6 · SNS 관리
caseSlide({
  task: 6, kicker: "개발 일지 · Game Maker's Toolkit",
  title: "개발 과정에서 한 편의 주제를 고르는 법",
  img: A("gmtk_developing_list.png"),
  cap: "Game Maker's Toolkit  /  「Developing」 연재 중 3편 (Mind Over Magnet 제작기)",
  items: [
    ["사례에서 볼 점", "한 게임의 제작 과정을 연재하면서 편마다 질문 하나만 다룬다. 퍼즐을 어떻게 만드나 · 설계 결정은 왜 어렵나 · 게임 전체를 바꾼 이유."],
    ["〈11:59〉에서 정할 것", "보스 패턴 · VFX를 만드는 과정처럼 전후 화면 차이가 큰 주제를 고른다."],
    ["기획안에 담을 내용", "실제 불편, 바꾼 이유, 다시 확인할 행동을 한 줄씩. 결과를 아직 모르면 검증 방법을 남긴다."],
  ],
  notes: "출처 https://www.youtube.com/watch?v=akeVPZLZejY 외 (확인 2026-12-18).",
});

caseSlideMulti({
  dark: true, task: 6, kicker: "IP 홍보 · Cult of the Lamb",
  title: "같은 주인공으로 다음 편을 기대하게 만들기",
  imgs: [[A("cotl_short1.png"), "Hook, Lamb and Sinker"], [A("cotl_short2.png"), "Leshy's Kitchen Nightmare"], [A("cotl_short3.png"), "Hide and Sheep!"]],
  h: 1.7,
  note: "반복되는 것(양 · 제목 띠 · 분홍 보라 색)과 매번 바뀌는 것(상황 · 조연)을 나눠 본다.",
  cap: "Massive Monster  /  공식 YouTube 애니메이션 단편 3편 썸네일",
  items: [
    ["사례에서 볼 점", "세 편 모두 양이 중심이고 낚시 · 요리 · 숨바꼭질로 상황만 바뀐다. 규칙을 몰라도 표정과 배경만으로 분위기가 전해진다."],
    ["〈11:59〉에서 정할 것", "반복할 고양이 사수의 성격과 매회 바꿀 상황. 보스도 캐릭터로 등장시킬지 정한다."],
    ["기획안에 담을 내용", "반복할 특징 한 가지와 서로 다른 소재 후보. 다음 편에서도 같은 인물로 느껴지는 이유를 적는다."],
  ],
  notes: "출처 Massive Monster YouTube: suj0HVsGG_U / Jm8ydafSU4g / YJXw0iSlSjU (확인 2026-12-18).",
});

caseSlide({
  task: 6, kicker: "인스타툰 · 키키캐키캡 (이게게개임)",
  title: "게임을 모르는 독자도 이해할 수 있는 이야기",
  img: A("kikicaps_instatoon_grid.png"),
  cap: "이게게개임 공식 Instagram @igegegaeim  /  게시물 64 · 팔로워 1,315 (2026.12.18)",
  items: [
    ["사례에서 볼 점", "텀블벅 484%를 달성한 국내 인디팀. 개발 만화 「이건 게임 개발 만화임」 42화와 '개발 일지' 카드를 번갈아 올린다. 표지 양식이 고정돼 목록에서 바로 구분된다."],
    ["〈11:59〉에서 정할 것", "고양이가 원하는 것과 가로막는 일을 먼저 고른다. 탄 배치 같은 규칙을 알아야 이해되는 소재는 피한다."],
    ["기획안에 담을 내용", "첫 독자에게 필요한 배경, 그림으로 전달할 감정, 마지막 인상. 연재 표지 양식과 제목 규칙."],
  ],
  notes: "출처 https://www.instagram.com/igegegaeim/ (확인 2026-12-18). 같은 팀의 텀블벅은 업무 7 참고.",
});

// ═════════════════════════ 업무 7 · 텀블벅
{
  const { s, t } = base({ task: 7, kicker: "마감 프로젝트 비교", title: "후원 규모와 달성률을 함께 읽는 법" });
  const imgW = 3.4;
  const r = fitImage(s, A("kikicaps_tumblbug.png"), { x: W - M - imgW, y: TOP, w: imgW, h: 3.3 }, { border: t.line });
  caption(s, t, "키키캐키캡 텀블벅 상단 — 데모 · 찜 안내", r.x, r.y + r.h + 0.1, imgW);
  const tw = W - 2 * M - imgW - 0.3;
  table(s, t, [
    ["프로젝트", "후원자 · 달성률", "기획할 때 확인할 점"],
    ["키키캐키캡", "487명 · 484%", "소개 첫머리에 Steam 데모 링크와 찜 요청"],
    ["Cosmo Cat", "211명 · 332%", "게임의 어떤 매력을 첫 화면에 내세웠나"],
    ["푸딩 고양이 인형 키링", "46명 · 202%", "실물 형태와 쓰임이 사진에 보이는가"],
    ["묘신계 아크릴 키링", "10명 · 33% 무산", "목표를 채우려면 몇 명이 필요한가"],
  ], { w: tw, colW: [2.1, 1.75, tw - 3.85], rowH: 0.62, fontSize: 12 });
  s.addText("목표액과 보상 구성이 다르면 달성률만으로 수요를 비교하기 어렵다.", T({ x: M, y: 5.35, w: tw, h: 0.4, fontSize: 13.5, bold: true, color: t.acc }));
  s.addText("〈11:59〉에서 확인할 항목은 가격을 본 뒤에도 신청할 사람의 수다.", T({ x: M, y: 5.8, w: tw, h: 0.4, fontSize: 12.5, color: t.soft }));
  s.addNotes("출처 tumblbug.com/kkckc · /cosmocat · /puddingcat · /meoshin (모두 마감, 확인 2026-12-18). 키키캐키캡 14,537,333원 · 2024.05.27~06.30.");
}

caseSlideMulti({
  dark: true, task: 7, kicker: "게임 프로젝트 대표 이미지",
  title: "작게 봐도 무엇이 기억에 남는가",
  imgs: [[A("tb_cosmocat.png"), "Cosmo Cat · 211명 · 332% 성공"], [A("tb_takemybomb.png"), "TAKE MY BOMB · 21명 · 57% 무산"]],
  h: 3.05,
  cap: "텀블벅  /  각 프로젝트의 실제 대표 이미지 (모두 비디오 게임 분류, 마감)",
  items: [
    ["사례에서 볼 점", "왼쪽은 어두운 바탕에 빛나는 제목, 오른쪽은 강한 색 대비와 캐릭터가 먼저 보인다. 목표액 · 보상 · 팬층이 달라 이미지만으로 성패를 설명할 수는 없다."],
    ["〈11:59〉에서 정할 것", "고양이 사수와 보스 중 무엇을 표지에 먼저 세울지. 화풍이 작은 크기에서도 보이는지 확인한다."],
    ["기획안에 담을 내용", "축소한 표지 후보와 예상 반응. 제목을 읽기 전 무엇이 보였는지 물어보고 선정 이유를 적는다."],
  ],
  notes: "출처 tumblbug.com/cosmocat · /takemybomb (확인 2026-12-18).",
});

caseSlide({
  task: 7, kicker: "굿즈 수요 · 푸딩 고양이 인형 키링",
  title: "좋아하는 캐릭터를 실제로 구매할 이유",
  img: A("tb_puddingcat.png"),
  imgBox: { x: M, y: TOP, w: 6.95, h: 4.45 },
  cap: "띵히 스튜디오  /  텀블벅 대표 이미지 · 46명 · 202% (2026.07)",
  items: [
    ["사례에서 볼 점", "디저트의 색과 고양이 생김새를 합친 상품. 사진만으로 크기 · 부착 방식 · 쓰임을 짐작할 수 있다."],
    ["〈11:59〉에서 정할 것", "어떤 사람이 어디에 쓸 물건인지부터 정한다. 소장 이유를 확인한 뒤 고양이 사수 · 보스 등 상품에 남길 요소를 고른다."],
    ["기획안에 담을 내용", "사용 장면이 보이는 사진 목록과 수요 조사 방법. 도안 선호와 배송비 포함 가격의 구매 의향을 따로 묻는다."],
  ],
  notes: "출처 https://tumblbug.com/puddingcat (확인 2026-12-18).",
});

// ═════════════════════════ 옮기는 순서
{
  const { s, t } = base({ dark: true, kicker: "모든 업무에 공통 · 기획안 한 장", title: "사례를 보고 내 기획안으로 옮기는 순서" });
  [
    ["01", "대상과 목적", "누가 어느 상황에서 이 콘텐츠를 보고 어떤 행동을 하길 바라는가?"],
    ["02", "사례와 근거", "실제 사례 한 장을 붙이고 눈에 보이는 사실과 내 해석을 구분한다."],
    ["03", "우리 게임의 장면", "VFX · 보스 · 화풍이 드러나는 장면 두 개를 고르고, 한쪽을 추천하는 이유를 쓴다."],
    ["04", "검증 방법", "반응을 확인할 기간과 지표를 고른다. 기대와 다를 때 바꿀 요소도 적는다."],
  ].forEach(([n, h, b], i) => {
    const y = TOP + 0.1 + i * 1.0;
    s.addShape(pres.ShapeType.line, { x: M, y: y + 0.82, w: W - 2 * M, h: 0, line: { color: t.line, width: 0.75 } });
    s.addText(n, T({ x: M, y, w: 0.7, h: 0.5, fontSize: 18, bold: true, color: t.acc }));
    s.addText(h, T({ x: M + 0.8, y, w: 2.6, h: 0.5, fontSize: 16.5, bold: true, color: t.acc }));
    s.addText(b, T({ x: M + 3.5, y: y + 0.03, w: W - 2 * M - 3.5, h: 0.6, fontSize: 14.5, color: t.fg, valign: "top" }));
  });
  lead(s, t, "검토 기준", "기획안을 읽은 사람이 무엇을 촬영하고 왜 비교하는지 설명할 수 있는가?", 6.15);
}

// ═════════════════════════ 준비 자료
{
  page += 1;
  const s = pres.addSlide();
  s.background = { color: C.night };
  const t = theme(true);
  const ix = 7.6;
  coverImage(s, IMG("boss_intro/card_ch2_boss.jpg"), { x: ix, y: 0, w: W - ix, h: 7.5 });
  s.addText("첫 기획 회의", T({ x: M, y: 0.42, w: 6, h: 0.3, fontSize: 12, bold: true, color: C.gold }));
  s.addText("마케팅 담당자 준비 자료", T({ x: M, y: 0.76, w: 6.8, h: 0.62, fontSize: 26, bold: true, color: C.snow }));
  [["01", "업무별 사례 비교", "화면과 출처, 참고할 점과 한계"],
   ["02", "후킹 장면 목록", "VFX · 보스 연출 · 화풍별 게임 화면 후보"],
   ["03", "업무별 추천안 한 장", "채널, 확인할 반응과 수정 기준"],
   ["04", "로비 미니게임", "후보 3종 비교와 추천안 1종의 상세 기획"]].forEach(([n, h, b], i) => {
    const y = 1.95 + i * 1.02;
    s.addText(n, T({ x: M, y, w: 0.7, h: 0.4, fontSize: 16, bold: true, color: C.gold }));
    s.addText(h, T({ x: M + 0.8, y, w: 6.0, h: 0.4, fontSize: 16.5, bold: true, color: C.snow }));
    s.addText(b, T({ x: M + 0.8, y: y + 0.45, w: 6.0, h: 0.34, fontSize: 12.5, color: C.snowSoft }));
  });
  lead(s, t, "회의에서 결정할 일", "먼저 검증할 소재와 필요한 자료", 6.2, 6.8);
  footer(s, t, ix - 1.35);
}

// ═════════════════════════ 출처
{
  const { s, t } = base({ kicker: "참고 자료 · 확인일 2026.12.18", title: "사례 출처" });
  const src = [
    ["05", "Cult of the Lamb · Lambert-O'-Lantern Contest", "store.steampowered.com/news/app/1313140/view/5779865497735076268"],
    ["06", "Hades II Technical Test Update", "supergiantgames.com/blog/hades2-tech-test-sign-up"],
    ["07 · 14", "Backpack Hero · itch.io / Steam", "thejaspel.itch.io/backpack-hero · store.steampowered.com/app/1970580"],
    ["08", "Hades · Steam", "store.steampowered.com/app/1145360"],
    ["10", "Enter the Gungeon · Steam", "store.steampowered.com/app/311690"],
    ["11 · 12", "스플래툰 Squid Jump · 커비 와들디 마을", "splatoon.nintendo.com · nintendo.com/sg/switch/arzg/town"],
    ["13", "Enter the Game 공개 조건 · FAQ", "enterthegamestudio.com"],
    ["14", "Pretty Soon · IndieArk · Moon Watch", "prettysoon.games/about · indieark.com · store.steampowered.com/app/2878030"],
    ["15", "Game Maker's Toolkit · Developing 9 · 3 · 13", "youtube.com/watch?v=akeVPZLZejY"],
    ["16", "Cult of the Lamb 애니메이션 단편 3편", "youtube.com/@MassiveMonster"],
    ["17", "이게게개임 Instagram", "instagram.com/igegegaeim"],
    ["18–20", "텀블벅 키키캐키캡 · Cosmo Cat · TAKE MY BOMB · 푸딩 고양이 · 묘신계", "tumblbug.com/kkckc · /cosmocat · /takemybomb · /puddingcat · /meoshin"],
  ];
  table(s, t, [["장", "자료", "주소"], ...src], { y: 1.6, colW: [1.0, 5.0, 6.13], rowH: 0.37, fontSize: 10, softCol: 2 });
  s.addText("외부 이미지는 각 원문 페이지 화면을 캡처한 것으로 기획 참고용이다. 외부 공개 자료에 쓰지 않는다. 〈11:59〉 이미지는 게임 내 캡처.", T({ x: M, y: 6.7, w: W - 2 * M, h: 0.26, fontSize: 9.5, color: t.soft }));
}

if (lowRes.length) console.log("LOW-RES:", lowRes.join(", "));
pres.writeFile({ fileName: OUT }).then((f) => console.log("saved", f, "slides", page));
