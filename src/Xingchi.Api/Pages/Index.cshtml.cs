using Microsoft.AspNetCore.Authorization;
using Xingchi.Api.Services;

namespace Xingchi.Api.Pages;

[Authorize]
public sealed class IndexModel : AppPageModel
{
    private readonly FinanceService _finance;

    public Dictionary<string, object?> Dashboard { get; set; } = new();
    public List<Dictionary<string, object?>> Aging { get; set; } = new();

    public IndexModel(AppDbContext db, FinanceService finance) : base(db) => _finance = finance;

    public async Task OnGetAsync()
    {
        Dashboard = await _finance.DashboardAsync();
        Aging = await _finance.AgingAsync();
    }

    public string Num(object? value) => Money(value);
}
