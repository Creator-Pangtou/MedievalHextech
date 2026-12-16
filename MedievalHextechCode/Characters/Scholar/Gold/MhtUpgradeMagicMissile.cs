using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Cards;
using StS2Mod.ScholarCode.Powers;

namespace MedievalHextech.Characters.Scholar.Gold;

/// <summary>
/// 升级：魔弹术（金）。
/// 你的魔弹术或魔爆术额外受到 3 点智慧加成；打出魔弹术或魔爆术会使你获得 1 点智慧。
/// 获得时：牌组里两张都没有则补 1 张魔弹术。
///
/// 两张牌的智慧倍率都读 ScholarCard.WisdomOf，所以在那里加 +3；
/// 魔爆术的费用也读同一入口，因此这 3 点智慧会顺带让它更便宜（卡面口径一致）。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Gold, "OUTPUT", null, 9, "magicMissileRune")]
public sealed class MhtUpgradeMagicMissile : MhtRuneBase, IMhtStarterUpgradeRune
{
    public IReadOnlyList<Type> StarterDeckCardTypes =>
        [typeof(MagicMissile), typeof(MagicDetonation)];
    private const decimal ExtraWisdom = 3m;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<MagicMissile>(),
        HoverTipFactory.FromCard<MagicDetonation>()
    ];

    protected override async Task OnObtained()
    {
        if (!MhtActions.DeckContains<MagicMissile>(Owner)
            && !MhtActions.DeckContains<MagicDetonation>(Owner))
        {
            await MhtActions.AddCardToDeck<MagicMissile>(Owner);
        }
    }

    protected override async Task OnCardPlayed(
        PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not (MagicMissile or MagicDetonation))
        {
            return;
        }

        if (!cardPlay.IsFirstInSeries)
        {
            return;
        }

        await MhtActions.ApplyPower<WisdomPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, cardPlay.Card);
    }

    /// <summary>魔弹术 / 魔爆术的智慧值 +3（只对持符文的玩家的实战牌，不影响图鉴）。</summary>
    [HarmonyPatch(typeof(ScholarCard), "WisdomOf")]
    internal static class ExtraWisdomPatch
    {
        [HarmonyPostfix]
        private static void Postfix(CardModel card, ref decimal __result)
        {
            if (card.IsCanonical || card is not (MagicMissile or MagicDetonation))
            {
                return;
            }

            if (card.Owner?.GetRelic<MhtUpgradeMagicMissile>() != null)
            {
                __result += ExtraWisdom;
            }
        }
    }
}
