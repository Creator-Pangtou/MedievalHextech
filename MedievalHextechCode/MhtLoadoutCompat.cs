using System.Collections;
using System.Reflection;
using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace MedievalHextech;

/// <summary>
/// Loadout 的遗物箱（Loadout Bag）软兼容：
/// Loadout 只认原版五个角色池键（IRONCLAD/SILENT/...），外部符文的 pool label 会被归到
/// 泛用「海克斯」组。这里用窄补丁把我们的符文映射成五个新分组，并给它们自定义标题；
/// 不引用 Loadout.dll，没装 Loadout 时整段跳过。
/// </summary>
public static class MhtLoadoutCompat
{
    private const string LoadoutAssemblyName = "Loadout";
    private const string GroupPrefix = "relic:hextech:character:MHT_";

    private static readonly object Gate = new();
    private static bool _initialized;
    private static bool _patched;
    private static bool _warned;

    private static Type? _headerType;
    private static MethodInfo? _headerCategoryMethod;
    private static Dictionary<ModelId, string>? _groupKeys;

    public static void Initialize()
    {
        lock (Gate)
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            Assembly? loadout = FindLoadoutAssembly();
            if (loadout != null)
            {
                TryPatch(loadout);
            }
            else
            {
                AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            }
        }
    }

    private static void OnAssemblyLoad(object? sender, AssemblyLoadEventArgs args)
    {
        if (!string.Equals(args.LoadedAssembly.GetName().Name, LoadoutAssemblyName, StringComparison.Ordinal))
        {
            return;
        }

        lock (Gate)
        {
            AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            TryPatch(args.LoadedAssembly);
        }
    }

    private static Assembly? FindLoadoutAssembly()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (string.Equals(assembly.GetName().Name, LoadoutAssemblyName, StringComparison.Ordinal))
            {
                return assembly;
            }
        }

        return null;
    }

    private static void TryPatch(Assembly loadout)
    {
        if (_patched)
        {
            return;
        }

        try
        {
            Type? bagType = loadout.GetType("Loadout.PanelItems.LoadoutBag", throwOnError: false);
            _headerType = loadout.GetType("Loadout.UI.Screens.SelectGroupHeader", throwOnError: false);
            MethodInfo? keyMethod = bagType?.GetMethod(
                "GetRelicGroupKey", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            _headerCategoryMethod = _headerType?.GetMethod(
                "Category", BindingFlags.Static | BindingFlags.Public);

            if (bagType == null || _headerType == null || keyMethod == null
                || _headerCategoryMethod == null)
            {
                WarnOnce("Loadout compatibility skipped: expected types/methods were not found.");
                return;
            }

            var harmony = new Harmony("MedievalHextech.LoadoutCompat");
            harmony.Patch(keyMethod, postfix: new HarmonyMethod(
                typeof(MhtLoadoutCompat).GetMethod(
                    nameof(KeyPostfix), BindingFlags.Static | BindingFlags.NonPublic)));

            _patched = true;
            MhtLog.Info("Loadout compatibility applied (five character groups).");
        }
        catch (Exception ex)
        {
            MhtLog.Error($"Loadout compatibility failed: {ex}");
        }
    }

    private static void KeyPostfix(RelicModel relic, object[] __args, ref string __result)
    {
        if (relic == null)
        {
            return;
        }

        try
        {
            if (GetGroupKeys().TryGetValue(relic.Id, out string? groupKey))
            {
                __result = groupKey;
                EnsureHeader(__args.Length > 1 ? __args[1] : null, groupKey);
            }
        }
        catch
        {
            // 保持 Loadout 原分组。
        }
    }

    /// <summary>
    /// 直接把我们的表头塞进 Loadout 的 RelicGroupingData.HeadersByKey。
    /// 原版 GetRelicGroupHeader 会先查这张表，查到就用自己的 SelectGroupHeader，
    /// 查不到才落到「其他」。这样不用去补丁返回 SelectGroupHeader 的方法。
    /// </summary>
    private static void EnsureHeader(object? groupingData, string groupKey)
    {
        if (groupingData == null)
        {
            return;
        }

        try
        {
            PropertyInfo? property = groupingData.GetType().GetProperty(
                "HeadersByKey", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (property?.GetValue(groupingData) is not IDictionary headers
                || headers.Contains(groupKey))
            {
                return;
            }

            object? header = BuildHeader(groupKey, null);
            if (header != null)
            {
                headers[groupKey] = header;
            }
        }
        catch (Exception ex)
        {
            WarnOnce($"Loadout header injection failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static object? BuildHeader(string key, object? original)
    {
        if (string.IsNullOrEmpty(key) || !key.StartsWith(GroupPrefix, StringComparison.Ordinal))
        {
            return original;
        }

        try
        {
            string suffix = key[GroupPrefix.Length..];
            string raw = new LocString("relic_collection", "MHT_CHARACTER." + suffix).GetFormattedText();
            string plain = raw.Replace("[gold]", string.Empty).Replace("[/gold]", string.Empty);
            int split = plain.IndexOfAny(['：', ':']);
            string title = split >= 0 ? plain[..split] : plain;
            string description = split >= 0 ? plain[(split + 1)..].Trim() : string.Empty;

            return _headerCategoryMethod!.Invoke(null, [title, description, null, false, null]);
        }
        catch (Exception ex)
        {
            WarnOnce($"Loadout header fallback: {ex.GetType().Name}: {ex.Message}");
            return original;
        }
    }

    private static Dictionary<ModelId, string> GetGroupKeys()
    {
        if (_groupKeys != null)
        {
            return _groupKeys;
        }

        var map = new Dictionary<ModelId, string>();
        foreach (MhtRuneInfo info in MhtRuneRegistry.ScanAndValidate())
        {
            try
            {
                map[ModelDb.GetId(info.RuneType)] =
                    GroupPrefix + info.Character.CollectionKey();
            }
            catch
            {
                // 忽略未注册的类型。
            }
        }

        _groupKeys = map;
        return map;
    }

    private static void WarnOnce(string message)
    {
        if (_warned)
        {
            return;
        }

        _warned = true;
        MhtLog.Warn(message);
    }
}
