using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using StS2Mod.ThiefCode.Cards;
using StS2Mod.ThiefCode.Keywords;
using StS2Mod.ThiefCode.Powers;

namespace MedievalHextech.Characters.Thief.Silver;

/// <summary>
/// 升级：谋划（白）。
/// 打出谋划后，本回合你的预谋值不会再减少。
/// 获得时：向牌组加入 1 张对应牌。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Silver, "TRICK", null, 1, "escapePlanRune")]
public sealed class MhtUpgradeScheme : MhtRuneBase, IMhtStarterUpgradeRune
{
    public override Type? SelectionFooterCardType => typeof(Scheme);
    public IReadOnlyList<Type> StarterDeckCardTypes => [typeof(Scheme)];
    private bool _noDecayThisTurn;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Scheme>(),
        HoverTipFactory.FromKeyword(ThiefKeywords.Premeditation)
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.AddCardToDeck<Scheme>(Owner);
    }

    protected override Task OnCombatStart()
    {
        _noDecayThisTurn = false;
        return Task.CompletedTask;
    }

    protected override Task OnCombatEnd(CombatRoom room)
    {
        _noDecayThisTurn = false;
        return Task.CompletedTask;
    }

    protected override Task OnCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is Scheme && cardPlay.Card.Owner == Owner)
        {
            _noDecayThisTurn = true;
            Flash();
        }

        return Task.CompletedTask;
    }

    protected override Task OnSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
    {
        if (side == CombatSide.Player)
        {
            _noDecayThisTurn = false;
        }

        return Task.CompletedTask;
    }

    /// <summary>只拦预谋的减少（Accomplice 下限、攻击清空、物尽其用都走同一入口）；增加照常。</summary>
    public override bool TryModifyPowerAmountReceived(
        PowerModel canonicalPower, Creature target, decimal amount, Creature? applier,
        out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (IsCanonical || !_noDecayThisTurn || canonicalPower is not PremeditationPower)
        {
            return false;
        }

        if (target != Owner?.Creature || amount >= 0m)
        {
            return false;
        }

        modifiedAmount = 0m;
        return true;
    }
}
