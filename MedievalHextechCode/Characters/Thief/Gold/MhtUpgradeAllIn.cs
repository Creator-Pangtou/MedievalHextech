using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ThiefCode.Cards;

namespace MedievalHextech.Characters.Thief.Gold;

/// <summary>
/// 升级：豪赌（金）。
/// 你的豪赌失去消耗，且在打出后回到手牌。
/// 获得时：牌组里没有豪赌则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Gold, "TRICK", null, 7, "jackpotUpgradeRune")]
public sealed class MhtUpgradeAllIn : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(AllIn);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<AllIn>()
    ];

    protected override Task OnObtained() =>
        MhtActions.EnsureCardInDeck<AllIn>(Owner);

    /// <summary>
    /// 战斗内词条修改（Hextech 升级符文的写法）：只在战斗中生效，
    /// 不改牌组实例、不碰 canonical 模型，本局结束/符文移除后自然恢复。
    /// </summary>
    protected override bool OnModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
    {
        if (card.Owner != Owner || card is not AllIn)
        {
            return false;
        }

        return keywords.Remove(CardKeyword.Exhaust);
    }

    /// <summary>打出后从弃牌堆改回手牌（保留消耗等其它落点语义）。</summary>
    public override CardLocation ModifyCardPlayResultLocation(
        CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (IsCanonical || Owner == null)
        {
            return cardLocation;
        }

        if (card is AllIn && card.Owner == Owner && cardLocation.pileType == PileType.Discard)
        {
            return new CardLocation(Owner, PileType.Hand, CardPilePosition.Bottom);
        }

        return cardLocation;
    }
}
