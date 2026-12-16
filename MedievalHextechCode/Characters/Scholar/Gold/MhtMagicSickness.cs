using System.Reflection;
using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Cards;
using StS2Mod.ScholarCode.Keywords;
using StS2Mod.ScholarCode.Powers;

namespace MedievalHextech.Characters.Scholar.Gold;

/// <summary>
/// 魔力病（金）。
/// 你可以无视枯竭打出法术牌。当你的枯竭达到 25 层时，你会死亡。
///
/// · ScholarCard 的枯竭拦截走 <see cref="ScholarCard.IgnoresDepletion"/> 后置；
/// · 「抄录」把法术词条挂到非 ScholarCard 上的枯竭拦截走主模组
///   `SpellDepletionPatch.BlockSpellsWhenDepleted`，这里在运行时给它挂一个跳过前缀
///   （该类是 internal，只能按名反射）。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Gold, "OUTPUT", null, 21, "soulEaterRune")]
public sealed class MhtMagicSickness : MhtRuneBase
{
    private const decimal DeathThreshold = 25m;
    private static bool _dynamicPatched;

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<DepletionPower>(),
        HoverTipFactory.FromKeyword(ScholarKeywords.Spell)
    ];

    protected override async Task OnPowerAmountChanged(
        PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power is not DepletionPower
            || power.Owner != Owner.Creature
            || power.Amount < DeathThreshold
            || !Owner.Creature.IsAlive)
        {
            return;
        }

        MhtLog.Info($"魔力病: depletion reached {power.Amount}, killing owner.");
        await CreatureCmd.Kill(Owner.Creature);
    }

    /// <summary>无视枯竭（ScholarCard 路径）。</summary>
    [HarmonyPatch(typeof(ScholarCard), nameof(ScholarCard.IgnoresDepletion), MethodType.Getter)]
    internal static class IgnoresDepletionPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ScholarCard __instance, ref bool __result)
        {
            if (!__result && !__instance.IsCanonical && __instance.Owner?.GetRelic<MhtMagicSickness>() != null)
            {
                __result = true;
            }
        }
    }

    /// <summary>忽略枯竭（抄录到非 ScholarCard 上的法术路径）。</summary>
    public static void ApplyDynamicPatches()
    {
        if (_dynamicPatched)
        {
            return;
        }

        _dynamicPatched = true;
        try
        {
            Type? patchType = typeof(HiddenWisdomPower).Assembly.GetType(
                "StS2Mod.ScholarCode.Patches.SpellDepletionPatch", throwOnError: false);
            MethodInfo? target = patchType?.GetMethod(
                "BlockSpellsWhenDepleted", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo? prefix = typeof(MhtMagicSickness).GetMethod(
                nameof(SkipDepletionBlockPrefix), BindingFlags.Static | BindingFlags.NonPublic);
            if (target == null || prefix == null)
            {
                MhtLog.Warn("魔力病: SpellDepletionPatch.BlockSpellsWhenDepleted not found; transcribed spells stay locked.");
                return;
            }

            var harmony = new Harmony("MedievalHextech.MagicSickness");
            harmony.Patch(target, prefix: new HarmonyMethod(prefix));
            MhtLog.Info("魔力病: spell depletion bypass applied.");
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"魔力病 dynamic patch failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>
    /// 给主模组的**静态**方法挂 prefix 时，参数必须用位置名 <c>__0</c>（= 被补丁方法的第 1 个实参）。
    /// ⚠️ 不能用 <c>__instance</c>：Harmony 的 <c>__instance</c> 是"目标方法实例"，静态方法恒为 null
    /// → 首次 CanPlay（战斗开局书签的卡面刷新）就 NRE、turn loop died、卡牌卡在左上角
    /// （2026-12-12 本地日志实锤，MedievalHextech.cs:100）。
    /// 返回 false 会跳过主模组的枯竭拦截：只有**持有魔力病**时才跳过（无符文时原样执行）。
    /// </summary>
    private static bool SkipDepletionBlockPrefix(CardModel __0) =>
        __0 == null || __0.IsCanonical || __0.Owner?.GetRelic<MhtMagicSickness>() == null;
}
