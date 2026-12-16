using System.Reflection;
using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.PaladinCode.Aura;
using StS2Mod.PaladinCode.Cards;
using StS2Mod.PaladinCode.Keywords;
using StS2Mod.PaladinCode.Powers;

namespace MedievalHextech.Characters.Paladin.Gold;

/// <summary>
/// 升级：初阶光环（金）。
/// 你的初阶光环或高阶光环的持续时间变为 99 回合，且同时触发两种光环效果。
/// 获得时：牌组里两种光环都没有则补 1 张初阶光环。
///
/// 两张光环牌都是 sealed，二选一逻辑写死在 TriggerAura；用 prefix 替换成「双效」版本：
///  · 首次打出（卡还在 Play 堆）时把 RemainingTurns 反射写成 99；
///  · 初阶：随机敌人伤害 + 获得格挡；
///  · 高阶：全体伤害 → 力量 → 格挡 → 韧性（力量必须在伤害后施加，避免重复吃加成）。
/// 伤害/格挡走 protected 的 DealAuraDamage / GainAuraBlock（反射调用，保留出牌/光环触发两套口径）。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Gold, "SURVIVAL", null, 10, "renewalRune")]
public sealed class MhtUpgradeNoviceAura : MhtRuneBase, IMhtStarterUpgradeRune
{
    public IReadOnlyList<Type> StarterDeckCardTypes => [typeof(Retribution), typeof(AdvancedAura)];
    private static readonly PropertyInfo RemainingTurnsProperty =
        typeof(PaladinAuraCard).GetProperty(
            "RemainingTurns", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;

    private static readonly MethodInfo DealAuraDamageMethod =
        typeof(PaladinAuraCard).GetMethod(
            "DealAuraDamage", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static readonly MethodInfo GainAuraBlockMethod =
        typeof(PaladinAuraCard).GetMethod(
            "GainAuraBlock", BindingFlags.Instance | BindingFlags.NonPublic)!;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Retribution>(),
        HoverTipFactory.FromCard<AdvancedAura>(),
        HoverTipFactory.FromKeyword(PaladinKeywords.Aura)
    ];

    protected override async Task OnObtained()
    {
        if (!Owner.Deck.Cards.Any(static card => card is Retribution or AdvancedAura))
        {
            await MhtActions.AddCardToDeck<Retribution>(Owner);
        }
    }

    /// <summary>首次打出时把持续时间改成 99；回合开始的持续触发不再重置。</summary>
    private static void ExtendIfFresh(PaladinAuraCard aura)
    {
        try
        {
            if (aura.Pile?.Type == PileType.Play)
            {
                RemainingTurnsProperty.SetValue(aura, 99);
            }
        }
        catch (Exception ex)
        {
            MhtLog.Error($"UpgradeNoviceAura duration: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static async Task DealAsync(
        PaladinAuraCard aura, PlayerChoiceContext choiceContext,
        IReadOnlyList<Creature> targets, decimal amount)
    {
        if (amount <= 0m)
        {
            return;
        }

        await (Task)DealAuraDamageMethod.Invoke(aura, [choiceContext, targets, amount])!;
    }

    private static async Task GainBlockAsync(PaladinAuraCard aura, decimal amount)
    {
        if (amount <= 0m)
        {
            return;
        }

        await (Task)GainAuraBlockMethod.Invoke(aura, [amount])!;
    }

    [HarmonyPatch(typeof(Retribution), nameof(Retribution.TriggerAura))]
    internal static class RetributionCombinedPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            Retribution __instance, PlayerChoiceContext choiceContext, ref Task __result)
        {
            if (__instance.Owner?.GetRelic<MhtUpgradeNoviceAura>() == null)
            {
                return true;
            }

            __result = RunAsync(__instance, choiceContext);
            return false;
        }

        private static async Task RunAsync(Retribution aura, PlayerChoiceContext choiceContext)
        {
            try
            {
                ExtendIfFresh(aura);
                if (aura.Owner is not { } owner || aura.CombatState is not { } combat)
                {
                    return;
                }

                IReadOnlyList<Creature> enemies = combat.HittableEnemies;
                if (enemies.Count > 0)
                {
                    Creature? target = owner.RunState.Rng.CombatTargets.NextItem(enemies);
                    if (target != null)
                    {
                        await DealAsync(
                            aura, choiceContext, [target], aura.DynamicVars.Damage.BaseValue);
                    }
                }

                await GainBlockAsync(aura, aura.DynamicVars.Block.BaseValue);
            }
            catch (Exception ex)
            {
                MhtLog.Error($"UpgradeNoviceAura Retribution: {ex}");
            }
        }
    }

    [HarmonyPatch(typeof(AdvancedAura), nameof(AdvancedAura.TriggerAura))]
    internal static class AdvancedAuraCombinedPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            AdvancedAura __instance, PlayerChoiceContext choiceContext, ref Task __result)
        {
            if (__instance.Owner?.GetRelic<MhtUpgradeNoviceAura>() == null)
            {
                return true;
            }

            __result = RunAsync(__instance, choiceContext);
            return false;
        }

        private static async Task RunAsync(AdvancedAura aura, PlayerChoiceContext choiceContext)
        {
            try
            {
                ExtendIfFresh(aura);
                if (aura.Owner is not { } owner || aura.CombatState is not { } combat)
                {
                    return;
                }

                IReadOnlyList<Creature> enemies = combat.HittableEnemies;
                await DealAsync(aura, choiceContext, enemies, aura.DynamicVars.Damage.BaseValue);

                await PowerCmd.Apply<AdvancedAuraStrengthPower>(
                    choiceContext, owner.Creature,
                    aura.DynamicVars["Strength"].BaseValue, owner.Creature, aura);

                await GainBlockAsync(aura, aura.DynamicVars.Block.BaseValue);

                await PowerCmd.Apply<AdvancedAuraTenacityPower>(
                    choiceContext, owner.Creature,
                    aura.DynamicVars["Tenacity"].BaseValue, owner.Creature, aura);
            }
            catch (Exception ex)
            {
                MhtLog.Error($"UpgradeNoviceAura AdvancedAura: {ex}");
            }
        }
    }
}
