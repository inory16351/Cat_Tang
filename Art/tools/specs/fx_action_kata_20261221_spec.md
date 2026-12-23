# 전체 이펙트를 건카타 V2만큼 화려하게 — ActionFx (2026-12-21)

사용자 요청: "심심한 이펙트들을 건카타 액션처럼 화려하게 수정", "확정냈던 것도 검수 대상 — 건카타만큼 화려하지 않으면 다 수정".

첨부 그림: 첫 장 = 기준(건카타 V2). 나머지 = 지금 이펙트들(고쳐야 할 것). 지금 것의 문제: **작고 · 짧고 · 한 겹**이라 화면에서 안 읽힘. 메아리 · 실루엣 · 이연 · 둔화 · 레벨 업 · 유성 산개는 거의 안 보임.

## 기준이 화려한 까닭 (이것을 모든 효과에 옮길 것)
1. 가운데에서 바깥으로 **길게 뻗는 탄줄기(Lance)** 여러 갈래 — 화면을 가로지르는 선
2. 굵은 잉크 외곽선이 있는 **부피 있는 덩어리(Blast)** 가 순간에 펑 → 식음 → 부서짐
3. 흰 심지 섬광(Star) → 색 → 어두운 잔재로 이어지는 **시간 층** (0.00 번쩍 / 0.03~0.15 뻗음 · 펑 / 0.2~0.6 잔재)
4. 엇갈리는 각도 · 제각각 길이 (대칭 금지), 여러 발이 0.02~0.06초씩 어긋남
5. 카메라 툭(`CameraFollow.Shake` · `ImpactZoom` — 있는 것만, 큰 효과만)

## 구조
- 새 파일 `Game/Assets/Scripts/Game/ActionFx.cs` (길면 `ActionFx.Skills.cs` partial로 나눔). `public static partial class ActionFx`, `public static bool Enabled = true;` 하나로 켜고 끔. **false면 지금 게임과 완전히 같아야 함.**
- 기존 연출은 지우지 않고 그 위에 겹침. 예외는 '고칠 것' 절에 적은 것만.
- `FxEffect.Spawn` 끝에서 `ActionFx.OnPrefab(name, pos, rot, scale, tint, fx)` 한 번 호출 → 이름별 레시피(switch). 모르는 이름은 아무것도 안 함. 적 · 보스 · 예고(`FX_Ch3_*`, `FX_WarnGlint`, `FX_FootDust`, `FX_DustClump`, `FX_Smoke*` 등)는 건드리지 않음.
- 기본 동작은 아래 표의 자리에 한 줄 훅 (`if (ActionFx.Enabled) ActionFx.X(...)` 또는 함수 안에서 검사).
- 조각은 `KataPiece.Spawn` (KataPartyFx.cs)을 그대로 씀. 기존 Kind의 곡선은 **바꾸지 말 것**(건카타 V2 연출은 승인본). 새 움직임이 필요하면 새 조각 클래스 `ActionPiece`를 ActionFx 쪽에 만들고 풀링(`GameObjectPool`) · `VividLayer` · MaterialPropertyBlock · `KataPiece.Lift` 방식을 따름. 예: 회전하며 날아가는 파편(Chip), 옆으로 그어지는 베기(Slash), 떨어지는 조각(Drop), 톡톡 끊기는 시곗바늘(Tick).
- 메시는 `Resources/FX/Meshes`에 있는 것 재사용 (`fx_kata_*`, `fx_shard_*`, `fx_glass_*`, `fx_spike_*`, `fx_slash`, `fx_crescent`, `fx_echo_blade`, `fx_ice_chunk_*`, `fx_ice_petal`, `fx_n_t_crystal`, `fx_n_t_scythe`, `fx_n_k_filmframe`, `fx_n_k_armshard`, `fx_n_k_slashcut`, `fx_n_k_thread`, `fx_n_g3_petals`, `fx_n_g3_photo_rim_*`, `fx_c2_clockhand`, `fx_c2_steamcone`, `fx_c2_ghost`, `fx_gear`, `fx_blast_gearshard`, `fx_n_met_comet`, `fx_n_g3_gem_chip`, `fx_flame_*`, `fx_wisp` …). `DashFx.M(name)`으로 읽음. 새 블렌더 메시는 만들지 않음.
- 재질: `KataPartyFx.blastMat` / `fireMat`을 `new Material(...)`로 복사해 테마 색으로 바꾼 것을 테마마다 한 벌씩 캐시. Enter Play Mode의 도메인 리로드가 꺼져 있어 static 재질이 파괴된 채 남음 → **쓸 때마다 `!mat` 검사 후 재생성** (안 하면 분홍색으로 나옴).
- 색 값은 건카타처럼 심지 2 안팎 · 가장자리 1.0~1.5로 밝게. 잉크(외곽)는 테마의 아주 어두운 색.

