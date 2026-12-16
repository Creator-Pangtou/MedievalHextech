using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using StS2Mod.StS2ModCode.Spices;

namespace MedievalHextech.Characters.PlagueDoctor.Silver;

/// <summary>
/// 学医救不了尖塔（白）。
/// 摧毁你的香囊。战斗开始时获得 3 点力量和敏捷；每获得 1 个药材，额外获得 1 点力量和敏捷。
///
/// 「摧毁」= 拿到符文时移除玩家所有实现 <see cref="ISachetModel"/> 的香囊遗物；
/// 已装备药材自然失效，但药材收藏与「每获得一个药材」的累计仍然保留。
/// 计数按本局累计（拿到符文时先以现有收藏数初始化），用 [SavedProperty] 跨战斗保存。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Silver, "STACKING", null, 1, "firstAidKitRune")]
public sealed class MhtHerbalVitality : MhtRuneBase
{
    private const decimal BaseAmount = 3m;

    private int _herbsGained;

    [SavedProperty]
    private int StS2Mod_HerbsGained
    {
        get => _herbsGained;
        set
        {
            AssertMutable();
            _herbsGained = value;
        }
    }

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromPower<StrengthPower>(),
        HoverTipFactory.FromPower<DexterityPower>()
    ];

    protected override async Task OnObtained()
    {
        // 以拿到符文时的收藏数初始化；之后每获得一个药材 +1。
        _herbsGained = SpiceLoadout.Get(Owner).Owned.Count;

        // 摧毁香囊：移除所有型号的香囊遗物。
        foreach (MegaCrit.Sts2.Core.Models.RelicModel sachet in Owner.Relics
                     .Where(static relic => relic is ISachetModel)
                     .ToList())
        {
            await RelicCmd.Remove(sachet);
        }
    }

    protected override async Task OnCombatStart()
    {
        decimal amount = BaseAmount + _herbsGained;
        Flash();
        var choiceContext = new ThrowingPlayerChoiceContext();
        await MhtActions.ApplyPower<StrengthPower>(
            choiceContext, Owner.Creature, amount, Owner.Creature);
        await MhtActions.ApplyPower<DexterityPower>(
            choiceContext, Owner.Creature, amount, Owner.Creature);
    }

    /// <summary>每获得一个药材（含重复）计数 +1；由 SpiceLoadout.AddOwned 的 postfix 调用。</summary>
    internal void OnHerbGained()
    {
        _herbsGained++;
    }

    [HarmonyPatch(typeof(SpiceLoadout), nameof(SpiceLoadout.AddOwned))]
    internal static class HerbGainPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Player player)
        {
            if (player.GetRelic<MhtHerbalVitality>() is { } rune)
            {
                rune.OnHerbGained();
            }
        }
    }
}
