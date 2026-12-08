using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Xingchi.Domain;
using Task = System.Threading.Tasks.Task;
using TaskEntity = Xingchi.Domain.Task;

namespace Xingchi.Infrastructure;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<EntityBase> Records => Set<EntityBase>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<DataGrant> DataGrants => Set<DataGrant>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<DictItem> DictItems => Set<DictItem>();
    public DbSet<MetaFieldDef> MetaFields => Set<MetaFieldDef>();
    public DbSet<MetaActionDef> MetaActions => Set<MetaActionDef>();
    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AttachmentMeta> Attachments => Set<AttachmentMeta>();
    public DbSet<WebhookSubscription> Webhooks => Set<WebhookSubscription>();
    public DbSet<JobDefinition> Jobs => Set<JobDefinition>();
    public DbSet<PresentationToken> PresentationTokens => Set<PresentationToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 与应用同名的独立 schema，避免与数据库中其他系统的表冲突
        modelBuilder.HasDefaultSchema("xingchi_app");

        var records = modelBuilder.Entity<EntityBase>();
        records.HasDiscriminator<string>("EntityType")
            .HasValue<Customer>("Customer")
            .HasValue<Lead>("Lead")
            .HasValue<Opportunity>("Opportunity")
            .HasValue<Quotation>("Quotation")
            .HasValue<Contract>("Contract")
            .HasValue<Project>("Project")
            .HasValue<TaskEntity>("Task")
            .HasValue<Invoice>("Invoice")
            .HasValue<Receipt>("Receipt")
            .HasValue<Reconciliation>("Reconciliation")
            .HasValue<RevenueRecognition>("RevenueRecognition")
            .HasValue<CostEntry>("CostEntry")
            .HasValue<Timesheet>("Timesheet")
            .HasValue<Checkin>("Checkin")
            .HasValue<MaterialAcceptance>("MaterialAcceptance")
            .HasValue<ChangeRecord>("ChangeRecord")
            .HasValue<Subcontract>("Subcontract")
            .HasValue<PurchaseOrder>("PurchaseOrder")
            .HasValue<Expense>("Expense")
            .HasValue<Payment>("Payment");
        records.HasIndex(r => r.StatusCode);
        records.HasIndex(r => r.CreatedBy);
        records.HasIndex(r => r.ProjectId);
        records.HasIndex(r => r.SignEntityCode);

        modelBuilder.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<DictItem>().HasIndex(d => new { d.DictCode, d.ItemCode }).IsUnique();
        modelBuilder.Entity<MetaFieldDef>().HasIndex(f => new { f.EntityKey, f.FieldKey }).IsUnique();
        modelBuilder.Entity<MetaActionDef>().HasIndex(a => new { a.EntityKey, a.ActionCode }).IsUnique();
        modelBuilder.Entity<NumberSequence>().HasIndex(s => new { s.DocType, s.DateKey }).IsUnique();
        modelBuilder.Entity<PresentationToken>().HasIndex(t => t.Token).IsUnique();

        var tableNames = new Dictionary<Type, string>
        {
            [typeof(EntityBase)] = "records",
            [typeof(AppUser)] = "app_users",
            [typeof(DataGrant)] = "data_grants",
            [typeof(AuditLog)] = "audit_logs",
            [typeof(DictItem)] = "dict_items",
            [typeof(MetaFieldDef)] = "meta_fields",
            [typeof(MetaActionDef)] = "meta_actions",
            [typeof(NumberSequence)] = "number_sequences",
            [typeof(Notification)] = "notifications",
            [typeof(AttachmentMeta)] = "attachments",
            [typeof(WebhookSubscription)] = "webhook_subscriptions",
            [typeof(JobDefinition)] = "jobs",
            [typeof(PresentationToken)] = "presentation_tokens"
        };

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.BaseType is null && tableNames.TryGetValue(entityType.ClrType, out var table))
                entityType.SetTableName(table);

            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(ToSnake(property.Name));
                if (property.ClrType == typeof(decimal))
                    property.SetColumnType("numeric(18,2)");
                if (property.Name is "DataJson" or "BeforeJson" or "AfterJson")
                    property.SetColumnType("jsonb");
            }
        }
    }

    private static string ToSnake(string name)
        => Regex.Replace(name, "(?<!^)([A-Z])", "_$1").ToLowerInvariant();
}
