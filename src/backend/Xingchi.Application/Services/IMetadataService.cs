using Xingchi.Domain.Entities;

namespace Xingchi.Application.Services;

/// <summary>
/// 元数据服务：表单声明驱动渲染与校验（BR-4-06 / BR-4-07 / BR-4-09）。
/// </summary>
public interface IMetadataService
{
    /// <summary>获取元数据声明（字段、控件、校验、操作）。</summary>
    Task<EntityMetadata?> GetDeclarationAsync(string entityKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// 按元数据声明校验提交值；返回错误列表，空列表表示通过。
    /// 后端必须按声明校验，不能只依赖前端（BR-4-07）。
    /// </summary>
    Task<IReadOnlyList<string>> ValidateAsync(
        string entityKey,
        IReadOnlyDictionary<string, object?> values,
        CancellationToken cancellationToken = default);
}
