// 11:59 마케팅 기획 가이드 Ver04 (2026-12-18)
// 원본: ChatGPT 스페이스 「11:59 마케팅 계획서」 21장(Codex 작업) → 사례 원문 재확인 · 이미지 교체 · 레이아웃 그리드 통일
// 실행: NODE_PATH=<pptxgenjs@3.12 · image-size@1 있는 node_modules> node docs/tools/build_marketing_guide_ver04.js
// 사례 이미지: docs/마케팅/가이드_assets (크롬에서 원문 페이지 캡처, 확인일 2026-12-18)
const path = require("path");
const pptxgen = require("pptxgenjs");
const sizeOf = require("image-size");

const DOCS = path.resolve(__dirname, "..");
const A = (f) => path.join(DOCS, "마케팅", "가이드_assets", f);
const IMG = (f) => path.join(DOCS, "images", f);
const OUT = path.join(DOCS, "마케팅", "1159_마케팅_가이드_20261218_Ver04.pptx");

const FONT = "Malgun Gothic";
const C = {
  cream: "FAF6EE", cream2: "F1E9DB", cream3: "E6DCCB",
  night: "211A27", night2: "2C2433", night3: "3A3042",
  ink: "241C28", inkSoft: "5E5560", line: "D9CFC0",
  snow: "F3EDE2", snowSoft: "B9AFC0", lineDark: "4A3F52",
  red: "B5412F", gold: "F0B04A",
};

const pres = new pptxgen();
pres.layout = "LAYOUT_WIDE"; // 13.333 x 7.5 in
pres.author = "정승운";
pres.title = "11:59 마케팅 기획 가이드";

const W = 13.333, M = 0.6;
const TOP = 1.78, BOTTOM = 6.72; // 본문 영역
let page = 0;

function theme(dark) {
  return dark
    ? { bg: C.night, fg: C.snow, soft: C.snowSoft, acc: C.gold, line: C.lineDark, panel: C.night2, panel2: C.night3 }
    : { bg: C.cream, fg: C.ink, soft: C.inkSoft, acc: C.red, line: C.line, panel: C.cream2, panel2: C.cream3 };
}

function base({ dark = false, kicker, title, sub, notes }) {
  page += 1;
  const t = theme(dark);
  const s = pres.addSlide();
  s.background = { color: t.bg };
  if (kicker) s.addText(kicker, { x: M, y: 0.42, w: W - 2 * M, h: 0.3, fontFace: FONT, fontSize: 12, bold: true, color: t.acc, margin: 0 });
  if (title) s.addText(title, { x: M, y: 0.74, w: W - 2 * M, h: 0.62, fontFace: FONT, fontSize: 27, bold: true, color: t.fg, margin: 0, valign: "top" });
  if (sub) s.addText(sub, { x: M, y: 1.36, w: W - 2 * M, h: 0.34, fontFace: FONT, fontSize: 14, color: t.soft, margin: 0 });
  s.addText("11:59 마케팅 기획 가이드", { x: M, y: 7.02, w: 5, h: 0.24, fontFace: FONT, fontSize: 9, color: t.soft, margin: 0 });
  s.addText(String(page).padStart(2, "0"), { x: W - M - 1, y: 7.02, w: 1, h: 0.24, fontFace: FONT, fontSize: 9, color: t.soft, align: "right", margin: 0 });
  if (notes) s.addNotes(notes);
  return { s, t };
}

// 박스 안에 비율 유지로 맞춤. align: 'center' | 'left', valign: 'top' | 'middle'
function fitImage(s, file, box, { align = "center", valign = "top", border = null } = {}) {
  const d = sizeOf(file);
  const r = Math.min(box.w / d.width, box.h / d.height);
  const w = d.width * r, h = d.height * r;
  const x = align === "center" ? box.x + (box.w - w) / 2 : box.x;
  const y = valign === "middle" ? box.y + (box.h - h) / 2 : box.y;
  s.addImage({ path: file, x, y, w, h });
  if (border) s.addShape(pres.ShapeType.rect, { x, y, w, h, fill: { type: "none" }, line: { color: border, width: 0.75 } });
  return { x, y, w, h };
}

function caption(s, t, text, x, y, w) {
  s.addText(text, { x, y, w, h: 0.26, fontFace: FONT, fontSize: 10, color: t.soft, margin: 0, valign: "top" });
}

// 우측 3블록 — 같은 높이 · 같은 간격
const RX = 7.95, RW = W - M - RX;
function blocks(s, t, items) {
  const n = items.length, gap = 0.22;
  const h = (BOTTOM - TOP - gap * (n - 1)) / n;
  items.forEach(([label, body], i) => {
    const y = TOP + i * (h + gap);
    s.addShape(pres.ShapeType.rect, { x: RX, y: y + 0.04, w: 0.05, h: 0.26, fill: { color: t.acc }, line: { color: t.acc, width: 0 } });
    s.addText(label, { x: RX + 0.17, y, w: RW - 0.17, h: 0.34, fontFace: FONT, fontSize: 13, bold: true, color: t.acc, margin: 0, valign: "top" });
    s.addText(body, { x: RX + 0.17, y: y + 0.42, w: RW - 0.17, h: h - 0.42, fontFace: FONT, fontSize: 13, color: t.fg, margin: 0, valign: "top", lineSpacingMultiple: 1.18 });
  });
}

const LBOX = { x: M, y: TOP, w: 6.95, h: 4.5 }; // 좌측 사례 이미지 영역

