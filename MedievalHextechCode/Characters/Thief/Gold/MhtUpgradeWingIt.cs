using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.ThiefCode.Cards;

namespace MedievalHextech.Characters.Thief.Gold;

/// <summary>
/// 升级：随机应变（金）。
/// 选择随机应变或千面的变化时，打出未选择的两张牌的复制；复制不会加入弃牌堆（同本体历史课）。
/// 获得时：牌组里两种都没有则补 1 张随机应变。
///
/// 不重写卡牌的候选/选择逻辑：在 BeforeHandDraw 外套一层观察器，
/// 捕获本次三选一的候选与结果，等原方法 Transform 完之后把其余候选的 dupe 自动打出。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Gold, "TRICK", null, 4, "manipulateRealityRune")]
public sealed class MhtUpgradeWingIt : MhtRuneBase, IMhtStarterUpgradeRune
{
    public IReadOnlyList<Type> StarterDeckCardTypes => [typeof(WingIt), typeof(ThousandFaces)];
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<WingIt>(),
        HoverTipFactory.FromCard<ThousandFaces>()
    ];

    protected override async Task OnObtained()
    {
        if (!Owner.Deck.Cards.Any(static card => card is WingIt or ThousandFaces))
        {
            await MhtActions.AddCardToDeck<WingIt>(Owner);
        }
    }

    [HarmonyPatch(typeof(WingIt), nameof(WingIt.BeforeHandDraw))]
    internal static class WingItPatch
    {
        [HarmonyPrefix]
        private static void Prefix(WingIt __instance, Player player)
        {
            if (player == __instance.Owner
                && __instance.Owner?.GetRelic<MhtUpgradeWingIt>() != null)
            {
                MhtChoiceEcho.Arm(player);
            }
        }

        [HarmonyPostfix]
        private static void Postfix(
            WingIt __instance, Player player, PlayerChoiceContext choiceContext,
            ref Task __result)
        {
            if (player == __instance.Owner
                && __instance.Owner?.GetRelic<MhtUpgradeWingIt>() != null)
            {
                __result = EchoAsync(player, choiceContext, __result);
            }
        }

        private static async Task EchoAsync(
            Player player, PlayerChoiceContext choiceContext, Task original)
        {
            try
            {
                await original;
            }
            catch (Exception ex)
            {
                MhtChoiceEcho.Disarm(player);
                MhtLog.Error($"UpgradeWingIt original: {ex}");
                return;
            }

            await MhtChoiceEcho.ReplayUnchosenAsync(choiceContext, player);
        }
    }

    [HarmonyPatch(typeof(ThousandFaces), nameof(ThousandFaces.BeforeHandDraw))]
    internal static class ThousandFacesPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ThousandFaces __instance, Player player)
        {
            if (player == __instance.Owner
                && __instance.Owner?.GetRelic<MhtUpgradeWingIt>() != null)
            {
                MhtChoiceEcho.Arm(player);
            }
        }

        [HarmonyPostfix]
        private static void Postfix(
            ThousandFaces __instance, Player player, PlayerChoiceContext choiceContext,
            ref Task __result)
        {
            if (player == __instance.Owner
                && __instance.Owner?.GetRelic<MhtUpgradeWingIt>() != null)
            {
                __result = EchoAsync(player, choiceContext, __result);
            }
        }

        private static async Task EchoAsync(
            Player player, PlayerChoiceContext choiceContext, Task original)
        {
            try
            {
                await original;
            }
            catch (Exception ex)
            {
                MhtChoiceEcho.Disarm(player);
                MhtLog.Error($"UpgradeWingIt original: {ex}");
                return;
            }

            await MhtChoiceEcho.ReplayUnchosenAsync(choiceContext, player);
        }
    }
}
