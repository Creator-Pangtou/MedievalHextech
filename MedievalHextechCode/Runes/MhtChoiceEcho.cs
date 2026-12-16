using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace MedievalHextech.Runes;

/// <summary>
/// 「选择后把未选中的候选复制并打出」的公共观察器（升级：随机应变用）。
///
/// 不复制/重写卡牌自己的选择逻辑：在目标卡的 BeforeHandDraw 前后 arm/take，
/// 期间捕获 <see cref="CardSelectCmd.FromChooseACardScreen"/> 的候选与结果，
/// 等原方法跑完（已 Transform）后，把其余候选的 dupe 自动打出。
/// dupe（IsDupe）打完进 Limbo，不进弃牌堆 —— 与本体「历史课」一致。
/// </summary>
public static class MhtChoiceEcho
{
    private readonly record struct Selection(IReadOnlyList<CardModel> Cards, CardModel? Chosen);

    private sealed class Slot
    {
        public bool Armed;
        public IReadOnlyList<CardModel>? Cards;
        public CardModel? Chosen;
    }

    private static readonly ConditionalWeakTable<Player, Slot> Slots = new();

    public static void Arm(Player player)
    {
        Slot slot = Slots.GetOrCreateValue(player);
        slot.Armed = true;
        slot.Cards = null;
        slot.Chosen = null;
    }

    public static void Disarm(Player player)
    {
        if (Slots.TryGetValue(player, out Slot? slot))
        {
            slot.Armed = false;
            slot.Cards = null;
            slot.Chosen = null;
        }
    }

    private static bool IsArmed(Player player) =>
        Slots.TryGetValue(player, out Slot? slot) && slot.Armed;

    private static Selection? Take(Player player)
    {
        if (!Slots.TryGetValue(player, out Slot? slot) || !slot.Armed)
        {
            return null;
        }

        slot.Armed = false;
        Selection? result = slot.Cards is null ? null : new Selection(slot.Cards!, slot.Chosen);
        slot.Cards = null;
        slot.Chosen = null;
        return result;
    }

    public static async Task ReplayUnchosenAsync(PlayerChoiceContext choiceContext, Player player)
    {
        Selection? selection = Take(player);
        if (selection is not { } value || value.Chosen is not { } chosen)
        {
            return;
        }

        foreach (CardModel card in value.Cards)
        {
            if (ReferenceEquals(card, chosen))
            {
                continue;
            }

            if (player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
            {
                return;
            }

            try
            {
                await CardCmd.AutoPlay(choiceContext, card.CreateDupe(player), null);
            }
            catch (Exception ex)
            {
                MhtLog.Error($"choice echo replay {card.Id.Entry}: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    /// <summary>选择命令返回后捕获候选与结果（只在本观察器 arm 期间生效）。</summary>
    [HarmonyPatch(typeof(CardSelectCmd), nameof(CardSelectCmd.FromChooseACardScreen))]
    internal static class CapturePatch
    {
        [HarmonyPostfix]
        private static void Postfix(
            IReadOnlyList<CardModel> cards, Player player, ref Task<CardModel?> __result)
        {
            if (!IsArmed(player))
            {
                return;
            }

            __result = CaptureAsync(__result, cards, player);
        }

        private static async Task<CardModel?> CaptureAsync(
            Task<CardModel?> original, IReadOnlyList<CardModel> cards, Player player)
        {
            CardModel? chosen = await original;
            if (Slots.TryGetValue(player, out Slot? slot) && slot.Armed)
            {
                slot.Cards = cards;
                slot.Chosen = chosen;
            }

            return chosen;
        }
    }
}
