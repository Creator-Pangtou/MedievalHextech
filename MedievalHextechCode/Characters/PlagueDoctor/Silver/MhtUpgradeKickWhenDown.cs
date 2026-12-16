using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.StS2ModCode.Cards;
using StS2Mod.StS2ModCode.Extensions;

namespace MedievalHextech.Characters.PlagueDoctor.Silver;

/// <summary>
/// 升级：趁人之危（白）。
/// 你的趁人之危获得的能量不再具有上限。
/// 获得时：牌组里没有趁人之危则补 1 张。
///
/// 卡牌本身两处 Math.Min(...,5)：卡面预览的 EnergyFromTarget 用 postfix 覆盖，
/// 实战在 OnCardPlayed 里补发超出 5 的部分。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Silver, "STACKING", null, 7, "gloomyCloudsRune")]
public sealed class MhtUpgradeKickWhenDown : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(KickWhenDown);
    private const int VanillaCap = 5;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<KickWhenDown>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<KickWhenDown>(Owner);
    }

    protected override async Task OnCardPlayed(
        PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not KickWhenDown || cardPlay.Target is not { IsAlive: true } target)
        {
            return;
        }

        int extra = DebuffTypeCount(target) - VanillaCap;
        if (extra > 0)
        {
            await PlayerCmd.GainEnergy(extra, Owner);
        }
    }

    [HarmonyPatch(typeof(KickWhenDown), "EnergyFromTarget")]
    internal static class PreviewUncapPatch
    {
        [HarmonyPostfix]
        private static void Postfix(CardModel card, Creature? target, ref decimal __result)
        {
            if (target != null && card.Owner?.GetRelic<MhtUpgradeKickWhenDown>() != null)
            {
                __result = DebuffTypeCount(target);
            }
        }
    }

    /// <summary>与 KickWhenDown.DebuffTypeCount 同口径（排除临时型与机制型）。</summary>
    private static int DebuffTypeCount(Creature target)
    {
        try
        {
            return target.Powers
                .Where(static power =>
                    power.IsDebuff() && !power.IsMechanicDebuff() && power is not ITemporaryPower)
                .Select(static power => power.GetType())
                .Distinct()
                .Count();
        }
        catch
        {
            return 0;
        }
    }
}
