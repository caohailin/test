using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Xingchi.Domain;
using Xingchi.Infrastructure;

namespace Xingchi.Api.Pages;

public abstract class AppPageModel : PageModel
{
    protected readonly AppDbContext Db;

    protected AppPageModel(AppDbContext db) => Db = db;

    protected string Email => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub") ?? "";

    protected string Role => User.FindFirstValue(ClaimTypes.Role) ?? Roles.Sales;

    protected bool IsAdmin => Role == Roles.Admin;

    protected async Task<Dictionary<string, List<DictItem>>> LoadDictsAsync(IEnumerable<string> codes)
    {
        var result = new Dictionary<string, List<DictItem>>(StringComparer.OrdinalIgnoreCase);
        foreach (var code in codes.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            result[code] = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                Db.DictItems.Where(d => d.DictCode == code && d.Enabled).OrderBy(d => d.Sort));
        }
        return result;
    }

    public static string DictName(Dictionary<string, List<DictItem>> dicts, string dictCode, object? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString())) return "-";
        if (!dicts.TryGetValue(dictCode, out var items))
            return value.ToString()!;
        var item = items.FirstOrDefault(d => d.ItemCode == value.ToString());
        return item?.ItemName ?? value.ToString()!;
    }

    public static string Money(object? value)
        => Convert.ToDecimal(value ?? 0).ToString("N2");

    public static string FmtDate(object? value)
    {
        if (value is null) return "-";
        var s = value.ToString()!;
        return s.Contains('T') ? s.Replace('T', ' ')[..16] : s;
    }
}
