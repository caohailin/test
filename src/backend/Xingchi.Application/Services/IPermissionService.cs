namespace Xingchi.Application.Services;

/// <summary>
/// 后端数据权限服务（BR-6-01 / BR-6-06）。
/// 最终可见性 = 角色数据范围 ∩（显式授权列表 ∪ 创建者）。
/// 前端过滤不可信，所有查询入口必须调用本服务。
/// </summary>
public interface IPermissionService
{
    /// <summary>对查询叠加数据权限条件；角色 ALL 范围返回全部，否则仅创建者或被显式授权的数据。</summary>
    Task<IQueryable<T>> ApplyDataScopeAsync<T>(
        IQueryable<T> query,
        string userId,
        IEnumerable<string> roles,
        string entityKey,
        CancellationToken cancellationToken = default) where T : Domain.Entities.EntityBase;

    /// <summary>单条数据可见性判定（用于详情/操作接口）。</summary>
    Task<bool> CanViewAsync(
        string entityKey,
        Guid entityId,
        string userId,
        IEnumerable<string> roles,
        CancellationToken cancellationToken = default);
}
