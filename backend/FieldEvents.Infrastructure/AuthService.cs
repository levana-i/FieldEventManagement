using FieldEvents.Application.Auth;
using FieldEvents.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Infrastructure;

public class AuthService(FieldEventsDbContext db, IPasswordHasher<User> passwordHasher) : IAuthService
{
    public async Task<User?> ValidateCredentialsAsync(string username, string password, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
        if (user is null)
            return null;

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }
}
