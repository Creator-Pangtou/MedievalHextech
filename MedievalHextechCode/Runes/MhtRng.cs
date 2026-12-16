using MedievalHextech.Interop;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;

namespace MedievalHextech.Runes;

/// <summary>
/// 本局种子稳定随机。优先反射 HextechRunesApi.StableIndex（两端一致、不消耗共享 RNG）；
/// 取不到时返回 0 并记一次日志——绝不退回 System.Random / GD.Rand。
/// </summary>
public static class MhtRng
{
    private static bool _warned;

    public static int StableIndex(Player? owner, int count, params string?[] salt)
    {
        if (count <= 0)
        {
            return 0;
        }

        if (owner?.RunState is not RunState runState)
        {
            return 0;
        }

        var method = HextechReflection.StableIndexMethod;
        if (method == null)
        {
            WarnOnce("HextechRunesApi.StableIndex is unavailable; stable random effects are disabled.");
            return 0;
        }

        try
        {
            object? result = method.Invoke(null, [runState, count, salt ?? Array.Empty<string?>()]);
            return result is int index ? Math.Clamp(index, 0, count - 1) : 0;
        }
        catch (Exception ex)
        {
            WarnOnce($"StableIndex failed: {ex.GetType().Name}: {ex.Message}");
            return 0;
        }
    }

    public static Creature? StableEnemy(Player? owner, params string?[] salt)
    {
        var combat = owner?.Creature.CombatState;
        if (combat == null)
        {
            return null;
        }

        List<Creature> enemies = combat.Creatures
            .Where(static c => c.Side == CombatSide.Enemy && c.IsAlive)
            .ToList();
        if (enemies.Count == 0)
        {
            return null;
        }

        return enemies[StableIndex(owner, enemies.Count, salt)];
    }

    private static void WarnOnce(string message)
    {
        if (_warned)
        {
            return;
        }

        _warned = true;
        MhtLog.Warn(message);
    }
}
