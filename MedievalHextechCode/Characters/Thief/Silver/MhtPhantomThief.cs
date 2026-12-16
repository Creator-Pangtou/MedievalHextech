using BaseLib.Utils;
using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using StS2Mod.ThiefCode.Testing;

namespace MedievalHextech.Characters.Thief.Silver;

/// <summary>
/// 怪盗（白）。
/// 将你本局偷取的卡池中的所有稀有卡牌加入你的牌组，它们的耗能为 0。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Silver, "ECONOMY", null, 13, "trickLicenseRune")]
public sealed class MhtPhantomThief : MhtRuneBase
{
    // 费用归属于发放的卡牌实例，不能按卡名或玩家当前是否持有符文判断。
    private static readonly SavedSpireField<CardModel, bool> Free =
        new(() => false, "MedievalHextechPhantomThief");

    internal static void RegisterField() => Free.CopyOnClone();

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetWithModifiers))]
    internal static class CostPatch
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(CardModel ____card, ref int __result)
        {
            if (__result > 0 && !____card.IsCanonical && Free[____card])
                __result = 0;
        }
    }

    // X 费的支付路径绕过 GetWithModifiers。保留 X 的结算机制，实际支付 0。
    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetAmountToSpend))]
    internal static class SpendPatch
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(CardModel ____card, ref int __result)
        {
            if (__result > 0 && !____card.IsCanonical && Free[____card])
                __result = 0;
        }
    }

    protected override async Task OnObtained()
    {
        List<CardModel> stolen = CrossPoolInjection.Extras(
            Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint);

        List<CardModel> rares = stolen
            .Where(static card => card.Rarity == CardRarity.Rare)
            .GroupBy(static card => card.Id)
            .Select(static group => group.First())
            .ToList();

        if (rares.Count == 0)
        {
            MhtLog.Info("怪盗: the stolen pool has no rare cards for this run.");
            return;
        }

        Flash();
        foreach (CardModel canonical in rares)
        {
            CardModel copy = Owner.RunState.CreateCard(canonical, Owner);
            Free[copy] = true;
            copy.EnergyCost.SetCustomBaseCost(0);
            CardPileAddResult result = await CardPileCmd.Add(copy, PileType.Deck);
            if (!result.success) continue;
            if (result.cardAdded != copy)
            {
                Free[result.cardAdded] = true;
                result.cardAdded.EnergyCost.SetCustomBaseCost(0);
            }
            SaveManager.Instance.MarkCardAsSeen(result.cardAdded);
            CardCmd.PreviewCardPileAdd(result, 2f);
        }
    }
}
