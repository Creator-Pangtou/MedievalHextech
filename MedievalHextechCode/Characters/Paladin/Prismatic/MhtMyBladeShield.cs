using StS2Mod.PaladinCode.Aura;
using StS2Mod.PaladinCode.Cards;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StS2Mod.PaladinCode.Powers;

namespace MedievalHextech.Characters.Paladin.Prismatic;

/// <summary>
/// 我的刀盾（棱彩）。
/// 荣耀同时增加攻击伤害和从卡牌中获得的格挡：
/// 原版荣耀正值只加格挡、负值只加伤害，这里补上缺失的那一侧。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Prismatic, "STACKING", null, 11, "masterOfDualityRune")]
public sealed class MhtMyBladeShield : MhtRuneBase
{
    // 光环持续触发时没有 cardSource，沿用主模组的光环格挡标记。
    private static readonly System.Reflection.FieldInfo? AuraBlockDepth =
        typeof(PaladinAuraCard).GetField("AuraBlockDepth",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

    // 只补荣耀未覆盖的一侧。破阵的荣耀倍率翻倍。
    private static decimal? MissingMultiplier(decimal layers, CardModel? source) =>
        layers > 0m ? 1m + layers * (source is PaladinBreakthrough ? 0.2m : 0.1m) : null;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<GloryPower>()
    ];

    protected override decimal? OnModifyDamageMultiplicative(
        Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if ((dealer ?? cardSource?.Owner?.Creature) != Owner.Creature || !props.IsPoweredAttack())
        {
            return null;
        }

        decimal glory = Owner.Creature.GetPower<GloryPower>()?.Amount ?? 0m;
        return MissingMultiplier(glory, cardSource);
    }

    protected override decimal? OnModifyBlockMultiplicative(
        Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner.Creature) return null;
        bool fromOwner = cardSource != null
            ? cardSource.Owner == Owner
            : AuraBlockDepth?.GetValue(null) is int depth && depth > 0;
        if (!fromOwner)
        {
            return null;
        }

        decimal glory = Owner.Creature.GetPower<GloryPower>()?.Amount ?? 0m;
        return MissingMultiplier(-glory, cardSource);
    }
}
