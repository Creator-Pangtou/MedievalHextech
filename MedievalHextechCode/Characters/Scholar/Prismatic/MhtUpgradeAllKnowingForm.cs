using MedievalHextech.Runes;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Scholar.Prismatic;

/// <summary>
/// 升级：全知形态（棱彩）。
/// 每场战斗开始时，自动打出你所有的全知形态。
/// 获得时：牌组里没有全知形态则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Prismatic, "STACKING", null, 14, "forbiddenGrimoireRune")]
public sealed class MhtUpgradeAllKnowingForm : MhtAutoPlayFormRune<AllKnowingForm>
{
}
