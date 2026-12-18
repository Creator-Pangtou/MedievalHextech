using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using StS2Mod.StS2ModCode.Cards;

namespace MedievalHextech.Characters.PlagueDoctor.Silver;

/// <summary>
/// 升级：阴狠（白）。
/// 你的阴狠同时使敌人获得虚弱和缩小。
/// 获得时：向牌组加入 1 张对应牌。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Silver, "POISON", null, 4, "corrosionRune")]
public sealed class MhtUpgradeInsidious : MhtRuneBase, IMhtStarterUpgradeRune
{
    public override Type? SelectionFooterCardType => typeof(Insidious);
    public IReadOnlyList<Type> StarterDeckCardTypes => [typeof(Insidious)];
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Insidious>(),
        HoverTipFactory.FromPower<WeakPower>(),
        HoverTipFactory.FromPower<ShrinkPower>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.AddCardToDeck<Insidious>(Owner);
    }

    protected override async Task OnCardPlayed(
        PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not Insidious insidious || insidious.Owner != Owner)
        {
            return;
        }

        if (Owner.Creature.CombatState is not { } combat)
        {
            return;
        }

        // 与阴狠给的易伤同量：阴狠 1 层，阴狠+ 2 层。
        decimal amount = insidious.DynamicVars.Vulnerable.BaseValue;
        foreach (var enemy in combat.HittableEnemies)
        {
            await PowerCmd.Apply<WeakPower>(
                choiceContext, enemy, amount, Owner.Creature, insidious);
            await PowerCmd.Apply<ShrinkPower>(
                choiceContext, enemy, amount, Owner.Creature, insidious);
        }
    }
}
