// 다국어 개발 메뉴 (2026-11-26): 플레이 중 화면에 나왔는데 스트링 테이블(Resources/Lang/StringTable.csv)에 없던 한국어 글을 파일로
using UnityEditor;
using UnityEngine;

namespace CatTang.EditorTools
{
    public static class LocMenu
    {
        [MenuItem("CatTang/번역/못 찾은 문구 저장")]
        static void DumpMisses()
        {
            var path = System.IO.Path.Combine(Application.dataPath, "../../Art/tools/specs/loc_misses_" + Loc.Lang + ".txt");
            System.IO.File.WriteAllText(path, Loc.DumpMisses());
            Debug.Log($"[Loc] 못 찾은 문구 {Loc.Misses.Count}개 → {path}");
        }

        [MenuItem("CatTang/번역/언어: 한국어")] static void Ko() => Loc.Lang = "ko";
        [MenuItem("CatTang/번역/언어: English")] static void En() => Loc.Lang = "en";
        [MenuItem("CatTang/번역/언어: 日本語")] static void Ja() => Loc.Lang = "ja";
        [MenuItem("CatTang/번역/언어: 简体中文")] static void Zh() => Loc.Lang = "zh";
        [MenuItem("CatTang/번역/언어: Français")] static void Fr() => Loc.Lang = "fr";
        [MenuItem("CatTang/번역/언어: Deutsch")] static void De() => Loc.Lang = "de";
        [MenuItem("CatTang/번역/언어: Русский")] static void Ru() => Loc.Lang = "ru";
        [MenuItem("CatTang/번역/언어: العربية")] static void Ar() => Loc.Lang = "ar";
    }
}
