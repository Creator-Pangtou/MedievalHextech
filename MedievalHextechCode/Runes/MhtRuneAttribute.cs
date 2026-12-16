namespace MedievalHextech.Runes;

/// <summary>
/// 标记一个外部海克斯符文。只用于注册元数据；具体效果写在 MhtRuneBase 的 On... 钩子里。
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class MhtRuneAttribute : Attribute
{
    public MhtRuneAttribute(
        MhtCharacter character,
        MhtRarity rarity,
        string tagKey,
        string? flags,
        int order,
        string iconFile)
    {
        Character = character;
        Rarity = rarity;
        TagKey = tagKey;
        Flags = flags;
        Order = order;
        IconFile = iconFile.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            ? iconFile[..^4]
            : iconFile;
    }

    public MhtCharacter Character { get; }
    public MhtRarity Rarity { get; }
    public string TagKey { get; }

    /// <summary>逗号分隔的 PlayerRuneFlags 名字；null 表示 None。</summary>
    public string? Flags { get; }

    public int Order { get; }

    /// <summary>Hextech pck 里的图标文件名（不含 .png），例如 "bloodPactRune"。</summary>
    public string IconFile { get; }
}
