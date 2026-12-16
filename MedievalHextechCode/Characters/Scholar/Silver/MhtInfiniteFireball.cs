using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Cards;
using StS2Mod.ScholarCode.Keywords;
using StS2Mod.ScholarCode.Utils;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 无限火球（白）。
/// 每打出一张法术牌，将一张炎爆术加入你的手牌。
/// 你的炎爆术额外受到 2 点智慧加成。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "OUTPUT", null, 15, "infernalDragonSoulRune")]
public sealed class MhtInfiniteFireball : MhtRuneBase
{
    private const decimal ExtraWisdom = 2m;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Pyroblast>(),
        HoverTipFactory.FromKeyword(ScholarKeywords.Spell)
    ];

    protected override async Task OnCardPlayed(
        PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.PlayIndex != 0
            || cardPlay.Card is not { } played
            || played.Owner != Owner
            || !SpellRules.IsSpell(played))
        {
            return;
        }

        if (Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        Flash();
        CardModel fireball = combatState.CreateCard<Pyroblast>(Owner);
        await CardPileCmd.AddGeneratedCardsToCombat(
            [fireball], PileType.Hand, Owner, CardPilePosition.Bottom);
    }

    /// <summary>炎爆术的智慧值 +2（只对持符文的玩家的实战牌，不影响图鉴）。</summary>
    [HarmonyPatch(typeof(ScholarCard), "WisdomOf")]
    internal static class ExtraWisdomPatch
    {
        [HarmonyPostfix]
        private static void Postfix(CardModel card, ref decimal __result)
        {
            if (card.IsCanonical || card is not Pyroblast)
            {
                return;
            }

            if (card.Owner?.GetRelic<MhtInfiniteFireball>() != null)
            {
                __result += ExtraWisdom;
            }
        }
    }
}
