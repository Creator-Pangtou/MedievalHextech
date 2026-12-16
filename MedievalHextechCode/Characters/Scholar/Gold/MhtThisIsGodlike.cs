using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using StS2Mod.ScholarCode.Relics;

namespace MedievalHextech.Characters.Scholar.Gold;

/// <summary>
/// 这集神了（金）。
/// 将一张神化加入你的牌组；获得微型大炮和微型城堡。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Gold, "RESOURCE", null, 10, "orobasBlessingRune")]
public sealed class MhtThisIsGodlike : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
        new[] { HoverTipFactory.FromCard<Apotheosis>() }
            .Concat(HoverTipFactory.FromRelic<MiniatureCannon>())
            .Concat(HoverTipFactory.FromRelic<MiniatureCastle>());

    protected override async Task OnObtained()
    {
        await MhtActions.AddCardToDeck<Apotheosis>(Owner);
        await RelicCmd.Obtain<MiniatureCannon>(Owner);
        await RelicCmd.Obtain<MiniatureCastle>(Owner);
    }
}
