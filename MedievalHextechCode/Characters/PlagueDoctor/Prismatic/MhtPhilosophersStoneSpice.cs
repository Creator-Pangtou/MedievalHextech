using System.Reflection;
using BaseLib.Utils.Attributes;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.StS2ModCode.Spices;

namespace MedievalHextech.Characters.PlagueDoctor.Prismatic;

/// <summary>
/// 「贤者之石」在图鉴里的展示模型（不是掉落药材，不进装备/掉落表）。
///
/// 实际效果由 <see cref="MhtPhilosophersStone"/> 通过 SpiceInterop 贡献；
/// 这个 SpiceModel 只让主模组的药材图鉴自动多出一行，并用自定义图标/来源标注。
/// </summary>
[CustomID("philosophers_stone")]
public sealed class MhtPhilosophersStoneSpice : SpiceModel
{
    private const string EntryId = "philosophers_stone";
    private const string IconPath = "res://MedievalHextech/images/spices/philosophers_stone.png";

    public override string TitleLocKey => EntryId + ".title";

    public override bool AppliesToGrade(SachetGrade grade) => true;

    public override string GetEffectText(SachetGrade grade) =>
        RenderEffectText(EntryId + ".effect", 0m);

    public override Task ApplyCombatStart(Player player, SachetGrade grade) =>
        Task.CompletedTask;

    /// <summary>主模组 SpiceModel.TryLoadIcon 只查 res://StS2Mod/images/spices；外部药材改用自己的 pck 图标。</summary>
    [HarmonyPatch(typeof(SpiceModel), nameof(SpiceModel.TryLoadIcon))]
    internal static class IconPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ModelId id, ref Texture2D? __result)
        {
            if (__result != null || id.Entry != EntryId)
            {
                return;
            }

            try
            {
                if (ResourceLoader.Exists(IconPath))
                {
                    __result = ResourceLoader.Load<Texture2D>(IconPath);
                }
            }
            catch (Exception ex)
            {
                MhtLog.Warn($"PhilosophersStone icon: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    /// <summary>图鉴详情左侧的掉落来源区：给贤者之石加一行「来自海克斯符文」。</summary>
    [HarmonyPatch(typeof(HerbCodexScreen), "Select")]
    internal static class CodexSourcePatch
    {
        private static readonly FieldInfo? EntriesField =
            typeof(HerbCodexScreen).GetField(
                "_entries", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo? StageField =
            typeof(HerbCodexScreen).GetField(
                "_monsterStage", BindingFlags.Instance | BindingFlags.NonPublic);

        [HarmonyPostfix]
        private static void Postfix(HerbCodexScreen __instance, int index)
        {
            try
            {
                if (EntriesField?.GetValue(__instance) is not System.Collections.IList entries
                    || index < 0 || index >= entries.Count
                    || StageField?.GetValue(__instance) is not Control stage)
                {
                    return;
                }

                object? entry = entries[index];
                if (entry?.GetType().GetProperty("Id")?.GetValue(entry) is not ModelId id
                    || id.Entry != EntryId)
                {
                    return;
                }

                var text = new LocString("spices", EntryId + ".source");
                if (!text.Exists())
                {
                    return;
                }

                var label = new Label
                {
                    Text = text.GetFormattedText(),
                    Position = new Vector2(0f, stage.Size.Y - 46f),
                    Size = new Vector2(stage.Size.X, 30f),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Modulate = new Color(0.95f, 0.82f, 0.4f),
                };
                label.AddThemeFontSizeOverride("font_size", 17);
                stage.AddChild(label);
            }
            catch (Exception ex)
            {
                MhtLog.Warn($"PhilosophersStone codex source: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}
