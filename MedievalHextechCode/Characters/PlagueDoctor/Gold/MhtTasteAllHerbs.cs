using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using StS2Mod.StS2ModCode.Powers;

namespace MedievalHextech.Characters.PlagueDoctor.Gold;

/// <summary>
/// 尝百草（金）。
/// **自身的**疫病和中毒不再对自己造成伤害，而是为自己回复生命值。失去 10 点最大生命值。
///
/// 没有公开的“伤害转治疗”钩子，只能窄补丁两个自我伤害入口：
///  · PoisonPower.Trigger：中毒在拥有者身上结算时，改为治疗拥有者，照原节奏减层；
///  · PlaguePower.DealDamage：目标带符文的玩家时，改为治疗目标。
/// 只处理“自己身上的”疫病/中毒；敌人身上的疫病/中毒照常造成伤害。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Gold, "SURVIVAL", null, 13, "lifeFlowRune")]
public sealed class MhtTasteAllHerbs : MhtRuneBase
{
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<PoisonPower>(),
        HoverTipFactory.FromPower<PlaguePower>()
    ];

    protected override async Task OnObtained()
    {
        await MhtCompat.LoseMaxHpAsync(
            new ThrowingPlayerChoiceContext(), Owner.Creature, 10m);
    }

    [HarmonyPatch(typeof(PoisonPower), nameof(PoisonPower.Trigger))]
    internal static class PoisonSelfToHealPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(PoisonPower __instance, ref Task __result)
        {
            Player? owner = __instance.Owner.Player;
            if (owner?.GetRelic<MhtTasteAllHerbs>() == null)
            {
                return true;
            }

            __result = HealAsync(__instance, owner);
            return false;
        }

        private static async Task HealAsync(PoisonPower poison, Player owner)
        {
            try
            {
                if (poison.Owner.CombatState is not { } combat)
                {
                    return;
                }

                int accelerant = combat.GetOpponentsOf(poison.Owner)
                    .Where(static creature => creature.IsAlive)
                    .Sum(static creature => creature.GetPowerAmount<AccelerantPower>());
                int iterations = Math.Min((int)poison.Amount, 1 + accelerant);

                for (int i = 0; i < iterations && poison.Owner.IsAlive; i++)
                {
                    decimal heal = poison.Amount;
                    await CreatureCmd.Heal(owner.Creature, heal);
                    await PowerCmd.Decrement(poison);
                }
            }
            catch (Exception ex)
            {
                MhtLog.Error($"TasteAllHerbs poison: {ex}");
            }
        }
    }

    [HarmonyPatch(typeof(PlaguePower), nameof(PlaguePower.DealDamage))]
    internal static class PlagueSelfToHealPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Creature target, decimal amount, ref Task __result)
        {
            Player? owner = target.Player;
            if (owner?.GetRelic<MhtTasteAllHerbs>() == null)
            {
                return true;
            }

            __result = HealAsync(target, amount);
            return false;
        }

        private static async Task HealAsync(Creature target, decimal amount)
        {
            try
            {
                await CreatureCmd.Heal(target, amount);
            }
            catch (Exception ex)
            {
                MhtLog.Error($"TasteAllHerbs plague: {ex}");
            }
        }
    }
}
