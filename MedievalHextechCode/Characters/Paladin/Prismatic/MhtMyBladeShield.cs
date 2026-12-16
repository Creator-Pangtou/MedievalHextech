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
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<GloryPower>()
    ];

    protected override decimal? OnModifyDamageMultiplicative(
        Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner.Creature || !props.IsPoweredAttack())
        {
            return null;
        }

        decimal glory = Owner.Creature.GetPower<GloryPower>()?.Amount ?? 0m;
        return glory > 0m ? 1m + glory / 100m : null;
    }

    protected override decimal? OnModifyBlockMultiplicative(
        Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner.Creature || cardSource?.Owner != Owner)
        {
            return null;
        }

        decimal glory = Owner.Creature.GetPower<GloryPower>()?.Amount ?? 0m;
        return glory < 0m ? 1m + Math.Abs(glory) / 100m : null;
    }
}
