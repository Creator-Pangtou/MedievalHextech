using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 升级：精挑细选（白）。
/// 你的精挑细选失去消耗，且改为升级抽到的未升级的牌（不再丢弃）。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "DRAW", null, 17, "carefulSelectionRune")]
public sealed class MhtUpgradeCarefulSelection : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(CarefulSelection);

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<CarefulSelection>()
    ];

    protected override Task OnObtained() =>
        MhtActions.EnsureCardInDeck<CarefulSelection>(Owner);

    /// <summary>
    /// 持有符文时去掉消耗关键词。
    /// 走战斗内词条钩子（与 Hextech 的升级狂怒/腐蚀波一致）：只在战斗中生效，
    /// 百科/图鉴用的 canonical 模型不会被调用，符文离手/本局结束后自然恢复。
    /// </summary>
    protected override bool OnModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
    {
        if (card.Owner != Owner || card is not CarefulSelection)
        {
            return false;
        }

        return keywords.Remove(CardKeyword.Exhaust);
    }

    /// <summary>持有符文时：抽牌后升级未升级的牌，而不是丢弃。</summary>
    [HarmonyPatch(typeof(CarefulSelection), "OnPlay")]
    internal static class UpgradeInsteadPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            CarefulSelection __instance, PlayerChoiceContext choiceContext, ref Task __result)
        {
            if (__instance.Owner?.GetRelic<MhtUpgradeCarefulSelection>() == null)
            {
                return true;
            }

            __result = UpgradeInsteadAsync(__instance, choiceContext);
            return false;
        }

        private static async Task UpgradeInsteadAsync(
            CarefulSelection card, PlayerChoiceContext choiceContext)
        {
            if (card.Owner is not { } owner)
            {
                return;
            }

            int draw = card.DynamicVars.Cards.IntValue;
            if (draw <= 0)
            {
                return;
            }

            IEnumerable<CardModel> drawn = await CardPileCmd.Draw(choiceContext, draw, owner);
            foreach (CardModel unresolved in drawn.Where(static c => !c.IsUpgraded))
            {
                CardCmd.Upgrade(unresolved, CardPreviewStyle.None);
            }
        }
    }
}
