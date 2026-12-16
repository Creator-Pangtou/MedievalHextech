using MegaCrit.Sts2.Core.Logging;

namespace MedievalHextech;

/// <summary>统一日志前缀，方便和 [HextechRunes][ExternalContent] 对照排查。</summary>
public static class MhtLog
{
    public static readonly Logger Logger = new(MainFile.ModId, LogType.Generic);

    public static void Info(string message) => Logger.Info($"[{MainFile.ModId}] {message}");

    public static void Warn(string message) => Logger.Warn($"[{MainFile.ModId}] {message}");

    public static void Error(string message) => Logger.Error($"[{MainFile.ModId}] {message}");
}
