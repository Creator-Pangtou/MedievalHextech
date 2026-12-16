using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 升级：魔法匕首（白）。
/// 你的魔法匕首不再具有消耗，且获得固有。
/// 获得时：牌组里没有魔法匕首则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "STACKING", null, 1, "sweepingBladeRune")]
public sealed class MhtUpgradeMagicDagger : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(MagicDagger);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<MagicDagger>()
    ];

    protected override Task OnObtained() =>
        MhtActions.EnsureCardInDeck<MagicDagger>(Owner);

    /// <summary>
    /// 战斗内词条修改（Hextech 升级符文的写法）：只在战斗中生效，
    /// 不改牌组实例、不碰 canonical 模型，本局结束/符文移除后自然恢复。
    /// </summary>
    protected override bool OnModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
    {
        if (card.Owner != Owner || card is not MagicDagger)
        {
            return false;
        }

        bool changed = keywords.Remove(CardKeyword.Exhaust);
        changed |= keywords.Add(CardKeyword.Innate);
        return changed;
    }
}
