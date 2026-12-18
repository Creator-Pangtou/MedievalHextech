using System.Reflection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;

namespace MedievalHextech.Runes;

/// <summary>
/// 0.111 参考程序集 ↔ 0.114 运行时的兼容层。
///
/// 本包和主模组一样按 0.111 编译、跑在 0.114 上；以下方法在 0.114 改了签名，
/// 直接调用会在 **JIT 该方法时** 抛 MissingMethodException（try/catch 拦不住）：
///  · CreatureCmd.LoseMaxHp：0.111 第 4 参 bool，0.114 第 4 参 CardModel?
///  · RelicFactory.PullNextRelicFromFront(Player)：0.114 改名 PullNextRelicForRewardFromFront
///  · CardModel.UpgradeInternal()：0.114 为 UpgradeInternal(bool silent)
/// 这里统一反射选运行时真实存在的重载。
/// </summary>
public static class MhtCompat
{
    private static MethodInfo? _loseMaxHp;

    public static async Task LoseMaxHpAsync(
        PlayerChoiceContext choiceContext, Creature creature, decimal amount)
    {
        _loseMaxHp ??= FindLoseMaxHp();
        if (_loseMaxHp == null)
        {
            MhtLog.Error("CreatureCmd.LoseMaxHp was not found.");
            return;
        }

        ParameterInfo[] parameters = _loseMaxHp.GetParameters();
        object? arg = parameters[3].ParameterType == typeof(bool) ? false : null;
        if (_loseMaxHp.Invoke(null, [choiceContext, creature, amount, arg]) is Task task)
        {
            await task;
        }
    }

    private static MethodInfo? FindLoseMaxHp()
    {
        MethodInfo[] methods = typeof(CreatureCmd)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(static method =>
            {
                ParameterInfo[] parameters = method.GetParameters();
                return method.Name == "LoseMaxHp"
                       && parameters.Length == 4
                       && parameters[0].ParameterType == typeof(PlayerChoiceContext)
                       && parameters[1].ParameterType == typeof(Creature)
                       && parameters[2].ParameterType == typeof(decimal);
            })
            .ToArray();

        return methods.FirstOrDefault(static method =>
                   method.GetParameters()[3].ParameterType == typeof(bool))
               ?? methods.FirstOrDefault(static method =>
                   method.GetParameters()[3].ParameterType == typeof(CardModel));
    }

    /// <summary>随机遗物：0.114 用 PullNextRelicForRewardFromFront，0.111 回退到无参版本。</summary>
    public static RelicModel? PullRandomRelic(Player player)
    {
        Type type = typeof(RelicFactory);
        MethodInfo? reward = type.GetMethod(
            "PullNextRelicForRewardFromFront",
            BindingFlags.Public | BindingFlags.Static,
            binder: null,
            types: [typeof(Player)],
            modifiers: null);
        if (reward != null)
        {
            return reward.Invoke(null, [player]) as RelicModel;
        }

        MethodInfo? legacy = type.GetMethod(
            "PullNextRelicFromFront",
            BindingFlags.Public | BindingFlags.Static,
            binder: null,
            types: [typeof(Player)],
            modifiers: null);
        return legacy?.Invoke(null, [player]) as RelicModel;
    }

    /// <summary>
    /// 按奖励稀有度抽一个满足 filter 的遗物（0.114 RollRarityForReward / 0.111 RollRarity）。
    /// filter 用于排除符文等不该进普通遗物奖励的模型。
    /// </summary>
    public static RelicModel? PullRandomRelicForReward(
        Player player, Func<RelicModel, bool> filter)
    {
        try
        {
            Type type = typeof(RelicFactory);
            MethodInfo? roll =
                type.GetMethod("RollRarityForReward", BindingFlags.Public | BindingFlags.Static,
                    binder: null, types: [typeof(Player)], modifiers: null)
                ?? type.GetMethod("RollRarity", BindingFlags.Public | BindingFlags.Static,
                    binder: null, types: [typeof(Player)], modifiers: null);
            MethodInfo? pull = type.GetMethod(
                "PullNextRelicFromFront", BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: [typeof(Player), typeof(RelicRarity), typeof(Func<RelicModel, bool>)],
                modifiers: null);
            if (roll == null || pull == null)
            {
                MhtLog.Error("RelicFactory reward APIs were not found.");
                return null;
            }

            object rarity = roll.Invoke(null, [player])!;
            return pull.Invoke(null, [player, rarity, filter]) as RelicModel;
        }
        catch (Exception ex)
        {
            MhtLog.Error($"PullRandomRelicForReward: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 把遗物做成奖励条目（RelicReward 在 0.114 多了一个可选 Rng 参数，
    /// 编译期 2 参调用会在 0.114 上 MissingMethodException，所以反射构造）。
    /// </summary>
    public static Reward? CreateRelicReward(RelicModel relic, Player player)
    {
        try
        {
            Type type = typeof(Reward).Assembly.GetType("MegaCrit.Sts2.Core.Rewards.RelicReward", false)!;
            ConstructorInfo? ctor2 = type.GetConstructor([typeof(RelicModel), typeof(Player)]);
            if (ctor2 != null)
            {
                return (Reward)ctor2.Invoke([relic.ToMutable(), player]);
            }

            ConstructorInfo? ctor3 = type.GetConstructor(
                [typeof(RelicModel), typeof(Player), typeof(MegaCrit.Sts2.Core.Random.Rng)]);
            return ctor3 == null
                ? null
                : (Reward)ctor3.Invoke([relic.ToMutable(), player, null]);
        }
        catch (Exception ex)
        {
            MhtLog.Error($"CreateRelicReward: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    /// <summary>战斗奖励里的随机锻造器（Hextech 内部 helper，反射；优先按 65/25/10 权重）。</summary>
    public static void AddRandomForgeReward(Player player, MegaCrit.Sts2.Core.Rooms.CombatRoom room, int ordinal)
    {
        Type? helper = Interop.HextechReflection.HextechAssembly?
            .GetType("HextechRunes.HextechForgeGrantHelper", false);
        if (helper == null)
        {
            MhtLog.Warn("HextechForgeGrantHelper not found; forge reward skipped.");
            return;
        }

        try
        {
            MethodInfo? weighted = helper.GetMethod(
                "AddWeightedRandomForgeReward", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                types:
                [
                    typeof(Player), typeof(MegaCrit.Sts2.Core.Rooms.CombatRoom),
                    typeof(string), typeof(int), typeof(int), typeof(int)
                ],
                modifiers: null);
            if (weighted != null)
            {
                if (weighted.Invoke(null,
                    [player, room, $"upgrade-heritage-random-forge-reward-{ordinal}", 65, 25, 10]) is false)
                {
                    MhtLog.Warn($"Heritage forge reward {ordinal} unavailable.");
                }
                return;
            }

            MethodInfo? plain = helper.GetMethod(
                "AddRandomForgeReward", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                types: [typeof(Player), typeof(MegaCrit.Sts2.Core.Rooms.CombatRoom)],
                modifiers: null);
            plain?.Invoke(null, [player, room]);
        }
        catch (Exception ex)
        {
            MhtLog.Error($"AddRandomForgeReward: {ex.InnerException?.Message ?? ex.Message}");
        }
    }
}