// 사례 슬라이드: 이미지 1장
function caseSlide({ dark, kicker, title, img, cap, items, notes, imgBox = LBOX, border }) {
  const { s, t } = base({ dark, kicker, title, notes });
  const r = fitImage(s, img, imgBox, { align: "left", border: border === undefined ? t.line : border });
  caption(s, t, cap, imgBox.x, r.y + r.h + 0.12, imgBox.w);
  blocks(s, t, items);
  return s;
}

// 사례 슬라이드: 이미지 여러 장 가로 배치
function caseSlideMulti({ dark, kicker, title, imgs, cap, items, notes, h = 2.3 }) {
  const { s, t } = base({ dark, kicker, title, notes });
  const n = imgs.length, gap = 0.2;
  const cw = (LBOX.w - gap * (n - 1)) / n;
  let bottom = TOP;
  imgs.forEach(([file, label], i) => {
    const r = fitImage(s, file, { x: M + i * (cw + gap), y: TOP, w: cw, h }, { align: "left", border: t.line });
    s.addText(label, { x: r.x, y: r.y + r.h + 0.1, w: cw, h: 0.3, fontFace: FONT, fontSize: 12, bold: true, color: t.fg, margin: 0 });
    bottom = Math.max(bottom, r.y + r.h + 0.4);
  });
  return { s, t, bottom, cap: () => caption(s, t, cap, M, 6.46, LBOX.w), items: () => blocks(s, t, items) };
}

function table(s, t, rows, { y = TOP, colW, rowH = 0.56, fontSize = 13, firstBold = true }) {
  const data = rows.map((r, ri) => r.map((cell, ci) => ({
    text: cell,
    options: {
      fontFace: FONT, fontSize: ri === 0 ? 12 : fontSize, bold: ri === 0 || (firstBold && ci === 0),
      color: ri === 0 ? C.snow : t.fg,
      fill: { color: ri === 0 ? C.night : (ri % 2 ? t.panel : t.bg === C.cream ? "FBF8F2" : t.panel2) },
      valign: "middle", margin: [0, 0.14, 0, 0.14],
    },
  })));
  s.addTable(data, { x: M, y, w: W - 2 * M, colW, rowH, border: { type: "solid", color: t.line, pt: 0.75 } });
}

// ───────────────────────── 01 표지
{
  page += 1;
  const s = pres.addSlide();
  s.background = { color: C.night };
  const kx = 6.1;
  s.addImage({ path: IMG("01_keyart.png"), x: kx, y: 0, w: W - kx, h: 7.5, sizing: { type: "cover", w: W - kx, h: 7.5 } });
  s.addText("11:59", { x: 0.75, y: 2.0, w: 5.2, h: 1.2, fontFace: "Georgia", fontSize: 72, bold: true, color: C.gold, margin: 0 });
  s.addText("마케팅 기획 가이드", { x: 0.75, y: 3.25, w: 5.2, h: 0.7, fontFace: FONT, fontSize: 32, bold: true, color: C.snow, margin: 0 });
  s.addText("실제 사례로 보는 콘텐츠 기획", { x: 0.78, y: 4.05, w: 5.2, h: 0.4, fontFace: FONT, fontSize: 16, color: C.snowSoft, margin: 0 });
  s.addText("2026.12.18 · Ver04 · 정승운", { x: 0.78, y: 6.6, w: 5.2, h: 0.3, fontFace: FONT, fontSize: 11, color: C.snowSoft, margin: 0 });
  s.addNotes("Ver03(스페이스 21장) → Ver04: 사례 원문 재확인 · 설명과 맞지 않던 이미지 교체 · 인스타툰 사례를 국내 인디팀으로 교체 · 그리드 통일 · 출처 장 추가.");
}

// ───────────────────────── 02 출발점
{
  const { s, t } = base({ kicker: "콘텐츠 기획의 출발점", title: "누구에게 어떤 행동을 기대하는가" });
  s.addImage({ path: A("own_clockwheel.jpg"), x: 6.95, y: 0, w: W - 6.95, h: 7.5, sizing: { type: "cover", w: W - 6.95, h: 7.5 } });
  const col = [
    ["처음 보는 사람에게는", "게임의 매력이 드러나는 순간을 고른다.\n영상을 보고 직접 해 보고 싶어졌는지\n데모 페이지 방문으로 확인한다."],
    ["이미 플레이한 사람에게는", "첫 장전에서 막혔던 순간을 묻는다.\n다음 수정에 쓸 수 있는 답을 받는 게 목표다."],
  ];
  col.forEach(([h, b], i) => {
    const y = 2.2 + i * 2.1;
    s.addText(h, { x: M, y, w: 5.9, h: 0.36, fontFace: FONT, fontSize: 15, bold: true, color: t.acc, margin: 0 });
    s.addText(b, { x: M, y: y + 0.48, w: 5.9, h: 1.3, fontFace: FONT, fontSize: 15, color: t.fg, margin: 0, valign: "top", lineSpacingMultiple: 1.25 });
  });
  // 쪽 번호가 이미지에 가리므로 왼쪽 단 끝으로 옮김
  s.addText("02", { x: 6.95 - 0.35 - 1, y: 7.02, w: 1, h: 0.24, fontFace: FONT, fontSize: 9, color: t.soft, align: "right", margin: 0 });
}

