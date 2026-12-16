using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 升级：魔法兔子（白）。
/// 打出魔法兔子（含魔法兔子+）后抽 1 张牌。
/// 获得时：牌组里没有魔法兔子则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "DRAW", null, 4, "pluckRune")]
public sealed class MhtUpgradeMagicRabbit : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(MagicRabbit);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<MagicRabbit>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<MagicRabbit>(Owner);
    }

    protected override Task OnCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not MagicRabbit)
        {
            return Task.CompletedTask;
        }

        return MhtActions.Draw(choiceContext, Owner, 1m);
    }
}
