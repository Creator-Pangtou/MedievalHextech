using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace MedievalHextech.Characters.PlagueDoctor.Silver;

/// <summary>
/// 老霸倒了（白）。
/// 每回合开始时，失去 2 点生命值，获得 16 点格挡。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Silver, "SURVIVAL", null, 3, "bloodIdolRune")]
public sealed class MhtFallenBully : MhtRuneBase
{
    protected override async Task OnPlayerTurnStart(
        PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        await MhtDamage.DamageAsync(
            choiceContext, [Owner.Creature], 2m,
            ValueProp.Unblockable | ValueProp.Unpowered, Owner.Creature);

        if (!Owner.Creature.IsDead)
        {
            await MhtActions.GainBlock(Owner.Creature, 16m);
        }
    }
}
