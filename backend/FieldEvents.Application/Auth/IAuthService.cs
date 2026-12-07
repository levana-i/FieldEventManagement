using FieldEvents.Domain;

namespace FieldEvents.Application.Auth;

public interface IAuthService
{
    /// <summary>Returns the user if the credentials are valid, otherwise null.</summary>
    Task<User?> ValidateCredentialsAsync(string username, string password, CancellationToken cancellationToken);
}
