// 데이터 테이블(CSV) 읽기. 원본: docs/tools/build_tables.py → Game/Assets/Data/Tables/*.csv
// 첫 줄은 "이름:타입" 헤더. 따옴표 안 쉼표 처리.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CatTang
{
    public class BulletDef
    {
        public int Id; public string Name; public string Grade; public int Damage;
        public string CondType; public int CondValue; public int Trait1, Trait2; public int OpSlots;
        public int Effect1, Effect2; public string Desc;
    }

    public class GunDef
    {
        public int Id; public string Name; public string Grade; public float DamageMul, FireInterval, ReloadTime, Range;
        public int SkillId, RightEffect1, RightEffect2, LeftEffect1, LeftEffect2; public string Desc;
        public float CritChance, CritDamage;      // 치명타 확률 · 피해 (양손 합산, 전역)
        /// <summary>손별 효과 (오른손 = 홀수 칸, 왼손 = 짝수 칸)</summary>
        public int[] HandEffects(bool right) => right ? new[] { RightEffect1, RightEffect2 } : new[] { LeftEffect1, LeftEffect2 };
    }

    public class EffectDef
    {
        public int Id; public string Trigger, Cond; public int CondValue; public float Chance;
        public string Target, Type; public float Value, Value2, Duration; public string Desc;
        public bool Borrowed;          // 다른 활성화된 탄에서 빌려 온 효과 (Chance = 빌림 확률)
    }

    public class OpDef { public int Id; public string Name, OpType; public int Operand, DropWeight; }

    public class TraitDef { public int Id; public string Name, Desc; }

    public class MemoryNodeDef
    {
        public int Id; public string Name, Stat; public float ValuePerLevel; public int MaxLevel, BaseCost; public string Desc;
        // 기억의 방 갈래 트리 (2026-11-23 사용자 확정: 화력 · 생존 · 손재주 3갈래, 층은 장을 넘을 때마다 열림, 위층은 아래층 노드를 찍어야)
        public string Branch; public int Floor, Req;                  // Req = 먼저 1단계 이상 찍어야 하는 노드 (0 = 아래층 아무거나 하나)
        public bool IsTech => Stat == "Tech";                         // 기술 노드: 한 번 해금 (판의 규칙을 바꿈)
    }

    public class ChapterDef
    {
        public int Id; public string Name; public Color Floor, Wall; public string Prop;
        public float HpMul, DmgMul, ShooterRatio; public string BossName, BossPattern; public int BossHp; public string Desc;
        /// <summary>보스전(중간 보스 포함)에서 고양이가 받는 피해 배율 — 2~5장 보스 패턴 피해는 문서 고정값이라 DmgMul이 안 먹음 (2026-12-02 밸런스)</summary>
        public float BossDmgMul = 1f;
        /// <summary>중간 보스전 피해 배율 (2026-12-30 따로 뗌, 비면 BossDmgMul). 둘 다 패턴 피해에만 — 기믹 실패(최대 체력 %)엔 안 곱함</summary>
        public float MidDmgMul = 1f;
        /// <summary>보통 방에서 고양이가 받는 피해 배율, 스테이지 1~4 (2026-12-31 전체 곡선: 장 첫 스테이지는 숨 고르기, 보스 앞이 가장 아프게). 비면 1</summary>
        public float RoomDmg1 = 1f, RoomDmg2 = 1f, RoomDmg3 = 1f, RoomDmg4 = 1f;
        public float RoomDmg(int stage) => stage <= 1 ? RoomDmg1 : stage == 2 ? RoomDmg2 : stage == 3 ? RoomDmg3 : RoomDmg4;
        /// <summary>이 장을 넘고 다음 장으로 갈 때 회복 (최대 체력 비율). 비면 0.3</summary>
        public float ClearHeal = 0.3f;
        /// <summary>보스 기믹 실패 벌칙(최대 체력 %)에 곱하는 배율. BossDmgMul은 일반 패턴에만 걸림</summary>
        public float GimmickMul = 1f;
        /// <summary>3~5장 일반 적 · 중간 보스 체력 보정 — 문서 고정 체력에 곱함 (HpMul은 1 · 2장 적만 씀, 2026-12-02 밸런스)</summary>
        public float EnemyHpScale = 1f;
        /// <summary>2~5장 중간 보스 체력 보정 (2026-12-07: 잡몹 EnemyHpScale을 크게 내리면서 중간 보스는 그대로 두려고 따로 뗌, 비면 EnemyHpScale)</summary>
        public float MidHpScale = 1f;
    }

    public class CostumeDef
    {
        public int Id; public string Name, UnlockType; public int UnlockValue, Cost, Effect1, Effect2, Effect3; public string ModelKey, Desc;
    }

    /// <summary>해금 묶음 (총포상 · 탄약 공방, 세피리아식): 조각으로 사면 Items가 드랍 · 상점 · 시작 총에 풀림. Cost 0 = 처음부터</summary>
    /// <summary>총 스킬 (우클릭). 처음 드는 총 2001만 스킬 없음, 나머지는 표대로 (2026-12-24)</summary>
    public class SkillDef
    {
        public int Id; public string Name, Action; public float Cooldown, Value, Value2, Duration; public string Desc;
    }

    public class UnlockGroupDef
    {
        public int Id; public string Facility, Name; public int Cost, ReqChapter; public List<int> Items = new(); public string Desc;
    }

    public static class Tables
    {
        public static readonly List<UnlockGroupDef> UnlockGroups = new();
        public static readonly List<ChapterDef> Chapters = new();
        public static readonly Dictionary<int, CostumeDef> Costumes = new();
        public static readonly Dictionary<int, BulletDef> Bullets = new();
        public static readonly Dictionary<int, GunDef> Guns = new();
        public static readonly Dictionary<int, SkillDef> Skills = new();
        public static readonly Dictionary<int, EffectDef> Effects = new();
        public static readonly Dictionary<int, OpDef> Ops = new();
        public static readonly Dictionary<int, TraitDef> Traits = new();
        public static readonly List<MemoryNodeDef> MemoryNodes = new();
        public static readonly List<(int trait, int tier, int effect)> TraitTiers = new();
        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Terms.Reset();                                       // 고유명사 표(특성 이름)를 표를 읽은 뒤 다시 만들게
            foreach (var r in Read("Bullet"))
                Bullets[I(r, "Id")] = new BulletDef
                {
                    Id = I(r, "Id"), Name = r["Name"], Grade = r["Grade"], Damage = I(r, "Damage"), CondType = r["CondType"],
                    CondValue = I(r, "CondValue"), Trait1 = I(r, "Trait1"), Trait2 = I(r, "Trait2"), OpSlots = I(r, "OpSlots"),
                    Effect1 = I(r, "Effect1"), Effect2 = I(r, "Effect2"), Desc = r["Desc"]
                };
            foreach (var r in Read("Gun"))
                Guns[I(r, "Id")] = new GunDef
                {
                    Id = I(r, "Id"), Name = r["Name"], Grade = r["Grade"], DamageMul = F(r, "DamageMul"), FireInterval = F(r, "FireInterval"),
                    ReloadTime = F(r, "ReloadTime"), Range = F(r, "Range"), SkillId = I(r, "SkillId"),
                    RightEffect1 = I(r, "RightEffect1"), RightEffect2 = I(r, "RightEffect2"),
                    LeftEffect1 = I(r, "LeftEffect1"), LeftEffect2 = I(r, "LeftEffect2"), Desc = r["Desc"],
                    CritChance = F(r, "CritChance"), CritDamage = F(r, "CritDamage")
                };
            foreach (var r in Read("Effect"))
                Effects[I(r, "Id")] = new EffectDef
                {
                    Id = I(r, "Id"), Trigger = r["Trigger"], Cond = r["Cond"], CondValue = I(r, "CondValue"), Chance = F(r, "Chance"),
                    Target = r["Target"], Type = r["Type"], Value = F(r, "Value"), Value2 = F(r, "Value2"), Duration = F(r, "Duration"), Desc = r["Desc"]
                };
            foreach (var r in Read("Op"))
                Ops[I(r, "Id")] = new OpDef { Id = I(r, "Id"), Name = r["Name"], OpType = r["OpType"], Operand = I(r, "Operand"), DropWeight = I(r, "DropWeight") };
            foreach (var r in Read("Trait"))
                Traits[I(r, "Id")] = new TraitDef { Id = I(r, "Id"), Name = r["Name"], Desc = r["Desc"] };
            foreach (var r in Read("Memory"))
                MemoryNodes.Add(new MemoryNodeDef
                {
                    Id = I(r, "Id"), Name = r["Name"], Stat = r["Stat"], ValuePerLevel = F(r, "ValuePerLevel"),
                    MaxLevel = I(r, "MaxLevel"), BaseCost = I(r, "BaseCost"), Desc = r["Desc"],
                    Branch = r.TryGetValue("Branch", out var br) ? br : "", Floor = r.ContainsKey("Floor") ? I(r, "Floor") : 1, Req = r.ContainsKey("Req") ? I(r, "Req") : 0,
                });
            foreach (var r in Read("TraitTier"))
                TraitTiers.Add((I(r, "TraitId"), I(r, "Tier"), I(r, "EffectId")));
            foreach (var r in Read("Chapter"))
                Chapters.Add(new ChapterDef
                {
                    Id = I(r, "Id"), Name = r["Name"], Floor = Hex(r["Floor"]), Wall = Hex(r["Wall"]), Prop = r["Prop"],
                    HpMul = F(r, "HpMul"), DmgMul = F(r, "DmgMul"), ShooterRatio = F(r, "ShooterRatio"),
                    BossName = r["BossName"], BossPattern = r["BossPattern"], BossHp = I(r, "BossHp"), Desc = r["Desc"],
                    BossDmgMul = r.ContainsKey("BossDmgMul") && r["BossDmgMul"] != "" ? F(r, "BossDmgMul") : 1f,
                    RoomDmg1 = r.ContainsKey("RoomDmg1") && r["RoomDmg1"] != "" ? F(r, "RoomDmg1") : 1f,
                    RoomDmg2 = r.ContainsKey("RoomDmg2") && r["RoomDmg2"] != "" ? F(r, "RoomDmg2") : 1f,
                    RoomDmg3 = r.ContainsKey("RoomDmg3") && r["RoomDmg3"] != "" ? F(r, "RoomDmg3") : 1f,
                    RoomDmg4 = r.ContainsKey("RoomDmg4") && r["RoomDmg4"] != "" ? F(r, "RoomDmg4") : 1f,
                    GimmickMul = r.ContainsKey("GimmickMul") && r["GimmickMul"] != "" ? F(r, "GimmickMul") : 1f,
                    ClearHeal = r.ContainsKey("ClearHeal") && r["ClearHeal"] != "" ? F(r, "ClearHeal") : 0.3f,
                    MidDmgMul = r.ContainsKey("MidDmgMul") && r["MidDmgMul"] != "" ? F(r, "MidDmgMul") : r.ContainsKey("BossDmgMul") && r["BossDmgMul"] != "" ? F(r, "BossDmgMul") : 1f,
                    EnemyHpScale = r.ContainsKey("EnemyHpScale") && r["EnemyHpScale"] != "" ? F(r, "EnemyHpScale") : 1f,
                    MidHpScale = r.ContainsKey("MidHpScale") && r["MidHpScale"] != "" ? F(r, "MidHpScale") : r.ContainsKey("EnemyHpScale") && r["EnemyHpScale"] != "" ? F(r, "EnemyHpScale") : 1f
                });
            foreach (var r in Read("Costume"))
                Costumes[I(r, "Id")] = new CostumeDef
                {
                    Id = I(r, "Id"), Name = r["Name"], UnlockType = r["UnlockType"], UnlockValue = I(r, "UnlockValue"), Cost = I(r, "Cost"),
                    Effect1 = I(r, "Effect1"), Effect2 = I(r, "Effect2"), Effect3 = I(r, "Effect3"), ModelKey = r.TryGetValue("ModelKey", out var mk) ? mk : "", Desc = r["Desc"]
                };
            foreach (var r in Read("Skill"))
                Skills[I(r, "Id")] = new SkillDef
                {
                    Id = I(r, "Id"), Name = r["Name"], Action = r["Action"], Cooldown = F(r, "Cooldown"), Value = F(r, "Value"),
                    Value2 = F(r, "Value2"), Duration = F(r, "Duration"), Desc = r["Desc"]
                };
            foreach (var r in Read("Unlock"))
            {
                var g = new UnlockGroupDef { Id = I(r, "Id"), Facility = r["Facility"], Name = r["Name"], Cost = I(r, "Cost"), ReqChapter = I(r, "ReqChapter"), Desc = r["Desc"] };
                foreach (var s in r["Items"].Split('|')) if (int.TryParse(s.Trim(), out var id)) g.Items.Add(id);
                UnlockGroups.Add(g);
            }
            Debug.Log($"[Tables] 챕터 {Chapters.Count} · 코스튬 {Costumes.Count} · 해금 묶음 {UnlockGroups.Count}");
            Debug.Log($"[Tables] 탄 {Bullets.Count} · 총 {Guns.Count} · 효과 {Effects.Count} · 연산 {Ops.Count} · 기억 {MemoryNodes.Count}");
        }

        public static ChapterDef Chapter(int id) => Chapters.Find(c => c.Id == id) ?? (Chapters.Count > 0 ? Chapters[0] : null);

        static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.gray;

        static int I(Dictionary<string, string> r, string k) =>
            r.TryGetValue(k, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var x) ? x : 0;

        static float F(Dictionary<string, string> r, string k) =>
            r.TryGetValue(k, out var v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ? x : 0f;

        static List<Dictionary<string, string>> Read(string name)
        {
            var list = new List<Dictionary<string, string>>();
            var path = Path.Combine(Application.dataPath, "Data/Tables", name + ".csv");
            if (!File.Exists(path)) { Debug.LogWarning("[Tables] 없음 " + path); return list; }
            var lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length == 0) return list;
            var head = Split(lines[0]);
            for (int i = 0; i < head.Count; i++) head[i] = head[i].Split(':')[0].Trim('﻿');
            for (int l = 1; l < lines.Length; l++)
            {
                if (string.IsNullOrWhiteSpace(lines[l])) continue;
                var cells = Split(lines[l]);
                var row = new Dictionary<string, string>();
                for (int i = 0; i < head.Count; i++) row[head[i]] = i < cells.Count ? cells[i] : "";
                list.Add(row);
            }
            return list;
        }

        static List<string> Split(string line)
        {
            var res = new List<string>();
            var sb = new StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; }
                else if (c == ',' && !q) { res.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            res.Add(sb.ToString());
            return res;
        }
    }
}
