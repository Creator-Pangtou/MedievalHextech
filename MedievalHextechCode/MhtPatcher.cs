using System.Reflection;
using HarmonyLib;

namespace MedievalHextech;

/// <summary>
/// 只给「必须改卡牌自身行为」的符文用窄补丁（例如升级：博学 / 升级：乱流）。
/// 逐类 try/catch，单个补丁失败不会影响其他补丁或内容注册。
/// </summary>
public static class MhtPatcher
{
    private static bool _applied;

    public static void ApplyAll()
    {
        if (_applied)
        {
            return;
        }

        _applied = true;
        var harmony = new Harmony(MainFile.ModId);
        int applied = 0;
        int failed = 0;

        foreach (Type type in typeof(MhtPatcher).Assembly.GetTypes())
        {
            if (!type.GetCustomAttributes(typeof(HarmonyPatch), inherit: true).Any())
            {
                continue;
            }

            try
            {
                new PatchClassProcessor(harmony, type).Patch();
                applied++;
            }
            catch (Exception ex)
            {
                failed++;
                MhtLog.Error($"Harmony patch class failed: {type.FullName}: {ex}");
            }
        }

        if (failed > 0)
        {
            MhtLog.Warn($"Harmony patches: {applied} applied, {failed} failed.");
        }
        else
        {
            MhtLog.Info($"Harmony patches applied: {applied}.");
        }
    }
}
