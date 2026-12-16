using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.BardCode.Cards;

namespace MedievalHextech.Characters.Bard.Gold;

/// <summary>
/// 你看又唱（金）。
/// 每回合结束时，打出一张副歌+。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Gold, "MELODY", null, 7, "preludeRune")]
public sealed class MhtYouSingAgain : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Chorus>()
    ];

    public override async Task AfterAutoPostPlayPhaseEntered(
        PlayerChoiceContext choiceContext, Player player)
    {
        if (IsCanonical || Owner == null || player != Owner)
        {
            return;
        }

        try
        {
            if (Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
            {
                return;
            }

            if (Owner.Creature.CombatState is not { } combat)
            {
                return;
            }

            CardModel card = combat.CreateCard<Chorus>(Owner);
            CardCmd.Upgrade(card, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.None);

            CardPileAddResult result = await CardPileCmd.Add(card, PileType.Play);
            if (!result.success || card.Pile?.Type != PileType.Play)
            {
                return;
            }

            await CardCmd.AutoPlay(choiceContext, card, null);
        }
        catch (Exception ex)
        {
            MhtLog.Error($"YouSingAgain: {ex}");
        }
    }
}
