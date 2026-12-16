using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.PaladinCode.Keywords;
using StS2Mod.PaladinCode.Powers;

namespace MedievalHextech.Characters.Paladin.Gold;

/// <summary>
/// 你相信光吗（金）。
/// 战斗开始时，打出牌组中所有光环牌（含被「升级：圣光护体」赋予光环的牌）。
///
/// 光环牌入堆由主模组统一负责（含自动打出的通用光环）；本符文只负责选牌、自动打出。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Gold, "SURVIVAL", null, 7, "enlightenmentRune")]
public sealed class MhtBelieveInLight : MhtRuneBase
{
    private bool _playedThisCombat;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(PaladinKeywords.Aura)
    ];

    protected override async Task OnCombatStart()
    {
        _playedThisCombat = false;

        var combat = Owner.Creature.CombatState;
        if (combat == null)
        {
            return;
        }

        bool hasAura = Owner.Deck.Cards.Any(static card => card.Keywords.Contains(PaladinKeywords.Aura))
            || (Owner.PlayerCombatState?.AllCards.Any(static card => card.Keywords.Contains(PaladinKeywords.Aura)) ?? false);
        if (!hasAura)
        {
            return;
        }

        await PowerCmd.Apply<AuraManagerPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature, null, silent: true);
    }

    protected override async Task OnPlayerTurnStart(
        PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        if (_playedThisCombat || Owner.PlayerCombatState is not { } playerCombat)
        {
            return;
        }

        _playedThisCombat = true;

        List<CardModel> auras = playerCombat.AllCards
            .Where(static card => card.Keywords.Contains(PaladinKeywords.Aura))
            .Where(static card => card.Pile?.Type is PileType.Draw or PileType.Hand or PileType.Discard)
            .ToList();

        if (auras.Count == 0)
        {
            return;
        }

        Flash();

        foreach (CardModel card in auras)
        {
            CardPileAddResult result = await CardPileCmd.Add(card, PileType.Play);
            if (!result.success || card.Pile?.Type != PileType.Play)
            {
                continue;
            }

            await CardCmd.AutoPlay(choiceContext, card, null);
        }
    }
}
