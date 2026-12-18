using System.Reflection;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Modding;

namespace MedievalHextech.Interop;

/// <summary>
/// 把 MhtRuneRegistry 里的符文注册进 HextechRunes。
///
/// 触发点：
///   1. 模组初始化时 HextechRunes 已加载 → 立即注册；
///   2. 未加载 → 订阅 AssemblyLoad，等 HextechRunes 程序集出现；
///   3. StS2Mod 晚于我们加载时，补做 SetPlayerRuneCharacter（只影响权重）。
/// </summary>
public static class HextechBridge
{
    private const string ConfigSectionTitleKey = "MEDIEVALHEXTECH_SECTION";

    private static readonly object Gate = new();
    private static readonly HashSet<Type> Registered = new();
    private static readonly HashSet<Type> CharacterMapped = new();
    private static readonly HashSet<Type> PendingCharacterMapping = new();

    private static bool _initialized;
    private static bool _configTitleRegistered;
    private static bool _windowClosedLogged;
    private static bool _noHextechLogged;

    public static void Initialize()
    {
        lock (Gate)
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;

            Assembly? hextech = HextechReflection.FindLoadedAssembly();
            if (hextech != null && HextechReflection.TryBind(hextech))
            {
                TryRegisterAllLocked("startup");
                MhtForeignFormPatch.TryApply(hextech);
                MhtHextechSelectionFooter.TryApply();
            }
            else
            {
                if (!_noHextechLogged)
                {
                    _noHextechLogged = true;
                    MhtLog.Info("HextechRunes is not loaded yet; deferring rune registration until AssemblyLoad.");
                }
            }
        }
    }

    private static void OnAssemblyLoad(object? sender, AssemblyLoadEventArgs args)
    {
        string? name = args.LoadedAssembly.GetName().Name;
        if (string.Equals(name, HextechReflection.HextechAssemblyName, StringComparison.Ordinal))
        {
            lock (Gate)
            {
                if (HextechReflection.TryBind(args.LoadedAssembly))
                {
                    TryRegisterAllLocked("assembly-load");
                    MhtForeignFormPatch.TryApply(args.LoadedAssembly);
                    MhtHextechSelectionFooter.TryApply();
                }
            }

            return;
        }

        if (string.Equals(name, "StS2Mod", StringComparison.Ordinal))
        {
            lock (Gate)
            {
                TryMapPendingCharactersLocked("sts2mod-load");
            }
        }
    }

    private static void TryRegisterAllLocked(string source)
    {
        if (ModManager.State != ModManagerState.None)
        {
            if (!_windowClosedLogged)
            {
                _windowClosedLogged = true;
                MhtLog.Warn(
                    $"HextechRunes registration window is closed (ModManager.State={ModManager.State}); " +
                    "runes were not registered. Restart the game after enabling the mods.");
            }

            return;
        }

        if (!HextechReflection.IsBound)
        {
            Assembly? assembly = HextechReflection.FindLoadedAssembly();
            if (assembly == null || !HextechReflection.TryBind(assembly))
            {
                return;
            }
        }

        var catalog = MhtRuneRegistry.ScanAndValidate();
        MethodInfo register = HextechReflection.RegisterPlayerRuneMethod!;
        int failed = 0;

        foreach (MhtRuneInfo info in catalog)
        {
            if (Registered.Contains(info.RuneType))
            {
                continue;
            }

            try
            {
                string? flags = SanitizeFlags(info.Flags, HextechReflection.ApiVersion);
                Func<Player, bool> predicate = player =>
                    MhtCharacters.Matches(player, info.Character)
                    && MhtRuneAvailability.IsAvailable(player, info.RuneType);
                register.Invoke(null,
                [
                    info.RuneType,
                    info.ApiRarity,
                    flags,
                    null,
                    info.Order,
                    info.TagKey,
                    MainFile.ModId,
                    predicate
                ]);
                Registered.Add(info.RuneType);
            }
            catch (TargetInvocationException ex)
            {
                failed++;
                MhtLog.Warn($"rune registration failed: {info.RuneType.Name}: {ex.InnerException?.Message ?? ex.Message}");
            }
            catch (Exception ex)
            {
                failed++;
                MhtLog.Warn($"rune registration failed: {info.RuneType.Name}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        foreach (MhtRuneInfo info in catalog)
        {
            if (!Registered.Contains(info.RuneType))
            {
                continue;
            }

            try
            {
                HextechReflection.SetPlayerRunePoolLabelMethod?.Invoke(null, [info.RuneType, info.PoolKey]);
            }
            catch (Exception ex)
            {
                MhtLog.Warn($"pool label failed: {info.RuneType.Name}: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        if (!_configTitleRegistered)
        {
            try
            {
                HextechReflection.RegisterConfigSectionTitleMethod?.Invoke(
                    null, [MainFile.ModId, ConfigSectionTitleKey]);
                _configTitleRegistered = true;
            }
            catch (Exception ex)
            {
                MhtLog.Warn($"config section title failed: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        TryMapPendingCharactersLocked(source);

        MhtLog.Info(
            $"Hextech registration done (source={source}, api={HextechReflection.ApiVersion}, " +
            $"catalog={catalog.Count}, registered={Registered.Count}, failed={failed}).");
    }

    private static void TryMapPendingCharactersLocked(string source)
    {
        if (Registered.Count == 0)
        {
            return;
        }

        foreach (Type runeType in Registered)
        {
            if (CharacterMapped.Contains(runeType))
            {
                continue;
            }

            MhtRuneInfo info = MhtRuneRegistry.MetaFor(runeType);
            Type? characterType = MhtCharacters.TryGetCharacterType(info.Character);
            if (characterType == null)
            {
                PendingCharacterMapping.Add(runeType);
                continue;
            }

            try
            {
                HextechReflection.SetPlayerRuneCharacterMethod?.Invoke(null, [runeType, characterType]);
                CharacterMapped.Add(runeType);
                PendingCharacterMapping.Remove(runeType);
            }
            catch (Exception ex)
            {
                MhtLog.Warn(
                    $"character weighting failed: {runeType.Name} -> {characterType.Name}: " +
                    $"{ex.InnerException?.Message ?? ex.Message}");
            }
        }

        if (PendingCharacterMapping.Count > 0)
        {
            MhtLog.Info(
                $"deferred character weighting for {PendingCharacterMapping.Count} rune(s) " +
                $"(source={source}, waiting for StS2Mod assembly).");
        }
    }

    private static string? SanitizeFlags(string? flags, int apiVersion)
    {
        if (string.IsNullOrWhiteSpace(flags))
        {
            return null;
        }

        if (apiVersion >= 2)
        {
            return flags;
        }

        string[] kept = flags
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(static flag => !string.Equals(flag, "GuaranteedFirstPick", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return kept.Length == 0 ? null : string.Join(",", kept);
    }
}
