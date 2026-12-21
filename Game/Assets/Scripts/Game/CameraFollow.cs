// 탑뷰 카메라: 플레이어를 부드럽게 따라가고 조준 방향으로 살짝 앞을 보여 줌
using UnityEngine;

namespace CatTang
{
    [DefaultExecutionOrder(10)] // Apply combat cues after default-order LateUpdate effects.
    public class CameraFollow : MonoBehaviour
    {
        public Vector3 offset = new Vector3(0, 17f, -11f);
        public float smooth = 8f;
        static float shake, shakeUntil, zoom = 1f, zoomTarget = 1f;
        static Vector3? focus;
        float impactZoom, impactReleaseAt, impactReturnTime;
        Vector3 impactOffset, impactPosition;
        /// <summary>보스 등장 연출 등이 카메라를 직접 잡는 동안 따라가기 멈춤</summary>
        public static bool Hold;

        /// <summary>지금 따라가기가 놓을 카메라 자리 (연출이 끝날 때 여기로 돌아옴)</summary>
        public static bool GetFollowPose(out Vector3 pos, out Quaternion rot)
        {
            var p = PlayerController.Instance;
            var c = FindFirstObjectByType<CameraFollow>();
            pos = default; rot = Quaternion.identity;
            if (!p || !c) return false;
            var look = focus ?? p.transform.position;
            pos = look + c.offset * zoom;
            rot = Quaternion.LookRotation(look + Vector3.up * 0.5f - pos, Vector3.up);
            return true;
        }                                        // 연출: 플레이어 대신 이 자리를 봄 (마을 다리 이어짐 등)

        /// <summary>플레이어 대신 한 자리를 비춤 (null = 다시 플레이어). zoom = 그동안 거리 배율 (0이면 그대로)</summary>
        public static void FocusOn(Vector3? at, float zoomMul) { focus = at; if (zoomMul > 0) zoomTarget = zoomMul; else zoomTarget = 1f; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { focus = null; zoom = zoomTarget = 1f; Hold = false; }       // 도메인 리로드를 꺼 둬서 플레이 사이에 남지 않게

        /// <summary>카메라 당기기 (1 = 기본, 0.5 = 절반 거리). 궁극기 연출용</summary>
        public static void Zoom(float target) => zoomTarget = target;
        /// <summary>바로 그 거리로 (보간 없이)</summary>
        public static void SnapZoom(float z) { zoom = zoomTarget = z; foreach (var c in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None)) c.Snap(); }
        void Snap()
        {
            var p = PlayerController.Instance;
            if (!p) return;
            impactOffset = Vector3.zero;
            transform.position = p.transform.position + offset * zoom;
        }

        public void ImpactZoom(float amount, float holdTime, float returnTime)
        {
            if (Hold || !isActiveAndEnabled || amount <= 0f || returnTime <= 0f) return;
            float now = Time.unscaledTime;
            if (amount < ImpactZoomAt(now)) return;
            impactZoom = amount;
            impactReleaseAt = now + holdTime;
            impactReturnTime = returnTime;
        }

        float ImpactZoomAt(float now) => impactZoom > 0f
            ? impactZoom * (1f - Mathf.SmoothStep(0f, 1f, (now - impactReleaseAt) / impactReturnTime))
            : 0f;

        Vector3 FollowPosition()
        {
            Vector3 current = transform.position;
            // A cutscene may have replaced the position since the last follow update.
            return current == impactPosition ? current - impactOffset : current;
        }

        void OnDisable() => ClearImpactZoom();

        void ClearImpactZoom()
        {
            if (impactOffset != Vector3.zero) transform.position = FollowPosition();
            impactOffset = Vector3.zero;
            impactZoom = 0f;
        }

        /// <summary>화면 흔들림 (세기, 0.15초)</summary>
        public static void Shake(float amount) { amount *= GameSettings.ShakeScale;   // 환경설정 흔들림 세기 (2026-11-26)
            shake = Mathf.Max(amount, Time.unscaledTime < shakeUntil ? shake : 0); shakeUntil = Time.unscaledTime + 0.15f; }

        // 녹화(captureDeltaTime) 중엔 고정 간격
        static float Dt => Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;

        void LateUpdate()
        {
            var p = PlayerController.Instance;
            if (!p || Hold)
            {
                ClearImpactZoom();
                return;
            }
            zoom = Mathf.Lerp(zoom, zoomTarget, 1 - Mathf.Exp(-10f * Dt));
            var look = focus ?? p.transform.position;
            var target = look + offset * zoom;
            var position = Vector3.Lerp(FollowPosition(), target, 1 - Mathf.Exp(-(focus.HasValue ? 3f : smooth) * Dt));
            transform.rotation = Quaternion.LookRotation(look + Vector3.up * 0.5f - target, Vector3.up);
            if (Time.unscaledTime < shakeUntil) position += Random.insideUnitSphere * shake;
            impactOffset = transform.forward * (offset.magnitude * zoom * ImpactZoomAt(Time.unscaledTime));
            impactPosition = position + impactOffset;
            transform.position = impactPosition;
        }
    }
}
