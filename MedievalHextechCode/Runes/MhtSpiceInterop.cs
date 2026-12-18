using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.StS2ModCode.Spices;

namespace MedievalHextech.Runes;

/// <summary>
/// 主模组 2026-12-10 开放的香料扩展点接线：
///  · 「我不是药神」：+3 槽位、Boss 药材上限 3；
///  · 「贤者之石」：把收藏里所有未装备药材作为活动条目贡献给香囊（SkipEquipGate）。
///
/// 所有 provider/contributor 都是只读纯函数（只读遗物与 SpiceLoadout），
/// 多人下两端各算一次、结果一致；异常由主模组隔离。
/// </summary>
public static class MhtSpiceInterop
{
    private static bool _registered;

    public static void Initialize()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        SpiceInterop.RegisterSlotBonusProvider(SlotBonus);
        SpiceInterop.RegisterBossEquipCapProvider(BossCapBonus);
        SpiceInterop.RegisterActiveSpiceContributor(ContributePhilosophersStone);
    }

    private static int SlotBonus(Player player) =>
        player.GetRelic<Characters.PlagueDoctor.Prismatic.MhtNotMedicineGod>() != null ? 3 : 0;

    /// <summary>返回“在默认 1 件之外额外允许的件数”：允许同时装 3 件 = +2。</summary>
    private static int BossCapBonus(Player player) =>
        player.GetRelic<Characters.PlagueDoctor.Prismatic.MhtNotMedicineGod>() != null ? 2 : 0;

    /// <summary>贤者之石：收藏中未装备的药材全部视为生效，且不受装备闸门约束。</summary>
    private static IEnumerable<SpiceLoadout.ActiveSpice> ContributePhilosophersStone(
        Player player, int slotCount, SachetGrade grade)
    {
        if (player.GetRelic<Characters.PlagueDoctor.Prismatic.MhtPhilosophersStone>() == null)
        {
            return [];
        }

        try
        {
            SpiceLoadout loadout = SpiceLoadout.Get(player);
            HashSet<ModelId> equipped = loadout.Equipped
                .Where(static id => id != null)
                .Select(static id => id!)
                .ToHashSet();

            ModelId selfId = ModelDb.GetId<Characters.PlagueDoctor.Prismatic.MhtPhilosophersStoneSpice>();
            var entries = new List<SpiceLoadout.ActiveSpice>();
            foreach (ModelId id in loadout.Owned)
            {
                if (equipped.Contains(id) || id == selfId)
                {
                    continue;
                }

                if (ModelDb.GetByIdOrNull<SpiceModel>(id) is not { } spice
                    || !spice.AppliesToGrade(grade)
                    || spice.CopiesRightSlot(grade))
                {
                    continue;
                }

                entries.Add(new SpiceLoadout.ActiveSpice(
                    id, id, spice, SkipEquipGate: true));
            }

            return entries;
        }
        catch (Exception ex)
        {
            MhtLog.Error($"PhilosophersStone contributor: {ex.GetType().Name}: {ex.Message}");
            return [];
        }
    }

    /// <summary>随机获得 n 个药材（去重；用 StableIndex 不消耗共享随机流，多人安全）。</summary>
    public static void GrantRandomHerbs(Player player, int count)
    {
        try
        {
            List<ModelId> pool = ModelDb.AllAbstractModelSubtypes
                .Where(static type => !type.IsAbstract && typeof(SpiceModel).IsAssignableFrom(type))
                .Select(static type => ModelDb.GetId(type))
                .Distinct()
                .OrderBy(static id => id.Entry, StringComparer.Ordinal)
                .ToList();
            if (pool.Count == 0)
            {
                return;
            }

            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                int index = MhtRng.StableIndex(
                    player, pool.Count, "not-medicine-god-herb", i.ToString());
                SpiceLoadout.AddOwned(player, pool[index]);
                pool.RemoveAt(index);
            }
        }
        catch (Exception ex)
        {
            MhtLog.Error($"GrantRandomHerbs: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
