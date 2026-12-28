// 무기 쥔 모양 점검 (BossFxRecorder -fxGrip): 적 하나를 따라다니는 가까운 카메라 두 대(옆 앞 · 위)와 수치.
// 결과: <폴더>/g_000.jpg (왼쪽 = 비스듬한 앞, 오른쪽 = 위에서) + grip.csv
//   무기, 프레임, 오른손↔자루(m), 왼손↔자루(m, 양손 무기만), 오른손목 꺾임, 왼손목 꺾임, 끝 속도, 날 방향 · 진행 방향(+1 = 날이 앞장 · −1 = 등으로 침)
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CatTang.Dev
{
    public class GripProbe
    {
        public static bool On;
        class W { public Transform t, hand, hand2, fore, fore2; public Vector3 axis, blade, fist, fist2, last, along, along2; public float len, side; public string name; public bool any; }
        readonly List<W> ws = new(); readonly Enemy e; readonly string dir; readonly Camera cam; readonly StringBuilder csv = new("weapon,frame,gapR,gapL,wristR,wristL,speed,lead\n");
        readonly Vector3 facing; readonly float size; readonly Texture2D tex; readonly RenderTexture rt; int n, step;

        public GripProbe(Enemy e, string dir)
        {
            this.e = e; this.dir = dir;
            cam = new GameObject("GripCam").AddComponent<Camera>(); cam.enabled = false;
            if (Camera.main) { cam.CopyFrom(Camera.main); Camera.main.cullingMask = 0; }      // 본 화면은 안 쓰므로 그리지 않음 (녹화 시간)
            cam.orthographic = false; cam.fieldOfView = 24; cam.nearClipPlane = 0.3f;
            facing = Effects.Flat(e.transform.forward).normalized;
            var an = e.GetComponentInChildren<Animator>();
            var b = new Bounds(e.transform.position, Vector3.one); foreach (var r in e.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled) b.Encapsulate(r.bounds);
            size = Mathf.Max(2.2f, b.size.y);
            rt = new RenderTexture(440, 440, 24, RenderTextureFormat.ARGB32); tex = new Texture2D(880, 440, TextureFormat.RGB24, false);
            var near = new Bounds(e.transform.position + Vector3.up * 1.5f, Vector3.one * 2f);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.enabled && r is not MeshRenderer && !r.transform.IsChildOf(e.transform) && r.bounds.Intersects(near)) { string path = r.name; for (var t = r.transform.parent; t; t = t.parent) path = t.name + "/" + path; Debug.Log($"[Grip] 곁의 그림 {r.GetType().Name} {path} {r.transform.position}"); }
            if (!an || !an.isHuman) return;
            foreach (var t in e.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("Weapon_")))
            {
                var pts = new List<Vector3>();
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh && mf.sharedMesh.isReadable) foreach (var v in mf.sharedMesh.vertices) pts.Add(t.InverseTransformPoint(mf.transform.TransformPoint(v)));
                if (pts.Count == 0) continue;
                var bb = new Bounds(pts[0], Vector3.zero); foreach (var p in pts) bb.Encapsulate(p);
                var s = bb.size; int l = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
                var w = new W { t = t, name = t.name.Substring(7) };
                w.axis = Vector3.zero; w.axis[l] = bb.center[l] >= 0 ? 1 : -1; w.len = Mathf.Abs(bb.center[l]) + s[l] / 2;
                var far = pts.Where(p => Vector3.Dot(p, w.axis) > w.len * 0.55f).ToList(); var mid = Vector3.zero; foreach (var p in far) mid += p; mid /= Mathf.Max(1, far.Count);
                w.blade = Vector3.ProjectOnPlane(mid, w.axis); w.side = w.blade.magnitude / w.len;
                var rh = an.GetBoneTransform(HumanBodyBones.RightHand); var lh = an.GetBoneTransform(HumanBodyBones.LeftHand);
                var srig = e.GetComponent<WeaponSwingRig>();
                bool right = t.IsChildOf(rh) || !t.IsChildOf(lh) && (!srig || srig.rightHand);
                w.hand = right ? rh : lh; w.hand2 = srig && srig.weapon == t && srig.twoHand ? right ? lh : rh : null;
                w.fore = an.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm); w.fore2 = an.GetBoneTransform(right ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                w.fist = Fist(w.hand); w.along = Along(w.hand, w.fore); if (w.hand2) { w.fist2 = Fist(w.hand2); w.along2 = Along(w.hand2, w.fore2); }
                ws.Add(w);
            }
        }

        /// <summary>손 뼈 기준 주먹 가운데 (그 손에 묶인 정점의 평균)</summary>
        Vector3 Fist(Transform hand)
        {
            foreach (var s in e.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!s.sharedMesh || !s.sharedMesh.isReadable || !s.enabled) continue;
                int h = System.Array.IndexOf(s.bones, hand); if (h < 0) continue;
                var bw = s.sharedMesh.boneWeights; var v = s.sharedMesh.vertices; var bp = s.sharedMesh.bindposes[h]; var sum = Vector3.zero; int c = 0;
                for (int i = 0; i < v.Length; i++) if (bw[i].boneIndex0 == h && bw[i].weight0 > 0.9f) { sum += bp.MultiplyPoint3x4(v[i]); c++; }
                if (c > 20) return sum / c;
            }
            return Vector3.zero;
        }

        /// <summary>손 뼈 기준, 모델을 묶은 자세에서 팔뚝이 뻗은 방향 (이 방향과 지금 팔뚝이 이루는 각 = 손목 꺾임)</summary>
        Vector3 Along(Transform hand, Transform fore)
        {
            foreach (var s in e.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!s.sharedMesh || !s.enabled) continue; int h = System.Array.IndexOf(s.bones, hand), f = System.Array.IndexOf(s.bones, fore); if (h < 0 || f < 0) continue;
                var bp = s.sharedMesh.bindposes; return -bp[h].MultiplyPoint3x4(bp[f].inverse.GetColumn(3)).normalized;
            }
            return Vector3.zero;
        }

        public void Step(float dt)
        {
            if (!e) return;
            foreach (var o in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) if (o && o != e && !o.GetComponent<BossBrain>()) Object.Destroy(o.gameObject);   // 곁의 하수인은 가리므로 치움
            bool fast = false;
            foreach (var w in ws)
            {
                if (!w.t || !w.hand) continue;
                var ax = w.t.TransformDirection(w.axis).normalized; var tip = w.t.TransformPoint(w.axis * w.len);
                float Gap(Transform h, Vector3 f) { var d = h.TransformPoint(f) - w.t.position; return Vector3.ProjectOnPlane(d, ax).magnitude; }
                float Bend(Transform h, Transform f, Vector3 al) => al == Vector3.zero ? -1 : Vector3.Angle(h.rotation * al, h.position - f.position);
                var vel = w.any ? (tip - w.last) / dt : Vector3.zero; w.last = tip; w.any = true;
                var side = Vector3.ProjectOnPlane(vel, ax);
                float lead = w.side > 0.06f && vel.magnitude > 9f ? Vector3.Dot(side.normalized, w.t.TransformDirection(w.blade).normalized) : float.NaN;
                if (vel.magnitude > 14f) fast = true;
                csv.Append($"{w.name},{n},{Gap(w.hand, w.fist):0.00},{(w.hand2 ? Gap(w.hand2, w.fist2) : float.NaN):0.00},{Bend(w.hand, w.fore, w.along):0},{(w.hand2 ? Bend(w.hand2, w.fore2, w.along2) : float.NaN):0},{vel.magnitude:0.0},{lead:0.00}\n");
            }
            if (step++ % 3 != 0 && !fast) { n++; return; }                      // 느린 동안은 세 장에 한 장만
            var c = e.transform.position + Vector3.up * size * 0.5f; var rt0 = RenderTexture.active;
            var right = Vector3.Cross(Vector3.up, facing);
            Shot(c, facing + right * 0.75f + Vector3.up * 0.55f, 0); Shot(c, facing * 0.35f + Vector3.up * 1.6f, 440);
            RenderTexture.active = rt0; tex.Apply();
            File.WriteAllText(Path.Combine(dir, "grip.csv"), csv.ToString());
            File.WriteAllBytes(Path.Combine(dir, $"g_{n++:000}.jpg"), tex.EncodeToJPG(85));
        }
        void Shot(Vector3 c, Vector3 from, int x)
        {
            cam.transform.position = c + from.normalized * size * (x == 0 ? 3.6f : 4.6f); cam.transform.LookAt(c); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 440, 440), x, 0, false);
        }
        public void End() { File.WriteAllText(Path.Combine(dir, "grip.csv"), csv.ToString()); if (cam) Object.Destroy(cam.gameObject); }
    }
}
