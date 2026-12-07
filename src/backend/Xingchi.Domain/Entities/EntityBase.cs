namespace Xingchi.Domain.Entities;

/// <summary>
/// 实体基类。创建人字段是数据权限"创建者恒可见"规则的基础（BR-6-08）。
/// </summary>
public abstract class EntityBase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}

/// <summary>
/// 业务单据基类：统一状态机 + 单据编号（BR-4-16 / BR-5-03）。
/// </summary>
public abstract class DocumentBase : EntityBase
{
    public string DocumentNo { get; set; } = string.Empty;
    public string Status { get; set; } = Xingchi.Shared.Enums.DocumentStatus.Draft;
}

/// <summary>
/// 记账类单据基类：必须携带签约主体编码（BR-4-02）。
/// </summary>
public abstract class AccountingDocumentBase : DocumentBase
{
    /// <summary>签约主体编码，存编码不存名称，必填（BR-4-02 / BR-4-12）。</summary>
    public string SignEntityCode { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}
