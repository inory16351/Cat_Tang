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
    }
}