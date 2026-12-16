using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using StS2Mod.ScholarCode.Cards;
using StS2Mod.ScholarCode.Powers;

namespace MedievalHextech.Characters.Scholar.Prismatic;

/// <summary>
/// 大法师（棱彩）。
/// 战斗开始时获得 2 点智慧；获得时将 1 张五彩魔弹加入你的牌组。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Prismatic, "RESOURCE", null, 13, "eurekaRune")]
public sealed class MhtArchmage : MhtRuneBase
{
    protected override IEnumerable<DynamicVar> BuildVars() =>
    [
        new PowerVar<WisdomPower>(2m)
    ];

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<WisdomPower>(),
        HoverTipFactory.FromCard<PrismaticMissile>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.AddCardToDeck<PrismaticMissile>(Owner);
    }

    protected override async Task OnCombatStart()
    {
        Flash();
        await MhtActions.ApplyPower<WisdomPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature,
            DynamicVars["WisdomPower"].BaseValue, Owner.Creature);
    }
}
