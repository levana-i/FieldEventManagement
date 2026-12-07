using FieldEvents.Api.Authentication;
using FieldEvents.Api.Contracts;
using FieldEvents.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService, JwtTokenService tokenService) : ControllerBase
{
    /// <summary>Working. 200 with a 60-minute JWT, or 401 for invalid credentials.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await authService.ValidateCredentialsAsync(request.Username!, request.Password!, cancellationToken);
        if (user is null)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "Invalid username or password." });

        var (token, expiresAt) = tokenService.Create(user);
        return Ok(new LoginResponse(token, expiresAt, new LoginUser(user.Id, user.Username, user.DisplayName, user.Role)));
    }
}
