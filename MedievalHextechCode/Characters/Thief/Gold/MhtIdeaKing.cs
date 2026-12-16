using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.ThiefCode.Keywords;
using StS2Mod.ThiefCode.Utils;

namespace MedievalHextech.Characters.Thief.Gold;

/// <summary>
/// 点子王（金）。
/// 你的预谋值上限变为 10。打出攻击牌仅消耗 2 点预谋值。
///
/// 上限走主模组的 <see cref="IPremeditationModifier"/>（盗贼基础 4 + 6 = 10）；
/// 「仅消耗 2 点」由 <see cref="MhtPremeditationSpending"/> 统一接管。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Gold, "TRICK", null, 16, "superBrainRune")]
public sealed class MhtIdeaKing : MhtRuneBase, IPremeditationModifier
{
    public int PremeditationBonus => 6;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(ThiefKeywords.Premeditation)
    ];
}
