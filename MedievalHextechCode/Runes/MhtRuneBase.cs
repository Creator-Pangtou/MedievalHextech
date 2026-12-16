using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace MedievalHextech.Runes;

/// <summary>
/// 所有外部海克斯符文的基类。
///
/// · CustomRelicModel(autoAdd:false)：拿到 BaseLib 的 ICustomModel/PrefixIdPatch
///   （ModelId = MEDIEVALHEXTECH-...），但不会自动进普通遗物池。
/// · Rarity 固定 Starter：Hextech 只对 Starter 外部符文发放。
/// · 钩子统一 sealed + try/catch 分发到 protected On...，单个符文异常不会炸回合循环。
/// </summary>
public abstract class MhtRuneBase : CustomRelicModel
{
    protected MhtRuneBase() : base(autoAdd: false)
    {
    }

    public sealed override RelicRarity Rarity => RelicRarity.Starter;

    public MhtRuneInfo Meta => MhtRuneRegistry.MetaFor(GetType());

    public override string PackedIconPath => MhtIcons.Resolve(GetType());

    protected override string PackedIconOutlinePath => MhtIcons.Outline;

    protected override string BigIconPath => PackedIconPath;

    protected sealed override IEnumerable<DynamicVar> CanonicalVars => BuildVars();

    protected virtual IEnumerable<DynamicVar> BuildVars() => Array.Empty<DynamicVar>();

    protected sealed override IEnumerable<IHoverTip> ExtraHoverTips => BuildHoverTips();

    protected virtual IEnumerable<IHoverTip> BuildHoverTips() => Array.Empty<IHoverTip>();

    /// <summary>
    /// Hextech 选择界面页脚「获得时，将1张X加入你的牌组」要显示的牌。
    /// 只有会在 OnObtained 里补牌的升级类符文覆写；初始卡升级不显示（与 Hextech 一致）。
    /// </summary>
    public virtual Type? SelectionFooterCardType => null;

    // 注意：原版 RelicModel（0.111）没有 IsAvailableForPlayer 虚方法；
    // 角色限制只通过 HextechRunesInterop.RegisterPlayerRune 的 predicate 生效。

    // ---------------------------------------------------------------- 生命周期

    public sealed override Task AfterObtained() =>
        SafeAsync(nameof(AfterObtained), OnObtained);

    protected virtual Task OnObtained() => Task.CompletedTask;

    public sealed override Task BeforeCombatStart() =>
        SafeAsync(nameof(BeforeCombatStart), OnCombatStart);

    protected virtual Task OnCombatStart() => Task.CompletedTask;

    /// <summary>所有 BeforeCombatStart 跑完之后（读荣耀上下限这类要等遗物改完再用）。</summary>
    public sealed override Task BeforeCombatStartLate() =>
        SafeAsync(nameof(BeforeCombatStartLate), OnCombatStartLate);

    protected virtual Task OnCombatStartLate() => Task.CompletedTask;

    public sealed override Task AfterCombatEnd(CombatRoom room) =>
        SafeAsync(nameof(AfterCombatEnd), () => OnCombatEnd(room));

    protected virtual Task OnCombatEnd(CombatRoom room) => Task.CompletedTask;

    // ---------------------------------------------------------------- 回合

