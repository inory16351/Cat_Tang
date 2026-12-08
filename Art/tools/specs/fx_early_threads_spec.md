# 종착역 총 스킬 '조기 도착' — 굵은 시간의 실로 지연 걸린 적 전부 도살 (2026-12-08)

작업 폴더 `D:\pro\Cat_Tang`. Unity 프로젝트 `Game/`. Unity 에디터는 이미 켜져 있고 unityMCP(`http://127.0.0.1:8080/mcp`)로 연결됨.
HANDOFF.md 맨 위 "작업 방식"(시안 → 블렌더 → MCP 프리팹 → 게임 녹화 GIF)과 G3/G4 요령(흰 도넛 고리 · 프리팹 점광원 금지, 열 0.45 이하, 스킬 총 테마색 진하게)을 따를 것.
git reset / clean / 전체 스테이징 / 커밋 금지. 다른 사람이 만든 변경은 건드리지 말 것.

## 사용자 요청
- 지금 실 연출(얇은 LineRenderer 5가닥이 고양이 → 적 1명, 0.35초)은 너무 가늘고 티가 안 남.
- 원하는 느낌: **굵은 줄이 영향 받는 적마다 하나씩 연결되고, 그 줄로 적들을 도살하는 느낌** (실을 당겨 적을 베어 버리는 느낌).
- **판정 변경(사용자 승인)**: 조준한 적 1명 → **고양이 14m(`sk.Value2`, 없으면 14) 안에서 지연 피해가 걸린 적 전부**. 각 적의 남은 지연 피해를 20%(`1 + sk.Value`) 키워 터뜨림. 적이 하나도 없으면 지금처럼 먼지만.

## 1. 시안 이미지 (Codex 이미지 생성)
- 프롬프트 파일: `docs/images/fx_concept/prompts/g4_early_threads_v1.txt` (그 안 지시대로, 참고 그림 `prompts/ref_ingame_fx.png`).
- 결과: `docs/images/fx_concept/g4_early_threads_v1.png`. 이미지 생성 도구로 만들 것(코드로 그리지 말 것).
- 이 시안의 실 굵기 · 꼬임 · 갈고리 · 베인 자국 모양 · 색을 아래 2~4의 기준으로 삼음.

## 2. 블렌더 메시
- 새 스크립트 `Art/tools/blender_fx_early_threads.py` (기존 `Art/tools/blender_fx_newitems_g4.py` 방식 · 내보내기 위치 · 이름 규칙 `fx_n_k_*` 따라감).
- 만들 것 (로우폴리, 시안 하단 띠 기준):
  - `fx_n_k_thread` : 굵은 세 가닥 꼬임 줄 한 토막. 길이 1(+Z 방향, 원점 = 한쪽 끝), 런타임에서 Z로만 늘림. UV U = 길이 방향 0~1 (흐름 · 디졸브용), 꼬임이 늘려도 어색하지 않게 토막 안 꼬임 수 적당히.
  - `fx_n_k_threadhook` : 적 몸을 한 바퀴 감는 매듭/갈고리 고리.
  - `fx_n_k_slashcut` : 적 몸을 가로지르는 베인 자국(날카로운 초승달형 판).
- FBX 내보내고 Unity로 가져오기(기존 `CatTang/FX 메시 가져오기` 메뉴 등 기존 경로 그대로). 미리보기 PNG `Art/tools/specs/blender_fx_early_threads_preview.png`.

