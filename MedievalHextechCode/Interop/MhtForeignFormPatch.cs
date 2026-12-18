using System.Reflection;
using HarmonyLib;
using MedievalHextech.Characters.Thief.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace MedievalHextech.Interop;

/// <summary>原版形态符文在首回合会再次检查职业。只放行已持有的实例，保留原版批量出牌逻辑。</summary>
internal static class MhtForeignFormPatch
{
    private static readonly HashSet<MethodInfo> Patched = new();

    // 两个入口均由 HextechBridge 的注册锁保护。
    internal static void TryApply(Assembly assembly)
    {
        try
        {
            Type? formBase = assembly.GetType("HextechRunes.AutoPlayFormsAtCombatStartRuneBase`1");
            if (formBase == null)
            {
                MhtLog.Warn("Hextech form base unavailable; foreign form compatibility disabled.");
                return;
            }

            var harmony = new Harmony(MainFile.ModId);
            var postfix = new HarmonyMethod(typeof(MhtForeignFormPatch), nameof(AllowOwnedForm));
            foreach (Type type in assembly.GetExportedTypes())
            {
                if (type.BaseType is not { IsGenericType: true } parent ||
                    parent.GetGenericTypeDefinition() != formBase)
                {
                    continue;
                }

                MethodInfo? method = AccessTools.DeclaredMethod(type, "IsAvailableForCharacter", [typeof(Player)]);
                if (method == null || method.ReturnType != typeof(bool) || Patched.Contains(method))
                {
                    continue;
                }

                try
                {
                    harmony.Patch(method, postfix: postfix);
                    Patched.Add(method);
                }
                catch (Exception ex)
                {
                    MhtLog.Warn($"Foreign form patch failed for {type.Name}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"Foreign form patch unavailable: {ex.Message}");
        }
    }

    private static void AllowOwnedForm(RelicModel __instance, Player __0, ref bool __result)
    {
        if (!__result && !__instance.IsCanonical && __0 != null && __instance.Owner == __0
            && __0.Relics.Any(r => ReferenceEquals(r, __instance))
            && __0.Relics.Any(r => r is MhtUpgradeRandom))
        {
            __result = true;
        }
    }
}
