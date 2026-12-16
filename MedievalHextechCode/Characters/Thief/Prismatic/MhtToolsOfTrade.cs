using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ThiefCode.Cards;
using StS2Mod.ThiefCode.Keywords;
using StS2Mod.ThiefCode.Utils;

namespace MedievalHextech.Characters.Thief.Prismatic;

/// <summary>
/// 手段了得（棱彩）。
/// 每当你打出其他颜色的牌，将 2 张升级过的工具牌加入手牌。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Prismatic, "TRICK", null, 12, "handOfBaronRune")]
public sealed class MhtToolsOfTrade : MhtRuneBase
{
    private const int ToolCount = 2;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(ThiefKeywords.Tool),
        HoverTipFactory.FromKeyword(ThiefKeywords.OtherColor)
    ];

    protected override async Task OnCardPlayed(
        PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not { } card || card.Owner != Owner)
        {
            return;
        }

        if (!IsOtherColor(card))
        {
            return;
        }

        if (Owner.Creature.CombatState is not { } combat)
        {
            return;
        }

        Flash();
        for (int i = 0; i < ToolCount; i++)
        {
            await ThiefTool.CreateRandomToolInHand(Owner, combat, null, upgraded: true);
        }
    }

    /// <summary>其他颜色 = 非本职业卡池（不含无色/Token/事件池），照 Reuse 的口径。</summary>
    private bool IsOtherColor(CardModel card)
    {
        try
        {
            return card.Pool != Owner.Character.CardPool
                   && Owner.UnlockState.CharacterCardPools.Contains(card.Pool)
                   && !StealFilter.IsCardBlocked(card, Owner);
        }
        catch
        {
            return false;
        }
    }
}
