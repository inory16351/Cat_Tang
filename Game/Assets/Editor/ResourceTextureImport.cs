// Resources 아래 UI · 아이콘 이미지: 원래 크기 유지(2의 거듭제곱으로 늘리지 않음), 밉맵 끔, 압축 끔.
// (HUD 이미지가 1024로 늘어나 탄피 위치가 어긋났던 문제 방지)
// 큰 그림(꿈 · 오프닝 · 추억 · 보스 카드 · 로비 배경 · 이펙트 그림 묶음)만 고품질 압축(BC7) — 2026-12-29 최적화: 꿈 그림 350장이 압축 없이 빌드의 1.3GB였음
//   압축은 가로 · 세로가 4의 배수여야 됨 → 원본 파일은 그대로 두고 읽어 들일 때 오른쪽 · 아래를 1~3픽셀만 잘라냄 (OnPostprocessTexture)
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public class ResourceTextureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;                          // 규칙을 바꾸면 올릴 것 (전부 다시 읽음)

        static readonly string[] Packed = { "/Resources/Story/Dreams/", "/Resources/Story/Opening/", "/Resources/Story/Memories/", "/Resources/UI/BossIntro/", "/Resources/UI/Portraits/", "/Resources/FX/anim/" };
        static readonly string[] PackedFiles = { "UI/Lobby/stage", "UI/Lobby/fg.", "UI/Lobby/title." };
        static bool IsPacked(string path)
        {
            path = path.Replace('\\', '/'); if (System.IO.Path.GetFileName(path).StartsWith("reveal_")) return false;   // 값 = 시각인 그림은 그대로
            return System.Array.Exists(Packed, path.Contains) || System.Array.Exists(PackedFiles, path.Contains);
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/")) return;
            var imp = (TextureImporter)assetImporter;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.mipmapEnabled = false;
            imp.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.textureCompression = IsPacked(assetPath) ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            // 로비 '그려지는' 순서 가면(reveal_*): 값 = 시각이라 색공간 변환 없이 (sRGB로 읽으면 순서가 휨)
            if (System.IO.Path.GetFileName(assetPath).StartsWith("reveal_")) imp.sRGBTexture = false;
        }

        void OnPostprocessTexture(Texture2D t)
        {
            if (!IsPacked(assetPath)) return;
            int w = t.width & ~3, h = t.height & ~3; if ((w == t.width && h == t.height) || w == 0 || h == 0) return;
            var px = t.GetPixels(0, t.height - h, w, h);                    // 유니티는 아래가 0 → 아래쪽 줄을 잘라냄
            t.Reinitialize(w, h); t.SetPixels(px); t.Apply();
            // 유니티는 원본 크기를 보고 "압축 못 함"으로 이미 정해 둠 → 여기서 직접 압축
            bool phone = context.selectedBuildTarget is BuildTarget.Android or BuildTarget.iOS;
            EditorUtility.CompressTexture(t, phone ? TextureFormat.ASTC_4x4 : TextureFormat.BC7, TextureCompressionQuality.Best);
        }
    }
}
