using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace Xingchi.Api.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected string Email => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub") ?? "";

    protected string Role => User.FindFirstValue(ClaimTypes.Role) ?? "Sales";

    protected IActionResult OkData(object? data) => Ok(new { code = 0, message = "ok", data });
}
