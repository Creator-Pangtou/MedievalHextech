using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 涅奥的悲恸（白）。
/// 将 3 张终焉加入你的牌组（终焉自带王室认证）。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "OUTPUT", null, 19, "instantDeathRune")]
public sealed class MhtNeowsGrief : MhtRuneBase
{
    private const int Copies = 3;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Finality>()
    ];

    protected override async Task OnObtained()
    {
        for (int i = 0; i < Copies; i++)
        {
            await MhtActions.AddCardToDeck<Finality>(Owner);
        }
    }
}
