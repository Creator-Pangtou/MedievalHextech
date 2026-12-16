using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using StS2Mod.StS2ModCode.Powers;

namespace MedievalHextech.Characters.PlagueDoctor.Gold;

/// <summary>
/// 傀儡（金）。
/// 每场战斗开始时，召唤一个 999 生命值的巫毒傀儡（复用巫毒傀儡卡的召唤流程）。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Gold, "SUMMON", null, 10, "summonForthRune")]
public sealed class MhtVoodooPuppet : MhtRuneBase
{
    protected override IEnumerable<DynamicVar> BuildVars() =>
    [
        new DynamicVar("Hp", 999m)
    ];

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<VoodooDollPower>()
    ];

    protected override async Task OnCombatStart()
    {
        if (Owner.Creature.CombatState is not { } combatState)
        {
            return;
        }

        // 场上已有巫毒傀儡时不重复召唤（与巫毒傀儡卡同口径，防两个假人互相反射）。
        Creature? existing = combatState.Creatures.FirstOrDefault(static c =>
            c.Side == CombatSide.Enemy && c.IsAlive && c.Monster is BattleFriendV1);
        if (existing != null)
        {
            return;
        }

        Flash();
        var choiceContext = new ThrowingPlayerChoiceContext();

        Creature doll = await CreatureCmd.Add(
            ModelDb.Monster<BattleFriendV1>().ToMutable(),
            combatState,
            CombatSide.Enemy,
            null);

        // 假人模型自带的 3 回合逃跑时限对常驻傀儡不适用。
        if (doll.GetPower<BattlewornDummyTimeLimitPower>() is { } timeLimit)
        {
            await PowerCmd.Remove(timeLimit);
        }

        await CreatureCmd.SetMaxAndCurrentHp(doll, DynamicVars["Hp"].BaseValue);

        if (!doll.HasPower<MinionPower>())
        {
            await PowerCmd.Apply<MinionPower>(choiceContext, doll, 1m, null, null);
        }

        await PowerCmd.Apply<VoodooDollPower>(choiceContext, doll, 1m, Owner.Creature, null);
    }
}
