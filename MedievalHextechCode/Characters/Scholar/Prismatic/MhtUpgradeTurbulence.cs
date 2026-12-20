using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Scholar.Prismatic;

/// <summary>
/// 升级：乱流（棱彩）。
/// 乱流对所有敌人造成伤害，并同时触发两种守藏效果。
/// 获得时：向牌组加入 1 张对应牌。
///
/// 参考 Hextech「升级：契约终结」：卡牌自身行为用窄 Harmony 补丁，且只在持有本符文时生效。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Prismatic, "OUTPUT", null, 11, "corrosiveWaveUpgradeRune")]
public sealed class MhtUpgradeTurbulence : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(Turbulence);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Turbulence>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.AddCardToDeck<Turbulence>(Owner);
    }

    /// <summary>
    /// 把 Turbo 的 `.TargetingRandomOpponents(combatState)` 换成“全体敌人”。
    /// Turbulence.OnPlay 是 async 方法，直接 transpile 打不到状态机；改在 AttackCommand
    /// 的 TargetingRandomOpponents 上做前缀，并用 ModelSource is Turbulence + 持有符文双重守卫。
    /// </summary>
    [HarmonyPatch(typeof(AttackCommand), nameof(AttackCommand.TargetingRandomOpponents))]
    internal static class TurbulenceTargetPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            AttackCommand __instance, ICombatState combatState, ref AttackCommand __result)
        {
            if (__instance.ModelSource is Turbulence { Owner: { } owner }
                && owner.GetRelic<MhtUpgradeTurbulence>() != null)
            {
                __result = __instance.TargetingAllOpponents(combatState);
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// 守藏：原版 50/50 在“增加伤害”和“次数 +1”里选一个；持有本符文时把另一个也补上。
    /// 用 prefix 记住旧值、postfix 比较哪一项没变，避免猜原版这次选了哪个。
    /// </summary>
    [HarmonyPatch(typeof(Turbulence), "OnHoardRetainedAsync")]
    internal static class TurbulenceHoardPatch
    {
        private static readonly AccessTools.FieldRef<Turbulence, int> DamageBonus =
            AccessTools.FieldRefAccess<Turbulence, int>("_damageBonus");

        private static readonly AccessTools.FieldRef<Turbulence, int> HitBonus =
            AccessTools.FieldRefAccess<Turbulence, int>("_hitBonus");

        [HarmonyPrefix]
        private static void Prefix(Turbulence __instance, out (int Damage, int Hit) __state)
            => __state = (DamageBonus(__instance), HitBonus(__instance));

        [HarmonyPostfix]
        private static void Postfix(Turbulence __instance, (int Damage, int Hit) __state)
        {
            if (__instance.Owner?.GetRelic<MhtUpgradeTurbulence>() == null)
            {
                return;
            }

            if (DamageBonus(__instance) == __state.Damage)
            {
                // 旧版主模组没有成长变量，沿用其原始数值。
                int growth = __instance.DynamicVars.ContainsKey("HoardGrowth")
                    ? (int)__instance.DynamicVars["HoardGrowth"].BaseValue
                    : 4;
                DamageBonus(__instance) += growth;
                __instance.DynamicVars.Damage.BaseValue += growth;
            }

            if (HitBonus(__instance) == __state.Hit)
            {
                HitBonus(__instance) += 1;
            }
        }
    }
}
