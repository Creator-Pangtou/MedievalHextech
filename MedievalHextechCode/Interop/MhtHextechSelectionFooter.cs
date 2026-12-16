using System.Reflection;
using Godot;
using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace MedievalHextech.Interop;

/// <summary>
/// Hextech 三选一界面页脚补丁。
///
/// Hextech 自己的升级符文通过 **内部** 接口 <c>IHextechSelectionFooterProvider</c>
/// 显示「获得时，将1张X加入你的牌组」小字；外部模组无法实现其内部接口，
/// 所以这里用两个窄补丁按同样格式补上：
///  · <c>HextechRuneSelectionScreen.CreateCardButton</c>：给卡面描述追加灰色小字；
///  · <c>PresenterOptionFooter</c>：手柄/呈现层读取页脚时返回同一段文字。
///
/// 哪些符文显示页脚由 <see cref="MhtRuneBase.SelectionFooterCardType"/> 决定；
/// 初始卡升级返回 null（与 Hextech 原版口径一致）。补丁只在本程序集符文上生效。
/// </summary>
internal static class MhtHextechSelectionFooter
{
    private const string HarmonyId = "MedievalHextech.HextechFooter";
    private const string FooterLocKey = "hextechUpgradeRune.selectionFooter";

    private static bool _applied;
    private static bool _warned;

    public static void TryApply()
    {
        if (_applied)
        {
            return;
        }

        Assembly? hextech = HextechReflection.HextechAssembly;
        if (hextech == null)
        {
            return;
        }

        _applied = true;
        try
        {
            Type? screen = hextech.GetType("HextechRunes.HextechRuneSelectionScreen", throwOnError: false);
            MethodInfo? createCard = screen?.GetMethod(
                "CreateCardButton",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                types: [typeof(RelicModel), typeof(int)],
                modifiers: null);
            if (screen == null || createCard == null)
            {
                MhtLog.Warn("Hextech selection footer skipped: HextechRuneSelectionScreen.CreateCardButton not found.");
                return;
            }

            var harmony = new Harmony(HarmonyId);
            MethodInfo? createCardPostfix = typeof(MhtHextechSelectionFooter).GetMethod(
                nameof(CreateCardButtonPostfix), BindingFlags.Static | BindingFlags.NonPublic);
            harmony.Patch(createCard, postfix: new HarmonyMethod(createCardPostfix));

            MethodInfo? presenterFooter = screen.GetMethod(
                "PresenterOptionFooter",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                types: [typeof(int)],
                modifiers: null);
            if (presenterFooter != null)
            {
                MethodInfo? presenterPostfix = typeof(MhtHextechSelectionFooter).GetMethod(
                    nameof(PresenterOptionFooterPostfix), BindingFlags.Static | BindingFlags.NonPublic);
                harmony.Patch(presenterFooter, postfix: new HarmonyMethod(presenterPostfix));
            }

            MhtLog.Info("Hextech selection footer compatibility applied.");
        }
        catch (Exception ex)
        {
            _applied = false;
            MhtLog.Warn($"Hextech selection footer failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static void CreateCardButtonPostfix(RelicModel relic, ref Button __result)
    {
        try
        {
            string? footer = BuildFooter(relic);
            if (footer == null)
            {
                return;
            }

            MegaRichTextLabel? label = FindDescriptionLabel(__result);
            if (label == null)
            {
                return;
            }

            label.SetTextAutoSize(
                label.Text + "\n[font_size=13][color=#d8d4c090]" + footer + "[/color][/font_size]");
        }
        catch (Exception ex)
        {
            WarnOnce("CreateCardButton", ex);
        }
    }

    private static void PresenterOptionFooterPostfix(object __instance, int slot, ref string? __result)
    {
        try
        {
            if (__result != null)
            {
                return;
            }

            FieldInfo? relicsField = __instance.GetType().GetField(
                "_relics", BindingFlags.Instance | BindingFlags.NonPublic);
            if (relicsField?.GetValue(__instance) is not List<RelicModel> relics
                || slot < 0 || slot >= relics.Count)
            {
                return;
            }

            __result = BuildFooter(relics[slot]);
        }
        catch (Exception ex)
        {
            WarnOnce("PresenterOptionFooter", ex);
        }
    }

    private static string? BuildFooter(RelicModel relic)
    {
        if (relic is not MhtRuneBase rune || rune.SelectionFooterCardType is not { } cardType)
        {
            return null;
        }

        CardModel canonical = ModelDb.GetById<CardModel>(ModelDb.GetId(cardType));
        var footer = new LocString("relics", FooterLocKey);
        footer.Add("CardName", canonical.Title);
        string text = footer.GetFormattedText();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static MegaRichTextLabel? FindDescriptionLabel(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is MegaRichTextLabel label)
            {
                return label;
            }

            if (FindDescriptionLabel(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    private static void WarnOnce(string source, Exception ex)
    {
        if (_warned)
        {
            return;
        }

        _warned = true;
        MhtLog.Warn($"Hextech selection footer {source}: {ex.GetType().Name}: {ex.Message}");
    }
}
