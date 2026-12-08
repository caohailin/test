using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Api.Services;
using Xingchi.Domain;
using Xingchi.Infrastructure;

namespace Xingchi.Api.Controllers;

[ApiController]
[Route("api/v1/data")]
[Authorize]
public sealed class DataController : ApiControllerBase
{
    private readonly DataService _data;
    private readonly AppDbContext _db;

    public DataController(DataService data, AppDbContext db)
    {
        _data = data;
        _db = db;
    }

    [HttpGet("{entity}")]
    public async Task<IActionResult> List(string entity, [FromQuery] string? status,
        [FromQuery] Guid? projectId, [FromQuery] string? search)
        => OkData(await _data.ListAsync(entity, Role, Email, status, projectId, search));

    [HttpGet("{entity}/{id:guid}")]
    public async Task<IActionResult> Get(string entity, Guid id)
        => OkData(await _data.GetAsync(entity, id, Role, Email));

    [HttpPost("{entity}")]
    public async Task<IActionResult> Create(string entity, [FromBody] JsonElement body)
        => OkData(await _data.CreateAsync(entity, body, Email));

    [HttpPut("{entity}/{id:guid}")]
    public async Task<IActionResult> Update(string entity, Guid id, [FromBody] JsonElement body,
        [FromQuery] bool confirm = false)
        => OkData(await _data.UpdateAsync(entity, id, body, Role, Email, confirm));

    [HttpDelete("{entity}/{id:guid}")]
    public async Task<IActionResult> Delete(string entity, Guid id, [FromQuery] bool confirm = false)
    {
        await _data.DeleteAsync(entity, id, Email, confirm);
        return OkData(true);
    }

    [HttpPost("{entity}/{id:guid}/actions/{actionCode}")]
    public async Task<IActionResult> Action(string entity, Guid id, string actionCode,
        [FromQuery] bool confirm = false)
        => OkData(await _data.ActionAsync(entity, id, actionCode, Role, Email, confirm));

    [HttpPost("{entity}/{id:guid}/grant")]
    public async Task<IActionResult> Grant(string entity, Guid id, [FromBody] GrantRequest request)
    {
        var record = await _db.Records.FirstOrDefaultAsync(r =>
            Microsoft.EntityFrameworkCore.EF.Property<string>(r, "EntityType") == entity && r.Id == id);
        if (record is null) return OkData(null);
        if (Role != Roles.Admin && record.CreatedBy != Email)
            return StatusCode(403, new { code = 403, message = "仅创建人或管理员可授权" });
        var existing = await _db.DataGrants.FirstOrDefaultAsync(g =>
            g.EntityKey == entity && g.RecordId == id && g.UserEmail == request.Email);
        if (existing is null)
        {
            _db.DataGrants.Add(new DataGrant { EntityKey = entity, RecordId = id, UserEmail = request.Email });
            await _db.SaveChangesAsync();
        }
        return OkData(true);
    }
}

public sealed record GrantRequest(string Email);
