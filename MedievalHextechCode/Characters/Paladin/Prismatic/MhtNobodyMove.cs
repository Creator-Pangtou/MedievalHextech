using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.PaladinCode.Cards;

namespace MedievalHextech.Characters.Paladin.Prismatic;

/// <summary>
/// 我们谁也别动手（棱彩）。
/// 将 2 张还击和 1 张至圣斩加入你的牌组；每回合额外获得 1 点能量。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Prismatic, "SURVIVAL", null, 12, "cantTouchThisRune")]
public sealed class MhtNobodyMove : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Riposte>(),
        HoverTipFactory.FromCard<HolySmite>()
    ];

    protected override async Task OnObtained()
    {
        for (int i = 0; i < 2; i++)
        {
            await MhtActions.AddCardToDeck<Riposte>(Owner);
        }

        await MhtActions.AddCardToDeck<HolySmite>(Owner);
    }

    protected override async Task OnPlayerTurnStart(
        PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        await PlayerCmd.GainEnergy(1m, Owner);
    }
}
