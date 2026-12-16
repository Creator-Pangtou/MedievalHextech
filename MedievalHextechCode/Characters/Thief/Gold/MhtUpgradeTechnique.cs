using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using StS2Mod.ThiefCode.Cards;
using StS2Mod.ThiefCode.Utils;

namespace MedievalHextech.Characters.Thief.Gold;

/// <summary>
/// 升级：手法（金）。
/// 你的手法改为将手牌变化为随机*非黑色*的先古卡牌（随机池与千面一致）。
/// 获得时：牌组里没有手法则补 1 张。
///
/// 手法是 sealed、替换池写死在 OnPlay 里；用 prefix 替换成同一套流程，只换候选池。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Gold, "TRICK", null, 6, "chainInSleeveRune")]
public sealed class MhtUpgradeTechnique : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(Technique);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Technique>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<Technique>(Owner);
    }

    [HarmonyPatch(typeof(Technique), "OnPlay")]
    internal static class TechniquePoolPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            Technique __instance, PlayerChoiceContext choiceContext, CardPlay cardPlay,
            ref Task __result)
        {
            if (__instance.Owner?.GetRelic<MhtUpgradeTechnique>() == null)
            {
                return true;
            }

            __result = RunAsync(__instance, choiceContext, cardPlay);
            return false;
        }

        private static async Task RunAsync(
            Technique card, PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            try
            {
                if (card.Owner is not { } owner)
                {
                    return;
                }

                await CreatureCmd.GainBlock(owner.Creature, card.DynamicVars.Block, cardPlay);

                if (owner.Creature.CombatState is not { } combatState)
                {
                    return;
                }

                Rng rng = owner.RunState.Rng.CombatCardSelection;

                CardModel? chosen;
                if (card.IsUpgraded)
                {
                    var prefs = new CardSelectorPrefs(
                        CardSelectorPrefs.TransformSelectionPrompt, 1);
                    chosen = (await CardSelectCmd.FromHand(
                        choiceContext, owner, prefs, source => source.IsTransformable, card))
                        .FirstOrDefault();
                }
                else
                {
                    List<CardModel> pickable =
                    [
                        .. PileType.Hand.GetPile(owner).Cards.Where(source => source.IsTransformable)
                    ];
                    chosen = pickable.TakeRandom(1, rng).FirstOrDefault();
                }

                if (chosen is null || chosen.Pile?.Type != PileType.Hand)
                {
                    return;
                }

                // 千面同款池：非黑色、先古、可被盗贼使用。
                List<CardModel> options = ModelDb.AllCards
                    .Where(source => source.Rarity == CardRarity.Ancient
                                     && source.Id != chosen.Id
                                     && CardUsability.IsNonBlack(source, owner.Creature))
                    .WhereUsable(owner)
                    .Distinct()
                    .ToList();
                if (options.Count == 0)
                {
                    return;
                }

                CardModel replacement = combatState.CreateCard(
                    options.TakeRandom(1, rng).First(), owner);
                await CardCmd.Transform(chosen, replacement);
            }
            catch (Exception ex)
            {
                MhtLog.Error($"UpgradeTechnique: {ex}");
            }
        }
    }
}