## 3. 런타임 (게임 코드)
- `Game/Assets/Scripts/Game/PlayerNewItems.cs` `EarlyArrival(SkillDef)` : 대상 = 위 판정. 대상마다 실 하나.
- `Game/Assets/Scripts/Game/EarlyArrivalThreads.cs` 를 대상 N명용으로 다시 짬 (또는 새 컴포넌트로 교체). 풀링(`IPooled`) 규칙 유지.
  - 흐름 (전체 약 0.7~0.9초, 묵직한 한 방):
    1. **발사** 0~0.15초: 총구(고양이 + 위 0.85)에서 실이 적마다 부채꼴로 뻗음, 적마다 0.02~0.03초 엇갈림.
    2. **걸림** ~0.3초: 실 끝 갈고리가 적 몸을 감음, 실은 살짝 처짐. 적 위치가 움직이면 따라감.
    3. **당김** ~0.45초: 동시에 팽팽하게 직선, 가운데가 더 굵고 가장 밝음, 적이 고양이 쪽으로 살짝 끌림(연출만, 실제 넉백 X 또는 아주 약하게).
    4. **도살** 당김 끝 순간: 적마다 베인 자국(`fx_n_k_slashcut`) + 주황 · 금 불꽃 · 조각 불티 + 흰 번쩍(`Health.FlashLater(0)` 등 기존 것). **피해는 이 순간에 적마다 지급** (`h.TakeDelayed()` → `Settle(d, 1 + sk.Value)`), 연출이 없거나 거둬지면 즉시 / `OnDespawned`에서 남은 피해 지급 (사신 `ArmCuts` 방식 참고: `FxModelMotion`).
    5. **끊김**: 잘린 실 끝이 고양이 쪽으로 튕겨 돌아오며 불티로 풀려 사라짐.
  - 굵기: 게임 카메라에서 확실히 굵게 (지름 약 0.25~0.35m, 당길 때 최대). 지금 0.06~0.14m LineRenderer는 버림.
  - 대상이 많을 때(10명 이상)도 끊기지 않게.
- 지연 피해 전이(`DelayedOnDeath`) 등 다른 지연 규칙은 그대로.

## 4. 프리팹
- `Game/Assets/Editor/NewItemsFxBuilder.Feedback.cs` 의 `effect == "FX_EarlyArrival"` 분기 (+ 필요하면 `.G4.cs` `EarlyArrival()`): 옛 TimeThread0~4 · 얇은 실 제거, 새 메시 · 재질로 다시 짬. 선로 · 전조등 등 기존 몸통 연출은 새 실과 어울리게 줄이거나 정리해도 됨(실이 주인공).
- MCP로 빌드해 `Resources/FX/Prefabs/FX_EarlyArrival.prefab` 갱신. 콘솔 컴파일 오류 0 확인.

## 5. 문구
- `Game/Assets/Data/Tables/Skill.csv` 6015 설명: "14m 안 지연 피해가 걸린 적 전부를 시간의 실로 당겨 남은 지연 피해를 20% 키워 즉시 터뜨림" 정도로.
- `Game/Assets/Resources/Lang/StringTable.csv` `SKL_0027` 행 8개 언어 같이 고치고, `Art/tools/specs/loc_sources.json`에 같은 원문이 있으면 맞춤.

## 6. 녹화 · GIF
- 시연 `Game/Assets/Scripts/Dev/NewItemsDemo.G4.cs` `"early"` 장면: 지연 걸린 적이 5명 이상 흩어져 있게(거리 다양), 프레임 수를 연출 끝까지 보이게 늘림(약 70~90).
- 녹화: `CatTang.EditorTools.SkillParticleReviewRecorder.StartSelected(@"D:\pro\Cat_Tang\Art\compare\fx_early_threads_v1", new[]{"4:early"})` (execute_code). Unity 창이 뒤에 있으면 멈추니 녹화 동안 Unity 창을 앞으로(WScript.Shell AppActivate, Unity PID) 유지. 끝나면 콘솔에 `Role particle actual skill review: 1 clips finished`.
- GIF: `Art/compare/fx_early_threads_v1/early_threads.gif` (원래 속도) + `early_threads_slow.gif` (0.5배속). 가능하면 960×540 이상(게임 뷰 크기 확인). ffmpeg 있음.
- 비교 그림: `Art/compare/fx_early_threads_v1/compare.png` = 왼쪽 시안 / 오른쪽 녹화 핵심 프레임 4장(발사 · 걸림 · 당김 · 도살).
- 녹화 프레임을 직접 보고 시안과 다르면(실이 가늘다, 안 보인다, 적과 안 이어진다 등) 고쳐서 다시 녹화. 만족할 때까지.

## 7. 끝
- HANDOFF.md 맨 위에 짧게: 바뀐 판정 · 파일 · 녹화 경로 · 사용자 확인 전.
- 마지막 출력: 만든/바꾼 파일 목록, GIF 경로, 남은 문제.
