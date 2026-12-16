using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using StS2Mod.BardCode.Keywords;

namespace MedievalHextech.Characters.Bard.Silver;

/// <summary>
/// 司凤音乐（白）。
/// 你的所有牌都具有乐曲；战斗开始时，你获得 3 点力量和敏捷。
///
/// 乐曲的自动打出判定读的是**本地关键词**（MelodyHelper.HasLocalKeyword），
/// 所以必须 AddKeyword，而不是走全局关键词钩子。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Silver, "MELODY", null, 3, "elegyRune")]
public sealed class MhtSifengMusic : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(BardKeywords.Melody),
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>()
    ];

    protected override async Task OnCombatStart()
    {
        foreach (CardModel card in Owner.Deck.Cards)
        {
            AddMelody(card);
        }

        if (Owner.PlayerCombatState is { } playerCombat)
        {
            foreach (CardModel card in playerCombat.AllCards)
            {
                AddMelody(card);
            }
        }

        Flash();
        var choiceContext = new ThrowingPlayerChoiceContext();
        await MhtActions.ApplyPower<StrengthPower>(
            choiceContext, Owner.Creature, 3m, Owner.Creature);
        await MhtActions.ApplyPower<DexterityPower>(
            choiceContext, Owner.Creature, 3m, Owner.Creature);
    }

    public override Task AfterCardEnteredCombat(CardModel card)
    {
        if (!IsCanonical && card.Owner == Owner)
        {
            AddMelody(card);
        }

        return Task.CompletedTask;
    }

    public override bool TryModifyCardBeingAddedToDeck(CardModel card, out CardModel? newCard)
    {
        newCard = card;
        if (!IsCanonical && card.Owner == Owner)
        {
            AddMelody(card);
            return true;
        }

        return false;
    }

    private static void AddMelody(CardModel card)
    {
        if (!card.Keywords.Contains(BardKeywords.Melody))
        {
            card.AddKeyword(BardKeywords.Melody);
        }
    }
}
