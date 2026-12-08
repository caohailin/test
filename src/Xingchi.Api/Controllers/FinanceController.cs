using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xingchi.Api.Services;

namespace Xingchi.Api.Controllers;

[ApiController]
[Route("api/v1/finance")]
[Authorize]
public sealed class FinanceController : ApiControllerBase
{
    private readonly FinanceService _finance;

    public FinanceController(FinanceService finance) => _finance = finance;

    [HttpPost("reconciliations")]
    public async Task<IActionResult> Reconcile([FromBody] JsonElement body)
        => OkData(await _finance.ReconcileAsync(body, Email));

    [HttpGet("projects/{id:guid}/pnl")]
    public async Task<IActionResult> Pnl(Guid id) => OkData(await _finance.PnlAsync(id));

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard() => OkData(await _finance.DashboardAsync());

    [HttpGet("aging")]
    public async Task<IActionResult> Aging() => OkData(await _finance.AgingAsync());
}
