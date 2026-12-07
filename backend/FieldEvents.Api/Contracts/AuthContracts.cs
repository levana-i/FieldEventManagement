using System.ComponentModel.DataAnnotations;
using FieldEvents.Domain;

namespace FieldEvents.Api.Contracts;

public sealed class LoginRequest
{
    [Required, MaxLength(100)]
    public string? Username { get; init; }

    [Required, MaxLength(200)]
    public string? Password { get; init; }
}

public sealed record LoginUser(Guid Id, string Username, string Name, UserRole Role);

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, LoginUser User);
