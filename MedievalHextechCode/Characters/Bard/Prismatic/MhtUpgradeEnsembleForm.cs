using MedievalHextech.Runes;
using StS2Mod.BardCode.Cards;

namespace MedievalHextech.Characters.Bard.Prismatic;

/// <summary>
/// 升级：合奏形态（棱彩）。
/// 每场战斗开始时，自动打出你所有的合奏形态。
/// 获得时：牌组里没有合奏形态则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Prismatic, "MELODY", null, 10, "symphonyOfWarRune")]
public sealed class MhtUpgradeEnsembleForm : MhtAutoPlayFormRune<EnsembleForm>
{
}
