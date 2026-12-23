// 창업공모전 10분 발표용 인게임 촬영 (2026-12-17). 배치 모드:
//   Unity -batchmode -projectPath Game -executeMethod CatTang.EditorTools.PitchShots.Run -quit -logFile -
// 결과: docs/창업공모전/발표_10분_assets/ingame_*.png
// '티 타임'(1001)을 2시 칸에 두고 연산 순서만 바꾼 두 상태(+1 → ×2 = 6시 / ×2 → +1 = 5시)를 인벤토리 · 시간 조율 창 그대로 찍음.
// 저장 슬롯은 쓰지 않음 (Meta.TestRoot 전용 접두어, 끝나면 그대로 둠 — 읽기만 함)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CatTang.EditorTools
{
    public static class PitchShots
    {
        const string Out = "../docs/창업공모전/발표_10분_assets/";
        const int W = 1920, H = 1080;

        public static void Run()
        {
            try
            {
                Directory.CreateDirectory(Out);
                Meta.TestRoot = "cattang.zz_pitch1217.";
                Tables.Load();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var add = Tables.Ops[5001]; var mul = Tables.Ops[5007];
                Shot("ingame_inv_A", new[] { add, mul }, false);
                Shot("ingame_tune_A", new[] { add, mul }, true);
                Shot("ingame_tune_B", new[] { mul, add }, true);
                Shot("ingame_inv_B", new[] { mul, add }, false);
                Debug.Log("[PitchShots] done");
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Shot(string name, OpDef[] ops, bool tune)
        {
            var camGo = new GameObject("PitchCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.08f, 0.1f);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;

            var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(W, H);
            scaler.matchWidthOrHeight = 1f;

            var pgo = new GameObject("Player");
            var p = pgo.AddComponent<PlayerController>();
            Equip(p, ops);

            var inv = InventoryScreen.Open(cgo.transform, p);
            if (tune)
                typeof(InventoryScreen).GetMethod("OpenEnhance", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(inv, new object[] { SlotPlace.Cylinder, 2 });
            else
                inv.ShowTip(inv.GetComponentsInChildren<SlotWidget>().First(w => w.place == SlotPlace.Cylinder && w.index == 2));

            Canvas.ForceUpdateCanvases();
            cam.Render();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Out + name + ".png", tex.EncodeToPNG());
            Debug.Log("[PitchShots] " + name);

            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(cgo);
            UnityEngine.Object.DestroyImmediate(pgo);
            UnityEngine.Object.DestroyImmediate(camGo);
            rt.Release();
        }

        // 발표 화면용 장비: 2시 = 티 타임(연산 2개), 나머지 칸은 여러 특수탄 · 기본탄, 양손 총, 보관함에 연산 몇 개
        static void Equip(PlayerController p, OpDef[] teaOps)
        {
            var rev = p.rev;
            var basic = Tables.Bullets[1000];
            var picks = Tables.Bullets.Values.Where(b => b.Id != 1000 && b.Id != 1001).OrderBy(b => b.Id).ToList();
            int[] specialSlots = { 1, 4, 5, 7, 9, 10, 12 };
            for (int i = 1; i <= 12; i++) { rev.slots[i].bullet = basic; rev.slots[i].ops = new List<OpDef>(); }
            for (int k = 0; k < specialSlots.Length && k < picks.Count; k++) rev.slots[specialSlots[k]].bullet = picks[k * 3 % picks.Count];
            rev.slots[2].bullet = Tables.Bullets[1001];
            rev.slots[2].ops = new List<OpDef>(teaOps);
            var guns = Tables.Guns.Values.OrderBy(g => g.Id).ToList();
            rev.rightGun = guns[0];
            rev.leftGun = guns[Math.Min(1, guns.Count - 1)];
            int s = 0;
            foreach (var id in new[] { 5002, 5004, 5008, 5009 }) p.inv.storage[s++] = Item.Of(Tables.Ops[id]);
            p.inv.storage[s++] = Item.Of(picks[5 % picks.Count]);
            p.inv.gold = 244;
        }
    }
}
