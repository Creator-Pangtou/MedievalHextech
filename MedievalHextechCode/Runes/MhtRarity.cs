namespace MedievalHextech.Runes;

/// <summary>Hextech 品级。注册时转成 API 需要的枚举名字符串。</summary>
public enum MhtRarity
{
    Silver,
    Gold,
    Prismatic
}

public static class MhtRarityExtensions
{
    public static string ToApiName(this MhtRarity rarity) => rarity.ToString();
}