// ───────────────────────── 03 Backpack Hero · Steam
caseSlide({
  kicker: "Steam 상점 · Backpack Hero",
  title: "아이템 배치가 왜 중요한지 보여주는 화면",
  img: A("backpackhero_steam_bag.png"),
  cap: "Backpack Hero  /  Steam 상점 스크린샷 · Jaspel 개발, Pretty Soon · IndieArk 배급",
  items: [
    ["사례에서 볼 점", "가방 칸 · 물건 · 전투가 한 화면에 있다. 깃털 갑옷 설명이 \"다른 칸의 갑옷마다 회피 +1\" — 놓는 위치가 곧 성능이다."],
    ["〈11:59〉에서 정할 것", "탄을 옮기기 전후 장면 두 장. 금빛 칸과 밀려나는 적이 한 화면에 들어오는 구도를 고른다."],
    ["기획안에 담을 내용", "후보 화면 두 장과 선택 이유. 처음 본 사람이 두 장의 관계를 설명할 수 있는지 확인한다."],
  ],
  notes: "출처 https://store.steampowered.com/app/1970580/Backpack_Hero/ (확인 2026-12-18). Ver03은 현상금 게시판 화면을 써서 '가방 배치' 설명과 맞지 않았음 → 가방+전투+아이템 툴팁 화면으로 교체.",
});

// ───────────────────────── 04 Hades · 영상 2종
caseSlide({
  dark: true,
  kicker: "홍보 영상 · Hades",
  title: "플레이 영상과 세계관 PV의 역할",
  img: A("hades_steam_store.png"),
  cap: "Hades  /  Steam 상점 상단 — 첫 영상 1:25 애니메이션 트레일러, 둘째 영상 플레이",
  items: [
    ["사례에서 볼 점", "상점 첫 영상은 세계관 트레일러, 두 번째는 플레이 영상이다. 그 뒤 스크린샷은 모두 실제 전투 화면."],
    ["〈11:59〉에서 정할 것", "Steam 첫 영상은 실제 조작과 전투, 세계관 PV는 고양이와 멈춘 시간의 분위기. 순서도 함께 정한다."],
    ["기획안에 담을 내용", "각 영상의 대상과 보고 난 뒤 기억할 한 가지. 두 영상에 같은 컷이 필요하다면 이유를 밝힌다."],
  ],
  notes: "출처 https://store.steampowered.com/app/1145360/Hades/ (확인 2026-12-18). 썸네일 2장 → 상점 실제 배치 화면으로 교체.",
});

// ───────────────────────── 05 Backpack Hero · itch.io
caseSlide({
  kicker: "무료 데모 · Backpack Hero",
  title: "체험판 페이지에서 다음 행동까지 안내하기",
  img: A("backpackhero_itch.png"),
  cap: "Backpack Hero  /  itch.io 페이지 — 브라우저 실행 버튼 아래 Steam 찜 위젯",
  items: [
    ["사례에서 볼 점", "페이지 맨 위에서 바로 실행된다. 본문 첫 줄은 Steam 찜 요청, 아래에 조작법 · Discord 피드백 · 개발 로그."],
    ["〈11:59〉에서 정할 것", "1장부터 2장 보스 로코모스까지 체험. 설치 전 필요한 정보와 플레이를 마친 뒤 안내할 내용을 나눈다."],
    ["기획안에 담을 내용", "방문부터 실행 · 후기 작성까지의 화면 순서. 중간에 그만둔 사람도 의견을 남길 경로를 표시한다."],
  ],
  notes: "출처 https://thejaspel.itch.io/backpack-hero (확인 2026-12-18). Ver03은 키아트만 있어 '페이지 구성' 설명을 볼 수 없었음 → 실제 페이지 캡처로 교체.",
});

// ───────────────────────── 06 Moon Watch
{
  const m = caseSlideMulti({
    kicker: "짧은 영상 · Moon Watch",
    title: "전략과 액션을 한 편에 담을 때의 편집 기준",
    imgs: [[A("moonwatch_relic.png"), "유물 선택 화면"], [A("moonwatch_battle.png"), "탄막이 펼쳐진 전투"]],
    cap: "Moon Watch  /  Steam 상점 스크린샷 2장 · Jaspel 개발, Pretty Soon 배급 (앞서 해보기)",
    items: [
      ["사례에서 볼 점", "덱빌딩과 탄막에 '원할 때 시간 정지'를 묶은 게임. 모든 화면 오른쪽 아래에 회중시계 게이지가 있다."],
      ["〈11:59〉에서 정할 것", "장전과 회피 중 첫 장면. 시계판 UI를 컷마다 같은 자리에 두어 시간을 다루는 게임임을 각인한다."],
      ["기획안에 담을 내용", "첫 장면 후보 두 개와 바꾸지 않을 조건. 완주율과 데모 방문 중 무엇으로 판단할지 정한다."],
    ],
    notes: "출처 https://store.steampowered.com/app/2878030/Moon_Watch/ (확인 2026-12-18). Ver03 '선택할 수 있는 카드' → 실제 화면은 'Add a Relic'(유물 선택)이라 명칭 수정. 시간 정지 · 회중시계 게이지는 11:59와 직접 맞닿는 지점이라 추가.",
  });
  m.s.addText("두 화면 모두 오른쪽 아래 회중시계 게이지 — 시간 조작 상태를 항상 보여준다.", { x: M, y: m.bottom + 0.15, w: LBOX.w, h: 0.6, fontFace: FONT, fontSize: 13, color: m.t.fg, margin: 0, valign: "top" });
  m.cap(); m.items();
}

// ───────────────────────── 07 Cult of the Lamb · 호박 행사
caseSlide({
  dark: true,
  kicker: "커뮤니티 참여 · Cult of the Lamb",
  title: "팬이 직접 만들고 공유할 수 있는 소재",
  img: A("cotl_lantern_contest.png"),
  cap: "Massive Monster  /  Steam 공지 「Lambert-O'-Lantern Contest」 2023.10",
  imgBox: { x: M, y: TOP, w: 6.95, h: 4.5 },
  border: null,
  items: [
    ["사례에서 볼 점", "게임 속 캐릭터로 호박을 꾸미는 행사. Reddit 또는 공식 Discord에 제출, 1인 1작품, 10월 31일 마감, 개발사 심사와 커뮤니티 투표상."],
    ["〈11:59〉에서 정할 것", "이미 게임을 즐기는 사람이 공유하고 싶을 소재. 장전 조합과 캐릭터 팬아트는 참여에 드는 노력이 다르다."],
    ["기획안에 담을 내용", "참가자가 할 일, 필요한 준비물, 게시 장소와 운영 부담. 참여물을 다시 소개하려면 동의 절차도 정한다."],
  ],
  notes: "출처 https://store.steampowered.com/news/app/1313140/view/5779865497735076268 (확인 2026-12-18).",
});

