using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using StS2Mod.ScholarCode.Powers;

namespace MedievalHextech.Characters.Scholar.Gold;

/// <summary>
/// 手牌法（金）。
/// 战斗开始时，你的手牌上限提升 10。获得符文金字塔、斗篷扣和黑曜石钳子。
///
/// 黑曜石钳子是 0.114 才加入本体的遗物，按类型名反射获取；0.111 上找不到时跳过。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Gold, "DRAW", null, 20, "bigHandsRune")]
public sealed class MhtHandMethod : MhtRuneBase
{
    private const string ObsidianViceTypeName =
        "MegaCrit.Sts2.Core.Models.Relics.ObsidianVice";

    private const decimal HandLimitBonus = 10m;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
        new[] { HoverTipFactory.FromPower<HandLimitPower>() }
            .Concat(HoverTipFactory.FromRelic<RunicPyramid>())
            .Concat(HoverTipFactory.FromRelic<CloakClasp>());

    protected override async Task OnObtained()
    {
        await RelicCmd.Obtain<RunicPyramid>(Owner);
        await RelicCmd.Obtain<CloakClasp>(Owner);

        Type? obsidian = typeof(RelicModel).Assembly.GetType(
            ObsidianViceTypeName, throwOnError: false);
        if (obsidian == null)
        {
            MhtLog.Warn("手牌法: ObsidianVice is not available in this game version.");
            return;
        }

        RelicModel relic = ModelDb.GetById<RelicModel>(ModelDb.GetId(obsidian)).ToMutable();
        await RelicCmd.Obtain(relic, Owner);
    }

    protected override async Task OnCombatStart()
    {
        Flash();
        await MhtActions.ApplyPower<HandLimitPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, HandLimitBonus, Owner.Creature);
    }
}
