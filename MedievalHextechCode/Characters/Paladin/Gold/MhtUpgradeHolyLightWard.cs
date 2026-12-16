using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.PaladinCode.Cards;
using StS2Mod.PaladinCode.Keywords;
using StS2Mod.PaladinCode.Powers;

namespace MedievalHextech.Characters.Paladin.Gold;

/// <summary>
/// 升级：圣光护体（金）。
/// 你的圣光护体具有光环（复用主模组的 GenericAura 通用光环状态）。
/// 获得时：牌组里没有圣光护体则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.Paladin, MhtRarity.Gold, "SURVIVAL", null, 5, "divineInterventionRune")]
public sealed class MhtUpgradeHolyLightWard : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(HolyLightWard);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(PaladinKeywords.Aura),
        HoverTipFactory.FromCard<HolyLightWard>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<HolyLightWard>(Owner);
        Apply(Owner.Deck.Cards.OfType<HolyLightWard>());

        if (Owner.PlayerCombatState is { } playerCombat)
        {
            Apply(playerCombat.AllCards.OfType<HolyLightWard>());
        }
    }

    protected override async Task OnCombatStart()
    {
        var combatCards = Owner.PlayerCombatState?.AllCards.OfType<HolyLightWard>().ToList() ?? [];
        if (combatCards.Count == 0 && !Owner.Deck.Cards.OfType<HolyLightWard>().Any())
        {
            return;
        }

        // 通用光环依赖隐藏的 AuraManagerPower 才把牌搬进光环堆；提前确保它在场。
        await PowerCmd.Apply<AuraManagerPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, 1m, Owner.Creature, null, silent: true);

        Apply(combatCards);
    }

    private static void Apply(IEnumerable<HolyLightWard> cards)
    {
        foreach (HolyLightWard card in cards)
        {
            card.AddKeyword(PaladinKeywords.Aura);
            MhtAura.Mark(card);
        }
    }
}
