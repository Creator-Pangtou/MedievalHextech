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
/// 关羽之歌（金）。
/// 将 1 张指挥和 1 张迸发加入你的牌组。每回合开始时，将 1 张延音加入你的手牌。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Gold, "MELODY", null, 12, "royalTrialRune")]
public sealed class MhtGuanyuSong : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Conductor>(),
        HoverTipFactory.FromCard<Surge>(),
        HoverTipFactory.FromCard<Sustain>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<Conductor>(Owner);
        await MhtActions.EnsureCardInDeck<Surge>(Owner);
    }

    protected override async Task OnPlayerTurnStart(
        PlayerChoiceContext choiceContext, Player player)
    {
        if (Owner.Creature.IsDead || player != Owner)
        {
            return;
        }

        if (Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        Flash();
        CardModel sustain = combatState.CreateCard<Sustain>(Owner);
        await CardPileCmd.AddGeneratedCardsToCombat(
            [sustain], PileType.Hand, Owner, CardPilePosition.Bottom);
    }
}
