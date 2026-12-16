using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using StS2Mod.StS2ModCode.Cards;
using StS2Mod.StS2ModCode.Powers;

namespace MedievalHextech.Characters.PlagueDoctor.Gold;

/// <summary>
/// 容嬷嬷（金）。
/// 你的连续戳击的熟练效果对所有连续戳击生效；将你的所有攻击牌变化为连续戳击。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Gold, "STACKING", null, 14, "hardBonesRune")]
public sealed class MhtRongMommo : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<PokeVenomHits>()
    ];

    protected override async Task OnObtained()
    {
        var transformations = new List<CardTransformation>();
        Collect(Owner.Deck.Cards, transformations);
        if (Owner.PlayerCombatState is { } playerCombat)
        {
            Collect(playerCombat.AllCards, transformations);
        }

        if (transformations.Count > 0)
        {
            Flash();
            await CardCmd.Transform(transformations, null, CardPreviewStyle.GridLayout);
        }
    }

    private void Collect(IEnumerable<CardModel> cards, List<CardTransformation> transformations)
    {
        foreach (CardModel card in cards.ToList())
        {
            if (card.Type != CardType.Attack || card is PokeVenomHits || !card.IsTransformable)
            {
                continue;
            }

            CardModel replacement = Owner.RunState.CreateCard<PokeVenomHits>(Owner);
            if (card.IsUpgraded && replacement.IsUpgradable)
            {
                CardCmd.Upgrade(replacement, CardPreviewStyle.None);
            }

            transformations.Add(new CardTransformation(card, replacement));
        }
    }

    protected override Task OnCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not PokeVenomHits played || played.Owner != Owner)
        {
            return Task.CompletedTask;
        }

        if (Owner.PlayerCombatState is not { } playerCombat)
        {
            return Task.CompletedTask;
        }

        int ticks = MasteryHelper.GetTicks(Owner.Creature);
        if (ticks <= 0)
        {
            return Task.CompletedTask;
        }

        foreach (PokeVenomHits other in playerCombat.AllCards.OfType<PokeVenomHits>())
        {
            if (ReferenceEquals(other, played))
            {
                continue;
            }

            for (int i = 0; i < ticks; i++)
            {
                other.DynamicVars["Hits"].BaseValue += 1m;
            }
        }

        return Task.CompletedTask;
    }
}
