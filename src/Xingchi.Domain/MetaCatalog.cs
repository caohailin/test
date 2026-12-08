namespace Xingchi.Domain;

public sealed record FieldDef(
    string Key,
    string Label,
    string Control = "text",
    string? Dict = null,
    string? Lookup = null,
    bool Required = false,
    bool Readonly = false,
    string? Rules = null);

public sealed record EntityDef(
    string Key,
    string Label,
    string? NumberPrefix,
    Type ClrType,
    FieldDef[] Fields,
    string[] Actions);

/// <summary>元数据声明中心：字段、控件、校验、操作集中定义，前端渲染与后端校验共用。</summary>
public static class MetaCatalog
{
    public static readonly string[] BaseActions =
        { "submit", "audit_submit", "audit_approve", "audit_reject", "reverse_audit", "void" };

    private static FieldDef[] Common(params FieldDef[] extra)
    {
        var list = new List<FieldDef>
        {
            new("id", "ID", "text", Readonly: true),
            new("status_code", "状态", "select", Dict: "doc_status", Readonly: true),
            new("amount", "金额", "number", Rules: "min:0"),
            new("sign_entity_code", "签约主体", "select", Dict: "legal_entity"),
            new("project_id", "项目", "lookup", Lookup: "Project"),
            new("customer_id", "客户", "lookup", Lookup: "Customer"),
            new("created_by", "创建人", "text", Readonly: true),
            new("created_at", "创建时间", "datetime", Readonly: true)
        };
        list.AddRange(extra);
        return list.ToArray();
    }

