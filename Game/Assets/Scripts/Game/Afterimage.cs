// 실루엣 잔상: 모델의 메시를 그 자세 그대로 반투명 단색으로 복제해 남기고 서서히 사라짐 (대시 · 회상 실루엣 · 불릿 파티 금빛 잔상)
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public class Afterimage : MonoBehaviour, IPooled
    {
        static Material baseMat;
        readonly List<MeshRenderer> rends = new();
        readonly List<Bake> baked = new();
        MaterialPropertyBlock mpb;
        float born, life;
        Color color;
        // 움직이는 분신: from → to 로 moveTime 동안 미끄러지며 들어옴 (끝에서 딱 멈춤), 지나간 자리에 옅은 꼬리 복제
        Vector3 from, to;
        float moveTime, trailT, popIn;
        bool moving, vivid;
        float baseScale = 1f;                            // 실루엣 크기 배율 (회상 실루엣은 크게)
        Color trailColor;

        // ---------- 구운 메시 나눠 쓰기 (2026-12-24 렉: 1장 중간 보스 뒤 강화형 무법자가 대시마다 2만 삼각형 몸을 8번씩 새로 구워 겹쳤음) ----------
        /// <summary>구운 자세 하나. 이 자세를 쓰는 잔상이 다 사라지면 메시를 되돌려 다시 씀</summary>
        sealed class Bake { public Mesh mesh; public int refs; public float time; }
        /// <summary>몬스터 잔상: 이 시간(초) 안에 구운 자세는 다시 굽지 않고 나눠 씀</summary>
        const float ShareTime = 0.09f;
        /// <summary>몬스터 이동 잔상이 한꺼번에 떠 있을 수 있는 수 · 되돌려 둘 메시 수</summary>
        const int MaxEnemyGhosts = 20, MaxSpare = 24;
        static readonly Stack<Mesh> spare = new();
        static readonly Dictionary<SkinnedMeshRenderer, Bake> recent = new();
        static int enemyGhosts;
        bool counted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetShared() { spare.Clear(); recent.Clear(); enemyGhosts = 0; last = null; }

        static Bake TakeBake(SkinnedMeshRenderer smr, bool share)
        {
            if (share && recent.TryGetValue(smr, out var b) && b.refs > 0 && b.mesh && Time.time - b.time < ShareTime) { b.refs++; return b; }
            Mesh m = null;
            while (spare.Count > 0 && !m) m = spare.Pop();
            if (!m) { m = new Mesh { name = "AfterimageBake" }; m.MarkDynamic(); }
            smr.BakeMesh(m, true);
            b = new Bake { mesh = m, refs = 1, time = Time.time };
            if (share) recent[smr] = b;
            return b;
        }

        static void Release(Bake b)
        {
            if (b == null || --b.refs > 0) return;
            if (b.mesh) { if (spare.Count < MaxSpare) spare.Push(b.mesh); else Destroy(b.mesh); }
            b.mesh = null;
            // 죽은 몬스터 · 다 쓴 자세는 목록에서 뺌
            if (recent.Count == 0) return;
            dead.Clear();
            foreach (var kv in recent) if (!kv.Key || kv.Value.refs <= 0) dead.Add(kv.Key);
            foreach (var k in dead) recent.Remove(k);
        }
        static readonly List<SkinnedMeshRenderer> dead = new();

        /// <param name="vivid">고양이 쪽 잔상(Vivid 레이어: 회색 화면에서도 제 색). 몬스터 대시 잔상은 false</param>
        public static void Spawn(Transform model, Color c, float life = 0.35f, bool vivid = true)
        {
            if (!model || !vivid && enemyGhosts >= MaxEnemyGhosts) return;   // 여러 마리가 한꺼번에 대시해도 잔상이 끝없이 겹치지 않게
            c.a *= GameSettings.FlashScale;   // 번쩍임 줄이기: 이동 잔상 옅게 (2026-11-26)
            SpawnAt(model, model.root.position, model.rotation, c, life, vivid);   // SpawnAt의 pos = 뿌리 자리 (모델 자리를 넘기면 손 · 뜬 높이가 두 번 더해져 무기 잔상이 머리 위에 떴음)
        }

        public static void SpawnAt(Transform model, Vector3 pos, Color c, float life)
        {
            if (model) SpawnAt(model, pos, model.rotation, c, life);
        }

        /// <summary>크기 배율을 준 실루엣 (발밑 기준으로 커짐). 회상 실루엣 등 눈에 띄어야 하는 분신</summary>
        public static Afterimage SpawnAt(Transform model, Vector3 pos, Color c, float life, float scale)
        {
            if (!model) return null;
            SpawnAt(model, pos, model.rotation, c, life);
            var a = last;
            if (a) { a.baseScale = scale; a.transform.localScale = Vector3.one * scale; }
            return a;
        }

        /// <summary>지금 자세 그대로, 바라보는 방향만 rot으로 바꾼 실루엣 (불릿 파티 분신: 사방을 향해 동시에 쏨)</summary>
        public static void SpawnAt(Transform model, Vector3 pos, Quaternion rot, Color c, float life, bool vivid = true)
        {
            if (!model) return;
            if (!baseMat) { var sh = Shader.Find("CatTang/Silhouette") ?? Shader.Find("Sprites/Default"); baseMat = new Material(sh) { renderQueue = 3050 }; }
            var a = Take(pos, rot, vivid);
            a.life = life;
            a.color = c;
            if (!vivid) { a.counted = true; enemyGhosts++; }
            var inv = Quaternion.Inverse(model.rotation);   // 껍데기는 배율 1 → 부품 자리도 실제 미터로
            model.GetComponentsInChildren(false, meshFilters);
            foreach (var mf in meshFilters)
            {
                if (!mf.TryGetComponent<MeshRenderer>(out var mr) || !mr.enabled) continue;
                a.AddPart(mf.sharedMesh, inv * (mf.transform.position - model.position), inv * mf.transform.rotation, mf.transform.lossyScale);
            }
            // 스킨 메시(고양이 모델): 지금 자세를 그대로 구워서 복제
            model.GetComponentsInChildren(false, skins);
            foreach (var smr in skins)
            {
                if (!smr.enabled || !smr.sharedMesh) continue;
                var baked = TakeBake(smr, !vivid);
                // 구운 메시는 스킨 메시 자기 단위(부모 배율 뺀 크기)로 나옴 → 부모 배율(고양이 Body 1.8배)을 다시 곱함.
                // (2026-11-17 전엔 이게 빠져 몸이 0.55배로 발 쪽으로 쪼그라들고, 제 위치에 놓인 총만 팔에서 떨어져 보였음)
                a.AddPart(baked.mesh, inv * (smr.transform.position - model.position), inv * smr.transform.rotation, smr.transform.lossyScale);
                a.baked.Add(baked);
            }
            // 모델이 플레이어 발밑 기준이면 위치 보정
            a.transform.position = pos + (model.position - model.root.position);
            a.Apply(1);
            last = a;
        }

        // ---------- 풀링 (2026-12-24): 잔상 하나 = 껍데기 + 부품 칸. 다 쓰면 끄고 돌려놓았다가 메시만 바꿔 다시 씀 ----------
        static readonly List<MeshFilter> meshFilters = new();
        static readonly List<SkinnedMeshRenderer> skins = new();
        readonly List<MeshFilter> filters = new();
        int used;
        static readonly System.Func<GameObject> factory = () =>
        {
            var go = new GameObject("Afterimage");
            go.AddComponent<Afterimage>().mpb = new MaterialPropertyBlock();
            return go;
        };

        static Afterimage Take(Vector3 pos, Quaternion rot, bool vivid)
        {
            var a = GameObjectPool.Get("Afterimage", factory).GetComponent<Afterimage>();
            a.transform.SetPositionAndRotation(pos, rot);
            a.born = Time.time; a.vivid = vivid; a.baseScale = 1f; a.trailT = a.popIn = a.moveTime = 0f; a.moving = false; a.used = 0;
            return a;
        }

        static readonly Dictionary<int, Material[]> matSets = new();
        static Material[] Mats(int n)
        {
            n = Mathf.Max(1, n);
            if (matSets.TryGetValue(n, out var m) && m[0] == baseMat) return m;
            m = new Material[n]; for (int i = 0; i < n; i++) m[i] = baseMat;
            return matSets[n] = m;
        }

        void AddPart(Mesh mesh, Vector3 at, Quaternion rot, Vector3 scale)
        {
            if (used == rends.Count)
            {
                var g = new GameObject("Part");
                g.transform.SetParent(transform, false);
                filters.Add(g.AddComponent<MeshFilter>());
                var r = g.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                rends.Add(r);
            }
            var part = rends[used].gameObject;
            part.layer = vivid && VividLayer.Id >= 0 ? VividLayer.Id : 0;
            part.transform.localPosition = at; part.transform.localRotation = rot; part.transform.localScale = scale;
            filters[used].sharedMesh = mesh;
            rends[used].sharedMaterials = Mats(mesh ? mesh.subMeshCount : 1);   // 재질이 여럿인 무기도 전부 (하나만 넣으면 손잡이 조각만 그려짐)
            part.SetActive(true);
            used++;
        }

        public void OnSpawned() { }
        public void OnDespawned() => Cleanup();
        void OnDestroy() => Cleanup();

        void Cleanup()
        {
            if (counted) { counted = false; enemyGhosts--; }
            foreach (var b in baked) Release(b);
            baked.Clear();
            for (int i = 0; i < used; i++) if (filters[i]) { filters[i].sharedMesh = null; rends[i].gameObject.SetActive(false); }
            used = 0;
        }

        /// <summary>분신 대시: 지금 자세 그대로 from에 나타나 to로 moveTime 동안 미끄러져 들어옴. 이동 중 꼬리 잔상, 도착 후 life 동안 사라짐</summary>
        public static Afterimage DashIn(Transform model, Vector3 from, Vector3 to, Quaternion rot, Color c, float moveTime, float life, bool vivid = true)
        {
            if (!model) return null;
            SpawnAt(model, from, rot, c, life + moveTime, vivid);
            var a = last;
            if (!a) return null;
            a.from = a.transform.position; a.to = to + (a.transform.position - from);
            a.moveTime = Mathf.Max(0.01f, moveTime);
            a.moving = true;
            a.popIn = 1;
            a.trailColor = new Color(c.r, c.g, c.b, c.a * 0.45f);
            return a;
        }
        static Afterimage last;

        /// <summary>같은 메시를 공유하는 정지 복제 (꼬리용)</summary>
        void SpawnCopy(Color c, float life)
        {
            var a = Take(transform.position, transform.rotation, vivid);
            a.transform.localScale = transform.localScale;
            a.life = life; a.color = c; a.baseScale = baseScale;
            foreach (var b in baked) { b.refs++; a.baked.Add(b); }      // 꼬리가 살아 있는 동안 메시를 되돌리지 않게
            for (int i = 0; i < used; i++)
            {
                var p = rends[i].transform;
                a.AddPart(filters[i].sharedMesh, p.localPosition, p.localRotation, p.localScale);
            }
            a.Apply(1);
        }

        void Apply(float k)
        {
            mpb.SetColor("_Color", new Color(color.r, color.g, color.b, color.a * k));
            for (int i = 0; i < used; i++) if (rends[i]) rends[i].SetPropertyBlock(mpb);
        }

        void Update()
        {
            float age = Time.time - born;
            float t = age / life;
            if (t >= 1) { GameObjectPool.Release(gameObject); return; }
            if (moving)
            {
                float m = Mathf.Clamp01(age / moveTime);
                float e = 1 - (1 - m) * (1 - m) * (1 - m);
                transform.position = Vector3.LerpUnclamped(from, to, e);
                trailT += Time.deltaTime;
                if (m < 1 && trailT > 0.016f) { trailT = 0; SpawnCopy(trailColor, 0.16f); }
                // 나타날 때 톡: 0.75 → 1.1 → 1
                float pop = Mathf.Clamp01(age / 0.12f);
                float sc = pop < 1 ? Mathf.Lerp(0.95f, 1.06f, Mathf.Sin(pop * Mathf.PI * 0.5f)) : Mathf.Lerp(1.06f, 1f, Mathf.Clamp01((age - 0.12f) / 0.1f));
                transform.localScale = Vector3.one * sc * baseScale;
                // 도착 전엔 진하게, 도착 뒤 사라짐
                float fade = age < moveTime ? 1 : 1 - (age - moveTime) / Mathf.Max(0.01f, life - moveTime);
                Apply(fade);
                return;
            }
            Apply(1 - t);
            transform.localScale = Vector3.one * (1 + 0.08f * t) * baseScale;
        }
    }
}
