// 보스 · 몹 투박한 이펙트 다듬기 (2026-12-09, 시안 Art/tools/specs/fx_boss_polish_1209_concept.jpg)
// 맨 도형(원기둥 원판 · 구)을 블렌더 메시(Art/tools/blender_fx_boss_polish.py) + CatTang/StylizedVfx 겉모습으로 바꿈
//  - 바닥 장판(녹은 웅덩이 · 불씨 장판): fx_melt_puddle 판 위에 흐르는 결 · 가장자리 모래처럼 흩어짐 (taperV)
//  - 석탄 덩이: fx_coal_chunk (돌 + 불씨 균열 두 재질)
using UnityEngine;

namespace CatTang
{
    static class BossPolishFx
    {
        public const string PuddleMesh = "fx_melt_puddle", PlanarMesh = "fx_floor_planar", GearMesh = "fx_melt_gear", HandMesh = "fx_melt_hand", CoalMesh = "fx_coal_chunk";

        /// <summary>장판 몸: 시간 내내 붙들어 두고(hold) 끝날 때 Release로 흩어짐. 크기는 부르는 쪽이 transform으로 다룸</summary>
        public static StylizedFx Floor(Vector3 at, float radius, float life, StylizedFx.Look look, float height = 0.03f, float spin = 0f, bool planar = false)
        {
            var mesh = DashFx.M(planar ? PlanarMesh : PuddleMesh) ?? DashFx.M(PuddleMesh);
            if (!mesh) return null;
            var size = new Vector3(radius, 1f, radius);
            return StylizedFx.Spawn(mesh, new Vector3(at.x, at.y + height, at.z), Quaternion.Euler(0, Random.Range(0f, 360f), 0),
                size, size, 0.45f, look, spin, life + 1f, 0.02f);
        }

        /// <summary>녹은 액체 겉모습: 밝은 심지 → 몸색 → 짙은 테 → 잉크 테두리, 바깥으로 천천히 흐르는 동심 결 (덮는 장판)</summary>
        public static StylizedFx.Look Melt(Color c)
        {
            var look = StylizedFx.Gold.With(pattern: 0, scale: new Vector2(2.6f, 7.5f), scroll: new Vector2(0.12f, -0.32f), taperV: 0.11f, opacity: 0.94f);   // V는 가운데 0.5 → 테 1이라 taperV 0.11 = 바깥 22%만 모래처럼 깎임
            look.core = Color.Lerp(c, new Color(1f, 0.95f, 0.6f), 0.5f) * 1.25f;
            look.mid = c * 1.0f;
            look.edge = new Color(c.r * 0.72f, c.g * 0.5f, c.b * 0.3f);
            look.ink = new Color(c.r * 0.16f, c.g * 0.12f, c.b * 0.1f, 1f);
            look.band1 = 0.64f; look.band2 = 0.4f;
            return look;
        }

        /// <summary>장판 위에 겹치는 반짝이는 모래 알갱이 (더해지는 빛, 잘게)</summary>
        public static StylizedFx.Look Grains(Color c)
        {
            // 잘고 높은 노이즈 봉우리만 남김 = 흩뿌린 알갱이 (보로노이는 금 간 유리처럼 보여 안 씀)
            var look = StylizedFx.Gold.With(pattern: 0, scale: new Vector2(34f, 68f), scroll: new Vector2(0.04f, -0.25f), taperV: 0.06f, opacity: 0f);
            look.core = Color.Lerp(c, Color.white, 0.5f) * 1.4f;
            look.mid = c * 0.75f;
            look.edge = c * 0.3f;
            look.band1 = 0.74f; look.band2 = 0.68f;
            return look;
        }

