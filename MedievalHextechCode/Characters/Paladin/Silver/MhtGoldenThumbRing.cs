using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using StS2Mod.PaladinCode.Keywords;

namespace MedievalHextech.Characters.Paladin.Silver;

/// <summary>
/// 金扳指（白）。
/// 战斗开始时，你的牌组中每有一张誓言牌，就获得 1 点敏捷。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Silver, "STACKING", null, 4, "royalCommandRune")]
public sealed class MhtGoldenThumbRing : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<DexterityPower>()
    ];

    protected override async Task OnCombatStart()
    {
        int vows = Owner.Deck.Cards.Count(static card => card is IVowCard);
        if (vows <= 0)
        {
            return;
        }

        Flash();
        await MhtActions.ApplyPower<DexterityPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, vows, Owner.Creature);
    }
}