## 지켜야 할 규칙 (사용자가 정한 것 — 어기면 반려)
- 피해 · 범위 · 시간 · 판정 · 쿨타임 · 이동은 한 줄도 바꾸지 않음. 순수 연출만.
- 건카타 V2(`KataPartyFx`, `PlayerKataParty`, `KataSil`)의 모양 · 속도 · 이펙트는 그대로.
- **둥근 고리 금지**, 흰 도넛 금지, 대칭 별 모양 일제 사격 금지, 가는 띠(지렁이) 불꽃 금지, 점광원(Light) 추가 금지.
- **같은 불꽃에 색만 바꿔 돌려쓰지 말 것.** 테마마다 실루엣(메시 · 배치 · 움직임)이 달라야 함. 주황 폭염 덩어리(blast)는 폭발 · 건카타 · 기관차 · 초신성에만.
- 고양이 몸을 가리지 않음: 고양이 중심 반경 0.7m 안에는 Star(0.1초 이하) 말고는 덩어리를 놓지 않음.
- 적의 공격 예고를 가리지 않음: 덩어리 · 연기는 0.65초 안에 사라짐. 바닥 그을음은 투명도 낮게.
- 특성 색 유지 (`GunkataFx.TraitColor`): 회상 하늘 · 추억 분홍 · 망각 청백 · 되감기 보라 · 종말 진홍 · 지연 호박 · 예지 금 · 영원 청록 · 미련 잿빛 주황. 대시 · 실루엣 = 하늘색. 환각 레이저 = 초록 층.
- 공명 섬광은 작게 유지 (다른 특수 효과를 가리지 않게), 그 자리에 연기 · 폭염 넣지 않음.
- `GameSettings.FlashScale < 1`(번쩍임 줄이기)이면 섬광 밝기 · 흔들림 · 갈래 수를 줄임.
- `HitPause` · `Time.timeScale` 새로 건드리지 않음.
- 특성 연출은 실제로 발동했을 때만 (지금 호출 자리 그대로).
- 불릿 파티 중(`PlayerController.UltimateActive`)에는 기본 사격 · 명중 훅을 건너뜀 (승인본 화면을 그대로).

## 성능
- 살아 있는 조각 상한 160개(ActionFx가 낸 것만 셈). 넘으면 작은 것부터 생략. 기본 사격 한 발 ≤ 5조각, 명중 ≤ 6, 발동 효과 ≤ 14, 스킬 ≤ 30.
- 같은 프리팹 이름이 한 프레임에 여러 번 나오면(광역) 세 번째부터는 반으로 줄임.
- 매 프레임 할당 없음(LINQ · 문자열 합치기 금지, 메시 이름은 static 배열).

