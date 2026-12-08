using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Api.Services;
using Xingchi.Domain;
using Xingchi.Infrastructure;
using Task = System.Threading.Tasks.Task;
using TaskEntity = Xingchi.Domain.Task;

namespace Xingchi.Api.Controllers;

[ApiController]
[Route("api/v1/present")]
[Authorize]
public sealed class PresentationController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly DataService _data;

    public PresentationController(AppDbContext db, DataService data)
    {
        _db = db;
        _data = data;
    }

    [HttpPost("tokens")]
    public async Task<IActionResult> CreateToken([FromBody] JsonElement body)
    {
        Guid projectId = default;
        foreach (var p in body.EnumerateObject())
        {
            if (string.Equals(p.Name, "projectId", StringComparison.OrdinalIgnoreCase) &&
                Guid.TryParse(p.Value.GetString(), out var id)) projectId = id;
        }
        var token = new PresentationToken { ProjectId = projectId, CreatedBy = Email };
        _db.PresentationTokens.Add(token);
        await _db.SaveChangesAsync();
        return OkData(new { token = token.Token, expiresAt = token.ExpiresAt });
    }

    [HttpGet("{projectId:guid}")]
    public async Task<IActionResult> View(Guid projectId, [FromQuery] string? token)
    {
        var t = await _db.PresentationTokens.FirstOrDefaultAsync(x =>
            x.Token == token && x.ProjectId == projectId && x.ExpiresAt > DateTime.UtcNow);
        if (t is null) return StatusCode(403, new { code = 403, message = "投屏令牌无效或已过期" });

        var project = await _db.Records.OfType<Project>().FirstOrDefaultAsync(p => p.Id == projectId);
        if (project is null) return OkData(null);
        var tasks = await _db.Records.OfType<TaskEntity>()
            .Where(x => x.ProjectId == projectId && x.StatusCode == "EFFECTIVE")
            .OrderBy(x => x.EndAt).Take(100)
            .Select(x => new { x.Name, x.Progress, x.StartAt, x.EndAt }).ToListAsync();

        // 后端字段级白名单：成本、利润、合同金额、收付款账号等不下发
        return OkData(new
        {
            projectName = project.Name,
            schedule = project.ScheduleJson,
            manager = project.ManagerId,
            status = project.StatusCode,
            tasks
        });
    }

    [HttpPost("{token}/reveal")]
    public async Task<IActionResult> Reveal(string token, [FromBody] JsonElement body)
    {
        var t = await _db.PresentationTokens.FirstOrDefaultAsync(x => x.Token == token);
        if (t is null) return StatusCode(403, new { code = 403, message = "令牌无效" });
        string field = "";
        foreach (var p in body.EnumerateObject())
            if (string.Equals(p.Name, "field", StringComparison.OrdinalIgnoreCase)) field = p.Value.GetString() ?? "";
        if (string.IsNullOrWhiteSpace(field)) return StatusCode(400, new { code = 400, message = "field 必填" });
        await _data.WriteAuditAsync(Email, "present_reveal", "Presentation", t.ProjectId, null, new { field });
        await _db.SaveChangesAsync();
        return OkData(true);
    }
}
