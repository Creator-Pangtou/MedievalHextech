using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 升级：魔法石（白）。
/// 你的魔法石可以被升级任意次；每次升级使打出时获得的智慧和守藏给予的虚弱层数都 +1。
/// 获得时：向牌组加入 1 张对应牌，并升级现有的魔法石。
///
/// 主模组里 MagicStone 是 sealed、守藏层数写死 1，这里用窄补丁叠加：
///  · MaxUpgradeLevel：持符文时放开到 999；
///  · OnUpgrade：每次升级给 DynamicVars["Wisdom"] +1；
///  · OnHoardRetainedAsync：仅持符文时升级过的魔法石守藏改为 1 + 升级次数层虚弱。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "STACKING", null, 5, "hiddenGemUpgradeRune")]
public sealed class MhtUpgradeMagicStone : MhtRuneBase, IMhtStarterUpgradeRune
{
    public override Type? SelectionFooterCardType => typeof(MagicStone);
    public IReadOnlyList<Type> StarterDeckCardTypes => [typeof(MagicStone)];
    private const int UpgradeCap = 999;

    [ThreadStatic] private static int _loadingLevels;

    // CurrentUpgradeLevel 的 setter 会检查上限。仅对正在还原的多级卡放开，
    // 不把读档状态当成智慧或守藏加成的依据。
    [HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable))]
    internal static class DeserializationGuard
    {
        [HarmonyPrefix]
        private static void Prefix(MegaCrit.Sts2.Core.Saves.Runs.SerializableCard __0, out int __state)
        {
            __state = _loadingLevels;
            _loadingLevels = __0.CurrentUpgradeLevel;
        }

        [HarmonyFinalizer]
        private static void Finalizer(int __state) => _loadingLevels = __state;
    }

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<MagicStone>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.AddCardToDeck<MagicStone>(Owner);

        foreach (MagicStone card in Owner.Deck.Cards.OfType<MagicStone>())
        {
            if (card.IsUpgradable)
            {
                CardCmd.Upgrade(card);
            }
        }

        if (Owner.PlayerCombatState is { } playerCombat)
        {
            foreach (MagicStone card in playerCombat.AllCards.OfType<MagicStone>())
            {
                if (card.IsUpgradable)
                {
                    CardCmd.Upgrade(card);
                }
            }
        }
    }

    private static bool HasUpgrade(MagicStone card) =>
        !card.IsCanonical && card.Owner?.GetRelic<MhtUpgradeMagicStone>() != null;

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.MaxUpgradeLevel), MethodType.Getter)]
    internal static class MaxUpgradeLevelPatch
    {
        [HarmonyPostfix]
        private static void Postfix(CardModel __instance, ref int __result)
        {
            if (__instance is not MagicStone stone || stone.IsCanonical) return;
            if (_loadingLevels > 1 && stone.Owner == null)
                __result = Math.Max(__result, _loadingLevels);
            else if (HasUpgrade(stone))
                __result = Math.Max(__result, UpgradeCap);
        }
    }

    [HarmonyPatch(typeof(MagicStone), "OnUpgrade")]
    internal static class OnUpgradePatch
    {
        [HarmonyPostfix]
        private static void Postfix(MagicStone __instance)
        {
            if (HasUpgrade(__instance))
                __instance.DynamicVars["Wisdom"].BaseValue = 1m + __instance.CurrentUpgradeLevel;
        }
    }

    // 0.111 / 0.115 均先还原牌组再还原遗物。UpgradeInternal 直接逐级重放，
    // 此时牌还没有主人，等遗物还原后再确认是否需要恢复加成。
    [HarmonyPatch(typeof(Player), "PopulateRelics")]
    internal static class RestoreWisdomPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Player __instance)
        {
            if (__instance.GetRelic<MhtUpgradeMagicStone>() == null) return;
            foreach (MagicStone stone in __instance.Deck.Cards.OfType<MagicStone>())
            {
                if (stone.CurrentUpgradeLevel > 0)
                    stone.DynamicVars["Wisdom"].BaseValue = 1m + stone.CurrentUpgradeLevel;
            }
        }
    }

    /// <summary>升级过的魔法石：守藏虚弱层数 = 1 + 升级次数。</summary>
    [HarmonyPatch(typeof(MagicStone), "OnHoardRetainedAsync")]
    internal static class HoardWeakPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            MagicStone __instance, PlayerChoiceContext choiceContext, ref Task __result)
        {
            if (__instance.CurrentUpgradeLevel <= 0 || !HasUpgrade(__instance))
            {
                return true;
            }

            __result = ApplyUpgradedHoard(__instance, choiceContext);
            return false;
        }

        private static async Task ApplyUpgradedHoard(
            MagicStone card, PlayerChoiceContext choiceContext)
        {
            if (card.Owner is not { } owner || card.CombatState is not { } state)
            {
                return;
            }

            Creature? target = owner.RunState.Rng.CombatTargets.NextItem(state.HittableEnemies);
            if (target is null)
            {
                return;
            }

            // 守藏触发不是「打出」：cardSource 必须为 null（不安油灯口径）。
            await PowerCmd.Apply<WeakPower>(
                choiceContext, target, 1m + card.CurrentUpgradeLevel, owner.Creature, null);
        }
    }
}
