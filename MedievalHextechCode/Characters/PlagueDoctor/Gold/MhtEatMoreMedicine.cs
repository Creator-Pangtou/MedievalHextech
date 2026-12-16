using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;
using StS2Mod.StS2ModCode.Cards;
using StS2Mod.StS2ModCode.Relics;

namespace MedievalHextech.Characters.PlagueDoctor.Gold;

/// <summary>
/// 多吃药（金）。
/// 将 1 张批量制药+加入你的牌组；获得医疗箱和 3 个药水栏位。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Gold, "RESOURCE", null, 16, "moreTheMerrierRune")]
public sealed class MhtEatMoreMedicine : MhtRuneBase
{
    private const int ExtraSlots = 3;
    private const int MaxSlots = 16;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
        new[] { HoverTipFactory.FromCard<BatchBrew>(upgrade: true) }
            .Concat(HoverTipFactory.FromRelic<MedicalKit>());

    protected override async Task OnObtained()
    {
        CardModel brew = Owner.RunState.CreateCard<BatchBrew>(Owner);
        if (brew.IsUpgradable)
        {
            CardCmd.Upgrade(brew, CardPreviewStyle.None);
        }

        CardPileAddResult result = await CardPileCmd.Add(brew, PileType.Deck);
        SaveManager.Instance.MarkCardAsSeen(brew);
        CardCmd.PreviewCardPileAdd(result, 2f);

        if (Owner.GetRelic<MedicalKit>() == null)
        {
            await RelicCmd.Obtain<MedicalKit>(Owner);
        }

        int room = Math.Max(0, MaxSlots - Owner.MaxPotionCount);
        int add = Math.Min(ExtraSlots, room);
        if (add > 0)
        {
            await PlayerCmd.GainMaxPotionCount(add, Owner);
        }
    }
}
