// 마지막 종소리 '시간 정지' (2026-12-24 사용자: "이펙트가 너무 그림인게 티나서 … 다른 시간 정지 하는 스킬이나 이펙트들 참고해서 다시")
// 시계 그림 대신 세계가 멈춘 것을 보여 준다:
//   종소리 파동이 훑고 지나간 자리의 색이 빠짐(CatTang/TimeField) → 튀어 오르던 유리 · 자갈 조각이 공중에 그대로 멈춤
//   → 끝나면 가운데부터 색이 돌아오며 멈췄던 조각이 떨어지고 바깥으로 튐. 판정은 PlayerController.TimeStopSkill
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatTang
{
    public sealed class TimeStopFx : MonoBehaviour
    {
        public const float Open = 0.38f, Close = 0.4f;
        static readonly int CenterId = Shader.PropertyToID("_Center"), RadiusId = Shader.PropertyToID("_Radius"), InnerId = Shader.PropertyToID("_Inner"),
            ReachId = Shader.PropertyToID("_Reach"), FadeId = Shader.PropertyToID("_Fade"), FlashId = Shader.PropertyToID("_Flash"), SettleId = Shader.PropertyToID("_Settle"),
            MotionId = Shader.PropertyToID("_Motion"), CatId = Shader.PropertyToID("_Cat"), AccentId = Shader.PropertyToID("_Accent"), TintId = Shader.PropertyToID("_Tint"), LeftId = Shader.PropertyToID("_Left");
        static readonly string[] BitMesh = { "fx_glass_0", "fx_glass_1", "fx_glass_2", "fx_shard_0", "fx_shard_1", "fx_shard_2" };
        static Material mat, harm;            // harm = 보스가 깐 정지장 (자홍 · 보라)
        bool hostile;

        class Bit { public Transform t; public MeshRenderer r; public Vector3 from, hang, fly, spin; public Quaternion rot; public float at, size, back; public Color tint; }

        readonly List<Bit> bits = new();
        MeshRenderer field;
        MaterialPropertyBlock block, bitBlock;
        float born, hold, reach;

        /// <summary>파동이 d(m)에 닿는 때(초)</summary>
        public static float WaveAt(float d, float reach) => Open * (1f - Mathf.Sqrt(Mathf.Clamp01(1f - d / Mathf.Max(0.1f, reach))));

        public static bool Spawn(Vector3 at, float reach, float hold, bool hostile = false)
        {
            if (!mat) mat = Resources.Load<Material>("FX/Mats/TimeField");
            if (!mat || !LightFx.Quad) return false;
            if (hostile && !harm)
            {
                harm = new Material(mat) { name = "TimeFieldHarm" };
                harm.SetColor("_Cold", new Color(.17f, .03f, .27f)); harm.SetColor("_Pale", new Color(.93f, .66f, 1f)); harm.SetColor("_Edge", new Color(1.5f, .32f, 1.05f));
                harm.SetFloat("_Band", 1f);
            }
            var go = new GameObject("TimeStopFx");
            var root = RunManager.Instance ? RunManager.Instance.StageRoot : null;
            if (root) go.transform.SetParent(root, true);
            go.transform.position = at;
            var f = go.AddComponent<TimeStopFx>();
            f.hostile = hostile; f.reach = reach; f.hold = Mathf.Max(hold, Open); f.born = Time.time;
            f.block = new MaterialPropertyBlock(); f.bitBlock = new MaterialPropertyBlock();
            var q = new GameObject("Field"); q.transform.SetParent(go.transform, false);
            q.AddComponent<MeshFilter>().sharedMesh = LightFx.Quad;
            f.field = q.AddComponent<MeshRenderer>();
            f.field.sharedMaterial = hostile ? harm : mat; f.field.shadowCastingMode = ShadowCastingMode.Off; f.field.receiveShadows = false;
            f.MakeBits();
            f.Apply(0f);
            return true;
        }

        void MakeBits()
        {
            if (!BossVolume.Mat) return;
            for (int i = 0; i < 54; i++)
            {
                var m = DashFx.M(BitMesh[i % BitMesh.Length]);
                if (!m) continue;
                float d = reach * Mathf.Sqrt(ActionFx.Range(0.04f, 0.92f));
                var dir = Quaternion.Euler(0, i * 137.5f + ActionFx.Range(-20, 20), 0) * Vector3.forward;
                var go = new GameObject("Bit"); go.transform.SetParent(transform, false); VividLayer.Set(go);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = BossVolume.Mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                bool glass = i % 6 < 3;
                bits.Add(new Bit
                {
                    t = go.transform, r = r, from = dir * d + Vector3.up * 0.05f,
                    hang = dir * (d + ActionFx.Range(0.2f, 0.8f)) + Vector3.up * ActionFx.Range(0.5f, 2.5f),
                    fly = dir * ActionFx.Range(2f, 5f) + Vector3.up * ActionFx.Range(0.5f, 2.5f),
                    spin = new Vector3(ActionFx.Range(-500, 500), ActionFx.Range(-500, 500), ActionFx.Range(-500, 500)),
                    rot = Quaternion.Euler(ActionFx.Range(0, 360), ActionFx.Range(0, 360), ActionFx.Range(0, 360)),
                    at = WaveAt(d, reach), back = Close * d / reach, size = (glass ? ActionFx.Range(0.42f, 0.85f) : ActionFx.Range(0.22f, 0.42f)) / Mathf.Max(0.05f, m.bounds.size.magnitude),
                    tint = glass ? new Color(0.75f, 0.92f, 1f) : hostile ? new Color(1f, 0.45f, 0.9f) : i % 2 == 0 ? new Color(1f, 0.84f, 0.5f) : new Color(0.5f, 0.6f, 0.8f),
                });
            }
        }

        void Update()
        {
            float t = Time.time - born;
            if (t > hold + Close + 0.35f) { Destroy(gameObject); return; }
            Apply(t);
        }

        void Apply(float t)
        {
            if (!field) return;
            var cam = Camera.main;
            float open = Mathf.Clamp01(t / Open), close = Mathf.Clamp01((t - hold) / Close);
            float r = reach * (1f - (1f - open) * (1f - open));
            field.enabled = cam && close < 1f;
            if (field.enabled)
            {
                field.transform.SetPositionAndRotation(transform.position + Vector3.up, cam.transform.rotation);
                field.transform.localScale = Vector3.one * (2f * (reach + 2.5f));
                block.SetVector(CenterId, transform.position);
                block.SetFloat(RadiusId, r); block.SetFloat(ReachId, reach);
                block.SetFloat(InnerId, close > 0 ? Mathf.Lerp(0.02f, reach + 0.6f, close * close * (3 - 2 * close)) : 0f);
                block.SetFloat(FadeId, Mathf.Clamp01(t / 0.05f) * (1f - Mathf.Clamp01((close - 0.85f) / 0.15f)));
                block.SetFloat(FlashId, Mathf.Clamp01(1f - (t - 0.05f) / 0.15f) * 0.85f * GameSettings.FlashScale);
                block.SetFloat(LeftId, hostile ? 1f - Mathf.Clamp01(t / hold) : 0f);
                block.SetFloat(SettleId, Mathf.SmoothStep(0, 1, (t - Open * 0.9f) / 0.18f));
                field.SetPropertyBlock(block);
            }
            foreach (var b in bits)
            {
                if (!b.r) continue;   // 스테이지를 나눠 지우는 동안 조각이 먼저 사라질 수 있음
                float a = t - b.at, z = t - hold - b.back;
                b.r.enabled = a > 0f && z < 0.45f;
                if (!b.r.enabled) continue;
                // 솟다가 0.16초에 뚝 멈춤 → 풀리면 바깥으로 튀며 떨어짐
                float u = Mathf.Clamp01(a / 0.16f); u = 1f - (1f - u) * (1f - u);
                var p = Vector3.Lerp(b.from, b.hang, u); var rot = b.rot * Quaternion.Euler(b.spin * (0.16f * u));
                float vis = 1f;
                if (z > 0f) { p += b.fly * z + Vector3.down * (9f * z * z); rot *= Quaternion.Euler(b.spin * z); vis = 1f - z / 0.45f; }
                p.y = Mathf.Max(p.y, 0.04f);
                b.t.localPosition = p; b.t.localRotation = rot; b.t.localScale = Vector3.one * b.size;
                bitBlock.SetVector(MotionId, new Vector4(9, 0, vis, 1f + 1.4f * Mathf.Exp(-a * 9f) + (z > 0 ? Mathf.Exp(-z * 9f) : 0)));
                bitBlock.SetVector(CatId, Vector4.zero); bitBlock.SetVector(AccentId, Vector4.zero); bitBlock.SetColor(TintId, b.tint);
                b.r.SetPropertyBlock(bitBlock);
            }
        }
    }
}
