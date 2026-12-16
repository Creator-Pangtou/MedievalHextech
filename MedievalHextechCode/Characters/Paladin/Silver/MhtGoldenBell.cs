using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using StS2Mod.PaladinCode.Powers;

namespace MedievalHextech.Characters.Paladin.Silver;

/// <summary>金钟罩（白）：战斗开始时获得 2 点韧性。</summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Silver, "SURVIVAL", null, 1, "powerShieldRune")]
public sealed class MhtGoldenBell : MhtRuneBase
{
    protected override IEnumerable<DynamicVar> BuildVars() =>
    [
        new PowerVar<TenacityPower>(2m)
    ];

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<TenacityPower>()
    ];

    protected override async Task OnCombatStart()
    {
        Flash();
        await MhtActions.ApplyPower<TenacityPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature,
            DynamicVars["TenacityPower"].BaseValue, Owner.Creature);
    }
}
