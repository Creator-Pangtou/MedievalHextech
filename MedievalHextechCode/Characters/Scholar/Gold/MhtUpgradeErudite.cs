using HarmonyLib;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using StS2Mod.ScholarCode.Cards;

namespace MedievalHextech.Characters.Scholar.Gold;

/// <summary>
/// 升级：博学（棱彩）。
/// 博学可以直接打出；每有 1 张其他手牌，额外造成 5 点伤害。
/// 获得时：牌组里没有博学则补 1 张。
///
/// 参考 Hextech「升级：契约终结」：卡牌自身条件用窄 Harmony 补丁（只在持有本符文时放开），
/// 额外伤害走 ModifyDamageAdditive。
/// </summary>
[MhtRune(MhtCharacter.Scholar, MhtRarity.Gold, "OUTPUT", null, 12, "deviantCognitionRune")]
public sealed class MhtUpgradeErudite : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(Erudite);
    protected override IEnumerable<DynamicVar> BuildVars() =>
    [
        new DynamicVar("PerCard", 5m)
    ];

    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<Erudite>()
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<Erudite>(Owner);
    }

    protected override decimal? OnModifyDamageAdditive(
        Creature? target, decimal amount, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay)
    {
        if (cardSource is not Erudite erudite || erudite.Owner != Owner)
        {
            return null;
        }

        int otherHandCards = PileType.Hand.GetPile(Owner).Cards.Count(card => card != erudite);
        return otherHandCards * DynamicVars["PerCard"].BaseValue;
    }

    /// <summary>持有本符文时，博学跳过「手牌必须达到上限」的条件。</summary>
    [HarmonyPatch(typeof(Erudite), "IsPlayable", MethodType.Getter)]
    internal static class EruditePlayablePatch
    {
        [HarmonyPostfix]
        private static void Postfix(Erudite __instance, ref bool __result)
        {
            if (__result)
            {
                return;
            }

            if (!__instance.IsCanonical && __instance.Owner?.GetRelic<MhtUpgradeErudite>() != null)
            {
                __result = true;
            }
        }
    }
}
