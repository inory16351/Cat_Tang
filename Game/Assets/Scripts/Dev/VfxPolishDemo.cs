// Actual Run-scene comparison. One effect per play session; editor stops as soon as frames are saved.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatTang.Dev
{
    public class VfxPolishDemo : MonoBehaviour
    {
        public static bool Busy;
        bool oldMotion, oldAccents, oldWaves;
        int oldFps, oldVsync;
        readonly List<Enemy> foes = new();

        public static void Compare(string folder, string effect)
        {
            if (Busy || !PlayerController.Instance) return;
            var host = new GameObject("VfxPolishDemo").AddComponent<VfxPolishDemo>();
            host.StartCoroutine(host.Run(folder, effect));
        }

        IEnumerator Run(string folder, string effect)
        {
            Busy = true;
            oldMotion = FxSurfaceMotion.Enabled; oldAccents = CombatAccentFx.Enabled;
            oldWaves = RunManager.DevNoWaves;
            oldFps = Application.targetFrameRate; oldVsync = QualitySettings.vSyncCount;
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0; RunManager.DevNoWaves = true;
            var p = PlayerController.Instance;
            p.health.invulnerable = true;
            foreach (var e in new List<Enemy>(Enemy.All)) if (e) Destroy(e.gameObject);
            yield return new WaitForSeconds(0.7f);
            var at = p.transform.position + Vector3.forward * 3.5f;
            if (RunManager.Instance) at = RunManager.Instance.ClampToRoom(at, 5f);
            p.Teleport(at - Vector3.forward * 2.5f);
            foreach (var offset in new[] { new Vector3(-1.8f,0,0.4f), new Vector3(1.7f,0,1.2f), new Vector3(0,0,2) })
            {
                var e = EnemyFactory.Outlaw(at + offset, RunManager.Instance ? RunManager.Instance.Chapter : null);
                if (!e) continue;
                e.health.maxHp = e.health.hp = 99999; e.health.ApplyStun(60); foes.Add(e);
            }
            yield return new WaitForSeconds(0.6f);
            // Fixed local time and random seed, same positions and camera in each pass.
            foreach (bool improved in new[] { false, true })
            {
                FxSurfaceMotion.Enabled = improved; CombatAccentFx.Enabled = improved;
                Random.InitState(8821);
                FxRecorder.Record(System.IO.Path.Combine(folder, improved ? "after" : "before"), 66, 30,
                    () => FxEffect.Spawn(effect, at, Quaternion.identity), 3);
                while (FxRecorder.Busy) yield return null;
                yield return new WaitForSeconds(0.35f);
            }
            Debug.Log("VfxPolishDemo DONE " + effect);
            Destroy(gameObject);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void OnDestroy()
        {
            foreach (var e in foes) if (e) Destroy(e.gameObject);
            FxSurfaceMotion.Enabled = oldMotion; CombatAccentFx.Enabled = oldAccents; RunManager.DevNoWaves = oldWaves;
            Application.targetFrameRate = oldFps; QualitySettings.vSyncCount = oldVsync;
            Busy = false;
        }
    }
}
