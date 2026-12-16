using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.StS2ModCode.Cards;

namespace MedievalHextech.Characters.PlagueDoctor.Prismatic;

/// <summary>
/// 升级：长此以往（棱彩）。
/// 你的长此以往的耗能变为 0；每回合开始时，将你的长此以往放入手牌，无论它们在哪。
/// 获得时：牌组里没有长此以往则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Prismatic, "STACKING", null, 21, "solidTimeRune")]
public sealed class MhtUpgradeEverlasting : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(Everlasting);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Everlasting>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<Everlasting>(Owner);
    }

    protected override bool OnModifyEnergyCostInCombat(
        CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card is not Everlasting || card.Owner != Owner)
        {
            return false;
        }

        modifiedCost = 0m;
        return true;
    }

    protected override async Task OnPlayerTurnStart(
        PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        if (Owner.PlayerCombatState is not { } combat)
        {
            return;
        }

        List<Everlasting> cards = combat.AllCards
            .OfType<Everlasting>()
            .Where(static card => card.Pile?.Type is PileType.Draw or PileType.Discard or PileType.Exhaust)
            .ToList();
        if (cards.Count == 0)
        {
            return;
        }

        Flash();
        foreach (Everlasting card in cards)
        {
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}
