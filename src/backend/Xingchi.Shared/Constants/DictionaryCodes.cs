namespace Xingchi.Shared.Constants;

/// <summary>
/// 字典编码常量。字典字段一律存编码不存名称（BR-4-12 / BR-4-13）。
/// </summary>
public static class DictionaryCodes
{
    /// <summary>法人/签约主体字典类型（BR-4-02 / BR-4-04）。</summary>
    public const string LegalEntity = "legal_entity";

    public const string LegalEntityXcExpo = "XC_EXPO";
    public const string LegalEntityXcCulture = "XC_CULTURE";

    /// <summary>税率字典类型。</summary>
    public const string TaxRate = "tax_rate";

    /// <summary>单据状态字典类型。</summary>
    public const string DocumentStatus = "document_status";

    /// <summary>业务模式字典类型。</summary>
    public const string BusinessMode = "business_mode";
}
