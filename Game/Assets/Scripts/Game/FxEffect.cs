// 이펙트 프리팹 (Resources/FX/Prefabs/*.prefab, 에디터에서 MCP로 만든 오브젝트)
// - 루트 FxEffect: 꺼내서 자리 · 방향 · 크기를 잡고, 탄 색을 입히고, 가장 늦게 끝나는 조각이 끝나면 지움
// - 조각 FxPart: 블렌더 메시(Resources/FX/Meshes, Art/tools/blender_fx.py) + 툰 불꽃 재질. 조각마다 수명 · 지연 · 날아가는 방향 · 회전 · 카메라 보기
//   크기 · 열 · 녹음 곡선은 FxMesh.Evaluate와 같음 (Kind)
// 런타임은 프리팹을 꺼내 놓기만 함 (도형을 코드로 조립하지 않음)
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public class FxEffect : MonoBehaviour, IPooled
    {
        [Tooltip("탄 색을 입힐지 (false면 조각 재질 색 그대로)")] public bool tintable = true;

        static readonly Dictionary<string, GameObject> cache = new();

        /// <summary>Resources/FX/Prefabs/name 을 꺼내 pos에 놓음. rot = 앞(+Z)이 탄도 방향. tint = 탄 색(없으면 재질 색)</summary>
        public static FxEffect Spawn(string name, Vector3 pos, Quaternion rot, float scale = 1f, Color? tint = null)
            => Spawn(name, pos, rot, scale, tint, true);

        internal static FxEffect Spawn(string name, Vector3 pos, Quaternion rot, float scale, Color? tint, bool actionExplosion)
        {
            if (!cache.TryGetValue(name, out var pf) || !pf)
            {
                pf = Resources.Load<GameObject>("FX/Prefabs/" + name);
                cache[name] = pf;
            }
            if (!pf) return null;
            // 풀링 (2026-11-20): 이름별 완성 프리팹을 재사용하고 기존 재생 길이를 유지한다.
            var go = GameObjectPool.Get(name, factory);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            var fx = go.GetComponent<FxEffect>();
            bool twin = Twin(name, pos, rot, scale, tint);
            if (fx) { fx.SetLayer(); fx.Play(tint); }
            // 겹친 쌍둥이: 피해 · 따라붙기 같은 진행은 그대로 두고 조각만 안 그림
            if (fx && twin) { foreach (var part in fx.parts) part.SuppressVisual(); Twins++; return fx; }
            if (fx && ActionFx.Enabled && (name != "FX_Explosion" || actionExplosion))
            {
                if (name == "FX_Explosion" && !ActionFx.Party)
                    foreach (var part in fx.parts) part.TrimExplosionSmoke();
                ActionFx.OnPrefab(name, pos, rot, scale, tint, fx);
            }
            return fx;
        }

        // 2026-12-28 사용자 "총알을 여러벌 장착하면 렉이 심해짐": 같은 이펙트가 같은 순간 · 같은 자리 · 같은 방향 · 같은 색으로 겹치면
        // 눈에는 하나로 보이므로 뒤엣것은 그리지 않는다. 하나라도 다르면(자리 0.35m · 각도 20° · 크기 15% · 색) 따로 그림
        struct Last { public float time, scale; public Vector3 pos; public Quaternion rot; public Color tint; }
        static readonly Dictionary<string, Last> last = new();
        internal static int Twins;   // 점검용: 겹쳐서 안 그린 수
        // 맞은 자리에서 터지고 마는 것만. 날아가거나 대상에 붙어 다니는 것은 같은 자리에서 나와 갈라지므로 제외
        static readonly Dictionary<string, bool> impact = new();
        static bool Impact(string name)
        {
            if (!impact.TryGetValue(name, out var y))
                impact[name] = y = name == "FX_Explosion" || name == "FX_PierceEcho" || name.Contains("Hit") || name is "FX_Trait_Doom" or "FX_Trait_Eternity" or "FX_Trait_Foresight" or "FX_Trait_Recall" or "FX_Trait_Rewind";
            return y;
        }
        static bool Twin(string name, Vector3 pos, Quaternion rot, float scale, Color? tint)
        {
            if (!Impact(name)) return false;
            var c = tint ?? Color.clear;
            if (last.TryGetValue(name, out var l) && Time.time - l.time is >= 0f and < 0.06f && (l.pos - pos).sqrMagnitude < 0.1225f
                && Mathf.Abs(scale - l.scale) <= l.scale * 0.15f && Quaternion.Angle(rot, l.rot) < 20f
                && Mathf.Abs(c.r - l.tint.r) + Mathf.Abs(c.g - l.tint.g) + Mathf.Abs(c.b - l.tint.b) < 0.15f) return true;
            last[name] = new Last { time = Time.time, scale = scale, pos = pos, rot = rot, tint = c };
            return false;
        }

        static readonly System.Func<string, GameObject> factory = Create;
        static GameObject Create(string name)
        {
            var go = Instantiate(cache[name]);
            VividLayer.SetAll(go);
            return go;
        }

        public static void Prewarm(string name, int count, int maxCreate = int.MaxValue)
        {
            if (Has(name)) GameObjectPool.Prewarm(name, factory, count, maxCreate);
        }

        FxPart[] parts;
        bool[] small;          // 화면이 붐빌 때 건너뛰어도 되는 잔조각 (FxLoad)
        /// <summary>이름이 prefix로 시작하는 조각을 안 그림 (ActionFx가 그림 같은 조각을 입체 이펙트로 바꿀 때, 2026-12-22)</summary>
        internal void MuteParts(params string[] prefix)
        {
            foreach (var p in parts)
                foreach (var x in prefix)
                    if (p && p.name.StartsWith(x)) { p.SuppressVisual(); break; }
        }
        SkillParticleFx particleFx;
        FxModelMotion modelMotion;
        Transform[] nodes;
        float releaseAt = -1f;
        void Awake() => CacheParts();
        void CacheParts()
        {
            if (parts != null) return;
            parts = GetComponentsInChildren<FxPart>(true);
            particleFx = GetComponent<SkillParticleFx>();
            modelMotion = GetComponent<FxModelMotion>();
            nodes = GetComponentsInChildren<Transform>(true);
            foreach (var p in parts) p.CachePose();
            small = new bool[parts.Length];
            for (int i = 0; i < parts.Length; i++) small[i] = !parts[i].hold && FxLoad.Small(parts[i].name);
        }

        void SetLayer()
        {
            foreach (var t in nodes) if (t) VividLayer.Set(t.gameObject);
        }

        public void OnSpawned() { CacheParts(); follow = null; followOffset = Vector3.zero; releaseAt = -1f; }
        public void OnDespawned() { follow = null; followOffset = Vector3.zero; releaseAt = -1f; }

        void Update()
        {
            if (releaseAt >= 0f && Time.time >= releaseAt) GameObjectPool.Release(gameObject);
        }

        Transform follow;
        Vector3 followOffset;

        /// <summary>대상에 붙어 따라다님 (지연 충전 폭탄 · 미련 불씨). 대상이 사라지면 그 자리에 남음</summary>
        public void Follow(Transform target)
        {
            follow = target;
            if (target) followOffset = transform.position - target.position;
        }

        void LateUpdate()
        {
            if (follow) transform.position = follow.position + followOffset;
        }

        /// <summary>날아가는 이펙트(유성 · 궤도탄 등): 최소 sec초는 살아 있게</summary>
        public void Hold(float sec) => releaseAt = Mathf.Max(releaseAt, Time.time + sec);
        /// <summary>지금 바로 거둠 (맞아서 사라짐)</summary>
        public void ReleaseNow() { if (gameObject.activeSelf) GameObjectPool.Release(gameObject); }

        public static bool Has(string name)
        {
            if (!cache.TryGetValue(name, out var pf) || !pf) { pf = Resources.Load<GameObject>("FX/Prefabs/" + name); cache[name] = pf; }
            return pf;
        }

        internal void Play(Color? tint)
        {
            float end = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                p.Begin(tintable ? tint : null);
                end = Mathf.Max(end, p.EndTime);
                if (small[i] && FxLoad.Skip()) p.SuppressVisual();
            }
            releaseAt = Time.time + end + 0.05f;
            if (particleFx)
            {
                particleFx.Begin();
                releaseAt = Mathf.Max(releaseAt, Time.time + particleFx.Duration + 0.05f);
            }
            if (modelMotion)
            {
                modelMotion.Begin();
                releaseAt = Mathf.Max(releaseAt, Time.time + modelMotion.Duration + 0.05f);
            }
            GroundFireParticles.ReplaceGroundRibbons(parts, transform, tintable ? tint : null);
            CombatAccentFx.Surface(parts, transform, tintable ? tint : null);
        }
    }
}
