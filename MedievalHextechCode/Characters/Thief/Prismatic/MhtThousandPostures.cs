using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ThiefCode.Utils;

namespace MedievalHextech.Characters.Thief.Prismatic;

/// <summary>
/// 千姿百态（棱彩）。
/// 每个回合开始时，从三张随机形态牌中选择一张并将其打出。
/// 形态牌池 = 所有 Power 且类名以 Form 结尾的牌（含本体恶魔/回响/死神形态等，以及中古五形态）。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Prismatic, "TRICK", null, 10, "myriadManifestationsRune")]
public sealed class MhtThousandPostures : MhtRuneBase
{
    private const int OptionCount = 3;

    protected override async Task OnPlayerTurnStartLate(
        PlayerChoiceContext choiceContext, Player player)
    {
        if (Owner.Creature.CombatState is not { } combat)
        {
            return;
        }

        List<CardModel> forms = ModelDb.AllCards
            .Where(static card =>
                card.Type == CardType.Power
                && card.GetType().Name.EndsWith("Form", StringComparison.Ordinal))
            .WhereUsable(Owner)
            .TakeRandom(OptionCount, Owner.RunState.Rng.CombatCardGeneration)
            .Select(card => combat.CreateCard(card, Owner))
            .ToList();

        if (forms.Count == 0)
        {
            return;
        }

        Flash();
        CardModel? chosen = await CardSelectCmd.FromChooseACardScreen(
            choiceContext, forms, Owner, canSkip: false);
        if (chosen is null)
        {
            return;
        }

        await CardCmd.AutoPlay(choiceContext, chosen, null);
    }
}
