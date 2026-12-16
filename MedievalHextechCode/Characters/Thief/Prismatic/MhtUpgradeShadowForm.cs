using MedievalHextech.Runes;
using StS2Mod.ThiefCode.Cards;

namespace MedievalHextech.Characters.Thief.Prismatic;

/// <summary>
/// 升级：暗影形态（棱彩）。
/// 每场战斗开始时，自动打出你所有的暗影形态。
/// 获得时：牌组里没有暗影形态则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Prismatic, "STACKING", null, 9, "ghostFormRune")]
public sealed class MhtUpgradeShadowForm : MhtAutoPlayFormRune<ShadowForm>
{
}
