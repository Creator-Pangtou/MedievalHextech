using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using StS2Mod.BardCode.Cards;
using StS2Mod.BardCode.Keywords;
using StS2Mod.BardCode.Utils;

namespace MedievalHextech.Characters.Bard.Silver;

/// <summary>
/// 升级：尾音（白）。
/// 你的尾音的落幕还会使你获得敏捷；尾音始终可以触发落幕效果。
/// 获得时：向牌组加入 1 张对应牌。
///
/// 在 BardCard.TriggerMelody（async）上做 prefix 强制 triggered + postfix 补敏捷：
/// 同时覆盖正常打出、滑弦强制触发与合奏形态多 tick 的情况。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Silver, "MELODY", null, 1, "curtainCallRune")]
public sealed class MhtUpgradeFinalNote : MhtRuneBase, IMhtStarterUpgradeRune
{
    public override Type? SelectionFooterCardType => typeof(FinalNote);
    public IReadOnlyList<Type> StarterDeckCardTypes => [typeof(FinalNote)];
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<FinalNote>(),
        HoverTipFactory.FromPower<DexterityPower>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.AddCardToDeck<FinalNote>(Owner);
    }

    [HarmonyPatch(typeof(BardCard), "TriggerMelody")]
    internal static class FinalNoteMelodyPatch
    {
        [HarmonyPrefix]
        private static void Prefix(BardCard __instance, CardKeyword keyword, ref bool triggered)
        {
            if (keyword == BardKeywords.Finale
                && __instance is FinalNote
                && __instance.Owner?.GetRelic<MhtUpgradeFinalNote>() != null)
            {
                triggered = true;
            }
        }

        [HarmonyPostfix]
        private static void Postfix(
            BardCard __instance, PlayerChoiceContext choiceContext, CardKeyword keyword,
            ref Task __result)
        {
            if (keyword == BardKeywords.Finale
                && __instance is FinalNote
                && __instance.Owner?.GetRelic<MhtUpgradeFinalNote>() != null)
            {
                __result = AddDexterityAsync(__instance, choiceContext, __result);
            }
        }

        private static async Task AddDexterityAsync(
            BardCard card, PlayerChoiceContext choiceContext, Task original)
        {
            try
            {
                await original;
            }
            catch (Exception ex)
            {
                MhtLog.Error($"UpgradeFinalNote original: {ex}");
                return;
            }

            if (card.Owner is not { } owner || owner.Creature.IsDead)
            {
                return;
            }

            // 与每 tick 的力量等量：尾音 1 点、尾音+ 2 点。
            decimal amount = card.DynamicVars["StrengthPower"].BaseValue;
            int ticks = MelodyHelper.GetTriggerTicks(owner.Creature);
            for (int i = 0; i < ticks; i++)
            {
                await PowerCmd.Apply<DexterityPower>(
                    choiceContext, owner.Creature, amount, owner.Creature, card);
            }
        }
    }

    /// <summary>尾音始终触发落幕 → 卡面的落幕紫环常驻。</summary>
    [HarmonyPatch(typeof(BardCard), "FinaleReady", MethodType.Getter)]
    internal static class FinaleReadyPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BardCard __instance, ref bool __result)
        {
            if (__result || __instance is not FinalNote || __instance.IsCanonical)
            {
                return;
            }

            if (__instance.Owner?.GetRelic<MhtUpgradeFinalNote>() != null
                && MelodyHelper.HasLocalKeyword(__instance, BardKeywords.Finale))
            {
                __result = true;
            }
        }
    }
}
