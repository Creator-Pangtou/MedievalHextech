using MedievalHextech.Interop;
using MedievalHextech.Runes;
using MegaCrit.Sts2.Core.Modding;

namespace MedievalHextech;

/// <summary>
/// 模组入口。只做编排：扫描符文目录 → 尝试注册到 HextechRunes。
/// 具体符文效果在 Characters/&lt;角色&gt;/&lt;品级&gt;/ 下。
/// </summary>
[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    public const string ModId = "MedievalHextech";
    public const string ResPath = "res://" + ModId;

    public static void Initialize()
    {
        MhtLog.Info("initializing MedievalHextech");
        Characters.Thief.Silver.MhtPhantomThief.RegisterField();

        Characters.Scholar.Silver.MhtLudensEcho.RegisterWisdom();

        var catalog = MhtRuneRegistry.ScanAndValidate();
        MhtLog.Info($"catalog loaded: {catalog.Count} rune(s)");

        HextechBridge.Initialize();
        MhtPatcher.ApplyAll();
        Characters.Scholar.Gold.MhtMagicSickness.ApplyDynamicPatches();
        MhtLoadoutCompat.Initialize();

        try
        {
            MhtSpiceInterop.Initialize();
        }
        catch (Exception ex)
        {
            MhtLog.Error($"spice interop registration failed: {ex}");
        }
    }
}