    public static readonly Dictionary<string, EntityDef> Entities = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Customer"] = new("Customer", "客户", null, typeof(Customer), Common(
            new("name", "客户名称", "text", Required: true),
            new("contact", "联系人", "text"),
            new("customer_type_code", "客户类型", "select", Dict: "customer_type")), BaseActions),

        ["Lead"] = new("Lead", "线索", "LD", typeof(Lead), Common(
            new("doc_no", "线索编号", "text", Readonly: true),
            new("source_code", "线索来源", "select", Dict: "lead_source"),
            new("owner_id", "负责人", "text")), BaseActions.Append("convert").ToArray()),

        ["Opportunity"] = new("Opportunity", "商机", "OP", typeof(Opportunity), Common(
            new("doc_no", "商机编号", "text", Readonly: true),
            new("stage_code", "阶段", "select", Dict: "opportunity_stage"),
            new("expected_amount", "预计金额", "number", Rules: "min:0")), BaseActions),

        ["Quotation"] = new("Quotation", "报价单", "QT", typeof(Quotation), Common(
            new("doc_no", "报价单号", "text", Readonly: true),
            new("opportunity_id", "商机", "lookup", Lookup: "Opportunity"),
            new("total_amount", "总价", "number", Rules: "min:0"),
            new("tax_rate_code", "税率", "select", Dict: "tax_rate")), BaseActions.Append("convert").ToArray()),

        ["Contract"] = new("Contract", "销售合同", "HT", typeof(Contract), Common(
            new("doc_no", "合同编号", "text", Readonly: true),
            new("sign_date", "签订日期", "date"),
            new("tax_rate_code", "税率", "select", Dict: "tax_rate"),
            new("quotation_id", "来源报价", "lookup", Lookup: "Quotation")), BaseActions.Append("convert").ToArray()),

        ["Project"] = new("Project", "项目", "XM", typeof(Project), Common(
            new("doc_no", "项目编号", "text", Readonly: true),
            new("name", "项目名称", "text", Required: true),
            new("contract_id", "销售合同", "lookup", Lookup: "Contract"),
            new("manager_id", "项目经理", "text"),
            new("schedule_json", "排期", "textarea")), BaseActions),

        ["Task"] = new("Task", "任务", "RW", typeof(Task), Common(
            new("doc_no", "任务编号", "text", Readonly: true),
            new("name", "任务名称", "text", Required: true),
            new("owner_id", "负责人", "text"),
            new("start_at", "开始时间", "datetime"),
            new("end_at", "结束时间", "datetime"),
            new("progress", "进度", "number", Rules: "min:0,max:100"),
            new("hours", "工时", "number", Rules: "min:0"),
            new("rate", "费率", "number", Rules: "min:0")), BaseActions),

        ["Invoice"] = new("Invoice", "发票", "FP", typeof(Invoice), Common(
            new("doc_no", "发票号", "text", Readonly: true),
            new("invoiced_amount", "开票金额", "number", Rules: "min:0"),
            new("receivable_balance", "应收余额", "number", Readonly: true)), BaseActions),

        ["Receipt"] = new("Receipt", "收款单", "SK", typeof(Receipt), Common(
            new("doc_no", "收款单号", "text", Readonly: true),
            new("claimed_amount", "认领金额", "number", Rules: "min:0")), BaseActions),

        ["Reconciliation"] = new("Reconciliation", "核销单", "HX", typeof(Reconciliation), Common(
            new("doc_no", "核销单号", "text", Readonly: true),
            new("receipt_id", "收款单", "lookup", Lookup: "Receipt"),
            new("invoice_id", "发票", "lookup", Lookup: "Invoice"),
            new("written_off_amount", "核销金额", "number", Rules: "min:0")), BaseActions),

        ["RevenueRecognition"] = new("RevenueRecognition", "收入确认", "SR", typeof(RevenueRecognition), Common(
            new("doc_no", "确认单号", "text", Readonly: true),
            new("recognized_amount", "确认收入金额", "number", Rules: "min:0"),
            new("invoiced_amount", "开票金额", "number", Rules: "min:0"),
            new("stage_code", "履约阶段", "select", Dict: "opportunity_stage")), BaseActions),

        ["CostEntry"] = new("CostEntry", "成本归集", "CB", typeof(CostEntry), Common(
            new("doc_no", "成本单号", "text", Readonly: true),
            new("category_code", "成本类别", "select", Dict: "cost_category"),
            new("hours", "工时", "number", Rules: "min:0"),
            new("rate", "费率", "number", Rules: "min:0")), BaseActions),

        ["Timesheet"] = new("Timesheet", "工时填报", "GS", typeof(Timesheet), Common(
            new("doc_no", "工时单号", "text", Readonly: true),
            new("task_id", "任务", "lookup", Lookup: "Task"),
            new("user_id", "填报人", "text"),
            new("hours", "工时", "number", Rules: "min:0"),
            new("rate", "费率", "number", Rules: "min:0")), BaseActions),

        ["Checkin"] = new("Checkin", "现场签到", "QD", typeof(Checkin), Common(
            new("doc_no", "签到编号", "text", Readonly: true),
            new("location", "位置", "text"),
            new("photo_id", "照片", "attachment")), BaseActions),

        ["MaterialAcceptance"] = new("MaterialAcceptance", "物料验收", "YS", typeof(MaterialAcceptance), Common(
            new("doc_no", "验收编号", "text", Readonly: true),
            new("material_name", "物料名称", "text"),
            new("photo_id", "照片", "attachment"),
            new("accepted", "验收通过", "checkbox")), BaseActions),

        ["ChangeRecord"] = new("ChangeRecord", "现场变更", "BG", typeof(ChangeRecord), Common(
            new("doc_no", "变更编号", "text", Readonly: true),
            new("description", "变更说明", "textarea"),
            new("cost_impact", "成本影响", "number")), BaseActions),

        ["Subcontract"] = new("Subcontract", "供应商分包", "FB", typeof(Subcontract), Common(
            new("doc_no", "分包编号", "text", Readonly: true),
            new("vendor_name", "供应商", "text")), BaseActions),

        ["PurchaseOrder"] = new("PurchaseOrder", "物料采购", "CG", typeof(PurchaseOrder), Common(
            new("doc_no", "采购单号", "text", Readonly: true),
            new("material_name", "物料名称", "text")), BaseActions),

        ["Expense"] = new("Expense", "费用报销", "BX", typeof(Expense), Common(
            new("doc_no", "报销单号", "text", Readonly: true),
            new("category_code", "费用类别", "select", Dict: "cost_category")), BaseActions),

        ["Payment"] = new("Payment", "付款单", "FK", typeof(Payment), Common(
            new("doc_no", "付款单号", "text", Readonly: true),
            new("subcontract_id", "分包合同", "lookup", Lookup: "Subcontract")), BaseActions)
    };

    public static readonly Dictionary<string, (string Code, string Name)[]> Dicts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["legal_entity"] = new[] { ("XC_EXPO", "星驰会展"), ("XC_CULTURE", "星驰文化传播") },
        ["tax_rate"] = new[] { ("T0", "0%"), ("T1", "1%"), ("T3", "3%"), ("T6", "6%"), ("T9", "9%"), ("T13", "13%") },
        ["customer_type"] = new[] { ("CORP", "企业客户"), ("GOV", "政府/协会"), ("OTHER", "其他") },
        ["lead_source"] = new[] { ("WEB", "官网"), ("REF", "转介绍"), ("EXPO", "展会获客"), ("OTHER", "其他") },
        ["opportunity_stage"] = new[] { ("NEW", "初步接触"), ("PROPOSAL", "方案阶段"), ("QUOTED", "已报价"), ("WON", "已签约"), ("LOST", "暂缓") },
        ["doc_status"] = new[] { ("DRAFT", "草稿"), ("SUBMITTED", "已提交"), ("IN_REVIEW", "审核中"), ("EFFECTIVE", "已生效"), ("VOID", "已作废") },
        ["cost_category"] = new[] { ("LABOR", "人力工时"), ("SUBCONTRACT", "供应商分包"), ("MATERIAL", "物料采购"), ("TRAVEL", "差旅杂费") },
        ["risk_level"] = new[] { ("low", "低"), ("medium", "中"), ("high", "高") },
        ["role"] = new[] { ("Admin", "管理员"), ("Sales", "销售"), ("Manager", "项目经理"), ("Finance", "财务"), ("Field", "现场执行") }
    };

    public static EntityDef? Get(string key) => Entities.TryGetValue(key, out var def) ? def : null;
}
