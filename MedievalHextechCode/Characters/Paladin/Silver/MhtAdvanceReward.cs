using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.PaladinCode.Cards;

namespace MedievalHextech.Characters.Paladin.Silver;

/// <summary>
/// 预付奖励（白）。
/// 将 1 张神谕和 1 张信仰不灭加入你的牌组。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Silver, "RESOURCE", null, 15, "advanceToRetreatRune")]
public sealed class MhtAdvanceReward : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Oracle>(),
        HoverTipFactory.FromCard<UndyingFaith>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<Oracle>(Owner);
        await MhtActions.EnsureCardInDeck<UndyingFaith>(Owner);
    }
}
