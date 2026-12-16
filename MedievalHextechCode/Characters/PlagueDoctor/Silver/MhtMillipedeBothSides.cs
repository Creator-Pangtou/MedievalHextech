using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.StS2ModCode.Spices;
using StS2Mod.StS2ModCode.Spices.Catalog;

namespace MedievalHextech.Characters.PlagueDoctor.Silver;

/// <summary>
/// 站中间串两边（白）。
/// 你的千足虫浆液会同时复制左侧药材的效果。
/// 获得时：药材收藏中没有千足虫浆液则加入一个。
///
/// 主模组 ResolveActive 只解析“右侧”复制；这里 postfix 追加左侧那一份。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Silver, "STACKING", null, 2, "snakebiteRune")]
public sealed class MhtMillipedeBothSides : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        new HoverTip(
            new MegaCrit.Sts2.Core.Localization.LocString("spices", "millipede_slime.title"),
            new MegaCrit.Sts2.Core.Localization.LocString("spices", "millipede_slime.effect")
                .GetFormattedText())
    ];

    protected override Task OnObtained()
    {
        SpiceLoadout.AddOwned(Owner, ModelDb.GetId<MillipedeSlimeSpice>());
        return Task.CompletedTask;
    }

    [HarmonyPatch(typeof(SpiceLoadout), nameof(SpiceLoadout.ResolveActive))]
    internal static class LeftCopyPatch
    {
        [HarmonyPostfix]
        private static void Postfix(
            Player player, int slotCount, SachetGrade grade,
            ref List<SpiceLoadout.ActiveSpice> __result)
        {
            if (player.GetRelic<MhtMillipedeBothSides>() == null
                || player.GetRelic<MhtHerbalVitality>() != null)
            {
                return;
            }

            try
            {
                SpiceLoadout loadout = SpiceLoadout.Get(player);
                for (int slot = 0; slot < slotCount && slot < loadout.Equipped.Count; slot++)
                {
                    if (loadout.Equipped[slot] is not { } id)
                    {
                        continue;
                    }

                    if (ModelDb.GetByIdOrNull<SpiceModel>(id) is not MillipedeSlimeSpice millipede
                        || !millipede.CopiesRightSlot(grade))
                    {
                        continue;
                    }

                    int leftSlot = slot - 1;
                    if (leftSlot < 0 || leftSlot >= loadout.Equipped.Count)
                    {
                        continue;
                    }

                    if (loadout.Equipped[leftSlot] is not { } leftId)
                    {
                        continue;
                    }

                    if (ModelDb.GetByIdOrNull<SpiceModel>(leftId) is not { } leftSpice)
                    {
                        continue;
                    }

                    if (!leftSpice.AppliesToGrade(grade) || leftSpice.CopiesRightSlot(grade))
                    {
                        continue;
                    }

                    __result.Add(new SpiceLoadout.ActiveSpice(id, leftId, leftSpice));
                }
            }
            catch (Exception ex)
            {
                MhtLog.Error($"MillipedeBothSides: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}
