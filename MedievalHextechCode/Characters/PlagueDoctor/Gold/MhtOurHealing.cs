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
    // 同一条治疗调用链中，所有持有者都忽略由本符文复制的治疗。
    // 每个原始治疗仍会分别通知所有持有者，互不阻塞。
    private static readonly AsyncLocal<bool> Echoing = new();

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
        if (delta <= 0m || creature == Owner.Creature || Echoing.Value)
        {
            return;
        }

        Echoing.Value = true;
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
            Echoing.Value = false;
        }
    }
}
