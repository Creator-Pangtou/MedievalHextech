using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace MedievalHextech.Runes;

/// <summary>
/// 「升级：XX形态」符文的公共骨架：获得时按惯例补 1 张，
/// 每场战斗第一个回合把抽牌堆/手牌/弃牌堆里的所有目标形态牌移到出牌区并自动打出。
///
/// 跑在 <see cref="MhtRuneBase.OnPlayerTurnStartLate"/>：抽牌和已有能力的回合开始钩子都跑完，
/// 避免刚挂上的形态能力在同一回合立刻又触发。
/// </summary>
public abstract class MhtAutoPlayFormRune<TCard> : MhtRuneBase where TCard : CardModel
{
    private bool _playedThisCombat;

    /// <summary>获得时是否按「升级：XX」惯例补 1 张目标牌。</summary>
    protected virtual bool AddCardOnObtain => true;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<TCard>()
    ];

    protected override async Task OnObtained()
    {
        if (AddCardOnObtain)
        {
            await MhtActions.EnsureCardInDeck<TCard>(Owner);
        }
    }

    protected override Task OnCombatStart()
    {
        _playedThisCombat = false;
        return Task.CompletedTask;
    }

    protected override Task OnCombatEnd(CombatRoom room)
    {
        _playedThisCombat = false;
        return Task.CompletedTask;
    }

    protected override async Task OnPlayerTurnStartLate(
        PlayerChoiceContext choiceContext, Player player)
    {
        if (_playedThisCombat || Owner.Creature.IsDead)
        {
            return;
        }

        if (Owner.PlayerCombatState is not { } playerCombat)
        {
            return;
        }

        List<CardModel> forms = playerCombat.AllCards
            .OfType<TCard>()
            .Where(static card =>
                card.Pile?.Type is PileType.Draw or PileType.Hand or PileType.Discard)
            .Cast<CardModel>()
            .ToList();
        if (forms.Count == 0)
        {
            _playedThisCombat = true;
            return;
        }

        _playedThisCombat = true;
        Flash();

        foreach (CardModel card in forms)
        {
            CardPileAddResult result = await CardPileCmd.Add(card, PileType.Play);
            if (!result.success || card.Pile?.Type != PileType.Play)
            {
                continue;
            }

            await CardCmd.AutoPlay(choiceContext, card, null);
        }
    }
}
