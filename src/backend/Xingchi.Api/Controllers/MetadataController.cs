using Microsoft.AspNetCore.Mvc;
using Xingchi.Application.Services;
using Xingchi.Shared.Results;

namespace Xingchi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MetadataController : ControllerBase
{
    private readonly IMetadataService _metadata;

    public MetadataController(IMetadataService metadata) => _metadata = metadata;

    /// <summary>前端拉取表单声明，按声明渲染（BR-4-06 / 图 4-1）。</summary>
    [HttpGet("{entityKey}")]
    public async Task<IActionResult> Get(string entityKey, CancellationToken cancellationToken)
    {
        var declaration = await _metadata.GetDeclarationAsync(entityKey, cancellationToken);
        return declaration is null
            ? NotFound(ApiResult<object>.Fail($"未找到实体 {entityKey} 的元数据声明。", "NOT_FOUND"))
            : Ok(ApiResult<object>.Ok(declaration));
    }
}