// ───────────────────────── 08 Hades II · 테스트
caseSlide({
  kicker: "커뮤니티 테스트 · Hades II",
  title: "테스터가 무엇을 확인하면 되는지 알려주기",
  img: A("hades2_techtest_post.png"),
  cap: "Supergiant Games  /  「HADES II Technical Test Update」 2024.04",
  items: [
    ["사례에서 볼 점", "Steam '접근 요청'으로 신청 → 소수 초대 → 문제 수정 → 대상 확대. 첫 지역만 포함, 여러 번 깨면 그만하도록 안내, 저장은 본편으로 옮겨지지 않는다고 공지."],
    ["〈11:59〉에서 정할 것", "데모 범위(2장까지) · 완료 안내 · 저장 분리를 공지 첫 화면에 같은 순서로. 국내 커뮤니티와 Reddit에서 확인할 문제를 나눈다."],
    ["기획안에 담을 내용", "참여 조건, 플레이 구간, 관찰할 행동과 답변 형식. 어떤 답이 오면 무엇을 고칠지도 적는다."],
  ],
  notes: "출처 https://www.supergiantgames.com/blog/hades2-tech-test-sign-up/ (확인 2026-12-18). Ver03은 플레이 화면만 있어 '모집 방식' 설명을 볼 수 없었음 → 공지 원문으로 교체.",
});

// ───────────────────────── 09 GMTK Developing
caseSlide({
  kicker: "YouTube 개발일지 · Game Maker's Toolkit",
  title: "개발 과정에서 한 편의 주제를 고르는 법",
  img: A("gmtk_developing_list.png"),
  cap: "Game Maker's Toolkit  /  「Developing」 연재 중 3편 (Mind Over Magnet 제작기)",
  items: [
    ["사례에서 볼 점", "한 게임의 제작 과정을 연재하면서 편마다 질문 하나만 다룬다. 퍼즐을 어떻게 만드나 · 설계 결정은 왜 어렵나 · 게임 전체를 바꾼 이유."],
    ["〈11:59〉에서 정할 것", "플레이어가 어디서 막혔는지 기록한다. 수정 전후를 같은 조건에서 다시 촬영할 수 있는 문제를 고른다."],
    ["기획안에 담을 내용", "실제 불편, 바꾼 이유, 다시 확인할 행동을 한 줄씩. 결과를 아직 모르면 검증 방법을 남긴다."],
  ],
  notes: "출처 https://www.youtube.com/watch?v=akeVPZLZejY 외 (확인 2026-12-18). 썸네일 1장 → 편별 제목이 보이는 목록으로 교체.",
});

// ───────────────────────── 10 Cult of the Lamb · 단편
{
  const m = caseSlideMulti({
    dark: true,
    kicker: "캐릭터 연재 · Cult of the Lamb",
    title: "같은 주인공으로 다음 편을 기대하게 만들기",
    imgs: [[A("cotl_short1.png"), "Hook, Lamb and Sinker"], [A("cotl_short2.png"), "Leshy's Kitchen Nightmare"], [A("cotl_short3.png"), "Hide and Sheep!"]],
    h: 1.7,
    cap: "Massive Monster  /  공식 YouTube 애니메이션 단편 3편 썸네일",
    items: [
      ["사례에서 볼 점", "세 편 모두 양이 중심이고 상황만 바뀐다(낚시 · 요리 · 숨바꼭질). 게임 규칙을 몰라도 표정과 배경으로 분위기를 짐작할 수 있다."],
      ["〈11:59〉에서 정할 것", "Instagram에서 반복할 고양이의 성격과 매회 바꿀 상황. 처음 보는 사람도 이해할 관계를 고른다."],
      ["기획안에 담을 내용", "반복할 특징 한 가지와 서로 다른 소재 후보. 다음 편에서도 같은 인물로 느껴지는 이유를 적는다."],
    ],
    notes: "출처 Massive Monster YouTube: suj0HVsGG_U / Jm8ydafSU4g / YJXw0iSlSjU (확인 2026-12-18). Ver03 2편 → 공개된 3편 모두 표시.",
  });
  m.s.addText("세 썸네일에서 반복되는 것(양 · 제목 띠 · 분홍 보라 색)과 매번 바뀌는 것(상황 · 조연)을 나눠 본다.", { x: M, y: m.bottom + 0.15, w: LBOX.w, h: 0.7, fontFace: FONT, fontSize: 13, color: m.t.fg, margin: 0, valign: "top" });
  m.cap(); m.items();
}

