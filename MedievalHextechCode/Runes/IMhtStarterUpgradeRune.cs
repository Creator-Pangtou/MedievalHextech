namespace MedievalHextech.Runes;

/// <summary>
/// 标记「升级初始卡」类符文：目标牌属于对应角色的初始卡组。
///
/// Hextech 原版的初始卡升级符文有一套额外口径：
///  · 牌组里没有对应牌（或替代牌）时**不会出现在选择里**；
///  · 获得时不补牌（角色本来就有）。
/// 本包仅沿用候选限制，获得后仍额外发一张基础牌：
///  · <see cref="MhtRuneAvailability"/> 用 <see cref="StarterDeckCardTypes"/> 做牌组校验；
///  · 「升级：？？」随机池排除这些符文，避免把别的角色的初始卡塞进牌组。
/// </summary>
public interface IMhtStarterUpgradeRune
{
    /// <summary>牌组里至少要有其中一张，符文才可被选中/发放（含替代牌）。</summary>
    IReadOnlyList<Type> StarterDeckCardTypes { get; }
}
