// 가독성 개선 검수 촬영 (2026-12-18: 텔레그래프 점멸 · 깨짐, 채도, 행동 피드백). 배치 모드:
//   Unity -batchmode -projectPath Game -executeMethod CatTang.EditorTools.ReadabilityShots.Run -shotTag before -quit
// 결과: Art/compare/readability_20261218/{장}_{tag}.png
// Run 씬(조명 · 카메라 그대로)에 그 장 전투 방을 짓고, 게임 카메라 자리(고양이 + (0,17,-11), FOV 40)에서 찍는다.
// 예고는 Update가 안 도니 Redraw(k)를 직접 불러 진행도를 맞춤. 실행 중 쓰는 설정(전투 색 보정 · 발밑 고리)은
// 있으면 리플렉션으로 같은 함수를 불러 게임과 같게 만든다 → 같은 스크립트로 전 · 후를 찍음.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CatTang.EditorTools
{
    public static class ReadabilityShots
    {
        const string Out = "../Art/compare/readability_20261218/";
        static string tag = "shot";
        static readonly Assembly Game = typeof(Telegraph).Assembly;

        public static void Run()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-shotTag");
                if (i >= 0 && i + 1 < args.Length) tag = args[i + 1];
                Directory.CreateDirectory(Out);
                Tables.Load();
                foreach (var (ch, boss, minions) in new[]
                {
                    (1, "Ch1_Boss", new[] { "Ch1_Outlaw", "Ch1_Brute", "Ch1_Bomber" }),
                    (3, "Ch3_MidBoss", new[] { "Ch3_Knight", "Ch3_Mage", "Ch3_Blade" }),
                    (5, "Ch5_Boss", new[] { "Ch5_Gunner", "Ch5_Caster", "Ch5_Giant" }),
                })
                    Shoot(ch, boss, minions);
                // -ch3colors: 3장 위험 · 조준 색 후보 비교 (2026-12-18 사용자: 3장 위험 색 바꾸기)
                if (Array.IndexOf(args, "-ch3colors") >= 0)
                {
                    string baseTag = tag;
                    foreach (var (name, danger, aim) in new[]
                    {
                        ("A_vermilion", new Color(1f, 0.3f, 0.04f), new Color(0.9f, 0.08f, 0.32f)),
                        ("B_red", new Color(0.95f, 0.04f, 0.08f), new Color(1f, 0.55f, 0.08f)),
                        ("C_orange", new Color(1f, 0.5f, 0f), new Color(0.9f, 0.08f, 0.32f)),
                        ("D_plum", new Color(0.6f, 0.05f, 0.45f), new Color(1f, 0.3f, 0.04f)),
                    })
                    {
                        SetStatic("CatTang.Telegraph", "DangerCh3", danger);
                        SetStatic("CatTang.Telegraph", "AimCh3", aim);
                        tag = baseTag + "_c3" + name;
                        Shoot(3, "Ch3_MidBoss", new[] { "Ch3_Knight", "Ch3_Mage", "Ch3_Blade" });
                    }
                    tag = baseTag;
                }
                Debug.Log("[ReadabilityShots] done " + tag);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Shoot(int chapter, string bossName, string[] minions)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Run.unity", OpenSceneMode.Single);
            SetStatic("CatTang.EnemyProjectile", "Ch4", chapter == 4);
            SetStatic("CatTang.EnemyProjectile", "Ch5", chapter == 5);
            SetStatic("CatTang.Telegraph", "PreviewChapter", chapter);
            var ch = Tables.Chapter(chapter);
            var layout = RoomBuilder.BuildStage(ch, 1, 7 + chapter, false);
            var c = layout.rooms.Count > 0 ? layout.rooms[0].center : Vector3.zero;
            c.y = 0;

            // 고양이 · 적
            // 씬의 Player(고양이 모델 포함)를 그대로 씀 — 따로 띄우면 고양이가 둘
            var hero = GameObject.Find("Player");
            if (!hero) hero = Spawn(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/CatHero/CatHero.prefab"), Vector3.zero, 20);
            hero.transform.position = c + new Vector3(-1.5f, 0, -3.5f);
            var heroModel = hero.GetComponentInChildren<Animator>();
            if (heroModel) heroModel.transform.rotation = Quaternion.LookRotation(new Vector3(0.6f, 0, 1f));
            VividLayer.SetAll(hero);
            Spawn(Resources.Load<GameObject>("Enemies/" + bossName), c + new Vector3(1.5f, 0, 4.5f), 200);
            var spots = new[] { new Vector3(-6, 0, 2), new Vector3(6.5f, 0, 0.5f), new Vector3(-4, 0, 6.5f) };
            for (int k = 0; k < minions.Length; k++)
            {
                var pf = Resources.Load<GameObject>("Enemies/" + minions[k]);
                if (pf) Spawn(pf, c + spots[k], 160 + k * 30);
            }

            // 예고: 보스 앞 넓은 직선(카메라 쪽으로 — 예전 정렬 뒤집힘이 잘 보이는 방향), 부채꼴, 겹친 원 셋, 폭탄병 원, 조준선
            var boss = c + new Vector3(1.5f, 0, 4.5f);
            Draw(Telegraph.Lane(boss, Vector3.back + Vector3.right * 0.15f, 9f, 3.2f, 1f, Telegraph.Danger), 0.45f);
            Draw(Telegraph.Sector(boss, new Vector3(1, 0, -0.4f), 6.5f, 30f, 1f, Telegraph.Danger), 0.7f);
            Draw(Telegraph.Ring(c + new Vector3(-5.5f, 0, -1.5f), 2.6f, 1f, Telegraph.Danger), 0.3f);
            Draw(Telegraph.Ring(c + new Vector3(-4.2f, 0, -2.6f), 2.6f, 1f, Telegraph.Danger), 0.65f);
            Draw(Telegraph.Ring(c + new Vector3(-6.4f, 0, -3.1f), 2.6f, 1f, Telegraph.Danger), 0.9f);
            Draw(Telegraph.Ring(c + new Vector3(5.5f, 0, -3.5f), 2.4f, 1f, Telegraph.Danger).Grow(), 0.6f);
            Draw(Telegraph.Lane(c + spots[1] + Vector3.left * 0.6f, (hero.transform.position - (c + spots[1])).normalized, 11f, 0.16f, 1f, Telegraph.Aim), 0.5f);

            // 게임에서는 BrawlStyle이 켜는 그림체 (배치 모드에선 안 돌아 적이 어둡게 찍혔음, 2026-12-28)
            BrawlStyle.Set(true);
            var block = new MaterialPropertyBlock();
            foreach (var a in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
                foreach (var r in a.GetComponentsInChildren<Renderer>()) { r.GetPropertyBlock(block); block.SetFloat("_BrawlActor", 1f); r.SetPropertyBlock(block); }

            // 게임 카메라
            var cam = Camera.main;
            var look = hero.transform.position + new Vector3(0, 0, 1.2f);   // 게임 카메라는 고양이 기준
            var pos = look + new Vector3(0, 17f, -11f);
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look + Vector3.up * 0.5f - pos, Vector3.up);
            cam.fieldOfView = 40;
            // 단계별: 예고만 → + 전투 색 보정 → + 발밑 표시 · 고양이 테두리 (함수가 없으면 = 수정 전, 한 장만)
            Save(cam, $"ch{chapter}_{tag}", 1600, 900);
            if (Invoke("CatTang.ScreenFx", "EnsureCombatGrade", chapter)) Save(cam, $"ch{chapter}_{tag}_grade", 1600, 900);
            if (Invoke("CatTang.PlayerMarker", "EditorPreview", hero.transform, new Vector3(0.6f, 0, 1f))) Save(cam, $"ch{chapter}_{tag}_full", 1600, 900);
        }

        // ---------- 플레이 점검 (배치 모드, 밸런스 봇이 1장부터 싸움) ----------
        //   Unity -batchmode -projectPath Game -executeMethod CatTang.EditorTools.ReadabilityShots.PlayCheck
        // 정지 사진으로는 안 보이는 것(조준선 따라가기 · 예고 만료 뒤 반환 · 맞은 적 멈칫 · 발밑 표시 갱신)의 에러를 셈하고,
        // 20초마다 게임 카메라 화면을 저장. 끝나면 스스로 종료 (에러 있으면 종료 코드 2)
        static double playStart = -1, nextShot;
        static int playErrors, playShots;
        static readonly System.Collections.Generic.List<string> errorLines = new();
        const double PlaySeconds = 240;

        public static void PlayCheck()
        {
            Directory.CreateDirectory(Out);
            PlayerPrefs.SetInt(BalanceBot.ReqKey, 1);
            PlayerPrefs.SetString(BalanceBot.ProfKey, "mid_survey");
            PlayerPrefs.SetInt(BalanceBot.RunsKey, 1);
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity", OpenSceneMode.Single);
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
                playErrors++;
                if (errorLines.Count < 30) errorLines.Add($"{type}: {msg}\n{stack}");
            };
            EditorApplication.update += PlayTick;
            EditorApplication.EnterPlaymode();
        }

        static void PlayTick()
        {
            if (!EditorApplication.isPlaying) return;
            if (playStart < 0) { playStart = EditorApplication.timeSinceStartup; nextShot = playStart + 30; }
            double now = EditorApplication.timeSinceStartup;
            if (now >= nextShot)
            {
                nextShot = now + 20;
                var cam = Camera.main;
                if (cam) { try { Save(cam, $"play_{playShots++:00}", 1600, 900); } catch (Exception e) { Debug.LogWarning(e.Message); } }
            }
            if (now - playStart < PlaySeconds) return;
            EditorApplication.update -= PlayTick;
            int tele = Telegraph.Live.Count;
            var pm = UnityEngine.Object.FindFirstObjectByType<PlayerMarker>();
            File.WriteAllText(Out + "play_check.txt",
                $"seconds={PlaySeconds} errors={playErrors} liveTelegraphs={tele} marker={(pm ? "yes" : "no")} shots={playShots}\n\n" + string.Join("\n---\n", errorLines));
            Debug.Log($"[ReadabilityShots] play check errors={playErrors}");
            EditorApplication.Exit(playErrors > 0 ? 2 : 0);
        }

        // ---------- 빌드 점검(BuildSmoke)을 에디터 플레이로 (빌드 없이 확인) ----------
        //   Unity -batchmode -smoke -projectPath Game -executeMethod CatTang.EditorTools.ReadabilityShots.SmokeInEditor -logFile smoke_editor.log
        //   -smoke 인자가 있으면 BuildSmoke가 플레이 시작 때 붙음. 에디터에선 Application.Quit이 안 먹어 [Smoke] 끝 로그 뒤(최대 60초) 여기서 끝냄
        public static void SmokeInEditor()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity", OpenSceneMode.Single);
            double start = -1;
            bool done = false;
            Application.logMessageReceived += (msg, stack, type) => { if (msg.StartsWith("[Smoke] 끝")) done = true; };
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying) return;
                if (start < 0) start = EditorApplication.timeSinceStartup;
                // 테스트 패널 점검(-panelCheck)은 보스 패턴까지 돌아 더 오래 걸림
                double limit = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-panelCheck") >= 0 ? 240 : 60;
                if (done || EditorApplication.timeSinceStartup - start > limit) EditorApplication.Exit(0);
            };
            EditorApplication.EnterPlaymode();
        }

        static GameObject Spawn(GameObject prefab, Vector3 at, float yaw)
        {
            if (!prefab) return new GameObject("Missing");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            var anim = go.GetComponentInChildren<Animator>();
            if (anim && anim.runtimeAnimatorController) { anim.Rebind(); anim.Update(0.2f); }
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            return go;
        }

        static readonly MethodInfo RedrawM = typeof(Telegraph).GetMethod("Redraw", BindingFlags.Instance | BindingFlags.NonPublic);
        static void Draw(Telegraph t, float k) => RedrawM.Invoke(t, new object[] { k });

        static void SetStatic(string type, string name, object v)
        {
            var t = Game.GetType(type);
            var p = t?.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.CanWrite) { p.SetValue(null, v); return; }
            var f = t?.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null && !f.IsInitOnly) f.SetValue(null, v);
        }

        static bool Invoke(string type, string method, params object[] a)
        {
            var m = Game.GetType(type)?.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (m == null) return false;
            m.Invoke(null, a); Debug.Log($"[ReadabilityShots] {type}.{method}");
            return true;
        }

        static void Save(Camera cam, string name, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = Mathf.Max(1, ((UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).msaaSampleCount) };
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();                               // 볼륨 · 그림자 첫 프레임 안정
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = prev;
            File.WriteAllBytes(Out + name + ".png", tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log("[ReadabilityShots] saved " + name);
        }
    }
}
