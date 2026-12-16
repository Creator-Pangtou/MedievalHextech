using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 只会集中冰（白）。
/// 战斗开始时，将 1 张积累经验和 1 张带有保留的充能法球加入你的手牌。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "DRAW", null, 6, "frostWraithRune")]
public sealed class MhtOnlyIce : MhtRuneBase
{
    private bool _addedThisCombat;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<AccumulateExperience>(),
        HoverTipFactory.FromCard<HomingOrb>()
    ];

    protected override Task OnCombatStart()
    {
        _addedThisCombat = false;
        return Task.CompletedTask;
    }

    protected override Task OnCombatEnd(MegaCrit.Sts2.Core.Rooms.CombatRoom room)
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

        CardModel experience = combatState.CreateCard<AccumulateExperience>(Owner);
        CardModel orb = combatState.CreateCard<HomingOrb>(Owner);
        orb.AddKeyword(CardKeyword.Retain);

        await CardPileCmd.AddGeneratedCardsToCombat(
            [experience, orb], PileType.Hand, Owner, CardPilePosition.Bottom);
    }
}
