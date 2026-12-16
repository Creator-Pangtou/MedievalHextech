using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StS2Mod.BardCode.Cards;

namespace MedievalHextech.Characters.Bard.Gold;

/// <summary>
/// 升级：和弦（金）。
/// 你的和弦或琶音获得格挡时，你获得等量层数的活力。
/// 获得时：牌组里两张都没有则补 1 张和弦。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Gold, "MELODY", null, 5, "violentChordUpgradeRune")]
public sealed class MhtUpgradeChord : MhtRuneBase, IMhtStarterUpgradeRune
{
    public IReadOnlyList<Type> StarterDeckCardTypes => [typeof(Chord), typeof(Arpeggio)];
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Chord>(),
        HoverTipFactory.FromCard<Arpeggio>(),
        HoverTipFactory.FromPower<VigorPower>()
    ];

    protected override async Task OnObtained()
    {
        if (!MhtActions.DeckContains<Chord>(Owner) && !MhtActions.DeckContains<Arpeggio>(Owner))
        {
            await MhtActions.AddCardToDeck<Chord>(Owner);
        }
    }

    protected override async Task OnBlockGained(
        Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    {
        if (amount <= 0m || creature != Owner.Creature)
        {
            return;
        }

        if (cardSource is not (Chord or Arpeggio) || cardSource.Owner != Owner)
        {
            return;
        }

        await MhtActions.ApplyPower<VigorPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, amount, Owner.Creature, cardSource);
    }
}