## 효과별 연출 (크기 = 화면에서 보이는 지름 · 길이)
기본 동작
| 자리 | 연출 |
|---|---|
| 기본 사격 (`Shoot` 끝, 총구 · 방향 · 맞은 거리) | 별 섬광 1.1 + 탄줄기(맞은 곳까지, 굵기 0.24) + 놋쇠 탄두. 왼손 · 오른손이 번갈아 살짝 엇갈린 각도(±4°). 특수탄이면 탄줄기에 그 특성 색. 총구 뒤로 작은 연기 1 |
| 명중 (`ApplyHit` 치명타 아님) | 탄이 **뚫고 나간 쪽**으로 부채꼴 불똥 탄줄기 3~4갈래(0.9~2.0m, 제각각) + 작은 별. 놋쇠 파편 2 |
| 치명타 | 해골은 그대로 + 진홍 탄줄기 2갈래가 적을 X로 관통(3.5m) + 붉은 유리 파편 5가 관통 방향으로 |
| 처치 (`Enemy` Die) | 맞은 방향으로 잉크색 큰 파편 6 + 보라 먼지 덩어리 1 + 탄줄기 3갈래(2.5m). 작은 적도 확실히 '터져 나감' |
| 처형 (`ExecutionFx`) | 진홍 대각 베기 두 줄이 0.05초 차로 4m 그어짐 → 0.1초 뒤 자른 자리를 따라 파편이 양쪽으로 갈라짐 |
| 대시 | 출발점: 뒤로 차는 하늘색 바람 자락 + 모래 덩이 2. 지나온 길: 하늘색 탄줄기 2~3갈래가 길을 따라 한 번에 꽂힘(홱). 도착: 작은 별 + 앞으로 끊기는 짧은 선 3 |
| 극한 회피 | 고양이를 비켜 지나간 푸른 베기 줄 4갈래가 엇갈려 그어짐(3m, 고양이 가운데는 비움) + 청백 파편 8이 천천히 흩어짐 (슬로우 중이라 `Time.timeScale` 영향 안 받게 unscaled) |
| 확률 회피 | 청록 옆걸음 자국: 좌우로 짧은 베기 2 + 파편 3 |
| 장전 시작 / 끝 | 시작: 빈 탄피 6이 놋쇠로 튀어 오름(양손에서 3씩). 끝: 두 총구에 별 반짝 + 위로 짧은 금빛 줄 2 (철컥) |
| 시계 난사 (`ClockBurst`) | 12발이 차례로 나갈 때마다 탄줄기 길이 · 굵기를 제각각으로, 3발마다 하나는 굵게. 고리 · 대칭 별 금지 |
| 기절 (`Effects.AreaStun`) | 종소리: 금빛 쐐기 파편이 바닥을 긁으며 제각각 길이로 뻗음 7~9갈래 + 맞은 적 머리에 놋쇠 별 |
| 둔화 (`Effects.AreaSlow`) | 톡톡 끊기며 느려지는 시곗바늘 5개가 바닥에 꽂힘(보라) + 바늘 자리마다 짧은 금 |
| 레벨 업 | 금빛 · 하늘색 탄줄기 5갈래가 발밑에서 위로 제각각 솟음 + 카드 조각 6 |