// ───────────────────────── 11 인스타툰 · 키키캐키캡
caseSlide({
  kicker: "인스타툰 기획 · 키키캐키캡 (이게게개임)",
  title: "게임을 모르는 독자도 이해할 수 있는 이야기",
  img: A("kikicaps_instatoon_grid.png"),
  cap: "이게게개임 공식 Instagram @igegegaeim  /  게시물 64 · 팔로워 1,315 (2026.12.18)",
  items: [
    ["사례에서 볼 점", "텀블벅 484%를 달성한 국내 인디팀. 개발 만화 「이건 게임 개발 만화임」 42화와 '개발 일지' 카드를 번갈아 올린다. 표지 양식이 고정돼 목록에서 바로 구분된다."],
    ["〈11:59〉에서 정할 것", "고양이가 원하는 것과 가로막는 일을 먼저 고른다. 시계 · 탄환 규칙을 알아야 이해되는 소재는 따로 둔다."],
    ["기획안에 담을 내용", "첫 독자에게 필요한 배경, 그림으로 전달할 감정, 마지막 인상. 연재 표지 양식과 제목 규칙."],
  ],
  notes: "출처 https://www.instagram.com/igegegaeim/ (확인 2026-12-18). Ver03 사례(Oni Press 코믹스 #1)는 104쪽 단행본이라 인스타툰 형식과 거리가 멀었음 → 실제 인스타툰을 연재하는 국내 인디 게임팀으로 교체. 같은 팀의 텀블벅은 12·13장 참고.",
});

// ───────────────────────── 12 채널 선택
{
  const { s, t } = base({ kicker: "채널 선택 · 기획안 검토", title: "목표에 따라 달라지는 콘텐츠와 확인 방법" });
  table(s, t, [
    ["목표", "기획할 콘텐츠", "담당자가 정할 것", "확인할 행동"],
    ["발견", "쇼츠 · 커뮤니티 영상", "첫 장면의 차이", "데모 페이지 방문"],
    ["체험", "데모 안내 · 테스트 모집", "실행 전 필요한 정보", "실행과 첫 특수탄 발동"],
    ["이해", "개발일지 · 전후 비교", "수정 전후의 공통 조건", "어느 부분이 나아졌는지 설명"],
    ["관심", "캐릭터 연재 · 참여 글", "반복해서 알아볼 특징", "저장 · 공유 · 다음 편 반응"],
  ], { colW: [1.4, 3.4, 3.35, 3.98], rowH: 0.62, fontSize: 13 });
  s.addText("비교할 때는 게시 기간과 대상이 비슷한 사례를 고른다.\n조회 수가 많아도 기대한 행동으로 이어졌는지 따로 확인한다.", { x: M, y: 5.45, w: W - 2 * M, h: 0.9, fontFace: FONT, fontSize: 14, bold: true, color: t.fg, margin: 0, valign: "top", lineSpacingMultiple: 1.25 });
}

// ───────────────────────── 13 텀블벅 비교
{
  const { s, t } = base({ kicker: "텀블벅 · 마감 프로젝트 비교", title: "후원 규모와 달성률을 함께 읽는 법" });
  const imgW = 3.4;
  const r = fitImage(s, A("kikicaps_tumblbug.png"), { x: W - M - imgW, y: TOP, w: imgW, h: 3.3 }, { align: "left", border: t.line });
  caption(s, t, "키키캐키캡 텀블벅 상단 — 데모 · 찜 안내", r.x, r.y + r.h + 0.1, imgW);
  const tw = W - 2 * M - imgW - 0.3;
  const rows = [
    ["프로젝트", "후원자 · 달성률", "기획할 때 확인할 점"],
    ["키키캐키캡", "487명 · 484%", "소개 첫머리에 Steam 데모 링크와 찜 요청"],
    ["Cosmo Cat", "211명 · 332%", "게임의 어떤 매력을 첫 화면에 내세웠나"],
    ["푸딩 고양이 인형 키링", "46명 · 202%", "실물 형태와 쓰임이 사진에 보이는가"],
    ["묘신계 아크릴 키링", "10명 · 33% 무산", "목표를 채우려면 몇 명이 필요한가"],
  ];
  const data = rows.map((rr, ri) => rr.map((cell, ci) => ({ text: cell, options: {
    fontFace: FONT, fontSize: ri === 0 ? 12 : 12.5, bold: ri === 0 || ci === 0, color: ri === 0 ? C.snow : t.fg,
    fill: { color: ri === 0 ? C.night : (ri % 2 ? t.panel : "FBF8F2") }, valign: "middle", margin: [0, 0.12, 0, 0.12] } })));
  s.addTable(data, { x: M, y: TOP, w: tw, colW: [2.05, 1.75, tw - 3.8], rowH: 0.62, border: { type: "solid", color: t.line, pt: 0.75 } });
  s.addText("목표액과 보상 구성이 다르면 달성률만으로 수요를 비교하기 어렵다.", { x: M, y: 5.35, w: tw, h: 0.4, fontFace: FONT, fontSize: 14, bold: true, color: t.acc, margin: 0 });
  s.addText("〈11:59〉에서 확인할 항목은 가격을 본 뒤에도 신청할 사람의 수다.", { x: M, y: 5.8, w: tw, h: 0.4, fontFace: FONT, fontSize: 13, color: t.soft, margin: 0 });
  s.addNotes("출처 tumblbug.com/kkckc · /cosmocat · /puddingcat · /meoshin (모두 마감, 확인 2026-12-18). 키키캐키캡 행 추가: 14,537,333원 · 2024.05.27~06.30.");
}

