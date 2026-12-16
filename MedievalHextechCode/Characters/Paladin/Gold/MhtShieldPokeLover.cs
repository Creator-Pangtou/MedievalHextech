using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StS2Mod.PaladinCode.Cards;

namespace MedievalHextech.Characters.Paladin.Gold;

/// <summary>
/// 盾戳爱好者（金）。
/// 完全抵挡住伤害也会提高还击的伤害；获得时将 2 张还击加入牌组。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Gold, "SURVIVAL", null, 6, "scaredStiffRune")]
public sealed class MhtShieldPokeLover : MhtRuneBase
{
    private const decimal RiposteGrowth = 1m;
    private const int RiposteCopies = 2;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Riposte>()
    ];

    protected override async Task OnObtained()
    {
        for (int i = 0; i < RiposteCopies; i++)
        {
            await MhtActions.AddCardToDeck<Riposte>(Owner);
        }
    }

    protected override Task OnDamageReceived(
        PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props,
        Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner.Creature)
        {
            return Task.CompletedTask;
        }

        if (!props.IsPoweredAttack() || dealer == null || dealer.Side == Owner.Creature.Side)
        {
            return Task.CompletedTask;
        }

        if (result.UnblockedDamage > 0)
        {
            return Task.CompletedTask;
        }

        if (Owner.PlayerCombatState is not { } playerCombat)
        {
            return Task.CompletedTask;
        }

        foreach (Riposte riposte in playerCombat.AllCards.OfType<Riposte>())
        {
            if (riposte.Pile?.Type == PileType.Deck)
            {
                continue;
            }

            riposte.DynamicVars.Damage.BaseValue += RiposteGrowth;
        }

        return Task.CompletedTask;
    }
}
