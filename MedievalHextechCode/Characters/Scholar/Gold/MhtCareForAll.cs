using System.Reflection;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Keywords;

namespace MedievalHextech.Characters.Scholar.Gold;

/// <summary>
/// 爱护有加（金）。
/// 每回合开始时，触发所有手牌的守藏效果一次。
///
/// 守藏的统一入口 <c>StS2Mod.ScholarCode.Utils.HoardEffects.TriggerAsync</c> 是 internal，
/// 用反射调用，保证和「保养藏书 / 擦亮」走完全相同的结算路径（含象牙梳计数与白光）。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Gold, "DRAW", null, 7, "allForYouRune")]
public sealed class MhtCareForAll : MhtRuneBase
{
    private static readonly object ResolveGate = new();
    private static bool _resolved;
    private static MethodInfo? _hasHoardEffect;
    private static MethodInfo? _triggerAsync;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromKeyword(ScholarKeywords.Hoard)
    ];

    protected override async Task OnPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!Resolve() || Owner.PlayerCombatState == null)
        {
            return;
        }

        // 先快照：触发过程中可能往手里塞新牌（魔法兔子），不要边遍历边改集合。
        List<CardModel> hand = PileType.Hand.GetPile(Owner).Cards.ToList();
        List<CardModel> withHoard = hand
            .Where(static card => (bool)(_hasHoardEffect!.Invoke(null, [card]) ?? false))
            .ToList();
        if (withHoard.Count == 0)
        {
            return;
        }

        Flash();
        foreach (CardModel card in withHoard)
        {
            try
            {
                if (_triggerAsync!.Invoke(null, [choiceContext, card]) is Task task)
                {
                    await task;
                }
            }
            catch (Exception ex)
            {
                MhtLog.Error($"{GetType().Name} trigger {card.Id.Entry}: {ex}");
            }
        }
    }

    private static bool Resolve()
    {
        if (_resolved)
        {
            return _triggerAsync != null;
        }

        lock (ResolveGate)
        {
            if (_resolved)
            {
                return _triggerAsync != null;
            }

            _resolved = true;
            const string typeName = "StS2Mod.ScholarCode.Utils.HoardEffects";

            Type? type = null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    type = assembly.GetType(typeName, throwOnError: false);
                }
                catch
                {
                    type = null;
                }

                if (type != null)
                {
                    break;
                }
            }

            if (type == null)
            {
                MhtLog.Warn("HoardEffects not found; 爱护有加 is disabled.");
                return false;
            }

            const BindingFlags flags =
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            _hasHoardEffect = type.GetMethod("HasHoardEffect", flags);
            _triggerAsync = type.GetMethod("TriggerAsync", flags);
            if (_hasHoardEffect == null || _triggerAsync == null)
            {
                MhtLog.Warn("HoardEffects methods not found; 爱护有加 is disabled.");
                return false;
            }

            return true;
        }
    }
}
