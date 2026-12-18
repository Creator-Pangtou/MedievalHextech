using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using StS2Mod.StS2ModCode.Cards;

namespace MedievalHextech.Characters.PlagueDoctor.Gold;

/// <summary>
/// 升级：抽骨（金）。
/// 抽骨不再给予敌人激怒。
/// 获得时：向牌组加入 1 张对应牌。
///
/// 在施加阶段阻止本次激怒，不扣除敌人已有的层数。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Gold, "SURVIVAL", null, 15, "immortalBoneRune")]
public sealed class MhtUpgradeBonePull : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(BonePull);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<BonePull>(),
        HoverTipFactory.FromPower<EnragePower>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.AddCardToDeck<BonePull>(Owner);
    }

    public override decimal ModifyPowerAmountGivenMultiplicative(
        PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource)
    {
        return !IsCanonical && Owner != null && giver == Owner.Creature
            && power is EnragePower && amount > 0m
            && cardSource is BonePull && cardSource.Owner == Owner
            ? 0m : 1m;
    }
}
