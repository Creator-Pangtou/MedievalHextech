using System.Collections.Concurrent;
using System.Reflection;

namespace MedievalHextech.Runes;

/// <summary>一条符文的注册元数据。类名/图标/品级/标签一旦发布就视为冻结。</summary>
public sealed class MhtRuneInfo
{
    public MhtRuneInfo(Type runeType, MhtRuneAttribute attribute)
    {
        RuneType = runeType;
        Character = attribute.Character;
        Rarity = attribute.Rarity;
        TagKey = attribute.TagKey;
        Flags = attribute.Flags;
        Order = attribute.Order;
        IconFile = attribute.IconFile;
    }

    public Type RuneType { get; }
    public MhtCharacter Character { get; }
    public MhtRarity Rarity { get; }
    public string TagKey { get; }
    public string? Flags { get; }
    public int Order { get; }
    public string IconFile { get; }

    public string ApiRarity => Rarity.ToApiName();
    public string PoolKey => Character.PoolKey();
    public string Entry => MhtIcons.EntryFor(RuneType);
}

/// <summary>
/// 扫描本程序集所有 [MhtRune] 类型，校验并排序。
/// 数量以用户设计稿清单为准，不在这里硬编码。
/// </summary>
public static class MhtRuneRegistry
{
    /// <summary>Hextech 0.10.4 文档列出的内置标签；新设计稿若用自定义标签，需要额外本地化。</summary>
    public static readonly IReadOnlySet<string> BuiltInTagKeys = new HashSet<string>(StringComparer.Ordinal)
    {
        "COMPREHENSIVE", "OUTPUT", "SURVIVAL", "RESOURCE", "ORB", "SUMMON", "RANDOM",
        "SWORDCRAFT", "DOOM", "POISON", "ECONOMY", "STATUS", "STARLIGHT", "STACKING",
        "MULTIPLAYER", "BLOODLETTING", "SHIV", "EXHAUST", "VOID", "TRICK", "DRAW", "COLORLESS",
        "MELODY"
    };

    private static readonly ConcurrentDictionary<Type, MhtRuneInfo> ByType = new();
    private static IReadOnlyList<MhtRuneInfo> _all = Array.Empty<MhtRuneInfo>();

    public static IReadOnlyList<MhtRuneInfo> All => _all;

    public static MhtRuneInfo MetaFor(Type type)
    {
        if (ByType.TryGetValue(type, out MhtRuneInfo? info))
        {
            return info;
        }

        // ModelDb 可能在 Initialize 之前构建；这里做一次惰性扫描兜底。
        if (_all.Count == 0)
        {
            ScanAndValidate();
            if (ByType.TryGetValue(type, out info))
            {
                return info;
            }
        }

        var attribute = type.GetCustomAttribute<MhtRuneAttribute>(inherit: false);
        if (attribute == null)
        {
            throw new InvalidOperationException(
                $"[{MainFile.ModId}] {type.FullName} derives from MhtRuneBase but has no [MhtRune] attribute.");
        }

        info = new MhtRuneInfo(type, attribute);
        ByType.TryAdd(type, info);
        return info;
    }

    public static IReadOnlyList<MhtRuneInfo> ScanAndValidate()
    {
        if (_all.Count > 0)
        {
            return _all;
        }

        var found = new List<MhtRuneInfo>();
        var errors = new List<string>();
        var seenOrders = new HashSet<(MhtCharacter, int)>();

        foreach (Type type in typeof(MhtRuneRegistry).Assembly.GetTypes())
        {
            if (type.IsAbstract || type.IsGenericTypeDefinition || !typeof(MhtRuneBase).IsAssignableFrom(type))
            {
                continue;
            }

            var attribute = type.GetCustomAttribute<MhtRuneAttribute>(inherit: false);
            if (attribute == null)
            {
                errors.Add($"{type.FullName}: missing [MhtRune]");
                continue;
            }

            if (!BuiltInTagKeys.Contains(attribute.TagKey))
            {
                errors.Add($"{type.FullName}: unknown tag key '{attribute.TagKey}'");
            }

            if (!seenOrders.Add((attribute.Character, attribute.Order)))
            {
                errors.Add($"{type.FullName}: duplicate order {attribute.Order} for {attribute.Character}");
            }

            var info = new MhtRuneInfo(type, attribute);
            ByType[type] = info;
            found.Add(info);
        }

        found.Sort(static (a, b) =>
        {
            int c = a.Character.CompareTo(b.Character);
            if (c != 0) return c;
            c = a.Rarity.CompareTo(b.Rarity);
            if (c != 0) return c;
            c = a.Order.CompareTo(b.Order);
            if (c != 0) return c;
            return string.CompareOrdinal(a.RuneType.Name, b.RuneType.Name);
        });

        _all = found;

        if (errors.Count > 0)
        {
            foreach (string error in errors)
            {
                MhtLog.Error($"rune validation: {error}");
            }
        }

        foreach (var group in found.GroupBy(static r => r.Character))
        {
            string rarities = string.Join("/", group.GroupBy(static r => r.Rarity).OrderBy(static g => g.Key)
                .Select(static g => $"{g.Key}:{g.Count()}"));
            MhtLog.Info($"registered catalog: {group.Key} {group.Count()} ({rarities})");
        }

        MhtLog.Info($"catalog total: {found.Count} rune(s), {errors.Count} validation error(s)");
        return _all;
    }
}
