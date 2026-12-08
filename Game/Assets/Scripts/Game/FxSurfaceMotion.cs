using UnityEngine;

namespace CatTang
{
    // 메시 이름으로 공통 표현을 고름. 색을 바꾼 프리팹과 런타임 탄 색에도 같은 결을 적용한다.
    // 별도 재질 생성 / 프레임별 메시 생성 없이 MPB만 사용한다.
    public static class FxSurfaceMotion
    {
        public static bool Enabled = true;
        static readonly int FlowId = Shader.PropertyToID("_SurfaceFlow");
        static readonly int TimeId = Shader.PropertyToID("_SurfaceTime");
        static readonly int AgeId = Shader.PropertyToID("_SurfaceAge");

        public static Vector4 Profile(Mesh mesh, FxMesh.Kind kind)
        {
            if (!mesh) return Vector4.zero;
            string n = mesh.name;
            var b = mesh.bounds;
            if (n == "fx_n_flamecrown" || n == "fx_n_crownbase" || n == "fx_n_flametrail" || n == "fx_flow_crown" || n == "fx_flow_wisp")
                return new Vector4(1, 0, Mathf.Max(0.1f, b.max.y), Mathf.Max(b.extents.x, b.extents.z));
            if (n == "fx_n_shockring" || n == "fx_flow_wave_xz" || n == "fx_flow_base")
                return new Vector4(2, 0, 1, Mathf.Max(b.extents.x, b.extents.z));
            if (kind == FxMesh.Kind.Ring && (n == "fx_ring" || n == "fx_n_torus" || n == "fx_flow_wave_xy" || n == "fx_flow_ring_xy"))
                return new Vector4(2, 1, 1, Mathf.Max(b.extents.x, b.extents.y));
            return Vector4.zero;
        }

        public static void Apply(MaterialPropertyBlock block, Vector4 profile, float age, float seconds)
        {
            block.SetVector(FlowId, Enabled ? profile : Vector4.zero);
            block.SetFloat(AgeId, Mathf.Clamp01(age));
            block.SetFloat(TimeId, Mathf.Max(0, seconds));
        }
    }
}