// ───────────────────────── 14 텀블벅 대표 이미지
{
  const m = caseSlideMulti({
    dark: true,
    kicker: "텀블벅 · 게임 프로젝트 대표 이미지",
    title: "작게 봐도 무엇이 기억에 남는가",
    imgs: [[A("tb_cosmocat.png"), "Cosmo Cat · 211명 · 332% 성공"], [A("tb_takemybomb.png"), "TAKE MY BOMB · 21명 · 57% 무산"]],
    h: 3.05,
    cap: "텀블벅  /  각 프로젝트의 실제 대표 이미지 (모두 비디오 게임 분류, 마감)",
    items: [
      ["사례에서 볼 점", "왼쪽은 어두운 바탕에 빛나는 제목, 오른쪽은 강한 색 대비와 캐릭터가 먼저 보인다. 결과는 갈렸지만 목표액 · 보상 · 팬층이 달라 이미지만으로 성패를 설명할 수는 없다."],
      ["〈11:59〉에서 정할 것", "고양이의 인상과 시계판의 규칙 중 처음 보는 사람에게 무엇을 먼저 기억시킬지 정한다."],
      ["기획안에 담을 내용", "축소한 표지 후보와 예상 반응. 제목을 읽기 전 무엇이 보였는지 물어보고 선정 이유를 적는다."],
    ],
    notes: "출처 tumblbug.com/cosmocat · /takemybomb (확인 2026-12-18). 성공/무산 결과를 라벨에 표기.",
  });
  m.cap(); m.items();
}

// ───────────────────────── 15 푸딩 고양이
caseSlide({
  kicker: "굿즈 수요 조사 · 푸딩 고양이 인형 키링",
  title: "좋아하는 캐릭터를 실제로 구매할 이유",
  img: A("tb_puddingcat.png"),
  imgBox: { x: M, y: TOP, w: 6.95, h: 4.45 },
  cap: "띵히 스튜디오  /  텀블벅 대표 이미지 · 46명 · 202% (2026.07)",
  items: [
    ["사례에서 볼 점", "디저트의 색과 고양이 생김새를 합친 상품. 사진만으로 크기 · 부착 방식 · 쓰임을 짐작할 수 있다."],
    ["〈11:59〉에서 정할 것", "어떤 사람이 어디에 쓸 물건인지부터 정한다. 소장 이유를 확인한 뒤 고양이 · 시계판 등 상품에 남길 요소를 고른다."],
    ["기획안에 담을 내용", "사용 장면이 보이는 사진 목록과 수요 조사 방법. 도안 선호와 배송비 포함 가격의 구매 의향을 따로 묻는다."],
  ],
  notes: "출처 https://tumblbug.com/puddingcat (확인 2026-12-18).",
});

// ───────────────────────── 16 옮기는 순서
{
  const { s, t } = base({ dark: true, kicker: "콘텐츠 기획서 · 한 장에 담을 항목", title: "사례를 보고 내 기획안으로 옮기는 순서" });
  const rows = [
    ["01", "대상과 목적", "누가 어느 상황에서 이 콘텐츠를 보고 어떤 행동을 하길 바라는가?"],
    ["02", "사례와 근거", "실제 사례 한 장을 붙이고 눈에 보이는 사실과 내 해석을 구분한다."],
    ["03", "우리 게임의 장면", "같은 역할을 할 수 있는 장면 두 개를 고르고, 한쪽을 추천하는 이유를 쓴다."],
    ["04", "검증 방법", "반응을 확인할 기간과 지표를 고른다. 기대와 다를 때 바꿀 요소도 적는다."],
  ];
  rows.forEach(([n, h, b], i) => {
    const y = TOP + 0.1 + i * 1.0;
    s.addShape(pres.ShapeType.line, { x: M, y: y + 0.82, w: W - 2 * M, h: 0, line: { color: t.line, width: 0.75 } });
    s.addText(n, { x: M, y, w: 0.7, h: 0.5, fontFace: FONT, fontSize: 18, bold: true, color: t.acc, margin: 0 });
    s.addText(h, { x: M + 0.8, y, w: 2.6, h: 0.5, fontFace: FONT, fontSize: 17, bold: true, color: t.acc, margin: 0 });
    s.addText(b, { x: M + 3.5, y: y + 0.02, w: W - 2 * M - 3.5, h: 0.6, fontFace: FONT, fontSize: 15, color: t.fg, margin: 0, valign: "top" });
  });
  s.addText([{ text: "검토 기준    ", options: { bold: true, color: t.acc } }, { text: "기획안을 읽은 사람이 무엇을 촬영하고 왜 비교하는지 설명할 수 있는가?", options: { bold: true, color: t.fg } }],
    { x: M, y: 6.15, w: W - 2 * M, h: 0.4, fontFace: FONT, fontSize: 14, margin: 0 });
}

// ───────────────────────── 17 국내 퍼블리셔
{
  const { s, t } = base({ kicker: "인디 퍼블리셔 시장 조사 · 국내 3곳 · 2026.12.18", title: "국내 첫 제안은 Enter the Game", sub: "빌드나 영상만으로 지원 가능. 로그라이크 · 로그라이트를 관심 장르로 명시했다." });
  table(s, t, [
    ["국내 후보", "관련 작품", "〈11:59〉 제안 방법"],
    ["Enter the Game", "Starward Protocol · 탄막 슈팅", "문의 양식에 35초 장전 비교 영상 첨부"],
    ["레드브릭하우스", "Badassgard · 2027년 예정", "1~2장 빌드로 해외 시연 협업 문의"],
    ["사이코플럭스", "Frantic Dimension · 트윈 스틱 슈팅", "이메일로 신규 접수와 번역 범위 확인"],
  ], { y: 2.05, colW: [2.6, 4.4, 5.13], rowH: 0.66, fontSize: 13 });
  s.addText([{ text: "공개 조건    ", options: { bold: true, color: t.acc } }, { text: "계약금 2,000달러(선지급, 출시 후 개발사 몫에서 차감) · 수익 8:2(개발사 8) · 스토어 페이지 · 스팀웍스 · 사업자 없이 지원", options: { color: t.fg, bold: true } }],
    { x: M, y: 5.05, w: W - 2 * M, h: 0.7, fontFace: FONT, fontSize: 13.5, margin: 0, valign: "top" });
  s.addNotes("출처 https://www.enterthegamestudio.com/ FAQ (확인 2026-12-18): 선지급금은 출시 후 개발자 수익에서 먼저 차감. 2025.11~2026.11 스팀 정식 출시 9종(자사 집계).");
}

