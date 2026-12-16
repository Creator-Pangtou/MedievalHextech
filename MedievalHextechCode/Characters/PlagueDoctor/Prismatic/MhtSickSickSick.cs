using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.ValueProps;
using StS2Mod.StS2ModCode.Powers;

namespace MedievalHextech.Characters.PlagueDoctor.Prismatic;

/// <summary>
/// 病！病！病！（棱彩）。
/// 敌人的回合开始时，失去与其疫病层数相等的生命值。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Prismatic, "POISON", null, 22, "miserableFateRune")]
public sealed class MhtSickSickSick : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<PlaguePower>()
    ];

    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (IsCanonical || Owner == null || side != CombatSide.Enemy || Owner.Creature.IsDead)
        {
            return;
        }

        try
        {
            foreach (Creature enemy in participants.Where(static creature => creature.IsAlive).ToList())
            {
                PlaguePower? plague = enemy.GetPower<PlaguePower>();
                if (plague is not { Amount: > 0 })
                {
                    continue;
                }

                await MhtDamage.DamageAsync(
                    new ThrowingPlayerChoiceContext(), [enemy], plague.Amount,
                    ValueProp.Unblockable | ValueProp.Unpowered, null);
            }
        }
        catch (Exception ex)
        {
            MhtLog.Error($"SickSickSick: {ex}");
        }
    }
}
