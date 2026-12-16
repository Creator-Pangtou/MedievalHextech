using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using StS2Mod.ThiefCode.Cards;
using StS2Mod.ThiefCode.Powers;
using StS2Mod.ThiefCode.Utils;

namespace MedievalHextech.Characters.Thief;

/// <summary>
/// 「点子王」与「他山之石」对预谋消耗口径的改写。
///
/// 主模组原规则：打出攻击牌后**整叠清空**预谋。
///  · 他山之石：非黑色攻击牌不消耗预谋（直接跳过清空）；
///  · 点子王：其余攻击牌只扣 2 点（不足 2 点时扣到 0）；
///  · 两者同时持有：非黑色攻击牌 0 点，其余 2 点。
/// 冻结（精心谋划）与不消耗预谋的牌（技能等）保持主模组原判据。
/// </summary>
[HarmonyPatch(typeof(PremeditationPower), nameof(PremeditationPower.AfterCardPlayed))]
internal static class MhtPremeditationSpending
{
    [HarmonyPrefix]
    private static bool Prefix(
        PremeditationPower __instance, PlayerChoiceContext choiceContext,
        CardPlay cardPlay, ref Task __result)
    {
        try
        {
            Player? player = __instance.Owner.Player;
            if (player == null)
            {
                return true;
            }

            bool ideaKing = player.GetRelic<Gold.MhtIdeaKing>() != null;
            bool stone = player.GetRelic<Gold.MhtStoneFromOtherHills>() != null;
            if (!ideaKing && !stone)
            {
                return true;
            }

            if (__instance.Amount <= 0m)
            {
                __result = Task.CompletedTask;
                return false;
            }

            if (PremeditationLockPower.IsActive(__instance.Owner))
            {
                __result = Task.CompletedTask;
                return false;
            }

            if (cardPlay?.Card is not { } card || card.Owner?.Creature != __instance.Owner)
            {
                return true;
            }

            bool clears = card is ThiefCard thief
                ? thief.ClearsPremeditation
                : card.Type == CardType.Attack;
            if (!clears)
            {
                return true;
            }

            if (stone && CardUsability.IsNonBlack(card, __instance.Owner))
            {
                __result = Task.CompletedTask;
                return false;
            }

            if (ideaKing)
            {
                int spend = Math.Min(2, (int)__instance.Amount);
                __result = PowerCmd.ModifyAmount(choiceContext, __instance, -spend, null, null);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            MhtLog.Error($"premeditation spending patch: {ex}");
            return true;
        }
    }
}
