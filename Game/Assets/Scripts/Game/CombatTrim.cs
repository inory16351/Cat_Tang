using UnityEngine;

namespace CatTang
{
    // Blender 장식은 각 원본 스킨의 바인드 포즈에 맞춰 제작한다.
    // 생성 시 한 번만 뼈 좌표계로 옮기므로 풀, 공격 동작, 사망 시에도 같은 계층을 따른다.
    internal static class CombatTrim
    {
        const string Folder = "CombatTrim/";
        static Material enamel;

        public static void Attach(Transform model, string key, bool elite)
        {
            string piece = key switch
            {
                "Ch1_Outlaw" => "Outlaw",
                "Ch1_Bomber" => "Bomber",
                "Ch1_Brute" => "Brute",
                "Ch3_Knight" when elite => "Knight",
                "Ch3_Shooter" when elite => "Shooter",
                "Ch3_Mage" when elite => "Mage",
                "Ch3_Blade" when elite => "Blade",
                "Ch3_Trickster" when elite => "Trickster",
                _ => null
            };
            if (piece == null || !model) return;

            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin || !skin.sharedMesh) return;
            // 1장 장식(등의 톱니 · 어깨 시계 · 머리 테)은 옛 Tripo 모델용. 블렌더로 다시 만든 모델에는 이미 들어 있음 (2026-12-28)
            if (key.StartsWith("Ch1") && skin.sharedMesh.name.EndsWith("_Blender")) return;
            var src = Resources.Load<GameObject>(Folder + piece);
            var filter = src ? src.GetComponentInChildren<MeshFilter>(true) : null;
            if (!enamel) enamel = Resources.Load<Material>(Folder + "EnamelToon");
            if (!filter || !filter.sharedMesh || !enamel) return;

            var bones = skin.bones;
            var binds = skin.sharedMesh.bindposes;
            int bone = -1;
            float nearest = float.PositiveInfinity;
            // 방패가 달린 손은 FBX의 좌우 축 변환을 고려해 바인드 위치로 찾는다.
            string socket = piece == "Bomber" || piece == "Trickster" ? "Head" : "Spine2";
            for (int i = 0; i < bones.Length && i < binds.Length; ++i)
            {
                if (!bones[i]) continue;
                var name = bones[i].name;
                if (piece == "Knight")
                {
                    if (name != "mixamorig:LeftHand" && name != "mixamorig:RightHand") continue;
                    var wrist = binds[i].inverse.MultiplyPoint3x4(Vector3.zero);
                    float dist = (filter.sharedMesh.bounds.center - wrist).sqrMagnitude;
                    if (dist < nearest) { nearest = dist; bone = i; }
                }
                else if (name == "mixamorig:" + socket) { bone = i; break; }
            }
            if (bone < 0) return;
            var mirror = piece == "Knight" ? model.Find("Mirror") : null;
            if (mirror) { OnMirror(mirror, model, skin, filter.sharedMesh, bones, binds); return; }
            var bind = binds[bone];
            var go = new GameObject("Trim_" + piece, typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = skin.gameObject.layer;
            go.transform.SetParent(bones[bone], false);
            go.transform.SetLocalPositionAndRotation(bind.MultiplyPoint3x4(Vector3.zero), bind.rotation);
            go.transform.localScale = bind.lossyScale;
            go.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = enamel;
            renderer.shadowCastingMode = skin.shadowCastingMode;
            renderer.renderingLayerMask = skin.renderingLayerMask;
        }

        /// <summary>기사 방패가 따로 서 있는 모델: 장식(왕관 모양 수정)을 방패 윗변에 얹고, 원래 메시의 앞 · 위를 방패의 앞 · 위로 돌려 붙임</summary>
        static void OnMirror(Transform mirror, Transform model, SkinnedMeshRenderer skin, Mesh mesh, Transform[] bones, Matrix4x4[] binds)
        {
            int Find(string n) { for (int i = 0; i < bones.Length; i++) if (bones[i] && bones[i].name == "mixamorig:" + n) return i; return -1; }
            int hips = Find("Hips"), head = Find("Head"), la = Find("LeftArm"), ra = Find("RightArm");
            if (hips < 0 || head < 0 || la < 0 || ra < 0) return;
            Vector3 At(int i) => binds[i].inverse.GetColumn(3);
            static Vector3 Axis(Vector3 v) { int k = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? (Mathf.Abs(v.x) > Mathf.Abs(v.z) ? 0 : 2) : (Mathf.Abs(v.y) > Mathf.Abs(v.z) ? 1 : 2); var q = Vector3.zero; q[k] = Mathf.Sign(v[k]); return q; }
            Vector3 up = Axis(At(head) - At(hips)), right = Axis(At(ra) - At(la));
            var rot = Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(right, up), up));
            float size = bones[hips].lossyScale.x * binds[hips].lossyScale.x / model.lossyScale.x;
            var go = new GameObject("Trim_Knight", typeof(MeshFilter), typeof(MeshRenderer)) { layer = skin.gameObject.layer };
            go.transform.SetParent(mirror, false);
            var shield = mirror.GetComponent<MeshFilter>().sharedMesh.bounds;
            float tall = Mathf.Abs(Vector3.Dot(mesh.bounds.extents, up)) * size;
            go.transform.SetLocalPositionAndRotation(rot * (-mesh.bounds.center * size) + new Vector3(shield.center.x, shield.max.y - shield.size.y * 0.06f + tall * 0.35f, shield.center.z), rot);
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = enamel; r.shadowCastingMode = skin.shadowCastingMode; r.renderingLayerMask = skin.renderingLayerMask;
        }
    }
}