using System.Text.Json;

namespace Xingchi.Domain;

/// <summary>所有业务单据的公共基类。业务字段按元数据声明落库，未知字段进入 DataJson。</summary>
public abstract class EntityBase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string StatusCode { get; set; } = "DRAFT";
    public string? SignEntityCode { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CustomerId { get; set; }
    public decimal Amount { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int Version { get; set; }
    public string? DataJson { get; set; }

    public Dictionary<string, JsonElement> Extra()
    {
        if (string.IsNullOrWhiteSpace(DataJson)) return new();
        try { return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(DataJson) ?? new(); }
        catch { return new(); }
    }

    public void SetExtra(Dictionary<string, JsonElement> values)
    {
        DataJson = values.Count == 0 ? null : JsonSerializer.Serialize(values);
    }
}

public sealed class Customer : EntityBase
{
    public string Name { get; set; } = "";
    public string? Contact { get; set; }
    public string? CustomerTypeCode { get; set; }
}

public sealed class Lead : EntityBase
{
    public string? SourceCode { get; set; }
    public string? OwnerId { get; set; }
    public Guid? ConvertedOpportunityId { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Opportunity : EntityBase
{
    public string? StageCode { get; set; }
    public decimal ExpectedAmount { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Quotation : EntityBase
{
    public Guid? OpportunityId { get; set; }
    public decimal TotalAmount { get; set; }
    public string? TaxRateCode { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Contract : EntityBase
{
    public DateTime? SignDate { get; set; }
    public string? TaxRateCode { get; set; }
    public string DocNo { get; set; } = "";
    public Guid? QuotationId { get; set; }
}

public sealed class Project : EntityBase
{
    public Guid? ContractId { get; set; }
    public string Name { get; set; } = "";
    public string? ScheduleJson { get; set; }
    public string? ManagerId { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Task : EntityBase
{
    public string Name { get; set; } = "";
    public string? OwnerId { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public decimal Progress { get; set; }
    public decimal Hours { get; set; }
    public decimal Rate { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Invoice : EntityBase
{
    public string DocNo { get; set; } = "";
    public decimal InvoicedAmount { get; set; }
    public decimal ReceivableBalance { get; set; }
}

public sealed class Receipt : EntityBase
{
    public string DocNo { get; set; } = "";
    public decimal ClaimedAmount { get; set; }
}

public sealed class Reconciliation : EntityBase
{
    public string DocNo { get; set; } = "";
    public Guid? ReceiptId { get; set; }
    public Guid? InvoiceId { get; set; }
    public decimal WrittenOffAmount { get; set; }
}

public sealed class RevenueRecognition : EntityBase
{
    public decimal RecognizedAmount { get; set; }
    public decimal InvoicedAmount { get; set; }
    public string? StageCode { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class CostEntry : EntityBase
{
    public string? CategoryCode { get; set; }
    public decimal Hours { get; set; }
    public decimal Rate { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Timesheet : EntityBase
{
    public Guid? TaskId { get; set; }
    public string? UserId { get; set; }
    public decimal Hours { get; set; }
    public decimal Rate { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Checkin : EntityBase
{
    public string? Location { get; set; }
    public string? PhotoId { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class MaterialAcceptance : EntityBase
{
    public string? MaterialName { get; set; }
    public string? PhotoId { get; set; }
    public bool Accepted { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class ChangeRecord : EntityBase
{
    public string? Description { get; set; }
    public decimal CostImpact { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Subcontract : EntityBase
{
    public string? VendorName { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class PurchaseOrder : EntityBase
{
    public string? MaterialName { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Expense : EntityBase
{
    public string? CategoryCode { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class Payment : EntityBase
{
    public Guid? SubcontractId { get; set; }
    public string DocNo { get; set; } = "";
}

public sealed class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = "";
    public string Password { get; set; } = "123456";
    public string Name { get; set; } = "";
    public string RoleCode { get; set; } = "Sales";
    public bool Enabled { get; set; } = true;
}

public sealed class DataGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EntityKey { get; set; } = "";
    public Guid RecordId { get; set; }
    public string UserEmail { get; set; } = "";
}

public sealed class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserEmail { get; set; } = "";
    public string Action { get; set; } = "";
    public string EntityKey { get; set; } = "";
    public Guid RecordId { get; set; }
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public sealed class DictItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DictCode { get; set; } = "";
    public string ItemCode { get; set; } = "";
    public string ItemName { get; set; } = "";
    public int Sort { get; set; }
    public bool Enabled { get; set; } = true;
}

public sealed class MetaFieldDef
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EntityKey { get; set; } = "";
    public string FieldKey { get; set; } = "";
    public string Label { get; set; } = "";
    public string Control { get; set; } = "text";
    public string? DictCode { get; set; }
    public string? LookupEntity { get; set; }
    public bool Required { get; set; }
    public bool Readonly { get; set; }
    public string? RulesJson { get; set; }
    public int Sort { get; set; }
}

public sealed class MetaActionDef
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EntityKey { get; set; } = "";
    public string ActionCode { get; set; } = "";
    public string Label { get; set; } = "";
    public string RiskLevel { get; set; } = "low";
    public bool AllowAutomation { get; set; }
    public bool ConfirmRequired { get; set; }
}

public sealed class NumberSequence
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DocType { get; set; } = "";
    public string DateKey { get; set; } = "";
    public int Current { get; set; }
}

public sealed class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserEmail { get; set; } = "";
    public string Message { get; set; } = "";
    public bool Read { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class AttachmentMeta
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EntityKey { get; set; } = "";
    public Guid RecordId { get; set; }
    public string FileName { get; set; } = "";
    public string Path { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
    public string UploadedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class WebhookSubscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Event { get; set; } = "";
    public string Url { get; set; } = "";
    public bool Enabled { get; set; } = true;
}

public sealed class JobDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Cron { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public DateTime? LastRunAt { get; set; }
}

public sealed class PresentationToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public string Token { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(2);
    public string CreatedBy { get; set; } = "";
}
