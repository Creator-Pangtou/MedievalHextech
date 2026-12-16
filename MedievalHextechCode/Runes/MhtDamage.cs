using System.Reflection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace MedievalHextech.Runes;

/// <summary>
/// 0.111 / 0.113+ 的 CreatureCmd.Damage 签名不同（7 参 vs 8 参，末参 ModifyDamageHookType）。
/// 运行时反射选可用重载，避免 MissingMethodException 把回合循环打断。
/// </summary>
public static class MhtDamage
{
    private static MethodInfo? _damage;

    public static async Task<IEnumerable<DamageResult>> DamageAsync(
        PlayerChoiceContext choiceContext,
        IEnumerable<Creature> targets,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource = null,
        CardPlay? cardPlay = null)
    {
        _damage ??= typeof(CreatureCmd)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(m =>
            {
                ParameterInfo[] ps = m.GetParameters();
                return m.Name == "Damage"
                       && ps.Length >= 7
                       && ps[0].ParameterType == typeof(PlayerChoiceContext)
                       && ps[1].ParameterType == typeof(IEnumerable<Creature>)
                       && ps[2].ParameterType == typeof(decimal)
                       && ps[3].ParameterType == typeof(ValueProp);
            })
            .OrderByDescending(m => m.GetParameters().Length)
            .FirstOrDefault();

        if (_damage == null)
        {
            MhtLog.Error("CreatureCmd.Damage(ctx, targets, amount, props, ...) was not found.");
            return Array.Empty<DamageResult>();
        }

        ParameterInfo[] parameters = _damage.GetParameters();
        object?[] args = new object?[parameters.Length];
        args[0] = choiceContext;
        args[1] = targets;
        args[2] = amount;
        args[3] = props;
        args[4] = dealer;
        args[5] = cardSource;
        args[6] = cardPlay;
        for (int i = 7; i < parameters.Length; i++)
        {
            if (parameters[i].HasDefaultValue)
            {
                args[i] = parameters[i].DefaultValue;
            }
            else if (parameters[i].ParameterType.IsEnum)
            {
                args[i] = Enum.Parse(parameters[i].ParameterType, "All");
            }
            else
            {
                args[i] = null;
            }
        }

        if (_damage.Invoke(null, args) is Task<IEnumerable<DamageResult>> task)
        {
            return await task;
        }

        return Array.Empty<DamageResult>();
    }
}
