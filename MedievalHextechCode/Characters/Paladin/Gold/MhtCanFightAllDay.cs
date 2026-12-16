using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;
using StS2Mod.PaladinCode.Cards;

namespace MedievalHextech.Characters.Paladin.Gold;

/// <summary>
/// 我可以打上一整天（金）。
/// 你的飞盾打出后回到手牌；获得时将 1 张飞盾+加入你的牌组。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Gold, "SURVIVAL", null, 9, "sturdyRune")]
public sealed class MhtCanFightAllDay : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<ShieldToss>(upgrade: true)
    ];

    protected override async Task OnObtained()
    {
        CardModel card = Owner.RunState.CreateCard<ShieldToss>(Owner);
        if (card.IsUpgradable)
        {
            // 用 CardCmd.Upgrade 而不是直接 UpgradeInternal()：
            // 0.114 的签名变成 UpgradeInternal(bool)，直接调用会在 JIT 时 MissingMethodException。
            CardCmd.Upgrade(card, CardPreviewStyle.None);
        }

        CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
        SaveManager.Instance.MarkCardAsSeen(card);
        CardCmd.PreviewCardPileAdd(result, 2f);
    }

    /// <summary>飞盾结算完本来要去弃牌堆——改成回手牌（照粒子墙/回声的 Discard→Hand 口径）。</summary>
    public override CardLocation ModifyCardPlayResultLocation(
        CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (IsCanonical || Owner == null)
        {
            return cardLocation;
        }

        if (card is ShieldToss && card.Owner == Owner && cardLocation.pileType == PileType.Discard)
        {
            return new CardLocation(Owner, PileType.Hand, CardPilePosition.Bottom);
        }

        return cardLocation;
    }
}
