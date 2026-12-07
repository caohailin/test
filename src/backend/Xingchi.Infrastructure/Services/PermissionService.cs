using Microsoft.EntityFrameworkCore;
using Xingchi.Application.Services;
using Xingchi.Domain.Entities;
using Xingchi.Infrastructure.Persistence;

namespace Xingchi.Infrastructure.Services;

/// <summary>
/// 后端强制数据权限实现（BR-6-01 ~ BR-6-09）。
/// 可见性 = 角色数据范围 ∩（显式授权列表 ∪ 创建者），创建者恒可见。
/// </summary>
public class PermissionService : IPermissionService
{
    private readonly XingchiDbContext _db;

    public PermissionService(XingchiDbContext db) => _db = db;

    public async Task<IQueryable<T>> ApplyDataScopeAsync<T>(
        IQueryable<T> query,
        string userId,
        IEnumerable<string> roles,
        string entityKey,
        CancellationToken cancellationToken = default) where T : EntityBase
    {
        var roleList = roles.Distinct().ToArray();

        var scopes = await _db.RoleDataScopes
            .AsNoTracking()
            .Where(x => roleList.Contains(x.RoleCode) && x.EntityKey == entityKey)
            .Select(x => x.ScopeCode)
            .ToListAsync(cancellationToken);

        // 角色范围为 ALL：可见全部（BR-6-07）
        if (scopes.Contains("ALL", StringComparer.OrdinalIgnoreCase))
            return query;

        // 显式授权列表（BR-6-06 / BR-6-09）
        var grantedIds = await _db.DataGrants
            .AsNoTracking()
            .Where(x => x.EntityKey == entityKey && x.GrantedUserId == userId)
            .Select(x => x.EntityId)
            .ToListAsync(cancellationToken);

        return query.Where(x => x.CreatedBy == userId || grantedIds.Contains(x.Id));
    }

    public async Task<bool> CanViewAsync(
        string entityKey,
        Guid entityId,
        string userId,
        IEnumerable<string> roles,
        CancellationToken cancellationToken = default)
    {
        var roleList = roles.Distinct().ToArray();
        var hasAll = await _db.RoleDataScopes
            .AsNoTracking()
            .AnyAsync(x => roleList.Contains(x.RoleCode) && x.EntityKey == entityKey && x.ScopeCode == "ALL", cancellationToken);
        if (hasAll) return true;

        var isCreatorOrGranted = await _db.DataGrants
            .AsNoTracking()
            .AnyAsync(x => x.EntityKey == entityKey && x.EntityId == entityId && x.GrantedUserId == userId, cancellationToken);
        if (isCreatorOrGranted) return true;

        // 创建者恒可见（BR-6-08）
        return await IsCreatorAsync(entityKey, entityId, userId, cancellationToken);
    }

    private async Task<bool> IsCreatorAsync(string entityKey, Guid entityId, string userId, CancellationToken ct)
    {
        return entityKey switch
        {
            "Customer" => await _db.Customers.AsNoTracking().AnyAsync(x => x.Id == entityId && x.CreatedBy == userId, ct),
            "Contract" => await _db.Contracts.AsNoTracking().AnyAsync(x => x.Id == entityId && x.CreatedBy == userId, ct),
            "Project" => await _db.Projects.AsNoTracking().AnyAsync(x => x.Id == entityId && x.CreatedBy == userId, ct),
            _ => false
        };
    }
}
