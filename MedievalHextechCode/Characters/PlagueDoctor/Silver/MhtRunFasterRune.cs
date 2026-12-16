using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Saves;
using StS2Mod.StS2ModCode.Cards;

namespace MedievalHextech.Characters.PlagueDoctor.Silver;

/// <summary>
/// 你跑不过我你信吗？（白）。
/// 获得冰淇淋；将奋力奔跑+和兴奋剂+各一张加入你的牌组。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Silver, "SURVIVAL", null, 5, "speedDemonRune")]
public sealed class MhtRunFasterRune : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
        new[]
        {
            HoverTipFactory.FromCard<Sprint>(upgrade: true),
            HoverTipFactory.FromCard<Stimulant>(upgrade: true)
        }.Concat(HoverTipFactory.FromRelic<IceCream>());

    protected override async Task OnObtained()
    {
        if (Owner.GetRelic<IceCream>() == null)
        {
            await RelicCmd.Obtain<IceCream>(Owner);
        }

        await AddUpgradedAsync<Sprint>();
        await AddUpgradedAsync<Stimulant>();
    }

    private async Task AddUpgradedAsync<T>() where T : CardModel
    {
        CardModel card = Owner.RunState.CreateCard<T>(Owner);
        if (card.IsUpgradable)
        {
            // 0.114 的 UpgradeInternal 变成 (bool)，直接调会在 JIT 时 MissingMethodException。
            CardCmd.Upgrade(card, CardPreviewStyle.None);
        }

        CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
        SaveManager.Instance.MarkCardAsSeen(card);
        CardCmd.PreviewCardPileAdd(result, 2f);
    }
}
