using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.BardCode.Cards;

namespace MedievalHextech.Characters.Bard.Gold;

/// <summary>
/// 升级：琴音（金）。
/// 打出琴音后，你获得 1 点能量。
///
/// 琴音是 Token（不能补进牌组），符文只做“打出后加能量”。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Gold, "MELODY", null, 8, "sonataRune")]
public sealed class MhtUpgradeLuteNote : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<LuteNote>()
    ];

    protected override async Task OnCardPlayed(
        PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is LuteNote && !cardPlay.IsFirstInSeries)
        {
            return;
        }

        if (cardPlay.Card is not LuteNote || Owner.Creature.IsDead)
        {
            return;
        }

        await PlayerCmd.GainEnergy(1m, Owner);
    }
}
