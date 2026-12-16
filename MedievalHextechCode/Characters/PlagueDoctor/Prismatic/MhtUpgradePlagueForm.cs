using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Rooms;
using StS2Mod.StS2ModCode.Cards;

namespace MedievalHextech.Characters.PlagueDoctor.Prismatic;

/// <summary>
/// 升级：瘟疫形态（棱彩）。
/// 每场战斗第一个玩家回合开始时，自动打出抽牌堆/手牌/弃牌堆里所有瘟疫形态。
/// 获得时：牌组里没有瘟疫形态则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Prismatic, "POISON", null, 19, "finalFormRune")]
public sealed class MhtUpgradePlagueForm : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(PlagueForm);
    private bool _playedThisCombat;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<PlagueForm>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<PlagueForm>(Owner);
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

    protected override async Task OnPlayerTurnStart(
        PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        if (_playedThisCombat || Owner.Creature.IsDead)
        {
            return;
        }

        if (Owner.PlayerCombatState is not { } playerCombat)
        {
            return;
        }

        List<PlagueForm> forms = playerCombat.AllCards
            .OfType<PlagueForm>()
            .Where(static c => c.Owner != null
                && c.Pile?.Type is PileType.Draw or PileType.Hand or PileType.Discard)
            .ToList();

        _playedThisCombat = true;
        if (forms.Count == 0)
        {
            return;
        }

        Flash();

        foreach (PlagueForm card in forms)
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
