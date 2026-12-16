using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.StS2ModCode.Spices;

namespace MedievalHextech.Characters.PlagueDoctor.Prismatic;

/// <summary>
/// 贤者之石（棱彩）。
/// 你收藏中所有未装备的药材效果也会生效；这些效果无法被千足虫浆液复制。
///
/// 不新建 SpiceModel：通过 SpiceInterop.RegisterActiveSpiceContributor 把未装备收藏
/// 作为活动条目贡献给香囊（SkipEquipGate，不在装备表里）。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Prismatic, "STACKING", null, 20, "transmuteChaosRune")]
public sealed class MhtPhilosophersStone : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
        Array.Empty<IHoverTip>();

    protected override Task OnObtained()
    {
        // 设计稿要求“获得药材：贤者之石”；效果本身由 SpiceInterop 贡献，
        // 这里把展示用药材加进收藏，让它出现在药材收藏/图鉴里。
        SpiceLoadout.AddOwned(Owner, ModelDb.GetId<MhtPhilosophersStoneSpice>());
        return Task.CompletedTask;
    }
}
