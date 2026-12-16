using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.ThiefCode.Cards;
using StS2Mod.ThiefCode.Keywords;
using StS2Mod.ThiefCode.Utils;

namespace MedievalHextech.Characters.Thief.Gold;

/// <summary>
/// 升级：九面骰（棱彩）。
/// 你的九面骰打出后，使其自动打出所需的出牌数减少 1（可一直减到 0）。
/// 获得时：牌组里没有九面骰则补 1 张。
///
/// 主模组用私有 `_playsSinceRoll` + 常量 9 判定，且掷出后计数归零；
/// 直接在计数上加偏移会随归零丢失。这里用符文自己的 per-card 状态
/// （Requirement/Count）替换 AfterCardPlayed，保证每次打出骰子都是永久减 1。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Gold, "TRICK", null, 11, "hattrickRune")]
public sealed class MhtUpgradeNineSidedDie : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(NineSidedDie);
    private const int BaseRequirement = 9;

    private sealed class DieState
    {
        public int Requirement = BaseRequirement;
        public int Count;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<NineSidedDie, DieState> States =
        new();

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<NineSidedDie>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<NineSidedDie>(Owner);
    }

    protected override Task OnCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is NineSidedDie die && die.Owner == Owner)
        {
            DieState state = States.GetOrCreateValue(die);
            if (state.Requirement > 0)
            {
                state.Requirement--;
            }
        }

        return Task.CompletedTask;
    }

    [HarmonyPatch(typeof(NineSidedDie), nameof(NineSidedDie.AfterCardPlayed))]
    internal static class DieCountPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            NineSidedDie __instance, PlayerChoiceContext choiceContext, CardPlay cardPlay,
            ref Task __result)
        {
            if (__instance.Owner?.GetRelic<MhtUpgradeNineSidedDie>() == null)
            {
                return true;
            }

            __result = RunAsync(__instance, choiceContext, cardPlay);
            return false;
        }

        private static async Task RunAsync(
            NineSidedDie die, PlayerChoiceContext choiceContext, CardPlay cardPlay)
        {
            try
            {
                if (die.Owner is not { } owner)
                {
                    return;
                }

                // 与 ThiefCard.AfterCardPlayed 同款的预谋标记（骰子本身没有该关键词，保留兼容）。
                if (cardPlay?.Card == die
                    && die.GetKeywordsWithSources(KeywordSources.Local).Contains(ThiefKeywords.Premeditation))
                {
                    await Premeditation.UnlockAsync(choiceContext, owner);
                }

                if (cardPlay?.Card?.Owner != owner || cardPlay.Card is NineSidedDie)
                {
                    return;
                }

                if (die.Pile is not { } pile || !pile.IsCombatPile)
                {
                    return;
                }

                DieState state = States.GetOrCreateValue(die);
                state.Count++;
                if (state.Count < state.Requirement)
                {
                    return;
                }

                if (pile.Type == PileType.Play)
                {
                    return;
                }

                state.Count = 0;
                await CardCmd.AutoPlay(choiceContext, die, null);
            }
            catch (Exception ex)
            {
                MhtLog.Error($"UpgradeNineSidedDie: {ex}");
            }
        }
    }
}