    public sealed override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (IsCanonical || Owner == null || player != Owner)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterPlayerTurnStart), () => OnPlayerTurnStart(choiceContext, player));
    }

    protected virtual Task OnPlayerTurnStart(PlayerChoiceContext choiceContext, Player player) =>
        Task.CompletedTask;

    public sealed override Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (IsCanonical || Owner == null || player != Owner)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterPlayerTurnStartLate), () => OnPlayerTurnStartLate(choiceContext, player));
    }

    protected virtual Task OnPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player) =>
        Task.CompletedTask;

    /// <summary>抽初始手牌之前（战斗开始把牌直接放进手牌用）。</summary>
    public sealed override Task BeforeHandDraw(
        Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (IsCanonical || Owner == null || player != Owner)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(BeforeHandDraw),
            () => OnBeforeHandDraw(choiceContext, player, combatState));
    }

    protected virtual Task OnBeforeHandDraw(
        PlayerChoiceContext choiceContext, Player player, ICombatState combatState) => Task.CompletedTask;

    public sealed override Task BeforeSideTurnEnd(
        PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (IsCanonical || Owner == null || !participants.Contains(Owner.Creature))
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(BeforeSideTurnEnd), () => OnSideTurnEnd(choiceContext, side));
    }

    protected virtual Task OnSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side) =>
        Task.CompletedTask;

    // ---------------------------------------------------------------- 卡牌

    public sealed override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (IsCanonical || Owner == null || cardPlay.Card?.Owner != Owner)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterCardPlayed), () => OnCardPlayed(choiceContext, cardPlay));
    }

    protected virtual Task OnCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Task.CompletedTask;

    public sealed override Task AfterCardDrawn(
        PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (IsCanonical || Owner == null || card.Owner != Owner)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterCardDrawn), () => OnCardDrawn(choiceContext, card, fromHandDraw));
    }

    protected virtual Task OnCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw) =>
        Task.CompletedTask;

    public sealed override Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
    {
        if (IsCanonical || Owner == null || card.Owner != Owner)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterCardDiscarded), () => OnCardDiscarded(choiceContext, card));
    }

    protected virtual Task OnCardDiscarded(PlayerChoiceContext choiceContext, CardModel card) =>
        Task.CompletedTask;

    public sealed override Task AfterCardExhausted(
        PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (IsCanonical || Owner == null || card.Owner != Owner)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterCardExhausted),
            () => OnCardExhausted(choiceContext, card, causedByEthereal));
    }

    protected virtual Task OnCardExhausted(
        PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal) => Task.CompletedTask;

    // ---------------------------------------------------------------- 战斗事件

    public sealed override Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (IsCanonical || Owner == null)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterPowerAmountChanged),
            () => OnPowerAmountChanged(choiceContext, power, amount, applier, cardSource));
    }

    protected virtual Task OnPowerAmountChanged(
        PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource) => Task.CompletedTask;

    public sealed override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (IsCanonical || Owner == null)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterCurrentHpChanged), () => OnCurrentHpChanged(creature, delta));
    }

    protected virtual Task OnCurrentHpChanged(Creature creature, decimal delta) => Task.CompletedTask;

    public sealed override Task AfterBlockGained(
        Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    {
        if (IsCanonical || Owner == null)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterBlockGained), () => OnBlockGained(creature, amount, props, cardSource));
    }

    protected virtual Task OnBlockGained(
        Creature creature, decimal amount, ValueProp props, CardModel? cardSource) => Task.CompletedTask;

    public sealed override Task AfterDamageReceived(
        PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props,
        Creature? dealer, CardModel? cardSource)
    {
        if (IsCanonical || Owner == null)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterDamageReceived),
            () => OnDamageReceived(choiceContext, target, result, props, dealer, cardSource));
    }

    protected virtual Task OnDamageReceived(
        PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props,
        Creature? dealer, CardModel? cardSource) => Task.CompletedTask;

    public sealed override Task AfterDamageGiven(
        PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props,
        Creature target, CardModel? cardSource)
    {
        if (IsCanonical || Owner == null)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterDamageGiven),
            () => OnDamageGiven(choiceContext, dealer, result, props, target, cardSource));
    }

    protected virtual Task OnDamageGiven(
        PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props,
        Creature target, CardModel? cardSource) => Task.CompletedTask;

    public sealed override Task BeforeDeath(Creature creature)
    {
        if (IsCanonical || Owner == null)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(BeforeDeath), () => OnBeforeDeath(creature));
    }

    protected virtual Task OnBeforeDeath(Creature creature) => Task.CompletedTask;

    public sealed override Task BeforePotionUsed(PotionModel potion, Creature? target)
    {
        if (IsCanonical || Owner == null)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(BeforePotionUsed), () => OnBeforePotionUsed(potion, target));
    }

    protected virtual Task OnBeforePotionUsed(PotionModel potion, Creature? target) => Task.CompletedTask;

    public sealed override Task AfterPotionUsed(PotionModel potion, Creature? target)
    {
        if (IsCanonical || Owner == null)
        {
            return Task.CompletedTask;
        }

        return SafeAsync(nameof(AfterPotionUsed), () => OnAfterPotionUsed(potion, target));
    }

    protected virtual Task OnAfterPotionUsed(PotionModel potion, Creature? target) => Task.CompletedTask;

    // ---------------------------------------------------------------- 数值修改器

    public sealed override decimal ModifyDamageAdditive(
        Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        // 这是「加算增量」钩子：引擎执行 num += 返回值，中性值是 0，不是原伤害。
        // 之前误返回 amount，会让每个符文监听者都把全额伤害再加一遍（13 × 8 = 104）。
        if (IsCanonical)
        {
            return 0m;
        }

        try
        {
            return OnModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay) ?? 0m;
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name}.{nameof(ModifyDamageAdditive)}: {ex}");
            return 0m;
        }
    }

    protected virtual decimal? OnModifyDamageAdditive(
        Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) => null;

    public sealed override decimal ModifyDamageMultiplicative(
        Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (IsCanonical)
        {
            return 1m;
        }

        try
        {
            return OnModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay) ?? 1m;
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name}.{nameof(ModifyDamageMultiplicative)}: {ex}");
            return 1m;
        }
    }

    protected virtual decimal? OnModifyDamageMultiplicative(
        Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) => null;

    public sealed override decimal ModifyBlockMultiplicative(
        Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (IsCanonical)
        {
            return 1m;
        }

        try
        {
            return OnModifyBlockMultiplicative(target, block, props, cardSource, cardPlay) ?? 1m;
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name}.{nameof(ModifyBlockMultiplicative)}: {ex}");
            return 1m;
        }
    }

    protected virtual decimal? OnModifyBlockMultiplicative(
        Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay) => null;

    public sealed override decimal ModifyMaxEnergy(Player player, decimal amount)
    {
        if (IsCanonical || Owner == null || player != Owner)
        {
            return amount;
        }

        try
        {
            return OnModifyMaxEnergy(player, amount);
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name}.{nameof(ModifyMaxEnergy)}: {ex}");
            return amount;
        }
    }

    protected virtual decimal OnModifyMaxEnergy(Player player, decimal amount) => amount;

    public sealed override decimal ModifyEnergyGain(Player player, decimal amount)
    {
        if (IsCanonical)
        {
            return amount;
        }

        try
        {
            return OnModifyEnergyGain(player, amount) ?? amount;
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name}.{nameof(ModifyEnergyGain)}: {ex}");
            return amount;
        }
    }

    protected virtual decimal? OnModifyEnergyGain(Player player, decimal amount) => null;

    public sealed override decimal ModifyHandDraw(Player player, decimal count)
    {
        if (IsCanonical)
        {
            return count;
        }

        try
        {
            return OnModifyHandDraw(player, count) ?? count;
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name}.{nameof(ModifyHandDraw)}: {ex}");
            return count;
        }
    }

    protected virtual decimal? OnModifyHandDraw(Player player, decimal count) => null;

    public sealed override bool TryModifyEnergyCostInCombat(
        CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (IsCanonical || Owner == null)
        {
            return false;
        }

        try
        {
            if (OnModifyEnergyCostInCombat(card, originalCost, out decimal value))
            {
                modifiedCost = value;
                return true;
            }
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name}.{nameof(TryModifyEnergyCostInCombat)}: {ex}");
        }

        return false;
    }

    protected virtual bool OnModifyEnergyCostInCombat(
        CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        return false;
    }

    /// <summary>
    /// 战斗内全局词条修改（Hextech 原版升级符文的写法）。
    /// 引擎只在战斗中、对非 canonical 卡牌调用；模型（符文遗物）在战斗里存在多久就生效多久，
    /// 不需要在获得时改牌组/改卡实例，也不会碰到百科/图鉴用的 canonical 模型。
    /// </summary>
    public sealed override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords)
    {
        if (IsCanonical || Owner == null)
        {
            return false;
        }

        try
        {
            return OnModifyKeywordsInCombat(card, keywords);
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name}.{nameof(TryModifyKeywordsInCombat)}: {ex}");
            return false;
        }
    }

    protected virtual bool OnModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords) => false;

    // ---------------------------------------------------------------- 内部

    private async Task SafeAsync(string hook, Func<Task> action)
    {
        if (IsCanonical || Owner == null)
        {
            return;
        }

        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            MhtLog.Error($"{GetType().Name}.{hook}: {ex}");
        }
    }
}
