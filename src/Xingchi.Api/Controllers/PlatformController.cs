using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Api.Services;
using Xingchi.Domain;
using Xingchi.Infrastructure;

namespace Xingchi.Api.Controllers;

[ApiController]
[Route("api/v1/platform")]
[Authorize]
public sealed class PlatformController : ApiControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public PlatformController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications()
        => OkData(await _db.Notifications.Where(n => n.UserEmail == Email)
            .OrderByDescending(n => n.CreatedAt).Take(100).ToListAsync());

    [HttpPost("notifications/{id:guid}/read")]
    public async Task<IActionResult> ReadNotification(Guid id)
    {
        var n = await _db.Notifications.FindAsync(id);
        if (n is not null && n.UserEmail == Email) n.Read = true;
        await _db.SaveChangesAsync();
        return OkData(true);
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs([FromQuery] int limit = 100)
        => OkData(await _db.AuditLogs.OrderByDescending(a => a.At).Take(Math.Min(limit, 500)).ToListAsync());

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q)) return OkData(new List<object>());
        var pattern = $"%{q.Trim()}%";
        var rows = await _db.Records
            .Where(r => EF.Functions.Like(r.DataJson ?? "", pattern) || EF.Functions.Like(r.StatusCode, pattern))
            .Take(100).ToListAsync();
        return OkData(rows.Select(r => new
        {
            entity = EF.Property<string>(r, "EntityType"),
            id = r.Id,
            data = EntitySerializer.ToDto(r)
        }).ToList());
    }

    [HttpPost("attachments")]
    public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromForm] string entity,
        [FromForm] Guid recordId)
    {
        if (file is null || file.Length == 0)
            return Ok(new { code = 400, message = "文件为空", data = (object?)null });
        var root = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads");
        Directory.CreateDirectory(root);
        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName)}";
        var path = Path.Combine(root, fileName);
        await using (var stream = System.IO.File.Create(path)) await file.CopyToAsync(stream);

        var meta = new AttachmentMeta
        {
            EntityKey = entity,
            RecordId = recordId,
            FileName = file.FileName,
            Path = $"/uploads/{fileName}",
            ContentType = file.ContentType,
            Size = file.Length,
            UploadedBy = Email
        };
        _db.Attachments.Add(meta);
        await _db.SaveChangesAsync();
        return OkData(meta);
    }

    [HttpGet("attachments")]
    public async Task<IActionResult> Attachments([FromQuery] string entity, [FromQuery] Guid recordId)
        => OkData(await _db.Attachments.Where(a => a.EntityKey == entity && a.RecordId == recordId)
            .OrderByDescending(a => a.CreatedAt).ToListAsync());

    [HttpGet("attachments/{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var a = await _db.Attachments.FindAsync(id);
        if (a is null) return OkData(null);
        var root = _env.WebRootPath ?? "wwwroot";
        var full = Path.Combine(root, a.Path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (!System.IO.File.Exists(full)) return OkData(null);
        return PhysicalFile(full, a.ContentType, a.FileName);
    }

    [HttpGet("webhooks")]
    public async Task<IActionResult> Webhooks() => OkData(await _db.Webhooks.ToListAsync());

    [HttpPost("webhooks")]
    public async Task<IActionResult> AddWebhook([FromBody] WebhookSubscription item)
    {
        if (Role != Roles.Admin) return StatusCode(403, new { code = 403, message = "仅管理员可配置" });
        item.Id = Guid.NewGuid();
        _db.Webhooks.Add(item);
        await _db.SaveChangesAsync();
        return OkData(item);
    }

    [HttpGet("jobs")]
    public async Task<IActionResult> Jobs() => OkData(await _db.Jobs.ToListAsync());

    [HttpPost("jobs/{id:guid}/run")]
    public async Task<IActionResult> RunJob(Guid id)
    {
        var job = await _db.Jobs.FindAsync(id);
        if (job is null) return OkData(null);
        job.LastRunAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return OkData(job);
    }
}
