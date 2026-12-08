using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Api.Services;
using Xingchi.Domain;
using Xingchi.Infrastructure;

namespace Xingchi.Api.Controllers;

[ApiController]
[Route("api/v1/meta")]
[Authorize]
public sealed class MetaController : ApiControllerBase
{
    private readonly AppDbContext _db;

    public MetaController(AppDbContext db) => _db = db;

    [HttpGet("entities")]
    public IActionResult Entities() => OkData(MetaCatalog.Entities.Values.Select(e => new
    {
        key = e.Key,
        label = e.Label,
        numberPrefix = e.NumberPrefix
    }).ToList());

    [HttpGet("entities/{key}")]
    public async Task<IActionResult> Entity(string key)
    {
        var def = MetaCatalog.Get(key);
        if (def is null) return OkData(null);
        var fields = await _db.MetaFields.Where(f => f.EntityKey == key).OrderBy(f => f.Sort).ToListAsync();
        var actions = await _db.MetaActions.Where(a => a.EntityKey == key).OrderBy(a => a.ActionCode).ToListAsync();
        return OkData(new { key, label = def.Label, fields, actions });
    }

    [HttpPost("fields")]
    public async Task<IActionResult> AddField([FromBody] JsonElement body)
    {
        if (Role != Roles.Admin) return StatusCode(403, new { code = 403, message = "仅管理员可改元数据" });
        var field = new MetaFieldDef();
        EntitySerializer.Apply(field, body);
        if (string.IsNullOrWhiteSpace(field.EntityKey) || string.IsNullOrWhiteSpace(field.FieldKey))
            return Ok(new { code = 400, message = "EntityKey 与 FieldKey 必填", data = (object?)null });
        _db.MetaFields.Add(field);
        await _db.SaveChangesAsync();
        return OkData(field);
    }

    [HttpPut("fields/{id:guid}")]
    public async Task<IActionResult> UpdateField(Guid id, [FromBody] JsonElement body)
    {
        if (Role != Roles.Admin) return StatusCode(403, new { code = 403, message = "仅管理员可改元数据" });
        var field = await _db.MetaFields.FindAsync(id);
        if (field is null) return OkData(null);
        EntitySerializer.Apply(field, body);
        await _db.SaveChangesAsync();
        return OkData(field);
    }

    [HttpDelete("fields/{id:guid}")]
    public async Task<IActionResult> DeleteField(Guid id)
    {
        if (Role != Roles.Admin) return StatusCode(403, new { code = 403, message = "仅管理员可改元数据" });
        var field = await _db.MetaFields.FindAsync(id);
        if (field is not null) _db.MetaFields.Remove(field);
        await _db.SaveChangesAsync();
        return OkData(true);
    }

    [HttpGet("dicts/{code}")]
    public async Task<IActionResult> Dict(string code)
        => OkData(await _db.DictItems.Where(d => d.DictCode == code && d.Enabled)
            .OrderBy(d => d.Sort).ToListAsync());

    [HttpPost("dicts/{code}/items")]
    public async Task<IActionResult> AddDictItem(string code, [FromBody] JsonElement body)
    {
        if (Role != Roles.Admin) return StatusCode(403, new { code = 403, message = "仅管理员可改字典" });
        var item = new DictItem { DictCode = code };
        EntitySerializer.Apply(item, body);
        item.DictCode = code;
        _db.DictItems.Add(item);
        await _db.SaveChangesAsync();
        return OkData(item);
    }

    [HttpPut("dicts/{code}/items/{id:guid}")]
    public async Task<IActionResult> UpdateDictItem(string code, Guid id, [FromBody] JsonElement body)
    {
        if (Role != Roles.Admin) return StatusCode(403, new { code = 403, message = "仅管理员可改字典" });
        var item = await _db.DictItems.FirstOrDefaultAsync(d => d.DictCode == code && d.Id == id);
        if (item is null) return OkData(null);
        EntitySerializer.Apply(item, body);
        item.DictCode = code;
        await _db.SaveChangesAsync();
        return OkData(item);
    }

    [HttpDelete("dicts/{code}/items/{id:guid}")]
    public async Task<IActionResult> DeleteDictItem(string code, Guid id)
    {
        if (Role != Roles.Admin) return StatusCode(403, new { code = 403, message = "仅管理员可改字典" });
        var item = await _db.DictItems.FirstOrDefaultAsync(d => d.DictCode == code && d.Id == id);
        if (item is not null) _db.DictItems.Remove(item);
        await _db.SaveChangesAsync();
        return OkData(true);
    }
}
