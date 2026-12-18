using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ThiefCode.Keywords;
using StS2Mod.ThiefCode.Utils;

namespace MedievalHextech.Characters.Thief.Gold;

/// <summary>
/// 他山之石（金）。
/// 你的非黑色攻击牌不再消耗预谋值。
/// 每回合开始时将一张随机非黑色攻击牌加入手牌，这张牌在本回合可以免费打出。
/// （预谋消耗改写见 <see cref="MhtPremeditationSpending"/>。）
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Gold, "TRICK", null, 17, "mirrorReflectionRune")]
public sealed class MhtStoneFromOtherHills : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(ThiefKeywords.OtherColor),
        HoverTipFactory.FromKeyword(ThiefKeywords.Premeditation)
    ];

    protected override async Task OnPlayerTurnStart(
        PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || Owner.Creature.IsDead)
        {
            return;
        }

        if (Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        List<CardModel> pool = ModelDb.AllCards
            .Where(static card => card.Type == CardType.Attack
                && card.CanBeGeneratedInCombat
                && card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
            .Where(card => CardUsability.IsNonBlack(card, Owner.Creature)
                && CardUsability.IsUsableByThief(card, Owner))
            .OrderBy(static card => card.Id.Entry, StringComparer.Ordinal)
            .ToList();

        if (pool.Count == 0)
        {
            return;
        }

        int turn = Owner.PlayerCombatState?.TurnNumber ?? 0;
        int index = MhtRng.StableIndex(
            Owner, pool.Count, "stone-from-other-hills", turn.ToString());
        CardModel card = combatState.CreateCard(pool[index], Owner);
        card.SetToFreeThisTurn();

        Flash();
        await CardPileCmd.AddGeneratedCardsToCombat(
            [card], PileType.Hand, Owner, CardPilePosition.Bottom);
    }
}
