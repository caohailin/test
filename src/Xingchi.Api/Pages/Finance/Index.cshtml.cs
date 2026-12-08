using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Api.Services;
using Xingchi.Domain;

namespace Xingchi.Api.Pages.Finance;

[Authorize]
public sealed class IndexModel : AppPageModel
{
    private readonly FinanceService _finance;

    public List<Dictionary<string, object?>> Aging { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    public List<Receipt> Receipts { get; set; } = new();
    public Dictionary<string, object?> Pnl { get; set; } = new();

    [BindProperty] public string InvoiceId { get; set; } = "";
    [BindProperty] public string ReceiptId { get; set; } = "";
    [BindProperty] public decimal Amount { get; set; }
    [BindProperty(SupportsGet = true)] public Guid? ProjectId { get; set; }

    public IndexModel(AppDbContext db, FinanceService finance) : base(db) => _finance = finance;

    public async Task OnGetAsync()
    {
        Aging = await _finance.AgingAsync();
        Projects = await Db.Records.OfType<Project>().OrderBy(p => p.Name).ToListAsync();
        Receipts = await Db.Records.OfType<Receipt>().OrderByDescending(r => r.CreatedAt).ToListAsync();
        if (ProjectId.HasValue) Pnl = await _finance.PnlAsync(ProjectId.Value);
    }

    public async Task<IActionResult> OnPostReconcileAsync()
    {
        if (!Guid.TryParse(InvoiceId, out var invoiceId) || !Guid.TryParse(ReceiptId, out var receiptId))
            TempData["Message"] = "发票与收款单必填";
        else if (Amount <= 0)
            TempData["Message"] = "核销金额必须大于 0";
        else
        {
            var body = System.Text.Json.JsonSerializer.SerializeToElement(new
            {
                invoice_id = invoiceId,
                receipt_id = receiptId,
                written_off_amount = Amount
            });
            try
            {
                await _finance.ReconcileAsync(body, Email);
                TempData["Message"] = "核销成功，应收余额已重算";
            }
            catch (ApiException ex) { TempData["Message"] = ex.Message; }
        }
        return Redirect("/Finance");
    }

    public async Task<IActionResult> OnPostPnlAsync(Guid projectId)
    {
        Pnl = await _finance.PnlAsync(projectId);
        return Page();
    }
}
