using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xingchi.Infrastructure.Persistence;
using Xingchi.Shared.Results;

namespace Xingchi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DictionaryController : ControllerBase
{
    private readonly XingchiDbContext _db;

    public DictionaryController(XingchiDbContext db) => _db = db;

    /// <summary>按字典类型返回编码与名称，仅在展示时翻译，前端不硬编码名称（BR-4-13）。</summary>
    [HttpGet("{dictCode}")]
    public async Task<IActionResult> Get(string dictCode, CancellationToken cancellationToken)
    {
        var items = await _db.DictionaryItems
            .AsNoTracking()
            .Where(x => x.DictCode == dictCode && x.Enabled && !x.IsDeleted)
            .OrderBy(x => x.SortOrder)
            .Select(x => new { x.ItemCode, x.ItemName })
            .ToListAsync(cancellationToken);

        return Ok(ApiResult<object>.Ok(items));
    }
}
