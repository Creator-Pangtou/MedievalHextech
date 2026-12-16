using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MedievalHextech.Characters.Paladin.Gold;

/// <summary>农垒（金）：战斗开始时获得壁垒。</summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Gold, "SURVIVAL", null, 8, "tanksShieldRune")]
public sealed class MhtFarmWall : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<BarricadePower>()
    ];

    protected override async Task OnCombatStart()
    {
        Flash();
        await MhtActions.ApplyPower<BarricadePower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature);
    }
}
