using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.BardCode.Powers;

namespace MedievalHextech.Characters.Bard.Prismatic;

/// <summary>
/// 不许动（棱彩）。
/// 每场战斗开始时，你获得 2 个额外回合。
///
/// 施加时机与 vanilla「蛇眼」一致：在 `BeforeCombatStart` 里直接 `PowerCmd.Apply`。
/// （2026-12-12 的卡死不是本符文：同层拿到的「升级：安魂曲」在
/// `Elegy.BeforeCombatStart` 的 skip-prefix 没补 `__result`，返回 null Task 导致
/// Hook.BeforeCombatStart `await null` → NRE。已在该符文处修复。）
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Prismatic, "SURVIVAL", null, 14, "unmovableMountainRune")]
public sealed class MhtDontMove : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<BardExtraTurnPower>()
    ];

    protected override async Task OnCombatStart()
    {
        Flash();
        await MhtActions.ApplyPower<BardExtraTurnPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, 2m, Owner.Creature);
    }
}
