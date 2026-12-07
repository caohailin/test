namespace Xingchi.Domain.Entities;

/// <summary>
/// 显式数据授权：主数据默认仅创建者可见，他人需点名授权（BR-6-05 / BR-6-09）。
/// </summary>
public class DataGrant : EntityBase
{
    public string EntityKey { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string GrantedUserId { get; set; } = string.Empty;
}

/// <summary>
/// 角色数据范围：按角色预设边界（如销售只看自己的客户、财务看全部合同）（BR-6-07）。
/// </summary>
public class RoleDataScope : EntityBase
{
    public string RoleCode { get; set; } = string.Empty;
    public string EntityKey { get; set; } = string.Empty;
    /// <summary>ALL = 全部；OWN = 仅本人创建；DEPARTMENT = 本部门。</summary>
    public string ScopeCode { get; set; } = "OWN";
}

/// <summary>审计日志：高危操作必须记录（BR-5-09 / BR-6-15）。</summary>
public class AuditLog : EntityBase
{
    public string UserId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityKey { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string BeforeValue { get; set; } = string.Empty;
    public string AfterValue { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
}
