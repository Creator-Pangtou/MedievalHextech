using System.Reflection;
using MedievalHextech.Interop;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ThiefCode.Utils;

namespace MedievalHextech.Characters.Thief.Gold;

/// <summary>
/// 升级：？？（金）。
/// 获得 2 个随机其他角色的升级类海克斯。
/// 候选来自 HextechCatalog.GetAllConfigurableRuneTypes：类名含 Upgrade 的玩家符文，
/// 排除「神化」和本符文自身；再过滤掉盗贼根本用不了的（目标牌需要辉星/奥斯提/奇巧等）。
/// 也排除中古尖塔角色的「升级初始卡」符文（<see cref="IMhtStarterUpgradeRune"/>）：
/// 这类符文给别的角色时会把对应的初始卡塞进牌组，和 Hextech 初始卡升级「获得时不补牌」的口径不符。
/// </summary>
[MhtRune(MhtCharacter.Thief, MhtRarity.Gold, "RANDOM", null, 3, "goodLuckRune")]
public sealed class MhtUpgradeRandom : MhtRuneBase
{
    private const int PickCount = 2;

    protected override async Task OnObtained()
    {
        if (HextechReflection.GetAllRuneTypesMethod?.Invoke(null, null) is not IEnumerable<Type> allTypes)
        {
            MhtLog.Warn("升级：？？: HextechCatalog.GetAllConfigurableRuneTypes unavailable.");
            return;
        }

        List<Type> candidates = allTypes
            .Where(static type => type.Name.Contains("Upgrade", StringComparison.Ordinal))
            .Where(static type => !string.Equals(type.Name, "UpgradeRune", StringComparison.Ordinal))
            .Where(static type => !string.Equals(type.Name, nameof(MhtUpgradeRandom), StringComparison.Ordinal))
            .Where(static type => !typeof(IMhtStarterUpgradeRune).IsAssignableFrom(type))
            .Where(static type => type.GetCustomAttribute<MhtRuneAttribute>()?.Character != MhtCharacter.Thief)
            .Where(static type => type.FullName != "HextechRunes.BodyguardUpgradeRune") // 依赖奥斯提且硬编码亡灵契约师。
            .Where(type => !Owner.Relics.Any(relic => relic.GetType() == type))
            .Where(IsUsableCandidate)
            .Distinct()
            .OrderBy(static type => type.FullName, StringComparer.Ordinal)
            .ToList();

        if (candidates.Count == 0)
        {
            MhtLog.Warn("升级：？？: no upgrade rune candidates found.");
            return;
        }

        Flash();
        int granted = 0;
        for (int attempt = 0; granted < PickCount && candidates.Count > 0; attempt++)
        {
            int index = MhtRng.StableIndex(Owner, candidates.Count, "thief-random-upgrade", attempt.ToString());
            Type type = candidates[index];
            candidates.RemoveAt(index);
            if (Owner.Relics.Any(r => r.GetType() == type) || !IsUsableCandidate(type))
            {
                continue;
            }

            try
            {
                RelicModel relic = ModelDb.GetById<RelicModel>(ModelDb.GetId(type)).ToMutable();
                await RelicCmd.Obtain(relic, Owner);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                MhtLog.Warn($"升级：？？ failed to grant {type.Name}: {ex.GetType().Name}: {ex.Message}");
            }

            // Obtain 先把遗物放入列表，再执行 AfterObtained，后者失败时不可多发一个。
            if (Owner.Relics.Any(r => r.GetType() == type))
            {
                granted++;
                MhtLog.Info($"升级：？？ granted {type.Name}");
            }
        }

        if (granted < PickCount)
        {
            MhtLog.Warn($"升级：？？ granted {granted}/{PickCount}; no usable candidates left.");
        }
    }

    /// <summary>
    /// 这张升级符文对当前玩家有没有意义：
    ///  1. 目标牌必须是盗贼打得出来的（复用主模组 CardUsability：辉星 / 奥斯提 / 奇巧 / 不可打出 / 点名）；
    ///  2. Hextech 自己的「牌组里已有对应牌才可选」要求（出击/重击等不补牌的升级符文）。
    /// 我们自己的 MhtUpgrade* 不继承 CardUpgradeRuneBase，从选牌页脚读取对应卡牌。
    /// </summary>
    private bool IsUsableCandidate(Type runeType)
    {
        try
        {
            Type? cardType = TryGetUpgradeCardType(runeType);
            if (typeof(MhtRuneBase).IsAssignableFrom(runeType))
            {
                // 只抽取能实际发牌的升级，排除琴音等衍生牌。
                var rune = ModelDb.GetById<RelicModel>(ModelDb.GetId(runeType)) as MhtRuneBase;
                cardType = rune?.SelectionFooterCardType;
                if (cardType == null)
                {
                    return false;
                }
            }

            if (cardType == null)
            {
                // 打击和防御没有泛型目标牌，直接复用原版的基础牌判定。
                if (runeType.FullName is not ("HextechRunes.StrikeUpgradeRune" or "HextechRunes.DefendUpgradeRune"))
                {
                    return false;
                }

                var canonical = ModelDb.GetById<RelicModel>(ModelDb.GetId(runeType));
                MethodInfo? available = runeType.GetMethod("IsAvailableForPlayer", [typeof(MegaCrit.Sts2.Core.Entities.Players.Player)]);
                return available?.Invoke(canonical, [Owner]) is true;
            }

            CardModel card = ModelDb.GetById<CardModel>(ModelDb.GetId(cardType));
            if (!CardUsability.IsUsableByThief(card, Owner))
            {
                MhtLog.Info(
                    $"升级：？？ skip {runeType.Name}: card {cardType.Name} is not usable by {Owner.Character.Id.Entry}.");
                return false;
            }
        }
        catch (Exception ex)
        {
            MhtLog.Warn(
                $"升级：？？ usability check failed for {runeType.Name}: {ex.GetType().Name}: {ex.Message}");
            return false;
        }

        try
        {
            MethodInfo? requirement = runeType.GetMethod(
                "MeetsCardAvailabilityRequirement",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (requirement != null)
            {
                RelicModel canonical = ModelDb.GetById<RelicModel>(ModelDb.GetId(runeType));
                if (requirement.Invoke(canonical, [Owner.Deck.Cards]) is false)
                {
                    MhtLog.Info($"升级：？？ skip {runeType.Name}: deck requirement not met.");
                    return false;
                }
            }
        }
        catch (Exception ex)
        {
            MhtLog.Warn(
                $"升级：？？ deck requirement check failed for {runeType.Name}: {ex.GetType().Name}: {ex.Message}");
            return false;
        }

        return true;
    }

    /// <summary>HextechRunes.CardUpgradeRuneBase&lt;TCard&gt; 的泛型实参 = 升级目标牌。</summary>
    private static Type? TryGetUpgradeCardType(Type runeType)
    {
        for (Type? type = runeType.BaseType; type != null; type = type.BaseType)
        {
            if (type.IsGenericType
                && string.Equals(
                    type.GetGenericTypeDefinition().FullName,
                    "HextechRunes.CardUpgradeRuneBase`1",
                    StringComparison.Ordinal))
            {
                return type.GetGenericArguments()[0];
            }
        }

        return null;
    }
}
