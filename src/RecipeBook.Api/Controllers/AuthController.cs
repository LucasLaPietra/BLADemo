using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RecipeBook.Application;

namespace RecipeBook.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(AuthService service, IAntiforgery antiforgery, ILogger<AuthController> logger) : ControllerBase
{
    [HttpGet("csrf")]
    public IActionResult Csrf()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
        { HttpOnly = false, Secure = Request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/" });
        return Ok(new { token = tokens.RequestToken });
    }
    [HttpPost("register"), ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        var user = await service.Register(input);
        logger.LogInformation("User {UserId} registered", user.Id);
        return StatusCode(201, user);
    }
    [HttpPost("login"), ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        var user = await service.Login(input);
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name) };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        logger.LogInformation("User {UserId} signed in", user.Id);
        return Ok(user);
    }
    [HttpGet("me"), Authorize]
    public async Task<IActionResult> Me() => Ok(await service.Me(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)));
    [HttpPost("logout"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        logger.LogInformation("User {UserId} signed out", User.FindFirstValue(ClaimTypes.NameIdentifier));
        return NoContent();
    }
}
