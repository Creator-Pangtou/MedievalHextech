using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using StS2Mod.PaladinCode.Powers;
using StS2Mod.PaladinCode.Utils;

namespace MedievalHextech.Characters.Paladin.Silver;

/// <summary>
/// 信仰圣光吧（白）。
/// 战斗开始时，你的荣耀值变为当前上限；你的荣耀无法减少，只能增加。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Silver, "STACKING", null, 3, "zealotRune")]
public sealed class MhtFaithInHolyLight : MhtRuneBase
{
    private bool _active;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<GloryPower>()
    ];

    protected override Task OnCombatStart()
    {
        _active = false;
        return Task.CompletedTask;
    }

    protected override Task OnCombatEnd(CombatRoom room)
    {
        _active = false;
        return Task.CompletedTask;
    }

    protected override async Task OnCombatStartLate()
    {
        int current = (int)(Owner.Creature.GetPower<GloryPower>()?.Amount ?? 0m);
        int target = GloryHelper.Cap(Owner.Creature);
        if (target == current)
        {
            _active = true;
            return;
        }

        Flash();
        await PowerCmd.Apply<GloryPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature,
            target - current, Owner.Creature, null);
        _active = true;
    }

    public override bool TryModifyPowerAmountReceived(
        PowerModel canonicalPower, Creature target, decimal amount, Creature? applier,
        out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (IsCanonical || !_active || canonicalPower is not GloryPower)
        {
            return false;
        }

        if (target != Owner?.Creature || amount >= 0m)
        {
            return false;
        }

        modifiedAmount = 0m;
        return true;
    }
}
