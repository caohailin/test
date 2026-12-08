using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Xingchi.Infrastructure;

namespace Xingchi.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Email.ToLower() == request.Email.ToLower().Trim() && u.Enabled);
        if (user is null || user.Password != request.Password)
            return Ok(new { code = 401, message = "账号或密码错误", data = (object?)null });

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Email),
            new Claim("sub", user.Email),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.RoleCode)
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _config["Jwt:Key"] ?? "xingchi-dev-signing-key-please-change-in-production-32bytes"));
        var token = new JwtSecurityToken(
            issuer: "xingchi",
            audience: "xingchi-web",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return Ok(new
        {
            code = 0,
            message = "ok",
            data = new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                email = user.Email,
                name = user.Name,
                role = user.RoleCode
            }
        });
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me() => Ok(new
    {
        code = 0,
        message = "ok",
        data = new
        {
            email = User.FindFirstValue(ClaimTypes.NameIdentifier),
            name = User.FindFirstValue(ClaimTypes.Name),
            role = User.FindFirstValue(ClaimTypes.Role)
        }
    });
}

public sealed record LoginRequest(string Email, string Password);