        public static readonly Color Charcoal = new(0.11f, 0.1f, 0.11f);
        /// <summary>숯 바닥: 짙은 회흑 덮개</summary>
        public static StylizedFx.Look Ash()
        {
            var look = StylizedFx.Gold.With(pattern: 0, scale: new Vector2(5f, 10f), scroll: Vector2.zero, taperV: 0.12f, opacity: 0.96f);
            look.core = new Color(0.3f, 0.26f, 0.25f); look.mid = new Color(0.16f, 0.14f, 0.15f);
            look.edge = new Color(0.08f, 0.07f, 0.08f); look.ink = new Color(0.02f, 0.015f, 0.02f, 1f);
            look.band1 = 0.62f; look.band2 = 0.4f;
            return look;
        }
        /// <summary>숯 이음매로 비치는 불씨 (보로노이 금 = 갈라진 틈, 더해지는 빛)</summary>
        public static StylizedFx.Look EmberSeams()
        {
            var look = StylizedFx.Gold.With(pattern: 1, scale: new Vector2(3.4f, 3.4f), scroll: new Vector2(0f, -0.04f), taperV: 0f, opacity: 0f);   // 평면 UV 판(fx_floor_planar)에 씀
            look.core = new Color(3.2f, 1.9f, 0.6f); look.mid = new Color(2.2f, 0.55f, 0.1f); look.edge = new Color(0.16f, 0.025f, 0.005f);   // 틈 바깥은 거의 안 더해짐 = 숯 그대로
            look.band1 = 0.76f; look.band2 = 0.64f;
            return look;
        }
        /// <summary>작은 불꽃 혀 (위로 흐르는 결)</summary>
        public static StylizedFx.Look Flame()
        {
            var look = StylizedFx.BlastRed.With(scale: new Vector2(2f, 5f), scroll: new Vector2(0f, -4.5f), opacity: 0f, taperV: 0.25f);
            look.core = new Color(3.2f, 2.4f, 1.1f); look.mid = new Color(2.6f, 0.9f, 0.15f); look.edge = new Color(0.9f, 0.18f, 0.04f);
            return look;
        }

        static Material rockMat, emberMat;
        /// <summary>석탄 덩이 하나 (돌 + 불씨 균열). 충돌체 없음</summary>
        public static GameObject Coal(string name, float size, bool glowing = true)
        {
            var mesh = DashFx.M(CoalMesh);
            if (!mesh) return null;
            if (!rockMat) rockMat = RoomBuilder.Mat(new Color(0.14f, 0.13f, 0.15f), 3f);
            if (!emberMat)
            {
                emberMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                emberMat.SetColor("_BaseColor", new Color(2.3f, 0.62f, 0.1f));
            }
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            // FBX 재질 순서는 믿지 않음: 면이 적은 쪽 = 불씨 균열
            if (mesh.subMeshCount > 1)
            {
                bool firstIsEmber = mesh.GetSubMesh(0).indexCount < mesh.GetSubMesh(1).indexCount;
                var ember = glowing ? emberMat : rockMat;
                mr.sharedMaterials = firstIsEmber ? new[] { ember, rockMat } : new[] { rockMat, ember };
            }
            else mr.sharedMaterials = new[] { rockMat };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            go.transform.localScale = Vector3.one * size;
            go.transform.rotation = Random.rotation;
            return go;
        }

        /// <summary>장판에 반쯤 잠긴 장식 (톱니 · 시계바늘): 외곽선 툰 재질</summary>
        public static GameObject Prop(string mesh, Transform parent, Vector3 local, Quaternion rot, float size, Color c)
        {
            var m = DashFx.M(mesh);
            if (!m) return null;
            var go = new GameObject(mesh);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local; go.transform.localRotation = rot; go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = RoomBuilder.Mat(c, 2f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>장판 테두리 둘레에서 모래 · 재가 흩어짐 (사라질 때 도형이 흩어지는 자리에서 이어지게)</summary>
        public static void RimDust(Vector3 at, float radius, Color c, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var d = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * radius * Random.Range(0.55f, 0.95f);
                FxBurst.Spawn(at + d + Vector3.up * 0.15f, radius * 0.45f, FxBurst.Kind.Dust, c);
            }
        }
    }
}
