using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.ScholarCode.Cards;
using StS2Mod.ScholarCode.Keywords;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 升级：幻象分身（白）。
/// 幻象分身的守藏效果触发时，你获得 5 点格挡。
/// 获得时：牌组里没有幻象分身则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "SURVIVAL", null, 3, "nowYouSeeMeRune")]
public sealed class MhtUpgradePhantomDouble : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(PhantomDouble);
    private const decimal BlockAmount = 5m;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<PhantomDouble>(),
        HoverTipFactory.FromKeyword(ScholarKeywords.Hoard)
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<PhantomDouble>(Owner);
    }

    /// <summary>
    /// 幻象分身的守藏是 async 方法：postfix 替换返回的 Task，
    /// 等它跑完（伤害/复制都结算后）再补格挡。
    /// 被动保留与主动触发（保养藏书/擦亮）都会经过这个方法。
    /// </summary>
    [HarmonyPatch(typeof(PhantomDouble), "OnHoardRetainedAsync")]
    internal static class PhantomDoubleHoardPatch
    {
        [HarmonyPostfix]
        private static void Postfix(PhantomDouble __instance, ref Task __result)
        {
            __result = WrapAsync(__instance, __result);
        }

        private static async Task WrapAsync(PhantomDouble card, Task original)
        {
            try
            {
                await original;
            }
            catch (Exception ex)
            {
                MhtLog.Error($"PhantomDouble hoard original failed: {ex}");
            }

            try
            {
                if (card.Owner?.GetRelic<MhtUpgradePhantomDouble>() is not { } rune)
                {
                    return;
                }

                rune.Flash();
                await MhtActions.GainBlock(rune.Owner.Creature, BlockAmount);
            }
            catch (Exception ex)
            {
                MhtLog.Error($"PhantomDouble hoard rune failed: {ex}");
            }
        }
    }
}
