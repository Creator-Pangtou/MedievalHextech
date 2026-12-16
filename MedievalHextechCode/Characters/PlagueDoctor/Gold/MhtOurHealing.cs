using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MedievalHextech.Characters.PlagueDoctor.Gold;

/// <summary>
/// 我们的治疗（金）。
/// 任何其他单位回复生命值时，你回复等量生命值；战斗开始时，所有单位获得 2 层再生。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Gold, "SURVIVAL", null, 12, "ourHealingRune")]
public sealed class MhtOurHealing : MhtRuneBase
{
    private bool _healing;

    protected override IEnumerable<DynamicVar> BuildVars() =>
    [
        new PowerVar<RegenPower>(2m)
    ];

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<RegenPower>()
    ];

    protected override async Task OnCombatStart()
    {
        if (Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        Flash();
        var choiceContext = new ThrowingPlayerChoiceContext();
        decimal amount = DynamicVars["RegenPower"].BaseValue;

        foreach (Creature creature in combatState.Creatures.Where(static c => c.IsAlive).ToList())
        {
            await PowerCmd.Apply<RegenPower>(
                choiceContext, creature, amount, Owner.Creature, null);
        }
    }

    protected override async Task OnCurrentHpChanged(Creature creature, decimal delta)
    {
        if (delta <= 0m || creature == Owner.Creature || _healing)
        {
            return;
        }

        _healing = true;
        try
        {
            await CreatureCmd.Heal(Owner.Creature, delta);
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name} heal echo failed: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            _healing = false;
        }
    }
}
