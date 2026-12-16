using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Random;
using StS2Mod.BardCode.Cards;
using StS2Mod.BardCode.Keywords;
using StS2Mod.BardCode.Utils;

namespace MedievalHextech.Characters.Bard.Gold;

/// <summary>
/// 升级：加花（金）。
/// 你的加花可以消耗任意张手牌，并将乐曲牌加入抽牌堆而不是弃牌堆。
/// 获得时：牌组里没有加花则补 1 张。
///
/// 主模组把「至多 3 张 / 进弃牌堆」写死在 OnPlay 里，这里用 prefix 替换成符文版。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Gold, "MELODY", null, 6, "overtoneRune")]
public sealed class MhtUpgradeFill : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(Fill);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Fill>(),
        HoverTipFactory.FromKeyword(BardKeywords.Melody)
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<Fill>(Owner);
    }

    [HarmonyPatch(typeof(Fill), "OnPlay")]
    internal static class FillOnPlayPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            Fill __instance, PlayerChoiceContext choiceContext, CardPlay cardPlay,
            ref Task __result)
        {
            if (__instance.Owner?.GetRelic<MhtUpgradeFill>() == null)
            {
                return true;
            }

            __result = PlayRuneVersion(__instance, choiceContext);
            return false;
        }

        private static async Task PlayRuneVersion(Fill fill, PlayerChoiceContext choiceContext)
        {
            try
            {
                if (fill.Owner is not { } owner || fill.CombatState is not { } combat)
                {
                    return;
                }

                if (PileType.Hand.GetPile(owner).Cards.Count == 0)
                {
                    return;
                }

                // 主模组的 selectionScreenPrompt 写死了「至多 3 张」；符文版用本包的
                // 「选择任意张牌」提示（见 localization/*/cards.json）。
                var prompt = new LocString(
                    "cards", "MEDIEVALHEXTECH-FILL_SELECT_ANY");

                List<CardModel> chosen = (await CardSelectCmd.FromHand(
                    choiceContext, owner,
                    new CardSelectorPrefs(prompt, 0, 999999999), null, fill)).ToList();
                if (chosen.Count == 0)
                {
                    return;
                }

                foreach (CardModel card in chosen)
                {
                    await CardCmd.Exhaust(choiceContext, card);
                }

                List<CardModel> pool = MelodyHelper.BardCardsFor(owner, BardKeywords.Melody);
                if (pool.Count == 0)
                {
                    return;
                }

                Rng rng = owner.RunState.Rng.CombatCardSelection;
                var generated = new List<CardModel>(chosen.Count);
                for (int i = 0; i < chosen.Count; i++)
                {
                    CardModel created = combat.CreateCard(
                        pool[rng.NextInt(pool.Count)], owner);
                    if (fill.IsUpgraded)
                    {
                        CardCmd.Upgrade(created, CardPreviewStyle.None);
                    }

                    generated.Add(created);
                }

                CardCmd.PreviewCardPileAdd(
                    await CardPileCmd.AddGeneratedCardsToCombat(
                        generated, PileType.Draw, owner, CardPilePosition.Random),
                    1.5f);
            }
            catch (Exception ex)
            {
                MhtLog.Error($"UpgradeFill: {ex}");
            }
        }
    }
}
