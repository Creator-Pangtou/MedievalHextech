using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StS2Mod.StS2ModCode.Extensions;
using StS2Mod.StS2ModCode.Powers;

namespace MedievalHextech.Characters.PlagueDoctor.Prismatic;

/// <summary>
/// 有大病（棱彩）。
/// 每当你造成未被格挡的攻击伤害时，给予敌人 5 层疫病（参考涂药细针）。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Prismatic, "POISON", null, 17, "venomousBladeRune")]
public sealed class MhtBigSickness : MhtRuneBase
{
    private const decimal Stacks = 5m;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<PlaguePower>()
    ];

    protected override async Task OnDamageGiven(
        PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner.Creature
            || !props.IsPoweredAttack()
            || result.UnblockedDamage <= 0
            || target.Side == CombatSide.Player
            || !target.IsAlive)
        {
            return;
        }

        await PowerCmd.Apply<PlaguePower>(
            choiceContext, target, Stacks, Owner.Creature, cardSource);
    }
}
