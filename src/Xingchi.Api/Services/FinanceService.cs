using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xingchi.Domain;
using Xingchi.Infrastructure;
using Task = System.Threading.Tasks.Task;
using TaskEntity = Xingchi.Domain.Task;

namespace Xingchi.Api.Services;

public sealed class FinanceService
{
    private readonly AppDbContext _db;
    private readonly NumberService _numbers;
    private readonly DataService _data;

    public FinanceService(AppDbContext db, NumberService numbers, DataService data)
    {
        _db = db;
        _numbers = numbers;
        _data = data;
    }

    public async Task<Dictionary<string, object?>> ReconcileAsync(JsonElement body, string email)
    {
        var amount = EntitySerializer.GetDecimal(body, "written_off_amount");
        var invoiceId = ReadGuid(body, "invoice_id");
        var receiptId = ReadGuid(body, "receipt_id");
        if (amount <= 0) throw new ApiException(400, "核销金额必须大于 0");
        if (invoiceId is null || receiptId is null) throw new ApiException(400, "发票与收款单必填");

        var invoice = await _db.Records.OfType<Invoice>().FirstOrDefaultAsync(i => i.Id == invoiceId.Value)
            ?? throw new ApiException(404, "发票不存在");
        if (string.IsNullOrWhiteSpace(invoice.SignEntityCode)) throw new ApiException(400, "记账单据必须带签约主体");

        var recon = new Reconciliation
        {
            DocNo = _numbers.Next("Reconciliation"),
            InvoiceId = invoiceId,
            ReceiptId = receiptId,
            WrittenOffAmount = amount,
            SignEntityCode = invoice.SignEntityCode,
            CustomerId = invoice.CustomerId,
            ProjectId = invoice.ProjectId,
            StatusCode = DocStatus.Effective,
            CreatedBy = email,
            UpdatedBy = email
        };
        _db.Records.Add(recon);

        var writtenOff = await _db.Records.OfType<Reconciliation>()
            .Where(r => r.InvoiceId == invoiceId && r.StatusCode == DocStatus.Effective)
            .SumAsync(r => r.WrittenOffAmount);
        invoice.ReceivableBalance = Math.Max(0, invoice.InvoicedAmount - writtenOff);
        invoice.UpdatedAt = DateTime.UtcNow;
        invoice.UpdatedBy = email;

        await _data.WriteAuditAsync(email, "reconcile", "Reconciliation", recon.Id, null, EntitySerializer.ToDto(recon));
        await _db.SaveChangesAsync();
        return EntitySerializer.ToDto(recon);
    }

    public async Task<Dictionary<string, object?>> PnlAsync(Guid projectId)
    {
        var revenue = await _db.Records.OfType<RevenueRecognition>()
            .Where(r => r.ProjectId == projectId && r.StatusCode == DocStatus.Effective)
            .SumAsync(r => r.RecognizedAmount);
        var costs = await _db.Records.OfType<CostEntry>()
            .Where(c => c.ProjectId == projectId && c.StatusCode == DocStatus.Effective)
            .ToListAsync();
        var timesheets = await _db.Records.OfType<Timesheet>()
            .Where(t => t.StatusCode == DocStatus.Effective &&
                _db.Records.OfType<TaskEntity>().Any(task => task.Id == t.TaskId && task.ProjectId == projectId))
            .ToListAsync();

        var labor = costs.Where(c => c.CategoryCode == "LABOR").Sum(c => c.Amount)
            + timesheets.Sum(t => t.Hours * t.Rate);
        var subcontract = costs.Where(c => c.CategoryCode == "SUBCONTRACT").Sum(c => c.Amount);
        var material = costs.Where(c => c.CategoryCode == "MATERIAL").Sum(c => c.Amount);
        var travel = costs.Where(c => c.CategoryCode == "TRAVEL").Sum(c => c.Amount);
        var totalCost = labor + subcontract + material + travel;

        var invoiced = await _db.Records.OfType<Invoice>()
            .Where(i => i.ProjectId == projectId && i.StatusCode == DocStatus.Effective)
            .SumAsync(i => i.InvoicedAmount);
        var received = await _db.Records.OfType<Receipt>()
            .Where(r => r.ProjectId == projectId && r.StatusCode == DocStatus.Effective)
            .SumAsync(r => r.Amount);

        return new Dictionary<string, object?>
        {
            ["project_id"] = projectId,
            ["recognized_revenue"] = revenue,
            ["invoiced_amount"] = invoiced,
            ["received_amount"] = received,
            ["labor_cost"] = labor,
            ["subcontract_cost"] = subcontract,
            ["material_cost"] = material,
            ["travel_cost"] = travel,
            ["total_cost"] = totalCost,
            ["profit"] = revenue - totalCost
        };
    }

    public async Task<Dictionary<string, object?>> DashboardAsync()
    {
        var customers = await _db.Records.OfType<Customer>().CountAsync();
        var contracts = await _db.Records.OfType<Contract>().CountAsync();
        var projects = await _db.Records.OfType<Project>().CountAsync();
        var effectiveContracts = await _db.Records.OfType<Contract>()
            .Where(c => c.StatusCode == DocStatus.Effective).SumAsync(c => c.Amount);
        var revenue = await _db.Records.OfType<RevenueRecognition>()
            .Where(r => r.StatusCode == DocStatus.Effective).SumAsync(r => r.RecognizedAmount);
        var cost = await _db.Records.OfType<CostEntry>()
            .Where(c => c.StatusCode == DocStatus.Effective).SumAsync(c => c.Amount);
        var pending = await _db.Records.CountAsync(r => r.StatusCode == DocStatus.Submitted || r.StatusCode == DocStatus.InReview);
        var receivable = await _db.Records.OfType<Invoice>()
            .Where(i => i.StatusCode == DocStatus.Effective).SumAsync(i => i.ReceivableBalance);

        return new Dictionary<string, object?>
        {
            ["customers"] = customers,
            ["contracts"] = contracts,
            ["projects"] = projects,
            ["effective_contract_amount"] = effectiveContracts,
            ["recognized_revenue"] = revenue,
            ["total_cost"] = cost,
            ["profit"] = revenue - cost,
            ["pending_approvals"] = pending,
            ["receivable_balance"] = receivable
        };
    }

    public async Task<List<Dictionary<string, object?>>> AgingAsync()
    {
        var invoices = await _db.Records.OfType<Invoice>()
            .Where(i => i.StatusCode == DocStatus.Effective && i.ReceivableBalance > 0)
            .OrderByDescending(i => i.ReceivableBalance).Take(200).ToListAsync();
        return invoices.Select(i => new Dictionary<string, object?>
        {
            ["invoice_id"] = i.Id,
            ["doc_no"] = i.DocNo,
            ["customer_id"] = i.CustomerId,
            ["sign_entity_code"] = i.SignEntityCode,
            ["invoiced_amount"] = i.InvoicedAmount,
            ["balance"] = i.ReceivableBalance,
            ["age_days"] = (DateTime.UtcNow - i.CreatedAt).Days
        }).ToList();
    }

    private static Guid? ReadGuid(JsonElement body, string name)
    {
        foreach (var p in body.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) &&
                p.Value.ValueKind == JsonValueKind.String && Guid.TryParse(p.Value.GetString(), out var id))
                return id;
        }
        return null;
    }
}
