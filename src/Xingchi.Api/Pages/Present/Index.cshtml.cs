using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Api.Services;
using Xingchi.Domain;
using TaskEntity = Xingchi.Domain.Task;

namespace Xingchi.Api.Pages.Present;

[Authorize]
public sealed class IndexModel : AppPageModel
{
    private readonly DataService _data;

    [BindProperty(SupportsGet = true)] public Guid? ProjectId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Token { get; set; }

    public List<Project> Projects { get; set; } = new();
    public string? ProjectName { get; set; }
    public string? Status { get; set; }
    public string? Manager { get; set; }
    public string? Schedule { get; set; }
    public List<TaskEntity> Tasks { get; set; } = new();

    public IndexModel(AppDbContext db, DataService data) : base(db) => _data = data;

    public async Task OnGetAsync()
    {
        Projects = await Db.Records.OfType<Project>().OrderBy(p => p.Name).ToListAsync();
        if (ProjectId.HasValue && !string.IsNullOrWhiteSpace(Token))
        {
            var t = await Db.PresentationTokens.FirstOrDefaultAsync(x =>
                x.Token == Token && x.ProjectId == ProjectId.Value && x.ExpiresAt > DateTime.UtcNow);
            if (t is not null) await LoadWhitelistAsync(ProjectId.Value);
        }
    }

    private async Task LoadWhitelistAsync(Guid projectId)
    {
        var project = await Db.Records.OfType<Project>().FirstOrDefaultAsync(p => p.Id == projectId);
        if (project is null) return;
        ProjectName = project.Name;
        Status = project.StatusCode;
        Manager = project.ManagerId;
        Schedule = project.ScheduleJson;
        Tasks = await Db.Records.OfType<TaskEntity>()
            .Where(x => x.ProjectId == projectId && x.StatusCode == DocStatus.Effective)
            .OrderBy(x => x.EndAt).Take(100).ToListAsync();
    }

    public async Task<IActionResult> OnPostCreateTokenAsync(Guid projectId)
    {
        var token = new PresentationToken { ProjectId = projectId, CreatedBy = Email };
        Db.PresentationTokens.Add(token);
        await Db.SaveChangesAsync();
        return Redirect($"/Present?ProjectId={projectId}&Token={token.Token}");
    }

    public async Task<IActionResult> OnPostRevealAsync(string field)
    {
        if (ProjectId.HasValue)
        {
            await _data.WriteAuditAsync(Email, "present_reveal", "Presentation", ProjectId.Value, null, new { field });
            await Db.SaveChangesAsync();
        }
        return Redirect($"/Present?ProjectId={ProjectId}&Token={Token}");
    }
}
