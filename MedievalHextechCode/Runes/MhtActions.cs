using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.ValueProps;

namespace MedievalHextech.Runes;

/// <summary>符文效果常用动作的薄封装；统一走原版命令，保证联机同步。</summary>
public static class MhtActions
{
    public static Task ApplyPower<T>(
        PlayerChoiceContext choiceContext, Creature target, decimal amount,
        Creature? applier, CardModel? cardSource = null) where T : PowerModel
    {
        // 0 层 Apply 会被原版跳过；显式挡一下，避免无意义调用。
        return amount <= 0
            ? Task.CompletedTask
            : PowerCmd.Apply<T>(choiceContext, target, amount, applier, cardSource);
    }

    public static async Task ApplyPowerToAllEnemies<T>(
        PlayerChoiceContext choiceContext, Player owner, decimal amount) where T : PowerModel
    {
        if (amount <= 0)
        {
            return;
        }

        var combat = owner.Creature.CombatState;
        if (combat == null)
        {
            return;
        }

        foreach (Creature enemy in combat.Creatures
                     .Where(static c => c.Side == CombatSide.Enemy && c.IsAlive)
                     .ToList())
        {
            await ApplyPower<T>(choiceContext, enemy, amount, owner.Creature);
        }
    }

    public static Task GainBlock(Creature target, decimal amount) =>
        amount <= 0
            ? Task.CompletedTask
            : CreatureCmd.GainBlock(target, amount, ValueProp.Unpowered, null);

    public static Task Damage(
        PlayerChoiceContext choiceContext, Creature target, decimal amount, Creature? dealer) =>
        amount <= 0
            ? Task.CompletedTask
            : MhtDamage.DamageAsync(
                choiceContext, [target], amount, ValueProp.Unpowered, dealer);

    public static async Task DamageAllEnemies(
        PlayerChoiceContext choiceContext, Player owner, decimal amount)
    {
        if (amount <= 0)
        {
            return;
        }

        var combat = owner.Creature.CombatState;
        if (combat == null)
        {
            return;
        }

        foreach (Creature enemy in combat.Creatures
                     .Where(static c => c.Side == CombatSide.Enemy && c.IsAlive)
                     .ToList())
        {
            await Damage(choiceContext, enemy, amount, owner.Creature);
        }
    }

    // 与海克斯形态符文一致，首回合 AfterPlayerTurnStartLate 自动打出，不补抽。
    internal static async Task PlayOpeningCards(
        PlayerChoiceContext context, Player player, IEnumerable<CardModel> cards)
    {
        foreach (CardModel card in cards)
        {
            if (player.Creature.IsDead) return;
            if (card.Owner != player ||
                card.Pile?.Type is not (PileType.Hand or PileType.Draw or PileType.Discard))
                continue;

            var result = await CardPileCmd.Add(card, PileType.Play);
            if (!result.success || card.Pile?.Type != PileType.Play) continue;

            await CardCmd.AutoPlay(context, card, null);
        }
    }

    public static Task Draw(PlayerChoiceContext choiceContext, Player player, decimal count) =>
        count <= 0
            ? Task.CompletedTask
            : CardPileCmd.Draw(choiceContext, count, player);

    // ---------------------------------------------------------------- 牌组

    /// <summary>无条件加 1 张到牌组（升级类符文及「大法师」等）。</summary>
    public static async Task AddCardToDeck<T>(Player owner) where T : CardModel
    {
        CardModel card = owner.RunState.CreateCard<T>(owner);
        CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
        SaveManager.Instance.MarkCardAsSeen(card);
        CardCmd.PreviewCardPileAdd(result, 2f);
    }
}