// ───────────────────────── 18 해외 퍼블리셔
{
  const { s, t } = base({ kicker: "인디 퍼블리셔 시장 조사 · 해외 2곳 · 2026.12.18", title: "해외 첫 제안은 Pretty Soon", sub: "아이템 배치가 중요한 〈Backpack Hero〉와 시간을 조작하는 〈Moon Watch〉를 배급했다." });
  table(s, t, [
    ["비교 항목", "Pretty Soon", "IndieArk"],
    ["검토 이유", "1인 개발자와 소규모 팀 지원, 100% 선회수 없음", "〈Peglin〉 · 〈Backpack Hero〉 공동 배급"],
    ["협업 요청", "영문 데모 홍보와 튜토리얼 검수", "중국어권 홍보와 장전 용어 번역"],
    ["제안 메일", "publishing@prettysoon.games", "pitch@indieark.com"],
  ], { y: 2.05, colW: [2.2, 5.0, 4.93], rowH: 0.66, fontSize: 13 });
  s.addText([{ text: "제안 영상    ", options: { bold: true, color: t.acc } }, { text: "탄 배치를 바꾸면 적이 밀려나고, 되감기 시간은 6초에서 5초로 줄어든다.", options: { color: t.fg, bold: true } }],
    { x: M, y: 5.05, w: W - 2 * M, h: 0.5, fontFace: FONT, fontSize: 14, margin: 0 });
  s.addNotes("출처 https://prettysoon.games/about/ · https://indieark.com/ · Steam 상점 배급사 표기(Peglin: Red Nexus Games · IndieArk / Backpack Hero: Pretty Soon · IndieArk) (확인 2026-12-18).");
}

// ───────────────────────── 19 로비 미니게임
{
  const { s, t } = base({ kicker: "별도 기획 과제 · 로비 미니게임", title: "마을에서 한 판 더 하고 싶은 이유", sub: "기존 게임에서 거점에 놀이를 배치한 방식과 한 판의 재미를 비교한다." });
  const imgW = 3.3;
  const r = fitImage(s, A("splatoon_squidjump.png"), { x: W - M - imgW, y: 2.05, w: imgW, h: 2.4 }, { align: "left", border: t.line });
  caption(s, t, "스플래툰 · 광장의 Squid Jump 오락기", r.x, r.y + r.h + 0.1, imgW);
  const tw = W - 2 * M - imgW - 0.3;
  const rows = [
    ["참고 게임", "거점에서 하는 행동", "기획할 때 살펴볼 점"],
    ["스플래툰", "오락기 버튼을 누른 만큼 점프", "한 번의 입력이 결과로 보이는 순간"],
    ["별의 커비 디스커버리", "마을 카페에서 주문 처리", "진행할수록 마을 시설이 늘어나는 구조"],
    ["파이널 판타지 VII 리메이크", "주점에서 다트 던지기", "점수가 다음 도전의 이유가 되는 방식"],
  ];
  const data = rows.map((rr, ri) => rr.map((cell, ci) => ({ text: cell, options: {
    fontFace: FONT, fontSize: ri === 0 ? 12 : 12.5, bold: ri === 0 || ci === 0, color: ri === 0 ? C.snow : t.fg,
    fill: { color: ri === 0 ? C.night : (ri % 2 ? t.panel : "FBF8F2") }, valign: "middle", margin: [0, 0.12, 0, 0.12] } })));
  s.addTable(data, { x: M, y: 2.05, w: tw, colW: [2.55, 2.6, tw - 5.15], rowH: 0.66, border: { type: "solid", color: t.line, pt: 0.75 } });
  s.addText([{ text: "기획 과제    ", options: { bold: true, color: t.acc } }, { text: "조작 방식이 다른 후보 3종을 비교하고, 홍보하기 좋은 장면을 각각 고른다.", options: { bold: true, color: t.fg } }],
    { x: M, y: 5.35, w: W - 2 * M, h: 0.5, fontFace: FONT, fontSize: 14, margin: 0 });
  s.addNotes("출처 splatoon.nintendo.com/base/en/world/inkopolis/squid-jump/ · nintendo.com/sg/switch/arzg/town/ · FF7R 다트는 7번가 세븐스 헤븐 주점(3장) 미니게임. 상세: docs/마케팅/1159_로비_미니게임_기획_의뢰.md");
}

// ───────────────────────── 20 커비
caseSlide({
  kicker: "미니게임 홍보 · 별의 커비 디스커버리",
  title: "장소만 봐도 어떤 놀이인지 짐작할 수 있는가",
  img: A("kirby_waddledee_town.png"),
  cap: "Nintendo  /  공식 사이트 「와들디 마을」 — 시설마다 핀 표시",
  items: [
    ["사례에서 볼 점", "구한 와들디가 늘수록 마을 시설이 늘어난다. 공식 사이트는 마을 전경에 시설을 핀으로 찍어 장소와 놀이를 함께 소개한다."],
    ["〈11:59〉에서 정할 것", "마을의 어느 장소가 놀이와 어울리는지. 처음 보는 사람이 입력과 결과를 이어서 볼 수 있는 순간을 찾는다."],
    ["기획안에 담을 내용", "추천안 한 개의 진입 · 조작 · 판정 · 보상 · 복귀 규칙과 15초 콘티. 설명 없이 알아볼 수 있는지 본다."],
  ],
  notes: "출처 https://www.nintendo.com/sg/switch/arzg/town/index.html (확인 2026-12-18). 카페 단독 이미지 → 마을 전경 지도로 교체(진행에 따라 시설이 늘어나는 구조가 보이도록).",
});

