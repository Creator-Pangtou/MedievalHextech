using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using StS2Mod.StS2ModCode.Cards;

namespace MedievalHextech.Characters.PlagueDoctor.Gold;

/// <summary>
/// 升级：抽骨（金）。
/// 抽骨不再给予敌人激怒。
/// 获得时：牌组里没有抽骨则补 1 张。
///
/// 抽骨结算后把目标身上的激怒净减 1 层，等价于“本次没有给激怒”。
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
        await MhtActions.EnsureCardInDeck<BonePull>(Owner);
    }

    protected override async Task OnCardPlayed(
        PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not BonePull)
        {
            return;
        }

        if (cardPlay.Target?.GetPower<EnragePower>() is not { } enrage)
        {
            return;
        }

        await PowerCmd.Decrement(enrage);
    }
}
