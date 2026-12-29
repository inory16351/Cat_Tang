// 보스 등장 연출 (2026-11-21 사용자): 메인 · 중간 보스 10명 전부.
// - 보스마다 다른 카메라 워킹 + 그 컷에 맞춘 보스 동작 · 이펙트(비트) → 마지막엔 시간을 멈추고 일러스트 + 영어 타이포 카드
// - 카드는 보스 테마별로 10종 (현상수배 · 녹아내림 · 발차판 · 기차 띠 · 극장 커튼 · 거울 금 · 느와르 사선 · 흑백 반쪽 · 글리치 · 시계판) — BossIntroCards.cs
// - 길이: 메인 6초 · 중간 4초 / 첫 만남은 스킵 불가, 이후엔 스페이스로 스킵 (슬롯별 기록)
// - 이름: 연출엔 영어 타이포, 체력바엔 한글 (BossBrain.DisplayName)
// 일러스트: Resources/UI/BossIntro/<id>.png (투명 배경, ChatGPT). 없으면 타이포만.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatTang
{
    public enum IntroCut { Hard, Flash, Whip, Wipe }
    public enum IntroCard { Wanted, Melt, Board, Rail, Curtain, Shatter, NoirSlash, TwinSplit, Glitch, Dial }

    public class BossIntroDef
    {
        public string id, titleEn, nameEn, titleKo, nameKo;
        public bool main;
        public Color accent, accent2;
        public IntroCard card;
        public bool glitch, noir;
        public bool faceLeft;              // 마지막 컷에서 보스를 화면 왼쪽 1/3에 둠 (정지 카드 일러스트가 얼굴을 안 가리게, 2026-11-22 사용자)
        public bool bust;                  // 거대한 보스: 일러스트를 상반신만 크게 (2026-11-21 사용자)
        public string KoLine => string.IsNullOrEmpty(titleKo) ? nameKo : titleKo + " · " + nameKo;
        public int Chapter => id[2] - '0';
    }

    public partial class BossIntro : MonoBehaviour
    {
        // ---------- 보스 표 (이름 · 칭호 2026-11-21 사용자 확정) ----------
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        public static BossIntroDef Def(int chapter, bool mid) => (chapter, mid) switch
        {
            // 1장 중간
            (1, true) => new BossIntroDef
            {
                id = "ch1_mid", titleEn = "OUTLAW OF THE WASTELAND", nameEn = "WINDER JACK", titleKo = "황야의 무법자", nameKo = "와인더 잭",
                accent = C("E39A3B"), accent2 = C("5A2A14"), card = IntroCard.Wanted,
            },
            // 1장 보스
            (1, false) => new BossIntroDef
            {
                id = "ch1_boss", bust = true, titleEn = "THE BURNING CLOCKTOWER", nameEn = "DALIOS", titleKo = "불타는 시계탑", nameKo = "달리오스", main = true,
                accent = C("F0702A"), accent2 = C("4A1608"), card = IntroCard.Melt,
            },
            // 2장 중간
            (2, true) => new BossIntroDef
            {
                id = "ch2_mid", titleEn = "LORD OF THE PLATFORM", nameEn = "CONDUCTOR VAN", titleKo = "승강장의 지배자", nameKo = "컨덕터 반",
                accent = C("D83A2E"), accent2 = C("3A0E0A"), card = IntroCard.Board,
            },
            // 2장 보스
            (2, false) => new BossIntroDef
            {
                id = "ch2_boss", bust = true, titleEn = "THE DERAILED TERMINUS", nameEn = "LOCOMOS", titleKo = "탈선한 종착역", nameKo = "로코모스", main = true,
                accent = C("C8733A"), accent2 = C("2E1A10"), card = IntroCard.Rail,
            },
            // 3장 중간
            (3, true) => new BossIntroDef
            {
                id = "ch3_mid", titleEn = "DIRECTOR OF REFLECTIONS", nameEn = "ILLUSIO", titleKo = "반사의 연출가", nameKo = "일루시오",
                accent = C("7FD6F5"), accent2 = C("12324A"), card = IntroCard.Curtain,
            },
            // 3장 보스
            (3, false) => new BossIntroDef
            {
                id = "ch3_boss", titleEn = "MEMORY OF THE LAKE", nameEn = "MOBY GLASS", titleKo = "호수의 기억", nameKo = "모비 글래스", main = true, faceLeft = true,
                accent = C("9AD4F2"), accent2 = C("16304A"), card = IntroCard.Shatter,
            },
            // 4장 중간
            (4, true) => new BossIntroDef
            {
                id = "ch4_mid", titleEn = "GUILLOTINE OF THE TOWER", nameEn = "GUILLOTINE", titleKo = "시계탑의 단두대", nameKo = "기로틴", noir = true,
                accent = C("E0262A"), accent2 = C("0A0A0C"), card = IntroCard.NoirSlash,
            },
            // 4장 보스
            (4, false) => new BossIntroDef
            {
                id = "ch4_boss", bust = true, titleEn = "GUARDIANS OF TIME", nameEn = "CHRONO & TEMPO", titleKo = "시간의 수문장", nameKo = "크로노 & 템포", main = true, noir = true,
                accent = C("D9D9DE"), accent2 = C("B3141A"), card = IntroCard.TwinSplit,
            },
            // 5장 중간
            (5, true) => new BossIntroDef
            {
                id = "ch5_mid", titleEn = "", nameEn = "UNKNOWN", titleKo = "", nameKo = "미지의 존재", glitch = true, faceLeft = true,
                accent = C("E8E4F4"), accent2 = C("2A1E48"), card = IntroCard.Glitch,
            },
            // 5장 보스
            (5, false) => new BossIntroDef
            {
                id = "ch5_boss", bust = true, titleEn = "RULER OF ETERNITY", nameEn = "LORD OF TIME", titleKo = "영원의 지배자", nameKo = "시간의 주인", main = true,
                accent = C("A45CF0"), accent2 = C("E9B84A"), card = IntroCard.Dial,
            },
            _ => null,
        };

        // ---------- 실행 ----------
        /// <summary>연출 중 (Enemy.Update · TwinDirector가 멈춤, 플레이어 입력 잠김)</summary>
        public static bool Playing { get; private set; }
        static BossIntro inst;
        /// <summary>녹화용 고정 한 프레임(초). 0이면 실제 시간. 켜면 카드 UI도 카메라에 붙여 그려 배치 녹화에 찍힘 (IntroDemo.RealSeq)</summary>
        public static float DevStep;
        public static float DevSkipAt;                       // 점검용: 이 초에 건너뛰기를 누른 셈 침
        static float Dt => DevStep > 0 ? DevStep : Time.unscaledDeltaTime;

        /// <summary>보스를 막 만든 뒤 RunManager 코루틴에서 yield return</summary>
        public static IEnumerator Play(Enemy boss, int chapter, bool mid)
        {
            var def = Def(chapter, mid);
            if (def == null || !boss || Playing) yield break;
            if (!inst) inst = new GameObject("BossIntro").AddComponent<BossIntro>();
            yield return inst.Run(boss, def);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Playing = false; inst = null; DevStep = 0; }

        Camera cam;
        float savedFov;
        bool skippable, skipped;
        readonly List<Canvas> hidden = new();
        readonly List<Enemy> targets = new();
        readonly List<float> groundY = new();
        readonly List<Vector3> groundPos = new();
        bool entryDone = true;
        BossIntroDef def;

        // 장면 기준
        Vector3 B, F, S;      // 보스 중심(발) · 보스 → 고양이 · 옆
        float H, R;           // 키 · 반지름
        float Reach;          // 보스 중심에서 고양이 쪽 앞 끝까지 (긴 보스의 머리)
        float shakeAmt;

        IEnumerator Run(Enemy boss, BossIntroDef d)
        {
            def = d;
            Playing = true;
            skipped = false;
            shakeAmt = 0;
            skippable = Meta.IntroSeen(d.id);
            var p = PlayerController.Instance;
            if (p) p.InputLocked = true;

            targets.Clear(); groundY.Clear();
            foreach (var e in Enemy.All) if (e && e.kind == Enemy.Kind.Boss && e.health && e.health.Alive) targets.Add(e);
            if (!targets.Contains(boss)) targets.Add(boss);
            foreach (var e in targets) groundY.Add(e.transform.position.y);
            foreach (var e in targets)
            {
                if (!e) continue;
                foreach (var an in e.GetComponentsInChildren<Animator>())
                {
                    an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    if (an.applyRootMotion) { an.applyRootMotion = false; rootMotion.Add(an); }   // 연출 중 휘두르기 · 돌기 동작이 모델을 돌려 등을 보이지 않게
                }
            }
            yield return null; yield return null;            // 갓 나온 보스는 아직 대기 자세 · 떠 있는 높이가 안 잡혀 키를 잘못 잼 → 두 프레임 뒤에
            targets.RemoveAll(e => !e);
            Frame(p);
            GatherOccluders();
            HushDust(true);
            groundPos.Clear(); foreach (var e in targets) groundPos.Add(e.transform.position);
            cam = Camera.main;
            savedFov = cam ? cam.fieldOfView : 40f;
            CameraFollow.Hold = true;
            HideHud(true);
            BuildUi();
            StartCoroutine(UploadCards());
            Music.Duck(0.3f, 0.4f);                          // 연출 동안 보스 곡을 낮춤 → 정지 순간 침묵 → 끝나며 곡을 처음부터 크게
            if (Sfx.Has("intro_riser")) Snd("intro_riser", 0.8f);

            if (cam)
            {
                yield return RunCine(Cine(d.Chapter, !d.main));
                if (!skipped) yield return Freeze();
            }

            StopCine();
            Time.timeScale = 1f;
            RestoreGround();
            RestoreOccluders();
            HushDust(false);
            Music.Restart();
            Music.Duck(1f, skipped ? 0.4f : 0.9f);
            yield return ReturnCamera(skipped ? 0f : 0.4f);
            Cleanup();
            Meta.MarkIntroSeen(d.id);
            if (DevLog)
                for (int i = 0; i < targets.Count; i++)
                    if (targets[i]) Debug.Log($"[BossIntro] 끝 건너뜀={skipped} {targets[i].name} 자리 어긋남 {(targets[i].transform.position - groundPos[i]).magnitude:0.00} 돌림 {Quaternion.Angle(targets[i].transform.rotation, face[i]):0} 배우 {targets[i].GetComponentsInChildren<IntroPoser>().Length} 하늘 {(sky ? 1 : 0)} 시간 {Time.timeScale:0.0} 시야 {cam.fieldOfView:0}/{savedFov:0}");
            yield return null;                               // 스킵한 스페이스가 같은 프레임에 대시로 먹히지 않게
            if (p) p.InputLocked = false;
            foreach (var e in targets) if (e && e.brain) e.brain.HoldPatterns(1.0f);
        }

        void Frame(PlayerController p)
        {
            B = Vector3.zero; H = 1.2f; R = 0.8f;
            foreach (var e in targets) B += e.transform.position;
            B /= Mathf.Max(1, targets.Count);
            var pp = p ? p.transform.position : B + Vector3.back * 10f;
            F = Effects.Flat(pp - B);
            F = F.sqrMagnitude > 0.01f ? F.normalized : Vector3.back;
            S = Vector3.Cross(Vector3.up, F);
            foreach (var e in targets)
            {
                var to = Effects.Flat(pp - e.transform.position);
                if (to.sqrMagnitude > 0.01f) e.transform.rotation = Quaternion.LookRotation(to);
                // 크기 = 팩토리가 정한 몸 캡슐 (스킨 메시 bounds는 헐렁하고 굽기는 배율이 들쭉날쭉)
                var col = e.GetComponent<CapsuleCollider>();
                float h = col ? col.height : 3f, rad = col ? col.radius : 1f;
                var an = e.GetComponentInChildren<Animator>();                      // 휴머노이드면 머리 뼈 높이가 더 정확 (캡슐은 실제 모델보다 큰 경우가 많음)
                var headBone = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;   // 떠 있는 사신은 리그 머리 뼈가 낮게 잡혀 캡슐을 믿음
                if (headBone) h = Mathf.Clamp((headBone.position.y - e.transform.position.y) * 1.12f + 0.15f, h * 0.65f, h * 1.3f);   // 리그가 이상한 모델(떠 있는 사신)은 캡슐의 65% 밑으로는 안 내려감
                H = Mathf.Max(H, h);
                R = Mathf.Max(R, rad + 0.55f * Effects.Flat(e.transform.position - B).magnitude);   // 쌍둥이: 벌어진 거리를 다 넣으면 너무 멀어짐
            }
            // 떠 있는 보스(시간의 주인): 발밑이 비어 있어 바닥 기준으로 겨누면 다리만 잡힘 → 실제 몸 메시의 아래 · 위로 (2026-12-28 사용자 "등장 연출도 제대로 나오는지")
            lift = 0f;
            // 키 = 실제 몸 메시의 꼭대기까지. 머리 뼈로 어림하면 모자 · 큰 머리가 빠져 얼굴이 화면 위로 잘렸음
            float tall = 0;
            foreach (var e in targets)
                if (Body(e, out float lo, out float hi))
                {
                    if (targets.Count == 1 && lo > 0.35f && e.GetComponent<HoverFloat>()) lift = lo;   // 정말 떠 있는 보스만
                    hi -= Mathf.Max(0f, lo);
                    tall = Mathf.Max(tall, hi);
                }
            if (tall > 0) H = Mathf.Clamp(tall, H * 0.8f, H * 2.2f);
            if (DevLog) Debug.Log($"[BossIntro] 키 {H:0.0} 반지름 {R:0.0} 뜸 {lift:0.0} 머리 {(targets.Count > 0 ? Bone(0, HumanBodyBones.Head, B).y - B.y : 0):0.0}");
            H = Mathf.Clamp(H, 1.6f, 14f);
            R = Mathf.Clamp(R, 0.8f, 10f);
            // 앞 끝까지 거리 (고양이 쪽 F 방향으로 모델이 얼마나 뻗었나): 긴 보스(고래)의 머리를 겨눌 때
            Reach = R;
            foreach (var e in targets)
            {
                if (!e) continue;
                foreach (var r in e.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                    var bb = r.bounds;
                    float ext = Mathf.Abs(bb.extents.x * F.x) + Mathf.Abs(bb.extents.z * F.z);
                    Reach = Mathf.Max(Reach, Vector3.Dot(Effects.Flat(bb.center - B), F) + ext);
                }
            }
        }

        public static bool DevLog = Application.isBatchMode;
        float lift;                                          // 바닥에서 떠 있는 높이 (카메라가 겨눌 때만 더함)
        /// <summary>몸 메시(무기 제외)의 바닥 기준 아래 · 위 높이</summary>
        static bool Body(Enemy e, out float lo, out float hi)
        {
            lo = float.MaxValue; hi = 0f;
            if (!e) return false;
            // 머리가 있으면 머리 둘레 기둥 안의 꼭짓점만: 손에 붙여 구운 칼 · 바늘 끝을 키로 재면 얼굴이 화면 아래로 처짐
            var an = e.GetComponentInChildren<Animator>();
            var head = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            Vector3 hp = head ? head.position : Vector3.zero; float near = head ? 0.22f * Mathf.Max(1f, hp.y - e.transform.position.y) : float.MaxValue;
            var m = new Mesh();
            foreach (var r in e.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!r.enabled || !r.sharedMesh || r.sharedMesh.vertexCount < 3000 || r.name.StartsWith("Weapon")) continue;
                r.BakeMesh(m, true);
                var to = r.transform.localToWorldMatrix;           // useScale로 구우면 배율까지 든 제 좌표 → 통째로 되돌려야 맞음
                foreach (var v in m.vertices)
                {
                    var w = to.MultiplyPoint3x4(v); float y = w.y - e.transform.position.y;
                    if (y < lo) lo = y;
                    if (y > hi && (!head || Effects.Flat(w - hp).magnitude < near)) hi = y;
                }
            }
            Destroy(m);
            return hi > lo;
        }

        void RestoreGround()
        {
            if (!entryDone) { for (int i = 0; i < targets.Count && i < groundPos.Count; i++) if (targets[i]) targets[i].transform.position = groundPos[i]; entryDone = true; return; }
            for (int i = 0; i < targets.Count && i < groundY.Count; i++)
                if (targets[i]) { var q = targets[i].transform.position; q.y = groundY[i]; targets[i].transform.position = q; }
        }

        // ---------- 비트에서 쓰는 도구 (BossIntroDef.beats 람다) ----------
        public Vector3 Feet => B;
        public Vector3 Chest => B + Vector3.up * (lift + H * 0.55f);
        public Vector3 Head => B + Vector3.up * (lift + H * 0.85f);
        public Vector3 Fw => F;
        /// <summary>지금 동작의 손 자리 (손 뼈가 없으면 팔뚝, 그것도 없으면 가슴)</summary>
        public Vector3 Hand(bool right)
        {
            var an = targets.Count > 0 && targets[0] ? targets[0].GetComponentInChildren<Animator>() : null;
            if (!an || !an.isHuman) return Chest;
            var b = an.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            if (!b) b = an.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            return b ? b.position : Chest;
        }
        /// <summary>이름으로 찾은 무기의 끝 (손에서 가장 먼 쪽). 없으면 오른손</summary>
        public Vector3 WeaponTip(string name)
        {
            if (targets.Count > 0 && targets[0])
                foreach (var t in targets[0].GetComponentsInChildren<Transform>())
                    if (t.name == name) return t.TransformPoint(WeaponReach.LongTip(t));
            return Hand(true);
        }
        public Vector3 CamPos => cam ? cam.transform.position : B + F * 6f;
        public Vector3 Side => S;
        public float Size => H;
        public float Radius => R;
        public Color Accent2 => def.accent2;
        /// <summary>쌍둥이 중 크로노(시침, true) · 템포(분침, false)의 번호. 없으면 0</summary>
        public int Twin(bool hour)
        {
            for (int i = 0; i < targets.Count; i++)
                if (targets[i] && (hour ? (Component)targets[i].GetComponent<Ch4HourBrain>() : targets[i].GetComponent<Ch4MinuteBrain>())) return i;
            return 0;
        }
        /// <summary>무기 리그의 쉬는 방향을 잠깐 바꿨다가 (게임 시간) s초 뒤 되돌림</summary>
        public void HoldAside(int idx, Vector3 dir, float s)
        {
            if (idx < 0 || idx >= targets.Count || !targets[idx]) return;
            var rig = targets[idx].GetComponent<WeaponSwingRig>();
            if (!rig) return;
            Vector3 d = rig.restDir, f = rig.restFlat;
            rig.SetRest(dir, Vector3.forward);
            Later(s, () => { if (rig) rig.SetRest(d, f); });
        }
        readonly List<Animator> rootMotion = new();
        public void Snd(string n, float vol = 0.9f) => Sfx.Play(n, vol * Soften(n), 0f);
        /// <summary>등장 연출에서만 줄이는 날카로운 소리 (2026-12-24: 보스 등장 음이 귀 아프다는 의견). 전투 중 크기는 그대로</summary>
        static float Soften(string n) => n switch
        {
            "e_whistle" => 0.4f,
            "e_steam" or "e5b_time_cut" or "e5b_summon" or "e4m_blink_1" or "e4m_blink_2" or "e3b_song" => 0.55f,
            "e5b_bell" or "e4_bell_1" or "e4_bell_2" or "e_bow" or "e5_phantom_split" or "shot_1" or "shot_2" => 0.7f,
            _ => 1f
        };
        public void Shake(float a) => shakeAmt = Mathf.Max(shakeAmt, a * GameSettings.ShakeScale);   // 환경설정 흔들림 세기 (2026-11-26)
        public void Flash(Color c, float a = 0.9f) { if (flash) StartCoroutine(FadeImg(flash, a * GameSettings.FlashScale, 0f, 0.18f, c)); }   // 번쩍임 줄이기 (2026-11-26)
        public void Flicker(float d) => StartCoroutine(GlitchFlicker(d));
        /// <summary>보스를 안 보이게 / 다시 보이게 (연기 속 등장). 끝나면 Cleanup이 되돌림</summary>
        public void Hide(bool hide)
        {
            foreach (var e in targets) if (e) foreach (var r in e.GetComponentsInChildren<Renderer>())
            {
                if (hide) { if (r.enabled) { r.enabled = false; flickered.Add(r); } }
                else if (flickered.Remove(r)) r.enabled = true;
            }
        }
        /// <summary>보스 모델을 양옆에 복제해 같은 동작을 따라 하며 깜빡이다 life초 뒤 유리처럼 깨짐 (거울 분신)</summary>
        public void Doubles(float dist, float life)
        {
            if (targets.Count == 0 || !targets[0]) return;
            var m = targets[0].transform.Find("Model");
            if (!m) return;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                var c = Instantiate(m.gameObject, m.position + S * sgn * dist, m.rotation);
                c.transform.localScale = m.lossyScale;
                foreach (var mb in c.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
                var an = c.GetComponentInChildren<Animator>();
                if (an) an.enabled = false;
                c.AddComponent<IntroEcho>().Follow(m);
                doubles.Add(c);
                StartCoroutine(DoubleRun(c, life));
            }
        }
        readonly List<GameObject> doubles = new();
        IEnumerator DoubleRun(GameObject c, float life)
        {
            var rs = c.GetComponentsInChildren<Renderer>();
            for (float t = 0; t < life && c; t += Time.deltaTime)
            {
                bool on = t < 0.12f ? Random.value > 0.5f : Random.value > 0.1f;
                foreach (var r in rs) if (r) r.enabled = on;
                yield return null;
            }
            if (!c) yield break;
            StylizedFx.Burst(c.transform.position + Vector3.up * H * 0.5f, 1.5f, StylizedFx.Glass);
            Snd("e_glass", 0.7f);
            Destroy(c);
        }
        /// <summary>보스 안에서 이름으로 부품 찾기 (리볼버 등)</summary>
        public Transform Part(string name)
        {
            foreach (var e in targets) if (e) foreach (var t in e.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }
        /// <summary>보스마다 내려앉을 자리에 예고 원</summary>
        public void MarkLandings(float radius, float dur) { foreach (var g in groundPos) Telegraph.Ring(g, radius, dur, Telegraph.Danger); }
        /// <summary>s초 뒤 (게임 시간) 실행 — 착지 순간 이펙트 등</summary>
        public void Later(float s, System.Action a) => StartCoroutine(LaterRun(s, a));
        IEnumerator LaterRun(float s, System.Action a) { yield return new WaitForSeconds(s); a?.Invoke(); }

        // ---------- 가림막 숨기기: 카메라와 보스 사이 소품 · 고양이를 잠깐 끔 ----------
        readonly List<Renderer> nearby = new();
        readonly HashSet<Renderer> hiddenOcc = new();
        readonly HashSet<Renderer> playerRends = new();

        void GatherOccluders()
        {
            nearby.Clear(); hiddenOcc.Clear(); playerRends.Clear();
            var mine = new HashSet<Renderer>();
            foreach (var e in targets) if (e) foreach (var x in e.GetComponentsInChildren<Renderer>(true)) mine.Add(x);
            var pl = PlayerController.Instance;
            if (pl) foreach (var x in pl.GetComponentsInChildren<Renderer>(true)) playerRends.Add(x);
            float reach = R + H * 3.5f + 14f;
            foreach (var x in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!x.enabled || mine.Contains(x) || x is ParticleSystemRenderer || x is TrailRenderer || x is LineRenderer) continue;
                var b = x.bounds;
                if (!playerRends.Contains(x) && (b.size.x > 14f || b.size.z > 14f || b.size.y < 0.25f)) continue;          // 바닥 · 큰 벽 · 바닥 장식은 그대로
                if (Effects.Flat(b.center - B).magnitude > reach) continue;
                nearby.Add(x);
            }
        }

        void UpdateOccluders(Vector3 camPos, Vector3 look, bool keepPlayer, bool hidePlayer = false)
        {
            var to = look - camPos; float dist = to.magnitude;
            if (dist < 0.01f) return;
            var ray = new Ray(camPos, to / dist);
            float limit = Mathf.Max(0.5f, dist - R * 0.8f);
            // 고양이는 한 몸으로 판단: 부위마다 따로 보면 몸만 꺼지고 손 · 총이 허공에 남았음
            bool catBlock = hidePlayer;
            if (!keepPlayer && !hidePlayer)
                foreach (var x in nearby) if (x && playerRends.Contains(x) && x.bounds.size.x < 5f && Blocks(x.bounds, ray, camPos, limit)) { catBlock = true; break; }
            foreach (var x in nearby)
            {
                if (!x) continue;
                bool block = playerRends.Contains(x) ? catBlock : Blocks(x.bounds, ray, camPos, limit);
                if (block && x.enabled) { x.enabled = false; hiddenOcc.Add(x); }
                else if (!block && hiddenOcc.Contains(x)) { x.enabled = true; hiddenOcc.Remove(x); }
            }
        }

        // 5장: 보스 자리 옆 지형에서 솟는 네모 부스러기(FX_Rise)가 낮은 카메라 앞을 메워 보스를 가림 → 연출 동안만 끔
        readonly List<Renderer> hushed = new();
        void HushDust(bool on)
        {
            foreach (var x in hushed) if (x) x.enabled = true;
            hushed.Clear();
            if (!on) return;
            foreach (var x in FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None))
                if (x.enabled && x.transform.root != transform && (x.name.StartsWith("FX_Rise") || x.transform.parent && x.transform.parent.name.StartsWith("FX_Rise"))
                    && Effects.Flat(x.transform.position - B).magnitude < R + H * 2.5f) { x.enabled = false; hushed.Add(x); }
        }

        static bool Blocks(Bounds b, Ray ray, Vector3 camPos, float limit)
        {
            b.Expand(0.4f);
            return b.Contains(camPos) || (b.IntersectRay(ray, out float d) && d < limit);
        }

        void RestoreOccluders()
        {
            foreach (var x in hiddenOcc) if (x) x.enabled = true;
            hiddenOcc.Clear(); nearby.Clear();
        }

        bool SkipPressed()
        {
            if (DevSkipAt > 0 && Clock > DevSkipAt && !skipped) return skipped = true;
            if (!skippable || skipped) return false;
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) { skipped = true; StartCoroutine(SkipPress()); }
            return skipped;
        }

        // ---------- 컷 ----------
        struct Shot { public Vector3 pos, look, up; public float fov, roll; }

        static float EaseInOut(float u) => u < 0.5f ? 4 * u * u * u : 1 - Mathf.Pow(-2 * u + 2, 3) / 2;
        static float EaseOut(float u) => 1 - Mathf.Pow(1 - u, 3);
        static float Expo(float u) => u >= 1 ? 1 : 1 - Mathf.Pow(2, -10 * u);
        static float Back(float u, float s = 1.70158f) { u = Mathf.Clamp01(u); return 1 + (s + 1) * Mathf.Pow(u - 1, 3) + s * Mathf.Pow(u - 1, 2); }

        // 2026-11-23 사용자: 와인더 잭 마지막 — 정면에서 총을 쏘면 카메라가 맞은 것처럼 빠르게 뒤로 날아가 바닥에 떨어지고 포스터
        //  0 ~ ShotHit: 정면 눈높이로 살짝 다가가며 망원 (총구가 카메라를 봄) → 맞음
        //  ~ 0.66: 뒤로 튕겨 날아감 (처음이 가장 빠름 · 위로 살짝 솟았다 떨어지는 포물선 · 하늘을 보며 한 바퀴 가까이 구름 · 광각으로 벌어짐)
        //  ~ 0.76: 바닥에 쿵 → 한 번 튀었다 옆으로 누움 / 끝: 누운 채 멀리 선 보스를 봄 (렌즈가 천천히 초점을 잡듯 화각이 조금 좁아짐)
        Shot ShotDownPose(float u)
        {
            float k = H; var up = Vector3.up;
            var pp = PlayerController.Instance ? PlayerController.Instance.transform.position : B + F * 10f;
            float d = Mathf.Clamp(Effects.Flat(pp - B).magnitude * 0.3f, 2.4f, 3.6f);   // 너무 멀면 누운 화면에서 보스가 점처럼 작아짐
            var p0 = B + F * (R + k * 1.6f) + up * k * 0.55f;
            var gunLook = B + up * k * 0.56f;
            float gy = B.y + 0.16f;
            const float hitU = 0.285f, flyEnd = 0.6f, landEnd = 0.7f;
            if (u < hitU)
            {
                float e = EaseOut(u / hitU);
                return new Shot { pos = p0 - F * k * 0.3f * e, look = gunLook, up = up, fov = Mathf.Lerp(40, 30, e) };
            }
            var start = p0 - F * k * 0.3f;
            if (u < flyEnd)
            {
                float w = (u - hitU) / (flyEnd - hitU);
                float e = 1 - Mathf.Pow(1 - w, 2.2f);                                   // 맞는 순간이 가장 빠름
                var pos = start + F * d * e;
                pos.y = Mathf.Lerp(start.y, gy, w * w) + Mathf.Sin(Mathf.PI * w) * 1.1f;
                float pitch = Mathf.Sin(Mathf.PI * Mathf.Min(1, w * 1.2f)) * 55f;         // 하늘을 보며 날아감
                var dir = Quaternion.AngleAxis(-pitch, S) * -F;
                return new Shot { pos = pos, look = pos + dir, up = up, fov = Mathf.Lerp(30, 76, e), roll = -300f * e };
            }
            var rest = start + F * d; rest.y = gy;
            var lieLook = B + up * k * 0.4f;
            if (u < landEnd)
            {
                float w = (u - flyEnd) / (landEnd - flyEnd);
                var pos = rest + up * 0.28f * Mathf.Sin(Mathf.PI * w);                  // 한 번 튐
                return new Shot { pos = pos, look = Vector3.Lerp(pos - F, lieLook, EaseOut(w)), up = up, fov = Mathf.Lerp(76, 70, w), roll = Mathf.Lerp(-300f, -294f, EaseOut(w)) };
            }
            {
                float w = (u - landEnd) / (1 - landEnd);
                return new Shot { pos = rest, look = lieLook, up = up, fov = Mathf.Lerp(70, 36, EaseInOut(w)), roll = Mathf.Lerp(-294f, -292f, w) };
            }
        }

        IEnumerator ReturnCamera(float dur)
        {
            if (!cam) yield break;
            var p0 = cam.transform.position; var r0 = cam.transform.rotation; float f0 = cam.fieldOfView;
            for (float t = 0; t < dur; t += Dt)
            {
                float e = EaseInOut(t / dur);
                if (CameraFollow.GetFollowPose(out var fp, out var fr))
                    cam.transform.SetPositionAndRotation(Vector3.Lerp(p0, fp, e), Quaternion.Slerp(r0, fr, e));
                cam.fieldOfView = Mathf.Lerp(f0, savedFov, e);
                yield return null;
            }
            cam.fieldOfView = savedFov;
            if (CameraFollow.GetFollowPose(out var pos, out var rot)) cam.transform.SetPositionAndRotation(pos, rot);
        }

        IEnumerator GlitchFlicker(float dur)
        {
            var models = new List<Renderer>();
            foreach (var e in targets) if (e) foreach (var r in e.GetComponentsInChildren<Renderer>()) if (r.enabled) { models.Add(r); flickered.Add(r); }
            for (float t = 0; t < dur; t += Dt)
            {
                bool on = Random.value > 0.25f;
                foreach (var r in models) if (r) r.enabled = on;
                yield return null;
            }
            foreach (var r in models) if (r) { r.enabled = true; flickered.Remove(r); }
        }
        readonly HashSet<Renderer> flickered = new();

        static Color Alpha(Color c, float a) { c.a = a; return c; }

        // ---------- 공통 UI (레터박스 · 섬광 · 휙 줄무늬 · 사선 닦기 · 스킵 안내) ----------
        Canvas canvas;
        RectTransform root, letterTop, letterBot, wipe, freezeRoot;
        Image flash;
        CanvasGroup streaks;
        readonly List<RectTransform> streakLines = new();

        void BuildUi()
        {
            if (canvas) Destroy(canvas.gameObject);
            UIKit.Init();
            var go = new GameObject("BossIntroCanvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            if (DevStep > 0 && Camera.main) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = Camera.main; canvas.planeDistance = Camera.main.nearClipPlane + 0.02f; }
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            root = (RectTransform)go.transform;

            var sg = new GameObject("Streaks", typeof(RectTransform), typeof(CanvasGroup));
            sg.transform.SetParent(root, false);
            Full((RectTransform)sg.transform);
            streaks = sg.GetComponent<CanvasGroup>(); streaks.alpha = 0;
            for (int i = 0; i < 26; i++)
            {
                var l = Rect("L", sg.transform, new Color(1, 1, 1, Random.Range(0.25f, 0.7f)));
                l.sizeDelta = new Vector2(Random.Range(300, 900), Random.Range(2, 7));
                l.anchoredPosition = new Vector2(Random.Range(-1100f, 1100f), Random.Range(-540f, 540f));
                streakLines.Add(l);
            }

            wipe = Rect("Wipe", root, new Color(0.04f, 0.03f, 0.05f, 1));
            wipe.sizeDelta = new Vector2(2200, 2600);
            wipe.localRotation = Quaternion.Euler(0, 0, -16);
            SetWipe(-2);

            letterTop = Rect("LetterTop", root, Color.black); letterTop.anchorMin = new Vector2(0, 1); letterTop.anchorMax = new Vector2(1, 1); letterTop.pivot = new Vector2(0.5f, 1); letterTop.sizeDelta = Vector2.zero;
            letterBot = Rect("LetterBot", root, Color.black); letterBot.anchorMin = new Vector2(0, 0); letterBot.anchorMax = new Vector2(1, 0); letterBot.pivot = new Vector2(0.5f, 0); letterBot.sizeDelta = Vector2.zero;

            freezeRoot = new GameObject("Freeze", typeof(RectTransform)).GetComponent<RectTransform>();
            freezeRoot.SetParent(root, false); Full(freezeRoot);

            flash = Rect("Flash", root, new Color(1, 1, 1, 0)).GetComponent<Image>(); Full(flash.rectTransform);

            if (skippable) BuildSkipPrompt();
        }

        // ---------- 건너뛰기 안내 (2026-11-22 사용자: 게임에 나오는 것처럼 아이콘이랑 같이 오른쪽 위에) ----------
        RectTransform skipRoot, skipCap;
        CanvasGroup skipGroup;
        Image skipFill;

        void BuildSkipPrompt()
        {
            var g = new GameObject("SkipPrompt", typeof(RectTransform), typeof(CanvasGroup));
            skipRoot = (RectTransform)g.transform; skipRoot.SetParent(root, false);
            skipRoot.anchorMin = skipRoot.anchorMax = skipRoot.pivot = new Vector2(1, 1);
            skipRoot.anchoredPosition = new Vector2(-40, -34); skipRoot.sizeDelta = new Vector2(360, 54);
            skipGroup = g.GetComponent<CanvasGroup>(); skipGroup.alpha = 0;

            // 키캡: 아래 두께(어두운 판) + 윗면 + 테두리 + 누르면 차는 띠
            var basePlate = Rect("CapBase", skipRoot, new Color(0.03f, 0.03f, 0.05f, 0.95f)).GetComponent<Image>();
            basePlate.sprite = Rounded(); basePlate.type = Image.Type.Sliced;
            var br = basePlate.rectTransform; br.anchorMin = br.anchorMax = br.pivot = new Vector2(1, 0.5f); br.sizeDelta = new Vector2(124, 48); br.anchoredPosition = new Vector2(0, -4);
            var cap = Rect("Cap", skipRoot, new Color(0.17f, 0.17f, 0.2f, 0.95f)).GetComponent<Image>();
            cap.sprite = Rounded(); cap.type = Image.Type.Sliced;
            skipCap = cap.rectTransform; skipCap.anchorMin = skipCap.anchorMax = skipCap.pivot = new Vector2(1, 0.5f); skipCap.sizeDelta = new Vector2(124, 46); skipCap.anchoredPosition = Vector2.zero;
            var ol = cap.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(1, 1, 1, 0.55f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            skipFill = Rect("Fill", skipCap, Alpha(def.accent, 0.0f)).GetComponent<Image>(); skipFill.sprite = Rounded(); skipFill.type = Image.Type.Sliced;
            Full(skipFill.rectTransform);
            var key = new GameObject("Key", typeof(RectTransform), typeof(LText)).GetComponent<Text>();
            key.transform.SetParent(skipCap, false); Full(key.rectTransform);
            key.font = UIKit.BodyBold ? UIKit.BodyBold : UIKit.Title; key.text = "SPACE"; key.fontSize = 22; key.alignment = TextAnchor.MiddleCenter; key.color = Color.white; key.raycastTarget = false;
            // 글자: 건너뛰기 + ▶▶
            var lab = new GameObject("Label", typeof(RectTransform), typeof(LText)).GetComponent<Text>();
            lab.transform.SetParent(skipRoot, false);
            var lr = lab.rectTransform; lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(1, 0.5f); lr.sizeDelta = new Vector2(220, 46); lr.anchoredPosition = new Vector2(-140, 0);
            lab.font = UIKit.Title; lab.text = "건너뛰기  ▶▶"; lab.fontSize = 26; lab.alignment = TextAnchor.MiddleRight; lab.color = new Color(1, 1, 1, 0.92f); lab.raycastTarget = false;
            var sh = lab.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.7f); sh.effectDistance = new Vector2(2, -2);
            StartCoroutine(SkipPulse());
        }

        IEnumerator SkipPulse()
        {
            for (float t = 0; skipGroup; t += Dt)
            {
                skipGroup.alpha = Mathf.Clamp01(t / 0.3f) * (0.82f + 0.18f * Mathf.Sin(t * 4f));
                yield return null;
            }
        }

        /// <summary>스페이스를 누른 순간: 키캡이 눌리며 한 번 차오름</summary>
        IEnumerator SkipPress()
        {
            if (!skipCap) yield break;
            for (float t = 0; t < 0.12f; t += Dt)
            {
                float u = t / 0.12f;
                skipCap.anchoredPosition = new Vector2(0, -3f * Mathf.Sin(u * Mathf.PI));
                if (skipFill) skipFill.color = Alpha(def.accent, 0.8f * (1 - u));
                yield return null;
            }
        }

        static Sprite roundedSpr;
        static Sprite Rounded()
        {
            if (roundedSpr) return roundedSpr;
            const int n = 64; const float rad = 16f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad - x - 0.5f, x + 0.5f - (n - rad))), dy = Mathf.Max(0, Mathf.Max(rad - y - 0.5f, y + 0.5f - (n - rad)));
                    float a = Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return roundedSpr = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
        }

        static RectTransform Rect(string name, Transform parent, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        static void Full(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        /// <summary>-1 = 왼쪽 밖 · 0 = 화면 덮음 · 1 = 오른쪽 밖 (그 밖 = 숨김)</summary>
        void SetWipe(float x)
        {
            if (!wipe) return;
            wipe.gameObject.SetActive(x >= -1.01f && x <= 1.01f);
            wipe.anchoredPosition = new Vector2(x * 2300f, 0);
        }

        void AnimateStreaks()
        {
            foreach (var l in streakLines)
            {
                var p = l.anchoredPosition; p.x -= 9000f * Dt;
                if (p.x < -1500) p.x += 3000;
                l.anchoredPosition = p;
            }
        }

        IEnumerator Letterbox(bool on)
        {
            float from = letterTop.sizeDelta.y, to = on ? 118f : 0f;
            for (float t = 0; t < 0.22f; t += Dt)
            {
                float h = Mathf.Lerp(from, to, EaseOut(t / 0.22f));
                letterTop.sizeDelta = letterBot.sizeDelta = new Vector2(0, h);
                yield return null;
            }
            letterTop.sizeDelta = letterBot.sizeDelta = new Vector2(0, to);
        }

        IEnumerator FadeImg(Image img, float a0, float a1, float dur, Color c)
        {
            for (float t = 0; t < dur && img; t += Dt)
            {
                img.color = new Color(c.r, c.g, c.b, Mathf.Lerp(a0, a1, t / dur));
                yield return null;
            }
            if (img) img.color = new Color(c.r, c.g, c.b, a1);
        }

        void HideHud(bool hide)
        {
            if (hide)
            {
                hidden.Clear();
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if (c.isRootCanvas && c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay && c.transform.root != transform) { c.enabled = false; hidden.Add(c); }
            }
            else
            {
                foreach (var c in hidden) if (c) c.enabled = true;
                hidden.Clear();
            }
        }

        void Cleanup()
        {
            Time.timeScale = 1f;
            StopAllCoroutines();
            StopCine();
            SkyOff();
            RestoreGround();
            if (canvas) Destroy(canvas.gameObject);
            canvas = null; streakLines.Clear();
            HideHud(false);
            RestoreOccluders();
            HushDust(false);
            if (cam) cam.fieldOfView = savedFov;
            CameraFollow.Hold = false;
            Music.Duck(1f, 0.3f);
            foreach (var g in doubles) if (g) Destroy(g);
            doubles.Clear();
            foreach (var r in flickered) if (r) r.enabled = true;
            flickered.Clear();
            foreach (var an in rootMotion) if (an) an.applyRootMotion = true;
            rootMotion.Clear();
            Playing = false;
        }

        void OnDestroy() { if (Playing) { Time.timeScale = 1f; CameraFollow.Hold = false; HideHud(false); Playing = false; } }
    }

    /// <summary>글자를 오른쪽으로 기울임 (영어 타이포 이탤릭 느낌)</summary>
    public class SkewText : BaseMeshEffect
    {
        public float skew = 0.2f;
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.position.x += v.position.y * skew;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
