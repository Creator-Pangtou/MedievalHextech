using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.BardCode.Cards;
using StS2Mod.BardCode.Keywords;
using StS2Mod.BardCode.Utils;

namespace MedievalHextech.Characters.Bard.Prismatic;

/// <summary>
/// 南庭的钥匙（棱彩）。
/// 无条件触发升调、降调和落幕效果。
///
/// 双保险：
///  · postfix BardCard.IsUpbeat/IsDownbeat/IsFinale 强制 true（覆盖直接读条件的牌）；
///  · prefix BardCard.TriggerMelody 把 triggered 置 true（覆盖走 Trigger* 包装的牌，
///    即使小方法被内联也不会漏）。
/// 同时拥有多个关键词的牌会两个方向都触发，符合“无条件触发”的字面。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Prismatic, "MELODY", null, 9, "mysteryRune")]
public sealed class MhtKeyOfSouthCourt : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(BardKeywords.Upbeat),
        HoverTipFactory.FromKeyword(BardKeywords.Downbeat),
        HoverTipFactory.FromKeyword(BardKeywords.Finale)
    ];

    private static bool HasRune(BardCard card) =>
        !card.IsCanonical && card.Owner?.GetRelic<MhtKeyOfSouthCourt>() != null;

    [HarmonyPatch(typeof(BardCard), "IsUpbeat")]
    internal static class UpbeatPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BardCard __instance, ref bool __result)
        {
            if (!__result && HasRune(__instance))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(BardCard), "IsDownbeat")]
    internal static class DownbeatPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BardCard __instance, ref bool __result)
        {
            if (!__result && HasRune(__instance))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(BardCard), "IsFinale")]
    internal static class FinalePatch
    {
        [HarmonyPostfix]
        private static void Postfix(BardCard __instance, ref bool __result)
        {
            if (!__result && HasRune(__instance))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(BardCard), "TriggerMelody")]
    internal static class TriggerMelodyPatch
    {
        [HarmonyPrefix]
        private static void Prefix(BardCard __instance, CardKeyword keyword, ref bool triggered)
        {
            if (triggered || !HasRune(__instance))
            {
                return;
            }

            if (keyword == BardKeywords.Upbeat
                || keyword == BardKeywords.Downbeat
                || keyword == BardKeywords.Finale)
            {
                triggered = true;
            }
        }
    }

    /// <summary>提示特效常驻：拥有对应关键词的牌，升调/降调/落幕就绪态恒为 true。</summary>
    [HarmonyPatch(typeof(BardCard), "UpbeatReady", MethodType.Getter)]
    internal static class UpbeatReadyPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BardCard __instance, ref bool __result)
        {
            if (!__result && HasRune(__instance)
                && MelodyHelper.HasLocalKeyword(__instance, BardKeywords.Upbeat))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(BardCard), "DownbeatReady", MethodType.Getter)]
    internal static class DownbeatReadyPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BardCard __instance, ref bool __result)
        {
            if (!__result && HasRune(__instance)
                && MelodyHelper.HasLocalKeyword(__instance, BardKeywords.Downbeat))
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(BardCard), "FinaleReady", MethodType.Getter)]
    internal static class FinaleReadyPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BardCard __instance, ref bool __result)
        {
            if (!__result && HasRune(__instance)
                && MelodyHelper.HasLocalKeyword(__instance, BardKeywords.Finale))
            {
                __result = true;
            }
        }
    }
}
