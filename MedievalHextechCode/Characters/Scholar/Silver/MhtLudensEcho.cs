using System.Reflection;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Keywords;
using StS2Mod.ScholarCode.Powers;
using StS2Mod.ScholarCode.Utils;

namespace MedievalHextech.Characters.Scholar.Silver;

/// <summary>
/// 卢登的回声（白）。
/// 每回合你打出的第一张法术牌额外受到 3 点智慧加成。
///
/// 新版主模组直接查询本遗物，旧版才需要写入隐藏智慧。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Silver, "OUTPUT", null, 18, "openingNoteRune")]
public sealed class MhtLudensEcho : MhtRuneBase
{
    private const decimal BonusWisdom = 3m;

    private static readonly MethodInfo? RefreshHandSpells =
        typeof(HiddenWisdomPower).Assembly
            .GetType("StS2Mod.ScholarCode.Utils.WisdomVisuals", throwOnError: false)
            ?.GetMethod("RefreshHandSpells", BindingFlags.Public | BindingFlags.Static);

    private static bool _registered;

    internal static void RegisterWisdom()
    {
        var register = typeof(HiddenWisdomPower).Assembly
            .GetType("StS2Mod.ScholarCode.Utils.SpellWisdom")
            ?.GetMethod("RegisterRelic", BindingFlags.Public | BindingFlags.Static);
        if (register == null) return;
        register.Invoke(null, [typeof(MhtLudensEcho), (Func<RelicModel, CardModel, decimal>)Bonus]);
        _registered = true;
    }

    private static decimal Bonus(RelicModel relic, CardModel card)
    {
        var rune = (MhtLudensEcho)relic;
        return rune._granted && (rune._boostedCard == null || rune._boostedCard == card)
            ? BonusWisdom : 0m;
    }

    private bool _granted;
    private CardModel? _boostedCard;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<HiddenWisdomPower>(),
        HoverTipFactory.FromKeyword(ScholarKeywords.Spell)
    ];

    protected override Task OnCombatStart()
    {
        ResetTurn();
        return Task.CompletedTask;
    }

    protected override Task OnCombatEnd(MegaCrit.Sts2.Core.Rooms.CombatRoom room)
    {
        ResetTurn();
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (_registered && !IsCanonical && Owner != null && side == CombatSide.Player &&
            participants.Contains(Owner.Creature) && Owner.Creature.IsAlive)
        {
            _boostedCard = null;
            _granted = true;
            RefreshHand();
        }
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (_granted && _boostedCard == null && cardPlay.PlayIndex == 0 &&
            cardPlay.Card.Owner == Owner && SpellRules.IsSpell(cardPlay.Card))
        {
            _boostedCard = cardPlay.Card;
            RefreshHand();
        }
        return Task.CompletedTask;
    }

    protected override async Task OnPlayerTurnStart(
        PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || Owner.Creature.IsDead)
        {
            return;
        }

        if (_registered) return;
        ResetTurn();
        await PowerCmd.Apply<HiddenWisdomPower>(
            choiceContext, Owner.Creature, BonusWisdom, Owner.Creature, null, silent: true);
        _granted = true;
        RefreshHand();
    }

    protected override async Task OnCardPlayed(
        PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!_granted || _boostedCard == null || cardPlay.Card != _boostedCard ||
            cardPlay.PlayIndex < cardPlay.PlayCount - 1)
        {
            return;
        }

        await ReleaseAsync(choiceContext);
    }

    protected override async Task OnSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side)
    {
        if (side == CombatSide.Player && _granted)
        {
            await ReleaseAsync(choiceContext);
        }
    }

    private async Task ReleaseAsync(PlayerChoiceContext choiceContext)
    {
        if (!_granted)
        {
            return;
        }

        ResetTurn();
        if (_registered)
        {
            RefreshHand();
            return;
        }

        decimal current = Owner.Creature.GetPower<HiddenWisdomPower>()?.Amount ?? 0m;
        decimal loss = Math.Min(BonusWisdom, current);
        if (loss > 0m)
        {
            await PowerCmd.Apply<HiddenWisdomPower>(
                choiceContext, Owner.Creature, -loss, Owner.Creature, null, silent: true);
        }

        RefreshHand();
    }

    private void ResetTurn()
    {
        _granted = false;
        _boostedCard = null;
    }

    private void RefreshHand()
    {
        try
        {
            RefreshHandSpells?.Invoke(null, [Owner]);
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"Luden's Echo hand refresh failed: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
