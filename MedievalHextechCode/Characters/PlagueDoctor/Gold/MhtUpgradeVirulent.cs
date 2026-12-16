using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StS2Mod.StS2ModCode.Cards;
using StS2Mod.StS2ModCode.Powers;

namespace MedievalHextech.Characters.PlagueDoctor.Gold;

/// <summary>
/// 升级：猛毒（金）。
/// 打出猛毒或狂毒时，立即触发所有敌人的中毒、疫病、灾厄一次。
/// 获得时：牌组里没有猛毒则补 1 张。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Gold, "POISON", null, 9, "snakebiteUpgradeRune")]
public sealed class MhtUpgradeVirulent : MhtRuneBase, IMhtStarterUpgradeRune
{
    public IReadOnlyList<Type> StarterDeckCardTypes => [typeof(Virulent), typeof(FrenzyVenom)];
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Virulent>(),
        HoverTipFactory.FromCard<FrenzyVenom>()
    ];

    protected override async Task OnObtained()
    {
        // 猛毒/狂毒都算「对应的牌」；两种都没有才补 1 张猛毒。
        if (!MhtActions.DeckContains<Virulent>(Owner) && !MhtActions.DeckContains<FrenzyVenom>(Owner))
        {
            await MhtActions.AddCardToDeck<Virulent>(Owner);
        }
    }

    protected override async Task OnCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not (Virulent or FrenzyVenom))
        {
            return;
        }

        if (Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        Flash();

        List<Creature> enemies = combatState.Creatures
            .Where(static c => c.Side == CombatSide.Enemy && c.IsAlive)
            .ToList();

        foreach (Creature enemy in enemies)
        {
            if (enemy.IsDead)
            {
                continue;
            }

            // 中毒：立即结算一次（与本体的回合触发同口径：伤害 = 当前层数，结算后减 1 层）。
            if (enemy.GetPower<PoisonPower>() is { } poison && poison.Amount > 0m)
            {
                await MhtDamage.DamageAsync(
                    choiceContext, [enemy], poison.Amount,
                    ValueProp.Unblockable | ValueProp.Unpowered, null);
                if (enemy.IsAlive)
                {
                    await PowerCmd.Decrement(poison);
                }
            }

            if (enemy.IsDead)
            {
                continue;
            }

            // 疫病：复用模组的统一结算入口（可格挡、不衰减、广播事件）。
            if (enemy.GetPower<PlaguePower>() is { } plague && plague.Amount > 0m)
            {
                await PlaguePower.DealDamage(choiceContext, enemy, plague.Amount, null);
            }
        }

        // 灾厄：灾厄 >= 当前生命值直接处决；整批一起交给 DoomKill（与本体回合末口径一致）。
        List<Creature> alive = enemies.Where(static c => c.IsAlive).ToList();
        IReadOnlyList<Creature> doomed = DoomPower.GetDoomedCreatures(alive);
        if (doomed.Count > 0)
        {
            await DoomPower.DoomKill(doomed);
        }
    }
}
