using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Domain;

namespace Xingchi.Api.Pages.Platform;

[Authorize]
public sealed class IndexModel : AppPageModel
{
    [BindProperty(SupportsGet = true)] public string Tab { get; set; } = "audit-logs";

    public List<AuditLog> AuditLogs { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
    public List<WebhookSubscription> Webhooks { get; set; } = new();
    public List<JobDefinition> Jobs { get; set; } = new();
    public List<SearchResultItem> SearchResults { get; set; } = new();

    public sealed record SearchResultItem(string Entity, Guid Id, string Status);

    public IndexModel(AppDbContext db) : base(db) { }

    public async Task OnGetAsync()
    {
        switch (Tab.ToLowerInvariant())
        {
            case "notifications":
                Notifications = await Db.Notifications.Where(n => n.UserEmail == Email)
                    .OrderByDescending(n => n.CreatedAt).Take(100).ToListAsync();
                break;
            case "webhooks":
                Webhooks = await Db.Webhooks.ToListAsync();
                break;
            case "jobs":
                Jobs = await Db.Jobs.ToListAsync();
                break;
            case "attachments":
                AuditLogs = new List<AuditLog>();
                break;
            default:
                AuditLogs = await Db.AuditLogs.OrderByDescending(a => a.At).Take(100).ToListAsync();
                break;
        }
    }

    public async Task<IActionResult> OnPostReadNotificationAsync(Guid id)
    {
        var n = await Db.Notifications.FindAsync(id);
        if (n is not null && n.UserEmail == Email) n.Read = true;
        await Db.SaveChangesAsync();
        return Redirect("/Platform?tab=notifications");
    }

    public async Task<IActionResult> OnPostAddWebhookAsync(string url, string eventName)
    {
        if (!IsAdmin) { TempData["Message"] = "仅管理员可配置"; return Redirect("/Platform?tab=webhooks"); }
        if (!string.IsNullOrWhiteSpace(url))
        {
            Db.Webhooks.Add(new WebhookSubscription { Event = eventName, Url = url });
            await Db.SaveChangesAsync();
        }
        return Redirect("/Platform?tab=webhooks");
    }

    public async Task<IActionResult> OnPostRunJobAsync(Guid id)
    {
        var job = await Db.Jobs.FindAsync(id);
        if (job is not null) job.LastRunAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        return Redirect("/Platform?tab=jobs");
    }

    public async Task<IActionResult> OnPostSearchAsync(string q)
    {
        if (string.IsNullOrWhiteSpace(q)) return Redirect("/Platform?tab=search");
        var pattern = $"%{q.Trim()}%";
        var rows = await Db.Records.Where(r =>
            EF.Functions.Like(r.DataJson ?? "", pattern) || EF.Functions.Like(r.StatusCode, pattern))
            .Take(100).ToListAsync();
        SearchResults = rows.Select(r => new SearchResultItem(
            EF.Property<string>(r, "EntityType") ?? "", r.Id, r.StatusCode)).ToList();
        Tab = "search";
        return Page();
    }
}
