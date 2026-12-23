// 움직이지 않는 장식(바닥 조각 등) 묶기 (2026-12-24 최적화): 같은 재질끼리 메시 하나로 합쳐 그리는 횟수를 줄임
//   - 조각마다 본체 · 외곽선 · 깊이 · 그림자를 따로 그리던 것을 재질당 한 번으로
//   - 메시를 읽을 수 있어야 함 (모델 가져오기 설정 Read/Write). 못 읽는 조각은 원래대로 둠
//   - 부서지거나 움직이는 것(통 · 상자 · 문)에는 쓰지 않음
using System.Collections.Generic;
using UnityEngine;

namespace CatTang
{
    public static class StaticMerge
    {
        /// <summary>holder 아래 조각들을 재질별로 합침. shadows = 합친 것이 그림자를 드리울지</summary>
        public static void Merge(Transform holder, bool shadows)
        {
            if (!holder) return;
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var done = new List<MeshRenderer>();
            var inv = holder.worldToLocalMatrix;
            foreach (var mf in holder.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (!mesh || !mesh.isReadable || !mf.TryGetComponent<MeshRenderer>(out var mr) || !mr.enabled || mr.HasPropertyBlock()) continue;
                var mats = mr.sharedMaterials;
                var m = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < mesh.subMeshCount && i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    if (!groups.TryGetValue(mats[i], out var l)) groups[mats[i]] = l = new List<CombineInstance>();
                    l.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = m });
                }
                done.Add(mr);
            }
            if (done.Count < 2) return;
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = "Merged", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true, false);
                mesh.UploadMeshData(true);
                var go = new GameObject("Merged");
                go.layer = holder.gameObject.layer;
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = kv.Key;
                r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<OwnedMesh>().mesh = mesh;
            }
            foreach (var r in done) if (r) Object.Destroy(r.gameObject.GetComponentsInChildren<Component>().Length > 3 ? r : r.gameObject);
        }

        /// <summary>합친 메시는 방이 사라질 때 같이 지움</summary>
        sealed class OwnedMesh : MonoBehaviour
        {
            public Mesh mesh;
            void OnDestroy() { if (mesh) Destroy(mesh); }
        }
    }
}
