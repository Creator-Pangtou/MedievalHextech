using MegaCrit.Sts2.Core.Entities.Players;

namespace MedievalHextech.Runes;

/// <summary>中古尖塔的五个角色。</summary>
public enum MhtCharacter
{
    PlagueDoctor,
    Bard,
    Thief,
    Paladin,
    Scholar
}

/// <summary>
/// 角色 → 主模组 CharacterModel 类型 / ModelId entry / 来源标签。
/// 只做字符串与反射查找，避免初始化阶段提前触发 StS2Mod 程序集解析。
/// </summary>
public static class MhtCharacters
{
    private const string Sts2ModAssemblyName = "StS2Mod";

    private static readonly Dictionary<MhtCharacter, Type?> TypeCache = new();

    public static string Entry(this MhtCharacter character) => character switch
    {
        MhtCharacter.PlagueDoctor => "STS2MOD-PLAGUE_DOCTOR",
        MhtCharacter.Bard => "STS2MOD-BARD",
        MhtCharacter.Thief => "STS2MOD-THIEF",
        MhtCharacter.Paladin => "STS2MOD-PALADIN",
        MhtCharacter.Scholar => "STS2MOD-SCHOLAR",
        _ => throw new ArgumentOutOfRangeException(nameof(character), character, null)
    };

    public static string TypeFullName(this MhtCharacter character) => character switch
    {
        MhtCharacter.PlagueDoctor => "StS2Mod.StS2ModCode.Character.PlagueDoctor",
        MhtCharacter.Bard => "StS2Mod.BardCode.Character.Bard",
        MhtCharacter.Thief => "StS2Mod.ThiefCode.Character.Thief",
        MhtCharacter.Paladin => "StS2Mod.PaladinCode.Character.Paladin",
        MhtCharacter.Scholar => "StS2Mod.ScholarCode.Character.Scholar",
        _ => throw new ArgumentOutOfRangeException(nameof(character), character, null)
    };

    /// <summary>图鉴/Loadout 分组用的角色键（MHT_CHARACTER.&lt;key&gt;）。</summary>
    public static string CollectionKey(this MhtCharacter character) => character switch
    {
        MhtCharacter.PlagueDoctor => "PLAGUE_DOCTOR",
        MhtCharacter.Bard => "BARD",
        MhtCharacter.Thief => "THIEF",
        MhtCharacter.Paladin => "PALADIN",
        MhtCharacter.Scholar => "SCHOLAR",
        _ => character.ToString().ToUpperInvariant()
    };

    /// <summary>三选一界面/配置菜单里的来源标签键（relic_collection: HEXTECH_POOL.&lt;key&gt;）。</summary>
    public static string PoolKey(this MhtCharacter character) => character switch
    {
        MhtCharacter.PlagueDoctor => "MEDIEVAL_PLAGUE_DOCTOR",
        MhtCharacter.Bard => "MEDIEVAL_BARD",
        MhtCharacter.Thief => "MEDIEVAL_THIEF",
        MhtCharacter.Paladin => "MEDIEVAL_PALADIN",
        MhtCharacter.Scholar => "MEDIEVAL_SCHOLAR",
        _ => throw new ArgumentOutOfRangeException(nameof(character), character, null)
    };

    /// <summary>玩家角色是否匹配。只读同步状态；异常时按不匹配处理。</summary>
    public static bool Matches(Player? player, MhtCharacter character)
    {
        try
        {
            return player?.Character?.Id.Entry == character.Entry();
        }
        catch
        {
            return false;
        }
    }

    /// <summary>在已加载的 StS2Mod 程序集里按完整名找任意类型。</summary>
    public static Type? TryGetSts2ModType(string fullName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!string.Equals(assembly.GetName().Name, Sts2ModAssemblyName, StringComparison.Ordinal))
            {
                continue;
            }

            return assembly.GetType(fullName, throwOnError: false);
        }

        return null;
    }

    /// <summary>
    /// 在已加载的 StS2Mod 程序集里找角色类型。找不到返回 null（不缓存空结果，等 AssemblyLoad 后再试）。
    /// </summary>
    public static Type? TryGetCharacterType(MhtCharacter character)
    {
        if (TypeCache.TryGetValue(character, out Type? cached) && cached != null)
        {
            return cached;
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!string.Equals(assembly.GetName().Name, Sts2ModAssemblyName, StringComparison.Ordinal))
            {
                continue;
            }

            Type? found = assembly.GetType(character.TypeFullName(), throwOnError: false);
            if (found != null)
            {
                TypeCache[character] = found;
                return found;
            }
        }

        return null;
    }
}
