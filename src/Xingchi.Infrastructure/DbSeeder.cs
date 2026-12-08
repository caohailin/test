using Microsoft.EntityFrameworkCore;
using Xingchi.Domain;
using Task = System.Threading.Tasks.Task;
using TaskEntity = Xingchi.Domain.Task;

namespace Xingchi.Infrastructure;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
            await db.Database.EnsureCreatedAsync();
        else
            await ApplyMigrationsAsync(db);

        if (await db.Users.AnyAsync()) return;

        db.Users.AddRange(
            new AppUser { Email = "admin@xc.com", Name = "系统管理员", RoleCode = Roles.Admin },
            new AppUser { Email = "sales@xc.com", Name = "销售专员", RoleCode = Roles.Sales },
            new AppUser { Email = "pm@xc.com", Name = "项目经理", RoleCode = Roles.Manager },
            new AppUser { Email = "finance@xc.com", Name = "财务专员", RoleCode = Roles.Finance },
            new AppUser { Email = "field@xc.com", Name = "现场执行", RoleCode = Roles.Field });

        foreach (var (dict, items) in MetaCatalog.Dicts)
        {
            for (var i = 0; i < items.Length; i++)
            {
                db.DictItems.Add(new DictItem
                {
                    DictCode = dict,
                    ItemCode = items[i].Code,
                    ItemName = items[i].Name,
                    Sort = i
                });
            }
        }

        foreach (var (key, def) in MetaCatalog.Entities)
        {
            for (var i = 0; i < def.Fields.Length; i++)
            {
                var f = def.Fields[i];
                db.MetaFields.Add(new MetaFieldDef
                {
                    EntityKey = key,
                    FieldKey = f.Key,
                    Label = f.Label,
                    Control = f.Control,
                    DictCode = f.Dict,
                    LookupEntity = f.Lookup,
                    Required = f.Required,
                    Readonly = f.Readonly,
                    RulesJson = f.Rules,
                    Sort = i
                });
            }

            foreach (var action in def.Actions)
            {
                db.MetaActions.Add(new MetaActionDef
                {
                    EntityKey = key,
                    ActionCode = action,
                    Label = action switch
                    {
                        "submit" => "提交审核",
                        "audit_submit" => "送审",
                        "audit_approve" => "审核通过",
                        "audit_reject" => "审核驳回",
                        "reverse_audit" => "反审核",
                        "void" => "作废",
                        "convert" => "转换下推",
                        _ => action
                    },
                    RiskLevel = StateMachine.Risk(action),
                    AllowAutomation = StateMachine.Risk(action) == "low",
                    ConfirmRequired = StateMachine.RequiresConfirm(action)
                });
            }
        }

        db.Jobs.AddRange(
            new JobDefinition { Name = "到期提醒", Cron = "0 9 * * *" },
            new JobDefinition { Name = "核销对账", Cron = "0 2 * * *" },
            new JobDefinition { Name = "经营快照", Cron = "0 1 * * *" });
        db.Webhooks.Add(new WebhookSubscription { Event = "contract.effective", Url = "https://example.com/hooks/contract" });

        SeedBusinessRecords(db);
        await db.SaveChangesAsync();
    }

    private static async Task ApplyMigrationsAsync(AppDbContext db)
    {
        var assembly = typeof(DbSeeder).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("V1.0.0__init.up.sql", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("未找到嵌入式迁移脚本 V1.0.0__init.up.sql");

        await using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException("无法读取迁移脚本");
        using var reader = new StreamReader(stream);
        var sql = await reader.ReadToEndAsync();
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static void SeedBusinessRecords(AppDbContext db)
    {
        var customer = new Customer
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Name = "星河科技有限公司",
            Contact = "张经理",
            CustomerTypeCode = "CORP",
            StatusCode = DocStatus.Effective,
            CreatedBy = "sales@xc.com"
        };
        var lead = new Lead
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            DocNo = "LD-20260601-0001",
            SourceCode = "EXPO",
            Amount = 200000,
            StatusCode = DocStatus.Effective,
            CreatedBy = "sales@xc.com"
        };
        var opportunity = new Opportunity
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            DocNo = "OP-20260601-0001",
            CustomerId = customer.Id,
            StageCode = "WON",
            ExpectedAmount = 200000,
            StatusCode = DocStatus.Effective,
            CreatedBy = "sales@xc.com"
        };
        var quotation = new Quotation
        {
            Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            DocNo = "QT-20260601-0001",
            OpportunityId = opportunity.Id,
            TaxRateCode = "T6",
            TotalAmount = 200000,
            StatusCode = DocStatus.Effective,
            CreatedBy = "sales@xc.com"
        };
        var contract = new Contract
        {
            Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            DocNo = "HT-20260601-0001",
            CustomerId = customer.Id,
            SignEntityCode = "XC_EXPO",
            QuotationId = quotation.Id,
            Amount = 200000,
            TaxRateCode = "T6",
            SignDate = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            StatusCode = DocStatus.Effective,
            CreatedBy = "sales@xc.com"
        };
        var project = new Project
        {
            Id = Guid.Parse("66666666-6666-6666-6666-666666666666"),
            DocNo = "XM-20260602-0001",
            ContractId = contract.Id,
            Name = "星河科技新品发布会",
            ManagerId = "pm@xc.com",
            Amount = 200000,
            StatusCode = DocStatus.Effective,
            CreatedBy = "pm@xc.com"
        };
        var task = new TaskEntity
        {
            Id = Guid.Parse("77777777-7777-7777-7777-777777777777"),
            DocNo = "RW-20260603-0001",
            ProjectId = project.Id,
            OwnerId = "pm@xc.com",
            Progress = 60,
            Hours = 120,
            Rate = 300,
            StatusCode = DocStatus.Effective,
            CreatedBy = "pm@xc.com"
        };
        var invoice = new Invoice
        {
            Id = Guid.Parse("88888888-8888-8888-8888-888888888888"),
            DocNo = "FP-20260610-0001",
            CustomerId = customer.Id,
            SignEntityCode = "XC_EXPO",
            ProjectId = project.Id,
            Amount = 120000,
            InvoicedAmount = 120000,
            ReceivableBalance = 120000,
            StatusCode = DocStatus.Effective,
            CreatedBy = "finance@xc.com"
        };
        var receipt = new Receipt
        {
            Id = Guid.Parse("99999999-9999-9999-9999-999999999999"),
            DocNo = "SK-20260615-0001",
            CustomerId = customer.Id,
            SignEntityCode = "XC_EXPO",
            ProjectId = project.Id,
            Amount = 80000,
            ClaimedAmount = 80000,
            StatusCode = DocStatus.Effective,
            CreatedBy = "finance@xc.com"
        };
        var revenue = new RevenueRecognition
        {
            Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            DocNo = "SR-20260620-0001",
            ProjectId = project.Id,
            SignEntityCode = "XC_EXPO",
            RecognizedAmount = 90000,
            InvoicedAmount = 120000,
            StageCode = "PROPOSAL",
            StatusCode = DocStatus.Effective,
            CreatedBy = "finance@xc.com"
        };
        var laborCost = new CostEntry
        {
            Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            DocNo = "CB-20260621-0001",
            ProjectId = project.Id,
            CategoryCode = "LABOR",
            Hours = 120,
            Rate = 300,
            Amount = 36000,
            StatusCode = DocStatus.Effective,
            CreatedBy = "pm@xc.com"
        };
        var subCost = new CostEntry
        {
            Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            DocNo = "CB-20260622-0001",
            ProjectId = project.Id,
            CategoryCode = "SUBCONTRACT",
            Amount = 25000,
            StatusCode = DocStatus.Effective,
            CreatedBy = "pm@xc.com"
        };

        db.Records.AddRange(customer, lead, opportunity, quotation, contract, project, task,
            invoice, receipt, revenue, laborCost, subCost);
    }
}
