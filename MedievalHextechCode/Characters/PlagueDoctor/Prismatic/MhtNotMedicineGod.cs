using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.StS2ModCode.Spices;

namespace MedievalHextech.Characters.PlagueDoctor.Prismatic;

/// <summary>
/// 我不是药神（棱彩）。
/// 药材槽位 +3；随机获得 3 个药材；可以同时装备 3 种 Boss 药材；免费调香次数 +3。
///
/// 槽位/Boss 上限通过 SpiceInterop 的 provider 生效（见 MhtSpiceInterop），
/// 获得时的三份随机药材与免费调香在这里结算。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Prismatic, "RESOURCE", null, 18, "prismaticEggRune")]
public sealed class MhtNotMedicineGod : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
        Array.Empty<IHoverTip>();

    protected override Task OnObtained()
    {
        Flash();
        SpiceInterop.GrantFreeBlends(Owner, 3);
        MhtSpiceInterop.GrantRandomHerbs(Owner, 3);
        return Task.CompletedTask;
    }
}
