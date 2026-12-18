using MedievalHextech.Interop;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;

namespace MedievalHextech.Runes;

/// <summary>
/// 本局种子稳定随机。优先反射 HextechRunesApi.StableIndex（两端一致、不消耗共享 RNG）；
/// 接口缺失时使用本局种子、楼层和调用参数生成跨进程稳定的索引。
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
            return FallbackIndex(count, "", 0, 0, salt);
        }

        var method = HextechReflection.StableIndexMethod;
        if (method != null)
        {
            try
            {
                if (method.Invoke(null, [runState, count, salt]) is int index && index >= 0 && index < count)
                {
                    return index;
                }
            }
            catch (Exception ex)
            {
                WarnOnce($"StableIndex failed; using deterministic fallback: {ex.Message}");
            }
        }

        WarnOnce("StableIndex unavailable; using deterministic fallback.");
        return FallbackIndex(count, runState.Rng.StringSeed, runState.CurrentActIndex, runState.TotalFloor, salt);
    }

    private static int FallbackIndex(int count, string seed, int act, int floor, string?[] salt)
    {
        // 不使用 string.GetHashCode，避免不同进程产生不同结果。
        uint hash = 2166136261u;
        void Mix(uint value) => hash = unchecked((hash ^ value) * 16777619u);
        void Add(string? part)
        {
            Mix((uint)(part?.Length ?? 0));
            foreach (char c in part ?? "") Mix(c);
        }

        Add(seed);
        Mix((uint)act);
        Mix((uint)floor);
        foreach (string? part in salt) Add(part);
        hash ^= hash >> 16;
        return (int)(hash % (uint)count);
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
