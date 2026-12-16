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
/// 圣光背叛了我（白）。
/// 战斗开始时，你的荣辱值变为当前下限；你的荣耀无法增加，只能减少。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Silver, "SURVIVAL", null, 2, "brokenGoldenCrownRune")]
public sealed class MhtLightBetrayedMe : MhtRuneBase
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

    /// <summary>
    /// 用 Late 版本：等「圣光庇佑」这类在 BeforeCombatStart 里改上下限的遗物先跑完，
    /// 再读「当前下限」并设值。
    /// </summary>
    protected override async Task OnCombatStartLate()
    {
        int current = (int)(Owner.Creature.GetPower<GloryPower>()?.Amount ?? 0m);
        int target = -GloryHelper.Floor(Owner.Creature);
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

        if (target != Owner?.Creature || amount <= 0m)
        {
            return false;
        }

        modifiedAmount = 0m;
        return true;
    }
}
