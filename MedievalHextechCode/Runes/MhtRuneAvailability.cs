using System.Collections.Concurrent;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace MedievalHextech.Runes;

/// <summary>
/// 外部符文注册 predicate 的补充判定。
///
/// Hextech 原版的初始卡升级符文在 <c>IsAvailableForPlayer</c> 里检查牌组：
/// 对应牌（或替代牌）不在牌组时不会出现在选择里。外部符文拿不到这层逻辑，
/// 所以由我们按 <see cref="IMhtStarterUpgradeRune.StarterDeckCardTypes"/> 补上。
/// </summary>
public static class MhtRuneAvailability
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<Type>> RequiredCards = new();
    private static readonly ConcurrentDictionary<Type, byte> Warned = new();

    public static bool IsAvailable(Player? player, Type runeType)
    {
        if (player == null)
        {
            return false;
        }

        IReadOnlyList<Type> required = ResolveRequired(runeType);
        if (required.Count == 0)
        {
            return true;
        }

        try
        {
            var cards = player.Deck.Cards;
            return cards.Any(card => required.Contains(card.GetType()));
        }
        catch (Exception ex)
        {
            if (Warned.TryAdd(runeType, 0))
            {
                MhtLog.Warn(
                    $"starter deck check failed for {runeType.Name}: {ex.GetType().Name}: {ex.Message}");
            }

            return false;
        }
    }

    private static IReadOnlyList<Type> ResolveRequired(Type runeType)
    {
        if (RequiredCards.TryGetValue(runeType, out IReadOnlyList<Type>? cached))
        {
            return cached;
        }

        if (!typeof(IMhtStarterUpgradeRune).IsAssignableFrom(runeType))
        {
            return Array.Empty<Type>();
        }

        try
        {
            RelicModel canonical = ModelDb.GetById<RelicModel>(ModelDb.GetId(runeType));
            IReadOnlyList<Type> required = canonical is IMhtStarterUpgradeRune starter
                ? starter.StarterDeckCardTypes
                : Array.Empty<Type>();
            RequiredCards[runeType] = required;
            return required;
        }
        catch (Exception ex)
        {
            if (Warned.TryAdd(runeType, 0))
            {
                MhtLog.Warn(
                    $"starter deck metadata failed for {runeType.Name}: {ex.GetType().Name}: {ex.Message}");
            }

            // 读不到元数据时保持旧行为（可选中），不因初始化时序问题把符文永久隐藏。
            return Array.Empty<Type>();
        }
    }
}
