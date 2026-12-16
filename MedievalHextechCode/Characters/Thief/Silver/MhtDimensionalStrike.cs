using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.ThiefCode.Powers;

namespace MedievalHextech.Characters.Thief.Silver;

/// <summary>
/// 降维打击（白）。
/// 战斗开始时获得 3 点技巧。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Silver, "OUTPUT", null, 15, "swordIntentRune")]
public sealed class MhtDimensionalStrike : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<FinessePower>()
    ];

    protected override async Task OnCombatStart()
    {
        Flash();
        await MhtActions.ApplyPower<FinessePower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, 3m, Owner.Creature);
    }
}