발동 효과 (프리팹 이름)
| 이름 | 테마 실루엣 |
|---|---|
| `FX_PierceEcho` | 관통 메아리: 적 줄을 따라 분홍 긴 창 하나가 뒤늦게 다시 꽂힘(6m) + 적마다 꽃잎 파편 2 |
| `FX_Trait_*` 명중 | 회상 = 하늘 유리 조각 · 추억 = 분홍 사진 조각/꽃잎 · 망각 = 청백 얼음 가시 부서짐 · 되감기 = 보라 바늘이 거꾸로 꺾임 · 종말 = 진홍 낫자국 · 지연 = 호박 톱니 조각 · 예지 = 금빛 눈 모양 쐐기 · 영원 = 청록 결정 · 미련 = 잿빛 주황 불씨 덩이. 각각 2~2.5m, 탄 방향을 따라 치우치게 |
| `FX_Explosion` | 폭염 덩어리 4~5개를 가운데가 아니라 바깥 방향마다 하나씩 + 그 사이를 꿰뚫는 흰 탄줄기 6갈래(반경 × 1.6) + 철 파편. 기존 연기 덩어리가 0.6초 넘게 화면을 덮는 문제도 같이 ('고칠 것') |
| `FX_HallucMuzzle` `FX_HallucLaser` `FX_HallucGiantBeam` `FX_HallucImpact` `FX_HallucDash` `FX_HallucPhantom` | 초록 층: 총구 옆으로 초록 불꽃 혀가 뒤로 젖혀짐, 광선 옆을 나란히 따라가는 가는 창 2~3, 맞은 곳은 초록 덩이가 진행 방향으로 뿜어짐 |
| `FX_ReflectShard` | 거울 조각마다 반사된 흰 창 1 + 유리 파편 |
| `FX_MeteorHit` `FX_MeteorDust` `FX_MeteorStorm` | 유성: 떨어진 각도 반대로 금백 창 3 + 별돌 조각 5, 남색 먼지 |
| `FX_Supernova` | 가장 큼: 금백 창 12(길이 제각각 4~9m, 3번에 나눠) + 남보라 폭염 5 + 배경 살짝 어둡게(`KataPartyFx.Dim`은 불릿 파티 아닐 때만, 끝나면 0) + ImpactZoom |
| `FX_PulsarBuff` | 고양이 좌우로 청백 창 2가 번갈아 |
| `FX_WatcherEye` `FX_EyeBolt` `FX_EyeHit` `FX_EyeSpark` `FX_EyeRift` `FX_EyeVanish` | 감시자의 눈: 자홍 · 검정 균열 창이 꺾이며 뻗음, 맞은 곳 검은 가시 파편 |
| `FX_PlanetHit_*` | 행성 색 창 3 + 행성 조각 5 |
| `FX_EquinoxSun` `FX_EquinoxMoon` `FX_EquinoxHit` `FX_EquinoxBlast` | 해 = 금빛 넓은 쐐기, 달 = 은청 초승달 베기. 폭발은 두 색이 반씩 엇갈려 |
| `FX_MarkStar` `FX_MarkSplash` `FX_MarkSpread` `FX_MarkShard` | 분홍 사진 조각 · 꽃잎이 다음 적 쪽으로 창처럼 날아감 |
| `FX_DelayWatch` `FX_DelayTransfer` | 호박 톱니 · 바늘 조각이 터져 나감, 옮길 때 굵은 호박 창 |
| `FX_MirrorTarget` | 연두 유리창이 꽂힘: 위에서 세로 유리 창 5가 제각각 각도로 바닥에 박힘 → 0.35초 뒤 부서짐 |
| `FX_NebulaShot` `FX_NebulaBlast` | 보라 · 청록 성운 덩이 4 + 별 창 6, 덩이가 비대칭으로 말려 나감 |
| `FX_FreezeFrame` | 셔터: 화면을 가르는 흰 청색 직선 2(대각) → 필름 조각 8 정지했다가 떨어짐 |
| `FX_EarlyArrival` | 호박 실이 팽팽해지는 순간 창으로 바뀌어 고양이 쪽으로 + 톱니 불똥 |
| `FX_MemoryEngrave` | 분홍 도장 찍힘: 위에서 굵은 짧은 창 1 → 바닥 꽃잎 갈라짐 6 |
| `FX_DoubleExposure` | 하늘색 고양이 잔상 옆으로 엇갈린 창 2쌍 |
| `FX_Requiem` | 청록 혼불 덩이가 파동마다 다른 방향으로 5씩 뻗고 꼬리를 남김, 종 파편 |
| `FX_ReaperWave` | 진홍 · 검정 낫 자국: 큰 초승달 베기 3이 0.05초 차, 베인 결을 따라 검은 파편 |
| `FX_ClockCollapse` | 보라 시곗바늘 창 7(시계 반대로 차례로) + 문자판 조각 |
| `FX_StopRupture` | 청백 균열 창이 꺾여 뻗음 + 얼음 조각 |
| `FX_GiantWraith` `FX_LingerWraith` | 잿빛 주황 불씨 덩이가 할퀸 자국 3줄로 |
| `FX_ProphecyReady` | 금빛 쐐기 3이 총구로 모임(바깥 → 안) |
| `FX_DodgeLock` `FX_LockTransfer` | 청록 결정이 다음 적 쪽으로 창처럼 |
| `FX_TraitComplete` | 특성 색 창 7이 위로 솟고 조각 8 |
| `FX_TrainShot` `FX_TrainEnd` `FX_RailSpark` | 기관차: 선로 양옆으로 주황 불똥 창, 끝에서 폭염 3 + 증기 덩이 2 |
| `FX_SteamDash` `FX_SteamBlast` | 크림색 증기 덩이가 뒤로 겹겹이 차임 · 끝에서 앞쪽 부채꼴로 창 5 + 증기 4 |
| `FX_LanternField` | 유리 파편 + 금빛 불 쐐기 5가 바닥을 핥고 지나감 |
| `FX_DodgePerfect` | 극한 회피 훅과 겹치지 않게 비움 |

얼음(`IceLock` · `IceBloom`)과 코스튬(`CostumeFx`, `ShadowStrike`, 장의사 · 모래)은 프리팹 경로가 아니면 그 코드의 터지는 순간에 훅을 하나씩: 얼음 = 청백 얼음 창 5 + 덩이 파편, 그림자 = 남색 베기 3, 장의사 = 진홍 못 창, 모래 = 금모래 쐐기.

## 고칠 것 (기존 연출)
1. 폭발의 회색 연기 덩어리: `ActionFx.Enabled`일 때 크기 0.7배 · 수명 0.6배로 (켜진 동안만).
2. 플레이를 다시 들어가면 폭발 파편(톱니 조각)이 **분홍(재질 없음)** 으로 나옴 — static 재질이 파괴된 채 남은 것. `!mat` 검사로 다시 만들게.

## 끝났을 때
- `git diff`에 네 파일 말고 다른 포맷 변경 · 재정렬이 없어야 함. 줄바꿈(CRLF/LF) 유지. 주석은 한국어로 짧게.
- 컴파일은 Claude가 Unity 배치로 확인함(여기서 Unity를 실행하지 말 것). API는 실제 파일에서 시그니처를 확인하고 쓸 것.
- 마지막에 훅을 단 파일:줄 목록과, 표에서 못 한 것이 있으면 그 이유를 적을 것.
