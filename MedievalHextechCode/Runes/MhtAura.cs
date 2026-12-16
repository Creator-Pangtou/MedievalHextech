using System.Reflection;
using MegaCrit.Sts2.Core.Models;

namespace MedievalHextech.Runes;

/// <summary>
/// 复用主模组的「通用光环」状态（GenericAura 是 internal，走反射）。
/// 只给「升级：圣光护体」这类需要把普通牌变成光环的设计用。
/// </summary>
public static class MhtAura
{
    private static bool _warned;

    public static void Mark(CardModel card)
    {
        try
        {
            Type? type = MhtCharacters.TryGetSts2ModType("StS2Mod.PaladinCode.Aura.GenericAura");
            MethodInfo? mark = type?.GetMethod(
                "Mark", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (mark == null)
            {
                WarnOnce("GenericAura.Mark not found; aura rune effect is inactive.");
                return;
            }

            mark.Invoke(null, [card]);
        }
        catch (Exception ex)
        {
            WarnOnce($"GenericAura.Mark failed: {ex.InnerException?.Message ?? ex.Message}");
        }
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
