using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using StS2Mod.StS2ModCode.Cards;

namespace MedievalHextech.Characters.PlagueDoctor.Silver;

/// <summary>
/// 熟能生巧（白）。
/// 战斗开始时，将 1 张精益求精和 1 张内啡肽加入你的手牌，它们在本回合可以免费打出。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Silver, "STACKING", null, 6, "catalystRune")]
public sealed class MhtPracticeMakesPerfect : MhtRuneBase
{
    private bool _addedThisCombat;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Refinement>(),
        HoverTipFactory.FromCard<Endorphins>()
    ];

    protected override Task OnCombatStart()
    {
        _addedThisCombat = false;
        return Task.CompletedTask;
    }

    protected override Task OnCombatEnd(CombatRoom room)
    {
        _addedThisCombat = false;
        return Task.CompletedTask;
    }

    protected override async Task OnBeforeHandDraw(
        PlayerChoiceContext choiceContext, Player player, ICombatState combatState)
    {
        if (_addedThisCombat)
        {
            return;
        }

        _addedThisCombat = true;
        Flash();

        CardModel refinement = combatState.CreateCard<Refinement>(Owner);
        CardModel endorphins = combatState.CreateCard<Endorphins>(Owner);
        refinement.SetToFreeThisTurn();
        endorphins.SetToFreeThisTurn();

        await CardPileCmd.AddGeneratedCardsToCombat(
            [refinement, endorphins], PileType.Hand, Owner, CardPilePosition.Bottom);
    }
}
