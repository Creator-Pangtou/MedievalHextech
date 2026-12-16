using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Saves;
using StS2Mod.BardCode.Cards;

namespace MedievalHextech.Characters.Bard.Gold;

/// <summary>
/// 凌迟队友（金）。
/// 将 2 张具有「灵魂之力」附魔的重复曲加入你的牌组。
/// （设计稿写「遗忘之魂附魔」；本体没有该附魔，遗忘之魂是同事件的遗物，
/// 对应的附魔是 SoulsPower / 灵魂之力。）
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Gold, "MELODY", null, 4, "hundredRefinementsRune")]
public sealed class MhtLingchiTeammate : MhtRuneBase
{
    private const int Copies = 2;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
        new[] { HoverTipFactory.FromCard<Riff>() }
            .Concat(HoverTipFactory.FromEnchantment<SoulsPower>());

    protected override async Task OnObtained()
    {
        EnchantmentModel souls = ModelDb.Enchantment<SoulsPower>();
        for (int i = 0; i < Copies; i++)
        {
            CardModel card = Owner.RunState.CreateCard<Riff>(Owner);
            CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
            SaveManager.Instance.MarkCardAsSeen(card);
            CardCmd.PreviewCardPileAdd(result, 2f);

            if (souls.CanEnchant(card))
            {
                CardCmd.Enchant<SoulsPower>(card, 1m);
            }
        }
    }
}
