namespace Xingchi.Domain.Entities;

/// <summary>客户（表 4-1）。</summary>
public class Customer : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public string? Contact { get; set; }
    public string CustomerTypeCode { get; set; } = string.Empty;
}

/// <summary>线索：转化后生成商机。</summary>
public class Lead : EntityBase
{
    public string SourceCode { get; set; } = string.Empty;
    public string StatusCode { get; set; } = string.Empty;
    public string OwnerUserId { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Guid? ConvertedOpportunityId { get; set; }
}

/// <summary>商机：关联方案与报价。</summary>
public class Opportunity : EntityBase
{
    public Guid CustomerId { get; set; }
    public Guid LeadId { get; set; }
    public string StageCode { get; set; } = string.Empty;
    public decimal ExpectedAmount { get; set; }
}

/// <summary>报价单：签约后转销售合同。</summary>
public class Quotation : AccountingDocumentBase
{
    public Guid OpportunityId { get; set; }
    public decimal TotalAmount { get; set; }
    public string TaxRateCode { get; set; } = string.Empty;
}

/// <summary>
/// 销售合同：确定签约主体，沿报价→合同→开票→收款传递，不允许中途改写（BR-4-03）。
/// </summary>
public class Contract : AccountingDocumentBase
{
    public Guid CustomerId { get; set; }
    public Guid QuotationId { get; set; }
    public DateTime SignDate { get; set; }
    public string TaxRateCode { get; set; } = string.Empty;
}

/// <summary>项目：损益归集中心，三条主链通过项目ID贯通（BR-5-01）。</summary>
public class Project : EntityBase
{
    public Guid ContractId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string ProjectManagerUserId { get; set; } = string.Empty;
    public string StatusCode { get; set; } = string.Empty;
}

/// <summary>任务：支撑交付链，工时填报用于成本归集（BR-7-07）。</summary>
public class ProjectTask : EntityBase
{
    public Guid ProjectId { get; set; }
    public string AssigneeUserId { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal Progress { get; set; }
}

/// <summary>任务工时：成本 = 工时 × 人员费率（BR-7-05 / BR-7-07）。</summary>
public class WorkLog : EntityBase
{
    public Guid TaskId { get; set; }
    public Guid ProjectId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public decimal Hours { get; set; }
    public decimal HourlyRate { get; set; }
    public DateTime WorkDate { get; set; }
    public decimal Cost => Hours * HourlyRate;
}

/// <summary>发票：记账类单据，带签约主体。</summary>
public class Invoice : AccountingDocumentBase
{
    public Guid ProjectId { get; set; }
    public Guid ContractId { get; set; }
    public string CounterAccount { get; set; } = string.Empty;
    /// <summary>开票金额（BR-7-01）。</summary>
    public decimal InvoiceAmount { get; set; }
}

/// <summary>收款单：记账类单据，带签约主体。</summary>
public class Receipt : AccountingDocumentBase
{
    public Guid CustomerId { get; set; }
    public string CounterAccount { get; set; } = string.Empty;
    public bool IsClaimed { get; set; }
}

/// <summary>
/// 核销明细：多对多 + 部分核销，每次核销留痕（BR-7-10）。
/// </summary>
public class ReconciliationDetail : EntityBase
{
    public Guid ReceiptId { get; set; }
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public DateTime ReconciledAt { get; set; }
}

/// <summary>收入确认：与开票分列、分口径（BR-7-01 / BR-7-02）。</summary>
public class RevenueRecognition : EntityBase
{
    public Guid ProjectId { get; set; }
    public Guid ContractId { get; set; }
    /// <summary>确认依据：履约进度/阶段验收，不得由开票直接触发。</summary>
    public string BasisCode { get; set; } = string.Empty;
    public decimal RecognizedAmount { get; set; }
    public DateTime RecognizedAt { get; set; }
}
