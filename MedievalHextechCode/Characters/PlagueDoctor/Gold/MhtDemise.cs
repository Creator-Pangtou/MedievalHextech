using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MedievalHextech.Characters.PlagueDoctor.Gold;

/// <summary>
/// 消亡（金）。
/// 每当你给予敌人减益效果时，额外给予 3 层消亡（本体 DemisePower：回合结束失去等同层数的生命）。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Gold, "DOOM", null, 11, "doomsdayRune")]
public sealed class MhtDemise : MhtRuneBase
{
    private const decimal Stacks = 3m;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<DemisePower>()
    ];

    protected override async Task OnPowerAmountChanged(
        PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (amount <= 0m
            || power is DemisePower
            || power.Type != PowerType.Debuff
            || applier != Owner.Creature
            || power.Owner == Owner.Creature
            || power.Owner.Side == Owner.Creature.Side
            || !power.Owner.IsAlive)
        {
            return;
        }

        await PowerCmd.Apply<DemisePower>(
            choiceContext, power.Owner, Stacks, Owner.Creature, null);
    }
}
