using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MedievalHextech.Characters.Bard.Gold;

/// <summary>
/// 音痴（金）。
/// 每场战斗开始时获得混乱效果。你的最大能量变为 7。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Gold, "RANDOM", null, 13, "markovBabbleRune")]
public sealed class MhtToneDeaf : MhtRuneBase
{
    private const decimal TargetMaxEnergy = 7m;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<ConfusedPower>()
    ];

    protected override async Task OnCombatStart()
    {
        Flash();
        await MhtActions.ApplyPower<ConfusedPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature);
    }

    protected override decimal OnModifyMaxEnergy(Player player, decimal amount) =>
        amount + (TargetMaxEnergy - player.MaxEnergy);
}
