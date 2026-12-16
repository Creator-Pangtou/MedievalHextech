using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.PaladinCode.Keywords;
using StS2Mod.PaladinCode.Powers;

namespace MedievalHextech.Characters.Paladin.Prismatic;

/// <summary>
/// 环字辈（原「好多环啊」，棱彩）。
/// 你的攻击牌具有光环；同名攻击牌仍会顶掉光环堆中的旧牌。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Prismatic, "STACKING", null, 13, "circleOfDeathRune")]
public sealed class MhtSoManyRings : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(PaladinKeywords.Aura)
    ];

    protected override async Task OnCombatStart()
    {
        if (Owner.PlayerCombatState is not { } playerCombat)
        {
            return;
        }

        List<CardModel> attacks = playerCombat.AllCards
            .Where(static card => card.Type == CardType.Attack)
            .ToList();
        if (attacks.Count == 0)
        {
            return;
        }

        Flash();
        await PowerCmd.Apply<AuraManagerPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature, null, silent: true);

        foreach (CardModel card in attacks)
        {
            Apply(card);
        }
    }

    /// <summary>战斗中生成的攻击牌也要挂光环，否则只显示关键词、不进光环堆。</summary>
    public override Task AfterCardEnteredCombat(CardModel card)
    {
        if (IsCanonical || Owner == null || card.Owner != Owner)
        {
            return Task.CompletedTask;
        }

        if (card.Type == CardType.Attack)
        {
            Apply(card);
        }

        return Task.CompletedTask;
    }

    private static void Apply(CardModel card)
    {
        if (card.Keywords.Contains(PaladinKeywords.Aura))
        {
            return;
        }

        MhtAura.Mark(card);
        card.AddKeyword(PaladinKeywords.Aura);
    }
}
