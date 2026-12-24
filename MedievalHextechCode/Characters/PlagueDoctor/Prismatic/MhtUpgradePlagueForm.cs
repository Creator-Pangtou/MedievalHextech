using MedievalHextech.Runes;
using StS2Mod.StS2ModCode.Cards;

namespace MedievalHextech.Characters.PlagueDoctor.Prismatic;

/// <summary>
/// 升级：瘟疫形态（棱彩）。
/// 每场战斗第一个玩家回合开始时，自动打出抽牌堆/手牌/弃牌堆里所有瘟疫形态。
/// 获得时：向牌组加入 1 张对应牌。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Prismatic, "POISON", null, 19, "finalFormRune")]
public sealed class MhtUpgradePlagueForm : MhtAutoPlayFormRune<PlagueForm>
{
}
