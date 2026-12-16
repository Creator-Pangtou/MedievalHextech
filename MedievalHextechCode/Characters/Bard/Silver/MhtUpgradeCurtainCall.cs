using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.BardCode.Cards;

namespace MedievalHextech.Characters.Bard.Silver;

/// <summary>
/// 升级：完美谢幕（白）。
/// 你的完美谢幕获得保留，且耗能不再固定为 4。
/// 获得时：牌组里没有完美谢幕则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Silver, "MELODY", null, 2, "unbrokenSongRune")]
public sealed class MhtUpgradeCurtainCall : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(CurtainCall);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<CurtainCall>(),
        HoverTipFactory.FromKeyword(CardKeyword.Retain)
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<CurtainCall>(Owner);
        foreach (CurtainCall card in Owner.Deck.Cards.OfType<CurtainCall>())
        {
            CardCmd.ApplyKeyword(card, CardKeyword.Retain);
        }

        if (Owner.PlayerCombatState is { } playerCombat)
        {
            foreach (CurtainCall card in playerCombat.AllCards.OfType<CurtainCall>())
            {
                CardCmd.ApplyKeyword(card, CardKeyword.Retain);
            }
        }
    }

    protected override Task OnCombatStart()
    {
        if (Owner.PlayerCombatState is { } playerCombat)
        {
            foreach (CurtainCall card in playerCombat.AllCards.OfType<CurtainCall>())
            {
                CardCmd.ApplyKeyword(card, CardKeyword.Retain);
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>之后新加入牌组的完美谢幕也带保留。</summary>
    public override bool TryModifyCardBeingAddedToDeck(CardModel card, out CardModel? newCard)
    {
        newCard = card;
        if (!IsCanonical && card is CurtainCall && card.Owner == Owner)
        {
            CardCmd.ApplyKeyword(card, CardKeyword.Retain);
            return true;
        }

        return false;
    }

    [HarmonyPatch(typeof(CurtainCall), nameof(CurtainCall.HasFixedCost), MethodType.Getter)]
    internal static class FixedCostFlagPatch
    {
        [HarmonyPostfix]
        private static void Postfix(CurtainCall __instance, ref bool __result)
        {
            if (__result && !__instance.IsCanonical && __instance.Owner?.GetRelic<MhtUpgradeCurtainCall>() != null)
            {
                __result = false;
            }
        }
    }

    /// <summary>跳过卡牌自身的“钉回 4 费”，让其它减费效果生效。</summary>
    [HarmonyPatch(typeof(CurtainCall), nameof(CurtainCall.TryModifyEnergyCostInCombatLate))]
    internal static class FixedCostHookPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(CurtainCall __instance)
        {
            return __instance.IsCanonical || __instance.Owner?.GetRelic<MhtUpgradeCurtainCall>() == null;
        }
    }
}