// ───────────────────────── 21 준비 자료
{
  page += 1;
  const s = pres.addSlide();
  s.background = { color: C.night };
  const ix = 7.35;
  s.addImage({ path: A("own_sunset.jpg"), x: ix, y: 0, w: W - ix, h: 7.5, sizing: { type: "cover", w: W - ix, h: 7.5 } });
  s.addText("첫 기획 회의", { x: M, y: 0.42, w: 6, h: 0.3, fontFace: FONT, fontSize: 12, bold: true, color: C.gold, margin: 0 });
  s.addText("마케팅 담당자 준비 자료", { x: M, y: 0.74, w: 6.5, h: 0.62, fontFace: FONT, fontSize: 27, bold: true, color: C.snow, margin: 0 });
  [["01", "실제 사례 비교", "화면과 출처, 참고할 점과 한계"], ["02", "콘텐츠 후보와 추천 이유", "대상과 기대 행동, 필요한 게임 화면"], ["03", "추천안 한 장", "장면 비교, 채널, 확인할 반응과 수정 기준"], ["04", "별도 과제 · 로비 미니게임", "후보 3종 비교와 추천안 1종의 상세 기획"]].forEach(([n, h, b], i) => {
    const y = 1.95 + i * 1.02;
    s.addText(n, { x: M, y, w: 0.7, h: 0.4, fontFace: FONT, fontSize: 16, bold: true, color: C.gold, margin: 0 });
    s.addText(h, { x: M + 0.8, y, w: 5.6, h: 0.4, fontFace: FONT, fontSize: 17, bold: true, color: C.snow, margin: 0 });
    s.addText(b, { x: M + 0.8, y: y + 0.44, w: 5.6, h: 0.34, fontFace: FONT, fontSize: 13, color: C.snowSoft, margin: 0 });
  });
  s.addText([{ text: "회의에서 결정할 일    ", options: { bold: true, color: C.gold } }, { text: "먼저 검증할 소재와 필요한 자료", options: { bold: true, color: C.snow } }],
    { x: M, y: 6.25, w: 6.5, h: 0.4, fontFace: FONT, fontSize: 13, margin: 0 });
  s.addText("11:59 마케팅 기획 가이드", { x: M, y: 7.02, w: 5, h: 0.24, fontFace: FONT, fontSize: 9, color: C.snowSoft, margin: 0 });
  s.addText(String(page).padStart(2, "0"), { x: ix - 1.3, y: 7.02, w: 1, h: 0.24, fontFace: FONT, fontSize: 9, color: C.snowSoft, align: "right", margin: 0 });
}

// ───────────────────────── 22 출처
{
  const { s, t } = base({ kicker: "참고 자료 · 확인일 2026.12.18", title: "사례 출처" });
  const src = [
    ["03 · 18", "Backpack Hero · Steam", "store.steampowered.com/app/1970580"],
    ["04", "Hades · Steam", "store.steampowered.com/app/1145360"],
    ["05", "Backpack Hero · itch.io", "thejaspel.itch.io/backpack-hero"],
    ["06 · 18", "Moon Watch · Steam", "store.steampowered.com/app/2878030"],
    ["07", "Cult of the Lamb · Lambert-O'-Lantern Contest", "store.steampowered.com/news/app/1313140/view/5779865497735076268"],
    ["08", "Hades II Technical Test Update", "supergiantgames.com/blog/hades2-tech-test-sign-up"],
    ["09", "Game Maker's Toolkit · Developing 9 · 3 · 13", "youtube.com/watch?v=akeVPZLZejY"],
    ["10", "Cult of the Lamb 애니메이션 단편 3편", "youtube.com/@MassiveMonster"],
    ["11", "이게게개임 Instagram", "instagram.com/igegegaeim"],
    ["13 · 14 · 15", "텀블벅 키키캐키캡 · Cosmo Cat · TAKE MY BOMB · 푸딩 고양이 · 묘신계", "tumblbug.com/kkckc · /cosmocat · /takemybomb · /puddingcat · /meoshin"],
    ["17", "Enter the Game 공개 조건 · FAQ", "enterthegamestudio.com"],
    ["18", "Pretty Soon · IndieArk", "prettysoon.games/about · indieark.com"],
    ["19 · 20", "스플래툰 Squid Jump · 커비 와들디 마을", "splatoon.nintendo.com · nintendo.com/sg/switch/arzg/town"],
  ];
  const data = [["장", "자료", "주소"], ...src].map((rr, ri) => rr.map((cell, ci) => ({ text: cell, options: {
    fontFace: FONT, fontSize: ri === 0 ? 10.5 : 10.5, bold: ri === 0 || ci === 0, color: ri === 0 ? C.snow : (ci === 2 ? t.soft : t.fg),
    fill: { color: ri === 0 ? C.night : (ri % 2 ? t.panel : "FBF8F2") }, valign: "middle", margin: [0, 0.1, 0, 0.1] } })));
  s.addTable(data, { x: M, y: 1.6, w: W - 2 * M, colW: [1.2, 5.0, 5.93], rowH: 0.36, border: { type: "solid", color: t.line, pt: 0.5 } });
  s.addText("이미지는 각 원문 페이지 화면을 캡처한 것으로 기획 참고용이다. 외부 공개 자료에 쓰지 않는다.", { x: M, y: 6.72, w: W - 2 * M, h: 0.26, fontFace: FONT, fontSize: 10, color: t.soft, margin: 0 });
}

pres.writeFile({ fileName: OUT }).then((f) => console.log("saved", f, "slides", page));
