using System.Reflection;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace MedievalHextech.Characters.Bard.Prismatic;

/// <summary>
/// 六指琴魔（棱彩）。
/// 获得 6 个拇指夹（原版事件遗物）。
///
/// 拇指夹是 0.114 才加入本体的遗物，本包按 0.111 引用编译，所以按类型名反射获取；
/// 0.111 上找不到时记日志并跳过。
/// </summary>
[MhtRune(MhtCharacter.Bard, MhtRarity.Prismatic, "STACKING", null, 15, "eightPennyGateRune")]
public sealed class MhtSixFingeredDemon : MhtRuneBase
{
    private const string ThumbscrewTypeName =
        "MegaCrit.Sts2.Core.Models.Relics.Thumbscrew";

    private const int Copies = 6;

    private static readonly MethodInfo? FromRelicMethod = typeof(HoverTipFactory)
        .GetMethods(BindingFlags.Public | BindingFlags.Static)
        .FirstOrDefault(static method => method.Name == "FromRelic" && method.IsGenericMethod);

    private static Type? ThumbscrewType() =>
        typeof(RelicModel).Assembly.GetType(ThumbscrewTypeName, throwOnError: false);

    protected override IEnumerable<IHoverTip> BuildHoverTips()
    {
        Type? type = ThumbscrewType();
        if (type == null || FromRelicMethod == null)
        {
            return Array.Empty<IHoverTip>();
        }

        try
        {
            return FromRelicMethod.MakeGenericMethod(type).Invoke(null, null)
                   as IEnumerable<IHoverTip> ?? Array.Empty<IHoverTip>();
        }
        catch
        {
            return Array.Empty<IHoverTip>();
        }
    }

    protected override async Task OnObtained()
    {
        Type? type = ThumbscrewType();
        if (type == null)
        {
            MhtLog.Warn("六指琴魔: Thumbscrew is not available in this game version.");
            return;
        }

        for (int i = 0; i < Copies; i++)
        {
            RelicModel relic = ModelDb.GetById<RelicModel>(ModelDb.GetId(type)).ToMutable();
            await RelicCmd.Obtain(relic, Owner);
        }
    }
}
