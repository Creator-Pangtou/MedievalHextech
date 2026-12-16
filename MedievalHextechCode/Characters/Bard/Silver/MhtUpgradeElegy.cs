using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using StS2Mod.BardCode.Cards;

namespace MedievalHextech.Characters.Bard.Silver;

/// <summary>
/// 升级：安魂曲（白）。
/// 安魂曲改为在本局游戏中提高阈值（战斗结束后不再重置）。
/// 获得时：牌组里没有安魂曲则补 1 张。
///
/// 实现要点：战斗中的安魂曲是牌组牌的**克隆**（`PopulateCombatState` → `CloneCard`），
/// 阈值成长只发生在克隆上，而且卡牌 DynamicVars 不进存档。所以：
///  · 战斗结束把克隆的阈值成长记进符文的 [SavedProperty]；
///  · 每场战斗开始把「基础值 + 累计成长」写回牌组牌和战斗克隆；
///  · `BeforeCombatStart` 的跳过补丁防止主模组把克隆重置回基础值。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Silver, "MELODY", null, 11, "dirgeUpgradeRune")]
public sealed class MhtUpgradeElegy : MhtRuneBase
{
    private const decimal BaseThreshold = 20m;
    private const decimal UpgradeBonus = 10m;

    private int _thresholdBonus;

    [SavedProperty]
    private int StS2Mod_ThresholdBonus
    {
        get => _thresholdBonus;
        set
        {
            AssertMutable();
            _thresholdBonus = value;
        }
    }

    public override Type? SelectionFooterCardType => typeof(Elegy);

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Elegy>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<Elegy>(Owner);

        // 拿到符文时把牌组里的安魂曲阈值归位，累计成长从 0 开始。
        _thresholdBonus = 0;
        foreach (Elegy elegy in Owner.Deck.Cards.OfType<Elegy>())
        {
            elegy.DynamicVars["Threshold"].BaseValue = BaseOf(elegy);
        }
    }

    /// <summary>进任何房间时先把牌组里的安魂曲同步成累计值，读档后牌组界面也显示正确数字。</summary>
    public override Task AfterRoomEntered(AbstractRoom room)
    {
        try
        {
            if (Owner?.Deck is { } deck)
            {
                foreach (Elegy elegy in deck.Cards.OfType<Elegy>())
                {
                    elegy.DynamicVars["Threshold"].BaseValue =
                        BaseOf(elegy) + _thresholdBonus;
                }
            }
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"Elegy threshold room sync failed: {ex.GetType().Name}: {ex.Message}");
        }

        return Task.CompletedTask;
    }

    /// <summary>每场战斗开始：把牌组牌和战斗克隆都写成「基础值 + 本局累计成长」。</summary>
    protected override Task OnCombatStart()
    {
        foreach (Elegy elegy in Owner.Deck.Cards.OfType<Elegy>())
        {
            elegy.DynamicVars["Threshold"].BaseValue = BaseOf(elegy) + _thresholdBonus;
        }

        if (Owner.PlayerCombatState is { } combatState)
        {
            foreach (Elegy elegy in combatState.AllCards.OfType<Elegy>())
            {
                elegy.DynamicVars["Threshold"].BaseValue = BaseOf(elegy) + _thresholdBonus;
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// 战斗结束：把克隆的成长写回牌组牌（牌组界面立刻显示新值），
    /// 并把「最大成长值」记进 [SavedProperty]（读档后仍保留）。
    /// </summary>
    protected override Task OnCombatEnd(CombatRoom room)
    {
        if (Owner.PlayerCombatState is not { } combatState)
        {
            return Task.CompletedTask;
        }

        decimal bestBonus = _thresholdBonus;
        foreach (Elegy combatCard in combatState.AllCards.OfType<Elegy>().ToList())
        {
            decimal current = combatCard.DynamicVars["Threshold"].BaseValue;
            bestBonus = Math.Max(bestBonus, current - BaseOf(combatCard));

            if (combatCard.DeckVersion is Elegy deckCard
                && !ReferenceEquals(deckCard, combatCard))
            {
                deckCard.DynamicVars["Threshold"].BaseValue = current;
            }
        }

        _thresholdBonus = Math.Max(0, (int)Math.Round(bestBonus));
        return Task.CompletedTask;
    }

    private static decimal BaseOf(Elegy elegy) =>
        BaseThreshold + (elegy.IsUpgraded ? UpgradeBonus : 0m);

    /// <summary>
    /// 每次打出后立刻把战斗克隆的阈值同步到牌组牌、并更新 SavedProperty。
    /// 这就是原版「巨镰」的写法：`(DeckVersion as TheScythe)?.BuffFromPlay(...)`。
    /// （巨镰能把成长写进存档，是因为它自己的类上有 [SavedProperty]；安魂曲是主模组
    /// 的类加不了字段，所以存档那半由本符文的 SavedProperty 承担。）
    /// </summary>
    [HarmonyPatch(typeof(Elegy), "OnPlay")]
    internal static class SyncDeckVersionPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Elegy __instance, ref Task __result)
        {
            __result = SyncAfterPlayAsync(__instance, __result);
        }

        private static async Task SyncAfterPlayAsync(Elegy card, Task original)
        {
            await original;

            try
            {
                if (card.Owner?.GetRelic<MhtUpgradeElegy>() is not { } rune)
                {
                    return;
                }

                decimal threshold = card.DynamicVars["Threshold"].BaseValue;
                if (card.DeckVersion is Elegy deckCard
                    && !ReferenceEquals(deckCard, card))
                {
                    deckCard.DynamicVars["Threshold"].BaseValue = threshold;
                }

                rune.NoteThreshold(threshold, card);
            }
            catch (Exception ex)
            {
                MhtLog.Warn($"Elegy deck sync failed: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    private void NoteThreshold(decimal threshold, Elegy card)
    {
        decimal bonus = threshold - BaseOf(card);
        if (bonus > _thresholdBonus)
        {
            _thresholdBonus = Math.Max(0, (int)Math.Round(bonus));
        }
    }

    /// <summary>
    /// 持有本符文时跳过「每场战斗开始重置阈值」。
    /// ⚠️ 目标是 **Task 返回**方法：prefix 返回 false 时必须补 `__result`，
    /// 否则 Hook.BeforeCombatStart 会 `await null` → NRE、turn loop died
    /// （2026-12-12 实机：升级：安魂曲 + 不许动同层拿到，下一场战斗卡死）。
    /// </summary>
    [HarmonyPatch(typeof(Elegy), nameof(Elegy.BeforeCombatStart))]
    internal static class KeepThresholdPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Elegy __instance, ref Task __result)
        {
            if (__instance.Owner?.GetRelic<MhtUpgradeElegy>() == null)
            {
                return true;
            }

            __result = Task.CompletedTask;
            return false;
        }
    }
}
