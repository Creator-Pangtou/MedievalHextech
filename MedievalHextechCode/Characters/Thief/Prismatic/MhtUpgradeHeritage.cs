using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using StS2Mod.ThiefCode.Cards;

namespace MedievalHextech.Characters.Thief.Prismatic;

/// <summary>
/// 升级：底蕴（棱彩）。
/// 你每次使用底蕴斩杀敌人时，在战斗结束后获得一个随机遗物和一个随机锻造器。
/// 获得时：向牌组加入 1 张对应牌。
///
/// 击杀判定挂 AfterDamageGiven（DamageResult.WasTargetKilled）；
/// 发奖在 AfterCombatVictory（参考 Hextech「当心小蛋糕」「掷骰狂人」：遗物走 RelicReward、
/// 锻造器走 HextechForgeGrantHelper，都进战斗奖励界面而不是直接入手）。
///
/// ⚠️ 击杀次数不能在 OnCombatEnd（AfterCombatEnd）里清——它先于 AfterCombatVictory 触发，
/// 会把次数清掉导致奖励永远不发；胜利结算前取出次数并清零，新战斗开始时重置。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Prismatic, "ECONOMY", null, 8, "jeweledGauntletRune")]
public sealed class MhtUpgradeHeritage : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(Heritage);
    private int _heritageKills;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Heritage>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.AddCardToDeck<Heritage>(Owner);
    }

    protected override Task OnCombatStart()
    {
        _heritageKills = 0;
        return Task.CompletedTask;
    }

    protected override Task OnDamageGiven(
        PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (result.WasTargetKilled
            && cardSource is Heritage heritage
            && heritage.Owner == Owner
            && target.Side == CombatSide.Enemy)
        {
            _heritageKills++;
        }

        return Task.CompletedTask;
    }

    public override Task AfterCombatVictory(CombatRoom room)
    {
        if (IsCanonical || _heritageKills == 0 || Owner == null)
        {
            return Task.CompletedTask;
        }

        int kills = _heritageKills;
        _heritageKills = 0;
        for (int i = 0; i < kills; i++)
        {
            AddKillRewards(room, i);
        }

        return Task.CompletedTask;
    }

    private void AddKillRewards(CombatRoom room, int ordinal)
    {
        // 随机遗物：排除符文（本包 MhtRuneBase + Hextech 的 Starter 符文）。
        try
        {
            RelicModel? relic = MhtCompat.PullRandomRelicForReward(Owner, IsRewardableRelic);
            if (relic != null && MhtCompat.CreateRelicReward(relic, Owner) is { } reward)
            {
                room.AddExtraReward(Owner, reward);
            }
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"UpgradeHeritage relic reward failed: {ex.GetType().Name}: {ex.Message}");
        }

        // 随机锻造器：Hextech 内部 helper，进奖励界面（65/25/10 权重）。
        try
        {
            MhtCompat.AddRandomForgeReward(Owner, room, ordinal);
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"UpgradeHeritage forge reward failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>普通遗物奖励：排除符文（外部符文都是 Starter 稀有度）与任何 Rune 系模型。</summary>
    private static bool IsRewardableRelic(RelicModel relic)
    {
        if (relic is MhtRuneBase || relic.Rarity == RelicRarity.Starter)
        {
            return false;
        }

        for (Type? type = relic.GetType(); type != null; type = type.BaseType)
        {
            if (type.Name.Contains("Rune", StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
