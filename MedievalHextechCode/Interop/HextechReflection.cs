using System.Reflection;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;

namespace MedievalHextech.Interop;

/// <summary>
/// HextechRunes 软依赖反射面。只缓存公开静态方法；不引用 HextechRunes.dll。
/// </summary>
public static class HextechReflection
{
    public const string HextechAssemblyName = "HextechRunes";
    public const string InteropTypeName = "HextechRunes.HextechRunesInterop";
    public const string ApiTypeName = "HextechRunes.HextechRunesApi";

    public static Assembly? HextechAssembly { get; private set; }
    public static Type? InteropType { get; private set; }
    public static int ApiVersion { get; private set; }

    public static MethodInfo? RegisterPlayerRuneMethod { get; private set; }
    public static MethodInfo? SetPlayerRunePoolLabelMethod { get; private set; }
    public static MethodInfo? SetPlayerRuneCharacterMethod { get; private set; }
    public static MethodInfo? RegisterConfigSectionTitleMethod { get; private set; }
    public static MethodInfo? StableIndexMethod { get; private set; }
    public static MethodInfo? GetAllRuneTypesMethod { get; private set; }

    public static bool IsBound => InteropType != null && RegisterPlayerRuneMethod != null;

    public static Assembly? FindLoadedAssembly()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (string.Equals(assembly.GetName().Name, HextechAssemblyName, StringComparison.Ordinal))
            {
                return assembly;
            }
        }

        return null;
    }

    public static bool TryBind(Assembly assembly)
    {
        if (!string.Equals(assembly.GetName().Name, HextechAssemblyName, StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            Type? interop = assembly.GetType(InteropTypeName, throwOnError: false);
            if (interop == null)
            {
                return false;
            }

            PropertyInfo? versionProperty = interop.GetProperty(
                "ApiVersion", BindingFlags.Public | BindingFlags.Static);
            if (versionProperty?.GetValue(null) is not int apiVersion || apiVersion < 1)
            {
                return false;
            }

            MethodInfo? register = interop.GetMethod(
                "RegisterPlayerRune",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types:
                [
                    typeof(Type), typeof(string), typeof(string), typeof(string),
                    typeof(int), typeof(string), typeof(string), typeof(Func<Player, bool>)
                ],
                modifiers: null);
            if (register == null)
            {
                return false;
            }

            HextechAssembly = assembly;
            InteropType = interop;
            ApiVersion = apiVersion;
            RegisterPlayerRuneMethod = register;
            SetPlayerRunePoolLabelMethod = interop.GetMethod(
                "SetPlayerRunePoolLabel", BindingFlags.Public | BindingFlags.Static,
                binder: null, types: [typeof(Type), typeof(string)], modifiers: null);
            SetPlayerRuneCharacterMethod = interop.GetMethod(
                "SetPlayerRuneCharacter", BindingFlags.Public | BindingFlags.Static,
                binder: null, types: [typeof(Type), typeof(Type)], modifiers: null);
            RegisterConfigSectionTitleMethod = interop.GetMethod(
                "RegisterConfigSectionTitle", BindingFlags.Public | BindingFlags.Static,
                binder: null, types: [typeof(string), typeof(string)], modifiers: null);

            Type? apiType = assembly.GetType(ApiTypeName, throwOnError: false);
            StableIndexMethod = apiType?.GetMethod(
                "StableIndex", BindingFlags.Public | BindingFlags.Static,
                binder: null, types: [typeof(RunState), typeof(int), typeof(string[])], modifiers: null);

            // 0.111 / 0.113 / 0.114 的目录方法叫 GetAllConfigurableRuneTypes；
            // 早期文档里的 GetAllRuneTypes 只是保留兜底，实际不存在。
            Type? catalogType = assembly.GetType("HextechRunes.HextechCatalog", throwOnError: false);
            GetAllRuneTypesMethod =
                catalogType?.GetMethod(
                    "GetAllConfigurableRuneTypes",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?? catalogType?.GetMethod(
                    "GetAllRuneTypes",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

            return true;
        }
        catch (Exception ex)
        {
            MhtLog.Warn($"failed to bind HextechRunes interop: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }
}
