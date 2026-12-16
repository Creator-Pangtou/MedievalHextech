using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Godot;
using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.RelicCollection;
using MegaCrit.Sts2.Core.Unlocks;

namespace MedievalHextech;

/// <summary>
/// 遗物图鉴：在「初始 / Starter」分类下补五栏「XX 海克斯」，每栏只放该角色的符文。
/// 复用 Hextech 同款 NRelicCollectionCategory 私有成员反射（0.111/0.114）。
/// </summary>
[HarmonyPatch(typeof(NRelicCollectionCategory), nameof(NRelicCollectionCategory.LoadRelics))]
internal static class MhtCollectionHooks
{
    private const string LocTable = "relic_collection";

    /// <summary>
    /// 每个 Starter 分类实例 → 我们创建的子分类。用列表而不是“加过就跳过”：
    /// 图鉴退出再进入时原版会清空/重建子分类，必须检查我们那几栏还在不在，不在就重加。
    /// </summary>
    private static readonly ConditionalWeakTable<NRelicCollectionCategory, List<NRelicCollectionCategory>> Created = new();

    private static readonly FieldInfo? HeaderLabelField = TryGetField("_headerLabel");
    private static readonly FieldInfo? SubCategoriesField = TryGetField("_subCategories");
    private static readonly FieldInfo? CollectionRelicsField =
        typeof(NRelicCollection).GetField("_relics", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly MethodInfo? CreateForSubcategoryMethod = TryGetMethod(
        "CreateForSubcategory", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly MethodInfo? LoadSubcategoryMethod = TryGetMethod(
        "LoadSubcategory",
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
        typeof(NRelicCollection),
        typeof(LocString),
        typeof(IEnumerable<RelicModel>),
        typeof(HashSet<RelicModel>),
        typeof(HashSet<RelicModel>));

    /// <summary>
    /// Starter 大栏的标题模板（`[gold][font_size=28][b]初始：[/b]...`）。
    /// Hextech 本体也用同一段模板把自己的分类标题排成同样大小；这里照抄。
    /// </summary>
    private static string? _starterHeaderTemplate;

    private static readonly Regex StarterHeaderPattern = new(
        "^(?<open>.*?\\[b\\])(?<title>.*?)(?<close>\\[/b\\].*?\\[/gold\\])(?<gap>\\s*)(?<body>.*)$",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex OwnHeaderPattern = new(
        "^\\s*\\[gold\\](?<title>.*?)\\[/gold\\]\\s*(?<body>.*)$",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    [HarmonyPostfix]
    private static void Postfix(
        NRelicCollectionCategory __instance,
        RelicRarity relicRarity,
        NRelicCollection collection,
        LocString header,
        HashSet<RelicModel> seenRelics,
        UnlockState unlockState,
        HashSet<RelicModel> allUnlockedRelics)
    {
        if (relicRarity != RelicRarity.Starter)
        {
            return;
        }

        // 图鉴标题模板：分类标题沿用 Starter 大栏的字号/颜色/加粗。
        _starterHeaderTemplate ??= header.GetRawText();

        if (HeaderLabelField == null || SubCategoriesField == null
            || CreateForSubcategoryMethod == null || LoadSubcategoryMethod == null)
        {
            return;
        }

        if (SubCategoriesField.GetValue(__instance) is not List<NRelicCollectionCategory> subCategories)
        {
            return;
        }

        if (!Created.TryGetValue(__instance, out List<NRelicCollectionCategory>? created))
        {
            created = [];
            Created.Add(__instance, created);
        }

        // 图鉴退出再进入时原版会清空子分类/遗物格；每次 LoadRelics 都把我们的五栏
        // 先摘掉重建，避免“栏还在但里面空了”或“整栏消失”。
        foreach (NRelicCollectionCategory category in created)
        {
            if (!GodotObject.IsInstanceValid(category))
            {
                continue;
            }

            subCategories.Remove(category);
            category.GetParent()?.RemoveChild(category);
            category.QueueFree();
        }

        created.Clear();

        try
        {
            List<RelicModel> ordered =
                AddCharacterCategories(__instance, collection, seenRelics, allUnlockedRelics, created);
            ReorderCollectionRelics(collection, ordered);
        }
        catch (Exception ex)
        {
            MhtLog.Error($"relic collection categories failed: {ex}");
        }
    }

    /// <summary>
    /// 原版会把所有 Starter 遗物先按标题排序塞进 collection._relics（我们的符文也在里面），
    /// 子分类 LoadSubcategory 又会再加一遍。把我们的符文全部抽掉，再按“角色→品级→Order”
    /// 连续追加，左右箭头浏览时才会按栏内顺序走（魔法匕首 → 大法师，而不是插进海克斯本体）。
    /// </summary>
    private static void ReorderCollectionRelics(
        NRelicCollection collection, IReadOnlyList<RelicModel> ordered)
    {
        if (ordered.Count == 0
            || CollectionRelicsField?.GetValue(collection) is not List<RelicModel> list)
        {
            return;
        }

        HashSet<ModelId> ids = ordered.Select(static relic => relic.Id).ToHashSet();
        list.RemoveAll(relic => ids.Contains(relic.Id));
        list.AddRange(ordered);
    }

    private static List<RelicModel> AddCharacterCategories(
        NRelicCollectionCategory starter,
        NRelicCollection collection,
        HashSet<RelicModel> seenRelics,
        HashSet<RelicModel> allUnlockedRelics,
        List<NRelicCollectionCategory> created)
    {
        var ordered = new List<RelicModel>();
        var byCharacter = new Dictionary<MhtCharacter, List<RelicModel>>();
        foreach (MhtRuneInfo info in MhtRuneRegistry.All)
        {
            try
            {
                RelicModel relic = ModelDb.GetById<RelicModel>(ModelDb.GetId(info.RuneType));
                if (!byCharacter.TryGetValue(info.Character, out List<RelicModel>? list))
                {
                    list = [];
                    byCharacter[info.Character] = list;
                }

                list.Add(relic);
            }
            catch (Exception ex)
            {
                MhtLog.Warn($"collection: could not resolve {info.RuneType.Name}: {ex.Message}");
            }
        }

        if (byCharacter.Count == 0)
        {
            return ordered;
        }

        HashSet<RelicModel> visible = byCharacter.Values
            .SelectMany(static list => list)
            .ToHashSet();
        HashSet<RelicModel> seenWith = seenRelics.Concat(visible).ToHashSet();
        HashSet<RelicModel> unlockedWith = allUnlockedRelics.Concat(visible).ToHashSet();

        // 直接把五个角色栏挂在 Starter 大栏下；不再建「中古尖塔海克斯」父栏。
        foreach (MhtCharacter character in Enum.GetValues<MhtCharacter>())
        {
            IReadOnlyList<RelicModel> relics = byCharacter.TryGetValue(character, out List<RelicModel>? list)
                ? list
                : Array.Empty<RelicModel>();
            try
            {
                NRelicCollectionCategory? category =
                    CreateCharacterCategory(starter, collection, character, relics, seenWith, unlockedWith);
                if (category != null)
                {
                    created.Add(category);
                    ordered.AddRange(relics);
                }
            }
            catch (Exception ex)
            {
                MhtLog.Warn($"collection category failed for {character}: {ex.Message}");
            }
        }

        return ordered;
    }

    private static NRelicCollectionCategory? CreateCharacterCategory(
        NRelicCollectionCategory parent,
        NRelicCollection collection,
        MhtCharacter character,
        IReadOnlyList<RelicModel> relics,
        HashSet<RelicModel> seenRelics,
        HashSet<RelicModel> allUnlockedRelics)
    {
        NRelicCollectionCategory? category = CreateSubcategory(
            parent, collection, "MHT_CHARACTER." + character.CollectionKey(),
            relics, seenRelics, allUnlockedRelics);
        if (category != null)
        {
            ApplyStarterHeaderStyle(category);
        }

        return category;
    }

    /// <summary>
    /// 把角色栏标题排成 Starter 大栏同款（金色、加粗、大字号），
    /// 与 Hextech 本体的分类标题一致。
    /// </summary>
    private static void ApplyStarterHeaderStyle(NRelicCollectionCategory category)
    {
        if (string.IsNullOrWhiteSpace(_starterHeaderTemplate)
            || HeaderLabelField?.GetValue(category) is not MegaRichTextLabel label)
        {
            return;
        }

        try
        {
            Match starter = StarterHeaderPattern.Match(_starterHeaderTemplate);
            Match own = OwnHeaderPattern.Match(label.Text);
            if (!starter.Success || !own.Success)
            {
                return;
            }

            label.SetTextAutoSize(
                starter.Groups["open"].Value
                + own.Groups["title"].Value
                + starter.Groups["close"].Value
                + starter.Groups["gap"].Value
                + own.Groups["body"].Value);
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"collection header style failed: {ex.Message}");
        }
    }

    private static NRelicCollectionCategory? CreateSubcategory(
        NRelicCollectionCategory parent,
        NRelicCollection collection,
        string localizationKey,
        IReadOnlyList<RelicModel> relics,
        HashSet<RelicModel> seenRelics,
        HashSet<RelicModel> allUnlockedRelics)
    {
        if (SubCategoriesField!.GetValue(parent) is not List<NRelicCollectionCategory> subCategories)
        {
            return null;
        }

        if (CreateForSubcategoryMethod!.Invoke(parent, null) is not NRelicCollectionCategory category)
        {
            return null;
        }

        subCategories.Add(category);
        parent.AddChild(category);

        LoadSubcategoryMethod!.Invoke(category,
        [
            collection,
            new LocString(LocTable, localizationKey),
            relics,
            seenRelics,
            allUnlockedRelics
        ]);

        return category;
    }

    private static string CharacterKey(MhtCharacter character) => character.CollectionKey();

    private static FieldInfo? TryGetField(string name) =>
        typeof(NRelicCollectionCategory).GetField(
            name, BindingFlags.Instance | BindingFlags.NonPublic);

    private static MethodInfo? TryGetMethod(string name, BindingFlags flags, params Type[] parameters) =>
        typeof(NRelicCollectionCategory).GetMethod(name, flags, binder: null, types: parameters, modifiers: null);
}
