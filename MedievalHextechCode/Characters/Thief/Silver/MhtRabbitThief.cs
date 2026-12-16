using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rooms;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Thief.Silver;

/// <summary>
/// 兔兔贼（白）。
/// 战斗开始时，将 2 张魔法兔子+加入你的手牌。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Silver, "TRICK", null, 2, "nimbleRune")]
public sealed class MhtRabbitThief : MhtRuneBase
{
    private bool _addedThisCombat;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<MagicRabbit>(upgrade: true)
    ];

    protected override Task OnCombatStart()
    {
        _addedThisCombat = false;
        return Task.CompletedTask;
    }

    protected override Task OnCombatEnd(CombatRoom room)
    {
        _addedThisCombat = false;
        return Task.CompletedTask;
    }

    protected override async Task OnBeforeHandDraw(
        PlayerChoiceContext choiceContext, Player player, ICombatState combatState)
    {
        if (_addedThisCombat)
        {
            return;
        }

        _addedThisCombat = true;
        Flash();

        CardModel first = combatState.CreateCard<MagicRabbit>(Owner);
        CardModel second = combatState.CreateCard<MagicRabbit>(Owner);
        CardCmd.Upgrade(first, CardPreviewStyle.None);
        CardCmd.Upgrade(second, CardPreviewStyle.None);

        await CardPileCmd.AddGeneratedCardsToCombat(
            [first, second], PileType.Hand, Owner, CardPilePosition.Bottom);
    }
}
