using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using StS2Mod.ScholarCode.Cards;
using StS2Mod.ScholarCode.Powers;

namespace MedievalHextech.Characters.Scholar.Gold;

/// <summary>
/// 升级：陨星术（金）。
/// 你的陨星术会立即结算后续回合的所有伤害。
/// 获得时：牌组里没有陨星术则补 1 张。
///
/// 陨星术的后续伤害存在 StarfallPower 里（Amount = 剩余回合数，伤害单独存在
/// DynamicVars.Damage）。OnPlay 是 async，postfix 替换返回的 Task，
/// 等卡牌结算完（power 已挂上、伤害已写入）后一次性打出 `伤害 × 回合数` 并移除。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Gold, "OUTPUT", null, 8, "fallingStarUpgradeRune")]
public sealed class MhtUpgradeStarfall : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(Starfall);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Starfall>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<Starfall>(Owner);
    }

    /// <summary>你的陨星术耗能 -2。</summary>
    protected override bool OnModifyEnergyCostInCombat(
        CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card is not Starfall || card.Owner != Owner || card.EnergyCost.CostsX)
        {
            return false;
        }

        decimal reduced = Math.Max(0m, originalCost - 2m);
        if (reduced == originalCost)
        {
            return false;
        }

        modifiedCost = reduced;
        return true;
    }

    [HarmonyPatch(typeof(Starfall), "OnPlay")]
    internal static class StarfallOnPlayPatch
    {
        [HarmonyPrefix]
        private static void Prefix(PlayerChoiceContext choiceContext, out PlayerChoiceContext __state)
            => __state = choiceContext;

        [HarmonyPostfix]
        private static void Postfix(
            Starfall __instance, PlayerChoiceContext __state, ref Task __result)
            => __result = WrapAsync(__instance, __state, __result);

        private static async Task WrapAsync(
            Starfall card, PlayerChoiceContext choiceContext, Task original)
        {
            await original;

            try
            {
                if (card.Owner?.GetRelic<MhtUpgradeStarfall>() is not { } rune)
                {
                    return;
                }

                if (rune.Owner.Creature.CombatState is not { } combat)
                {
                    return;
                }

                List<StarfallPower> powers = rune.Owner.Creature
                    .GetPowerInstances<StarfallPower>()
                    .ToList();
                foreach (StarfallPower power in powers)
                {
                    if (power.Amount <= 0m)
                    {
                        continue;
                    }

                    decimal damage = power.DynamicVars.Damage.BaseValue * power.Amount;
                    rune.Flash();
                    await MhtDamage.DamageAsync(
                        choiceContext, combat.HittableEnemies, damage,
                        MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered, rune.Owner.Creature);
                    await PowerCmd.Remove(power);
                }
            }
            catch (Exception ex)
            {
                MhtLog.Error($"{nameof(MhtUpgradeStarfall)}: {ex}");
            }
        }
    }
}
