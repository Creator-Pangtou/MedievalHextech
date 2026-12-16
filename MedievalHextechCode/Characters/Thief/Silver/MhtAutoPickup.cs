using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StS2Mod.ThiefCode.Powers;

namespace MedievalHextech.Characters.Thief.Silver;

/// <summary>
/// 自动拾取（白）。
/// 你造成未被格挡的攻击伤害时，获得等量层数的赃物（只算损失生命值，不算溢出）。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Silver, "ECONOMY", null, 14, "collectorRune")]
public sealed class MhtAutoPickup : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<LootPower>()
    ];

    protected override async Task OnDamageGiven(
        PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner.Creature
            || !props.IsPoweredAttack()
            || result.UnblockedDamage <= 0
            || target.Side == CombatSide.Player
            || !Owner.Creature.IsAlive)
        {
            return;
        }

        await PowerCmd.Apply<LootPower>(
            choiceContext, Owner.Creature, result.UnblockedDamage, Owner.Creature, cardSource);
    }
}
