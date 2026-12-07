using Microsoft.EntityFrameworkCore;
using Xingchi.Domain.Entities;

namespace Xingchi.Infrastructure.Persistence;

/// <summary>
/// 业务库 + 元数据库统一上下文（BR-3-01 数据层）。
/// 所有数据访问通过 EF Core ORM，禁止手写 SQL（BR-2-03 / BR-9-14）。
/// </summary>
public class XingchiDbContext : DbContext
{
    public XingchiDbContext(DbContextOptions<XingchiDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
    public DbSet<WorkLog> WorkLogs => Set<WorkLog>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReconciliationDetail> ReconciliationDetails => Set<ReconciliationDetail>();
    public DbSet<RevenueRecognition> RevenueRecognitions => Set<RevenueRecognition>();

    public DbSet<EntityMetadata> EntityMetadata => Set<EntityMetadata>();
    public DbSet<FieldMetadata> FieldMetadata => Set<FieldMetadata>();
    public DbSet<ActionMetadata> ActionMetadata => Set<ActionMetadata>();
    public DbSet<DictionaryItem> DictionaryItems => Set<DictionaryItem>();
    public DbSet<ExtensionFieldDef> ExtensionFieldDefs => Set<ExtensionFieldDef>();
    public DbSet<ExtensionValue> ExtensionValues => Set<ExtensionValue>();
    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();

    public DbSet<DataGrant> DataGrants => Set<DataGrant>();
    public DbSet<RoleDataScope> RoleDataScopes => Set<RoleDataScope>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 单据继承使用 TPC：每类单据独立表，避免共享列导致字段语义混淆。
        modelBuilder.Entity<DocumentBase>().UseTpcMappingStrategy();

        modelBuilder.Entity<Customer>().ToTable("customers");
        modelBuilder.Entity<Lead>().ToTable("leads");
        modelBuilder.Entity<Opportunity>().ToTable("opportunities");
        modelBuilder.Entity<Quotation>().ToTable("quotations");
        modelBuilder.Entity<Contract>().ToTable("contracts");
        modelBuilder.Entity<Project>().ToTable("projects");
        modelBuilder.Entity<ProjectTask>().ToTable("tasks");
        modelBuilder.Entity<WorkLog>().ToTable("work_logs");
        modelBuilder.Entity<Invoice>().ToTable("invoices");
        modelBuilder.Entity<Receipt>().ToTable("receipts");
        modelBuilder.Entity<ReconciliationDetail>().ToTable("reconciliation_details");
        modelBuilder.Entity<RevenueRecognition>().ToTable("revenue_recognitions");
        modelBuilder.Entity<EntityMetadata>().ToTable("entity_metadata");
        modelBuilder.Entity<FieldMetadata>().ToTable("field_metadata");
        modelBuilder.Entity<ActionMetadata>().ToTable("action_metadata");
        modelBuilder.Entity<DictionaryItem>().ToTable("dictionary_items");
        modelBuilder.Entity<ExtensionFieldDef>().ToTable("extension_field_defs");
        modelBuilder.Entity<ExtensionValue>().ToTable("extension_values");
        modelBuilder.Entity<NumberSequence>().ToTable("number_sequences");
        modelBuilder.Entity<DataGrant>().ToTable("data_grants");
        modelBuilder.Entity<RoleDataScope>().ToTable("role_data_scopes");
        modelBuilder.Entity<AuditLog>().ToTable("audit_logs");

        // 记账类单据签约主体必填（BR-4-02）
        modelBuilder.Entity<AccountingDocumentBase>()
            .Property(x => x.SignEntityCode).IsRequired().HasMaxLength(32);
        modelBuilder.Entity<DocumentBase>()
            .Property(x => x.DocumentNo).IsRequired().HasMaxLength(64);
        modelBuilder.Entity<DocumentBase>()
            .HasIndex(x => x.DocumentNo).IsUnique();

        // 字典存编码，编码唯一（BR-4-12）
        modelBuilder.Entity<DictionaryItem>()
            .HasIndex(x => new { x.DictCode, x.ItemCode }).IsUnique();

        // 编号序列：单据类型 + 日期维度唯一（BR-4-17）
        // NextValue 作为并发令牌，避免并发重号；冲突时由编号服务重试（BR-4-16）。
        modelBuilder.Entity<NumberSequence>()
            .HasIndex(x => new { x.DocumentType, x.DatePart }).IsUnique();
        modelBuilder.Entity<NumberSequence>()
            .Property(x => x.NextValue).IsConcurrencyToken();

        // 扩展值：实体 + 字段唯一（BR-4-10）
        modelBuilder.Entity<ExtensionValue>()
            .HasIndex(x => new { x.EntityKey, x.EntityId, x.FieldKey }).IsUnique();

        modelBuilder.Entity<EntityMetadata>()
            .HasIndex(x => x.EntityKey).IsUnique();

        // 级联：元数据字段随元数据删除
        modelBuilder.Entity<FieldMetadata>()
            .HasOne<EntityMetadata>().WithMany(x => x.Fields)
            .HasForeignKey(x => x.EntityMetadataId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ActionMetadata>()
            .HasOne<EntityMetadata>().WithMany(x => x.Actions)
            .HasForeignKey(x => x.EntityMetadataId).OnDelete(DeleteBehavior.Cascade);

        // 软删除实体默认过滤（权限过滤在查询服务中强制叠加，BR-6-02）
        // TPC 继承层次中过滤器只能定义在根类型上。
        modelBuilder.Entity<DocumentBase>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Customer>().HasQueryFilter(x => !x.IsDeleted);
        modelBuilder.Entity<Project>().HasQueryFilter(x => !x.IsDeleted);
    }
}
