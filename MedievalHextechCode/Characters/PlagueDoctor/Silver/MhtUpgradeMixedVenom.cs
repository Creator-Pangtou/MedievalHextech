using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using StS2Mod.StS2ModCode.Cards;
using StS2Mod.StS2ModCode.Powers;

namespace MedievalHextech.Characters.PlagueDoctor.Silver;

/// <summary>
/// 升级：混合毒药（白）。
/// 你的混合毒药额外获得熟练效果：给予的减益层数 +1。
/// 获得时：牌组里没有混合毒药则补 1 张。
///
/// 熟练本身按 MasteryHelper.GetTriggerTicks 触发；符文在每次打出后
/// 按同样次数给 DynamicVars["Amount"] 累加，后续打出的减益层数就多 +1/次。
/// </summary>
[MhtRune(MhtCharacter.PlagueDoctor, MhtRarity.Silver, "POISON", null, 8, "terminalIllnessRune")]
public sealed class MhtUpgradeMixedVenom : MhtRuneBase
{
    public override Type? SelectionFooterCardType => typeof(MixedVenom);
    protected override IEnumerable<IHoverTip> BuildHoverTips() =>
    [
        HoverTipFactory.FromCard<MixedVenom>(),
        HoverTipFactory.FromKeyword(StS2Mod.StS2ModCode.Keywords.PlagueDoctorKeywords.Mastery)
    ];

    protected override async Task OnObtained()
    {
        await MhtActions.EnsureCardInDeck<MixedVenom>(Owner);
    }

    protected override Task OnCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card is not MixedVenom venom || venom.Owner != Owner)
        {
            return Task.CompletedTask;
        }

        int ticks = MasteryHelper.GetTicks(Owner.Creature);
        for (int i = 0; i < ticks; i++)
        {
            venom.DynamicVars["Amount"].BaseValue += 1m;
        }

        return Task.CompletedTask;
    }
}
