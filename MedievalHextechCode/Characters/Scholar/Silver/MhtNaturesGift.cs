using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Keywords;
using StS2Mod.ScholarCode.Utils;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 大自然的恩赐（白）。
/// 你的法术牌的耗能减少 1。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "RESOURCE", null, 16, "thornmailRune")]
public sealed class MhtNaturesGift : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(ScholarKeywords.Spell)
    ];

    protected override bool OnModifyEnergyCostInCombat(
        CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card.Owner != Owner
            || card.EnergyCost.CostsX
            || !SpellRules.IsSpell(card))
        {
            return false;
        }

        decimal reduced = Math.Max(0m, originalCost - 1m);
        if (reduced == originalCost)
        {
            return false;
        }

        modifiedCost = reduced;
        return true;
    }
}
