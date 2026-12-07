namespace Xingchi.Shared.Enums;

/// <summary>
/// 操作风险分级（BR-5-07 / 表 5-2）。
/// </summary>
public enum OperationRisk
{
    /// <summary>新增草稿、查询、草稿内编辑：可人/AI 执行，无需二次确认。</summary>
    Low = 0,

    /// <summary>提交审核、审核通过：必须人执行，按角色授权。</summary>
    Medium = 1,

    /// <summary>反审核、修改金额、作废、删除已生效单据：必须人 + 二次确认 + 审计日志。</summary>
    High = 2
}
