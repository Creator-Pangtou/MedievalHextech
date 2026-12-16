using MedievalHextech.Runes;
using StS2Mod.PaladinCode.Cards;

namespace MedievalHextech.Characters.Paladin.Prismatic;

/// <summary>
/// 升级：天神形态（棱彩）。
/// 每场战斗开始时，自动打出你所有的天神形态。
/// 获得时：牌组里没有天神形态则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Prismatic, "STACKING", null, 14, "mikaelsBlessingRune")]
public sealed class MhtUpgradeDivineForm : MhtAutoPlayFormRune<DivineForm>
{
}
