using System.Collections.Concurrent;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;

namespace MedievalHextech.Runes;

/// <summary>
/// 图标解析：优先直连 Hextech pck 里的遗物图；若某个 UI 面不吃 PackedIconPath，
/// 再退回本包 pck 里按 ToImageFileStem(entry) 命名的副本。
/// </summary>
public static class MhtIcons
{
    private const string HextechRelicRoot = "res://HextechRunes/images/relics/";
    private const string HextechOutline = "res://HextechRunes/images/ui/relicOutlineEmpty.png";
    private const string LocalRelicRoot = MainFile.ResPath + "/images/relics/";
    private const string LocalOutline = MainFile.ResPath + "/images/ui/relicOutlineEmpty.png";

    private static readonly ConcurrentDictionary<Type, bool> Warned = new();

    public static string Resolve(Type runeType)
    {
        MhtRuneInfo info = MhtRuneRegistry.MetaFor(runeType);

        string primary = HextechRelicRoot + info.IconFile + ".png";
        if (ResourceLoader.Exists(primary, ""))
        {
            return primary;
        }

        string local = LocalRelicRoot + ToImageFileStem(info.Entry) + ".png";
        if (ResourceLoader.Exists(local, ""))
        {
            return local;
        }

        if (Warned.TryAdd(runeType, true))
        {
            MhtLog.Warn($"icon missing for {runeType.Name}: {primary} / {local}; using placeholder");
        }

        return ImageHelper.GetImagePath("powers/missing_power.png");
    }

    public static string Outline
    {
        get
        {
            if (ResourceLoader.Exists(HextechOutline, ""))
            {
                return HextechOutline;
            }

            if (ResourceLoader.Exists(LocalOutline, ""))
            {
                return LocalOutline;
            }

            return ImageHelper.GetImagePath("powers/missing_power.png");
        }
    }

    public static string EntryFor(Type runeType)
    {
        try
        {
            return ModelDb.GetId(runeType).Entry;
        }
        catch
        {
            return runeType.Name.ToUpperInvariant();
        }
    }

    /// <summary>
    /// 与 HextechAssets.ToImageFileStem 完全一致：entry 全小写、按 '_' 分段、
    /// 第一段原样、后续段首字母大写。例：
    /// MEDIEVALHEXTECH-MHT_PALADIN_HOLY_BACKFLOW
    /// → medievalhextech-mhtPaladinHolyBackflow
    /// </summary>
    public static string ToImageFileStem(string entry)
    {
        string[] parts = entry.ToLowerInvariant().Split('_', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return entry;
        }

        return string.Concat(parts[0], string.Concat(parts.Skip(1)
            .Select(static part => char.ToUpperInvariant(part[0]) + part[1..])));
    }
}
