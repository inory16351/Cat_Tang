using UnityEngine;

namespace CatTang.EditorTools
{
    public static partial class NewItemsFxBuilder
    {
        static void PolishG5(string effect)
        {
            // Keep each trait's established model and activation. Reduce static floor clutter and
            // white holds, then add short flowing follow-through timed to that trait's actual impact.
            foreach (var p in root.GetComponentsInChildren<FxPart>())
            {
                if ((effect == "FX_ProphecyReady" && p.name == "Dial") ||
                    (effect == "FX_DodgeLock" && (p.name == "Dial" || p.name == "HandMin" || p.name == "HandHour")))
                {
                    Object.DestroyImmediate(p.gameObject);
                    continue;
                }
                if (p.hold) p.holdHeat = Mathf.Min(p.holdHeat, 0.45f);
                if (p.name.StartsWith("Crack")) { p.life = Mathf.Min(p.life, 0.55f); p.holdHeat = 0.28f; }
                if (p.name.StartsWith("Burst")) p.transform.localScale *= 0.8f;
                if (effect == "FX_DodgeLock" && p.name == "Dome")
                {
                    p.life = 0.3f; p.hold = false;
                    var scale = p.transform.localScale; scale.y *= 0.55f; p.transform.localScale = scale;
                }
                if (effect == "FX_TraitComplete" && p.name == "Pillar") p.transform.localScale *= 0.6f;
            }
            string hex = effect == "FX_ReaperWave" ? "#E63246" : effect == "FX_ClockCollapse" ? "#F89732" :
                effect == "FX_StopRupture" ? "#EAC34D" : effect == "FX_GiantWraith" ? "#6B75D8" :
                effect == "FX_RewindBolt" || effect == "FX_DodgeLock" ? "#56DCC6" :
                effect == "FX_ProphecyReady" ? "#BD96EA" : "#E9B853";
            var flow = Flow4("FxG5Flow_" + effect, hex);
            float impact = effect == "FX_ClockCollapse" ? 0.24f : effect == "FX_StopRupture" || effect == "FX_ReaperWave" ? 0.12f :
                effect == "FX_GiantWraith" ? 0.35f : effect == "FX_TraitComplete" ? 0.58f : 0.03f;
            int count = effect == "FX_TraitComplete" ? 4 : effect == "FX_RewindBolt" ? 2 : 6;
            for (int i = 0; i < count; i++)
            {
                var radial = G4Ring(i * 137.5f, 1);
                bool bolt = effect == "FX_RewindBolt";
                float radius = bolt ? 0.12f : effect == "FX_GiantWraith" ? 2.8f : effect == "FX_TraitComplete" ? 0.65f : 1.6f;
                var at = radial * radius + Vector3.up * (effect == "FX_TraitComplete" ? 2.4f : bolt ? 0 : 0.4f);
                var dir = bolt ? Vector3.back : Vector3.up + radial * 0.4f;
                var p = Wisp4("FollowThrough" + i, flow, at, dir, new Vector3(0.45f, bolt ? 1.5f : 1.2f, 0.45f),
                    bolt ? 1.0f : 0.42f, impact + (bolt ? 0 : i * 0.025f), bolt ? Vector3.zero : radial * 1.7f + Vector3.up);
                p.useTint = effect == "FX_TraitComplete";
            }
        }
    }
}
