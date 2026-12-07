namespace Xingchi.Domain.Entities;

/// <summary>表单元数据声明（BR-4-06 / BR-4-07）。</summary>
public class EntityMetadata : EntityBase
{
    public string EntityKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ICollection<FieldMetadata> Fields { get; set; } = new List<FieldMetadata>();
    public ICollection<ActionMetadata> Actions { get; set; } = new List<ActionMetadata>();
}

/// <summary>字段元数据：控件类型、校验规则、字典绑定。</summary>
public class FieldMetadata : EntityBase
{
    public Guid EntityMetadataId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Control { get; set; } = "text";
    public bool Required { get; set; }
    public bool Readonly { get; set; }
    public string? DictCode { get; set; }
    /// <summary>校验规则 JSON 数组，如 ["min:0"]（BR-4-07）。</summary>
    public string RulesJson { get; set; } = "[]";
    public int SortOrder { get; set; }
    public bool IsAudit { get; set; }
}

/// <summary>操作元数据：可声明 submit/audit/reverse_audit/void 等（BR-4-07）。</summary>
public class ActionMetadata : EntityBase
{
    public Guid EntityMetadataId { get; set; }
    public string Key { get; set; } = string.Empty;
    public OperationRiskMetadata Risk { get; set; } = OperationRiskMetadata.Low;
}

public enum OperationRiskMetadata
{
    Low = 0,
    Medium = 1,
    High = 2
}

/// <summary>字典项：存编码，展示时翻译（BR-4-12 / BR-4-13）。</summary>
public class DictionaryItem : EntityBase
{
    public string DictCode { get; set; } = string.Empty;
    public string ItemCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool Enabled { get; set; } = true;
}

/// <summary>扩展字段定义：客户自定义字段注册（BR-4-10）。</summary>
public class ExtensionFieldDef : EntityBase
{
    public string EntityKey { get; set; } = string.Empty;
    public string FieldKey { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Control { get; set; } = "text";
    public string? DictCode { get; set; }
}

/// <summary>扩展值：实体ID + 字段Key + 值，不动主表 DDL（BR-4-10）。</summary>
public class ExtensionValue : EntityBase
{
    public string EntityKey { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string FieldKey { get; set; } = string.Empty;
    public string? Value { get; set; }
}

/// <summary>编号序列：独立编号服务使用（BR-4-16 / BR-4-17 / BR-4-18）。</summary>
public class NumberSequence : EntityBase
{
    public string DocumentType { get; set; } = string.Empty;
    public string DatePart { get; set; } = string.Empty;
    public long NextValue { get; set; } = 1;
}
