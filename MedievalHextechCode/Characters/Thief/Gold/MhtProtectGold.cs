using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using StS2Mod.ThiefCode.Cards;

namespace MedievalHextech.Characters.Thief.Gold;

/// <summary>
/// 保护金币（金）。
/// 获得 200 金币；将一张硬币射击和一张我的小钱钱加入你的牌组。
///
/// 我的小钱钱（MY_SHINIES）在 0.111 参考程序集里没有类型，运行时（0.113/0.114）才有，
/// 所以按全名反射取 canonical，再走 RunState.CreateCard。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Gold, "ECONOMY", null, 5, "piggyBankRune")]
public sealed class MhtProtectGold : MhtRuneBase
{
    private const string MyShiniesTypeName = "MegaCrit.Sts2.Core.Models.Cards.MyShinies";

    protected override IEnumerable<IHoverTip> BuildHoverTips()
    {
        List<IHoverTip> tips = [HoverTipFactory.FromCard<CoinShot>()];
        try
        {
            Type? type = typeof(CardModel).Assembly.GetType(
                MyShiniesTypeName, throwOnError: false);
            if (type != null)
            {
                CardModel card = ModelDb.GetById<CardModel>(ModelDb.GetId(type));
                // CardHoverTip 会把 {Damage:diff()} 等占位符按卡牌动态变量渲染；
                // 手写 new HoverTip(LocString, LocString) 只会露出原始占位符。
                tips.Add(HoverTipFactory.FromCard(card));
            }
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"ProtectGold hover: {ex.GetType().Name}: {ex.Message}");
        }

        return tips;
    }

    protected override async Task OnObtained()
    {
        await PlayerCmd.GainGold(200m, Owner);
        await MhtActions.AddCardToDeck<CoinShot>(Owner);
        await AddMyShiniesAsync();
    }

    private async Task AddMyShiniesAsync()
    {
        Type? type = typeof(CardModel).Assembly.GetType(MyShiniesTypeName, throwOnError: false);
        if (type == null)
        {
            MhtLog.Warn("ProtectGold: MY_SHINIES not found at runtime; skipped.");
            return;
        }

        try
        {
            CardModel canonical = ModelDb.GetById<CardModel>(ModelDb.GetId(type));
            CardModel card = Owner.RunState.CreateCard(canonical, Owner);
            CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
            SaveManager.Instance.MarkCardAsSeen(card);
            CardCmd.PreviewCardPileAdd(result, 2f);
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"ProtectGold: failed to add MY_SHINIES: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
