using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using StS2Mod.ScholarCode.Powers;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 学识之重（白）。
/// 战斗开始时手牌上限提升 2；回合结束时对所有敌人造成等同于手牌数量的伤害。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "DRAW", null, 2, "mindToMatterRune")]
public sealed class MhtWeightOfKnowledge : MhtRuneBase
{
    protected override IEnumerable<DynamicVar> BuildVars() =>
    [
        new PowerVar<HandLimitPower>(2m)
    ];

    protected override async Task OnCombatStart()
    {
        Flash();
        await MhtActions.ApplyPower<HandLimitPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature,
            DynamicVars["HandLimitPower"].BaseValue, Owner.Creature);
    }

    protected override async Task OnSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
    {
        if (side != CombatSide.Player)
        {
            return;
        }

        int handCount = PileType.Hand.GetPile(Owner).Cards.Count;
        if (handCount <= 0)
        {
            return;
        }

        await MhtActions.DamageAllEnemies(choiceContext, Owner, handCount);
    }
}
