using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xingchi.Domain;
using Xingchi.Infrastructure;
using Task = System.Threading.Tasks.Task;

namespace Xingchi.Api.Services;

public sealed class ApiException : Exception
{
    public int Status { get; }
    public ApiException(int status, string message) : base(message) => Status = status;
}

public sealed class DataService
{
    private static readonly HashSet<string> AccountingEntities = new(StringComparer.OrdinalIgnoreCase)
        { "Contract", "Invoice", "Receipt", "Payment", "Subcontract", "PurchaseOrder", "Expense" };

    private readonly AppDbContext _db;
    private readonly NumberService _numbers;

    public DataService(AppDbContext db, NumberService numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    private static EntityDef Def(string entityKey)
        => MetaCatalog.Get(entityKey) ?? throw new ApiException(404, $"未知实体：{entityKey}");

    private IQueryable<EntityBase> Visible(string entityKey, string role, string email)
    {
        var q = _db.Records.Where(r => EF.Property<string>(r, "EntityType") == entityKey);
        if (DataVisibility.SeesAll(role)) return q;
        return q.Where(r => r.CreatedBy == email ||
            _db.DataGrants.Any(g => g.EntityKey == entityKey && g.RecordId == r.Id && g.UserEmail == email));
    }

    public async Task<List<Dictionary<string, object?>>> ListAsync(
        string entityKey, string role, string email, string? status, Guid? projectId, string? search)
    {
        Def(entityKey);
        var q = Visible(entityKey, role, email);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(r => r.StatusCode == status);
        if (projectId.HasValue) q = q.Where(r => r.ProjectId == projectId.Value);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(r => EF.Functions.Like(r.GetType().Name, $"%{search}%"));
        var rows = await q.OrderByDescending(r => r.UpdatedAt).Take(500).ToListAsync();
        return rows.Select(EntitySerializer.ToDto).ToList();
    }

    public async Task<Dictionary<string, object?>> GetAsync(string entityKey, Guid id, string role, string email)
    {
        Def(entityKey);
        var row = await Visible(entityKey, role, email).FirstOrDefaultAsync(r => r.Id == id);
        return row is null ? throw new ApiException(404, "记录不存在或无权访问") : EntitySerializer.ToDto(row);
    }

    public async Task<Dictionary<string, object?>> CreateAsync(string entityKey, JsonElement data, string email)
    {
        var def = Def(entityKey);
        var entity = Activator.CreateInstance(def.ClrType) as EntityBase
            ?? throw new ApiException(500, "实体实例化失败");
        EntitySerializer.Apply(entity, data);
        entity.Id = Guid.NewGuid();
        entity.CreatedBy = email;
        entity.UpdatedBy = email;
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.StatusCode = DocStatus.Draft;
        entity.Version = 1;

        if (string.IsNullOrWhiteSpace(entity.SignEntityCode) && AccountingEntities.Contains(entityKey))
            throw new ApiException(400, "记账类单据必须填写签约主体");
        if (entity.Amount < 0) throw new ApiException(400, "金额不得为负数");

        var docNo = entity.GetType().GetProperty("DocNo");
        if (docNo is not null && !string.IsNullOrWhiteSpace(def.NumberPrefix))
            docNo.SetValue(entity, _numbers.Next(entityKey));

        _db.Records.Add(entity);
        await WriteAuditAsync(email, "create", entityKey, entity.Id, null, EntitySerializer.ToDto(entity));
        await _db.SaveChangesAsync();
        return EntitySerializer.ToDto(entity);
    }

    public async Task<Dictionary<string, object?>> UpdateAsync(
        string entityKey, Guid id, JsonElement data, string role, string email, bool confirm)
    {
        var def = Def(entityKey);
        var entity = await _db.Records.FirstOrDefaultAsync(r => EF.Property<string>(r, "EntityType") == entityKey && r.Id == id)
            ?? throw new ApiException(404, "记录不存在");
        if (!DataVisibility.CanWrite(role, email, entity.CreatedBy!))
            throw new ApiException(403, "仅创建人或管理员可修改");
        if (entity.StatusCode == DocStatus.Effective)
            throw new ApiException(409, "已生效单据需先反审核才能修改");
        if (AccountingEntities.Contains(entityKey) && string.IsNullOrWhiteSpace(entity.SignEntityCode))
            throw new ApiException(400, "签约主体不能为空");

        var incomingAmount = EntitySerializer.GetDecimal(data, "amount", entity.Amount);
        if (entity.StatusCode == DocStatus.Effective && incomingAmount != entity.Amount && !confirm)
            throw new ApiException(422, "修改金额属高危操作，需二次确认");

        var before = EntitySerializer.ToDto(entity);
        EntitySerializer.Apply(entity, data);
        entity.CreatedBy = before["created_by"] as string;
        entity.CreatedAt = (DateTime)(before["created_at"] ?? DateTime.UtcNow);
        entity.UpdatedBy = email;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.Version++;
        await WriteAuditAsync(email, "update", entityKey, entity.Id, before, EntitySerializer.ToDto(entity));
        await _db.SaveChangesAsync();
        return EntitySerializer.ToDto(entity);
    }

    public async Task DeleteAsync(string entityKey, Guid id, string email, bool confirm)
    {
        Def(entityKey);
        var entity = await _db.Records.FirstOrDefaultAsync(r => EF.Property<string>(r, "EntityType") == entityKey && r.Id == id)
            ?? throw new ApiException(404, "记录不存在");
        if (entity.StatusCode == DocStatus.Effective && !confirm)
            throw new ApiException(422, "删除已生效单据属高危操作，需二次确认");
        var before = EntitySerializer.ToDto(entity);
        _db.Records.Remove(entity);
        await WriteAuditAsync(email, "delete", entityKey, entity.Id, before, null);
        await _db.SaveChangesAsync();
    }

    public async Task<Dictionary<string, object?>> ActionAsync(
        string entityKey, Guid id, string action, string role, string email, bool confirm)
    {
        Def(entityKey);
        var entity = await _db.Records.FirstOrDefaultAsync(r => EF.Property<string>(r, "EntityType") == entityKey && r.Id == id)
            ?? throw new ApiException(404, "记录不存在");

        if (action == "convert") return await ConvertAsync(entityKey, entity, email);

        if (!StateMachine.TryTransition(entity.StatusCode, action, out var target))
            throw new ApiException(409, $"非法状态流转：{entity.StatusCode} -({action})-> 未知");
        if (action.StartsWith("audit", StringComparison.OrdinalIgnoreCase) && !DataVisibility.CanAudit(role))
            throw new ApiException(403, "当前角色无权审核");
        if (action == "reverse_audit" && !DataVisibility.CanReverse(role))
            throw new ApiException(403, "当前角色无权反审核");
        if (StateMachine.RequiresConfirm(action) && !confirm)
            throw new ApiException(422, "高危操作需二次确认");

        var before = EntitySerializer.ToDto(entity);
        entity.StatusCode = target;
        entity.UpdatedBy = email;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.Version++;
        await WriteAuditAsync(email, action, entityKey, entity.Id, before, EntitySerializer.ToDto(entity));
        await _db.SaveChangesAsync();
        return EntitySerializer.ToDto(entity);
    }

    private async Task<Dictionary<string, object?>> ConvertAsync(string entityKey, EntityBase source, string email)
    {
        switch (entityKey.ToLowerInvariant())
        {
            case "lead":
            {
                var lead = (Lead)source;
                var opp = new Opportunity
                {
                    CustomerId = lead.CustomerId,
                    ExpectedAmount = lead.Amount,
                    StageCode = "NEW",
                    StatusCode = DocStatus.Draft,
                    CreatedBy = email,
                    UpdatedBy = email,
                    DocNo = _numbers.Next("Opportunity")
                };
                _db.Records.Add(opp);
                lead.ConvertedOpportunityId = opp.Id;
                await WriteAuditAsync(email, "convert_lead", "Lead", lead.Id, null, EntitySerializer.ToDto(opp));
                await _db.SaveChangesAsync();
                return EntitySerializer.ToDto(opp);
            }
            case "quotation":
            {
                var q = (Quotation)source;
                var opp = await _db.Records.OfType<Opportunity>().FirstOrDefaultAsync(o => o.Id == q.OpportunityId);
                if (string.IsNullOrWhiteSpace(q.SignEntityCode))
                    throw new ApiException(400, "签约主体必填，报价转合同需明确法人主体");
                var contract = new Contract
                {
                    CustomerId = opp?.CustomerId,
                    SignEntityCode = q.SignEntityCode,
                    QuotationId = q.Id,
                    Amount = q.TotalAmount,
                    TaxRateCode = q.TaxRateCode,
                    StatusCode = DocStatus.Draft,
                    CreatedBy = email,
                    UpdatedBy = email,
                    DocNo = _numbers.Next("Contract")
                };
                _db.Records.Add(contract);
                await WriteAuditAsync(email, "convert_quotation", "Quotation", q.Id, null, EntitySerializer.ToDto(contract));
                await _db.SaveChangesAsync();
                return EntitySerializer.ToDto(contract);
            }
            case "contract":
            {
                var c = (Contract)source;
                var project = new Project
                {
                    ContractId = c.Id,
                    CustomerId = c.CustomerId,
                    SignEntityCode = c.SignEntityCode,
                    Name = "新立项项目",
                    Amount = c.Amount,
                    StatusCode = DocStatus.Draft,
                    CreatedBy = email,
                    UpdatedBy = email,
                    DocNo = _numbers.Next("Project")
                };
                _db.Records.Add(project);
                await WriteAuditAsync(email, "convert_contract", "Contract", c.Id, null, EntitySerializer.ToDto(project));
                await _db.SaveChangesAsync();
                return EntitySerializer.ToDto(project);
            }
            default:
                throw new ApiException(400, $"{entityKey} 不支持转换下推");
        }
    }

    public async Task WriteAuditAsync(string email, string action, string entityKey, Guid id, object? before, object? after)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            UserEmail = email,
            Action = action,
            EntityKey = entityKey,
            RecordId = id,
            BeforeJson = before is null ? null : JsonSerializer.Serialize(before),
            AfterJson = after is null ? null : JsonSerializer.Serialize(after)
        });
        await Task.CompletedTask;
    }

    public List<DictItem> Dicts(string dictCode)
        => _db.DictItems.Where(d => d.DictCode == dictCode && d.Enabled).OrderBy(d => d.Sort).ToList();
}
