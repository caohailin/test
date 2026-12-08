using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Xingchi.Api.Pages;

[AllowAnonymous]
public sealed class LoginModel : AppPageModel
{
    [BindProperty] public string LoginEmail { get; set; } = "admin@xc.com";
    [BindProperty] public string Password { get; set; } = "123456";
    public string? ErrorMessage { get; set; }

    public LoginModel(AppDbContext db) : base(db) { }

    public void OnGet(string? email)
    {
        if (!string.IsNullOrWhiteSpace(email)) LoginEmail = email;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        var user = await Db.Users.FirstOrDefaultAsync(u =>
            u.Email.ToLower() == LoginEmail.ToLower().Trim() && u.Enabled);
        if (user is null || user.Password != Password)
        {
            ErrorMessage = "账号或密码错误";
            return Page();
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Email),
            new Claim("sub", user.Email),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.RoleCode)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
        return Redirect(returnUrl ?? "/");
    }
}
