using DatabaseExtensions.Api.Contracts;
using DatabaseExtensions.Application.Modules.Identity;
using DevFest.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatabaseExtensions.Api.Controllers;

[ApiController]
[Route("auth")]
public sealed class AuthController(
    Register register,
    Login login,
    RefreshSession refresh,
    Logout logout,
    GetCurrentUser me) : BaseController
{
    [HttpPost("login")]
    public async Task<SessionResponse> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        SessionResponse.From(await login.ExecuteAsync(new LoginCommand(request.Email, request.Password), ct));

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var session = await register.ExecuteAsync(
            new RegisterCommand(request.Email, request.Password, request.DisplayName), ct);
        return StatusCode(StatusCodes.Status201Created, SessionResponse.From(session));
    }

    [HttpPost("refresh")]
    public async Task<SessionResponse> Refresh([FromBody] RefreshRequest request, CancellationToken ct) =>
        SessionResponse.From(await refresh.ExecuteAsync(new RefreshSessionCommand(request.RefreshToken), ct));

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest request, CancellationToken ct)
    {
        await logout.ExecuteAsync(new LogoutCommand(request.RefreshToken), ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<SessionUserResponse> Me(CancellationToken ct)
    {
        var current = await me.ExecuteAsync(User.UserId(), ct);
        return new SessionUserResponse(current.Id, current.Email, current.DisplayName, current.Roles);
    }
}
