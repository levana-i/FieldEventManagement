using FieldEvents.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FieldEvents.Infrastructure;

public static class DevelopmentUserSeeder
{
    /// <summary>
    /// Creates users listed in configuration (SeedUsers:0:Username, DisplayName, Role, Password) that do not exist yet.
    /// Passwords come from user-secrets; only their hashes are stored.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FieldEventsDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        foreach (var section in configuration.GetSection("SeedUsers").GetChildren())
        {
            var username = section["Username"];
            var password = section["Password"];
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)
                || !Enum.TryParse<UserRole>(section["Role"], out var role))
                continue;

            if (await db.Users.AnyAsync(u => u.Username == username))
                continue;

            var user = new User(username, section["DisplayName"] ?? username, "pending", role);
            db.Users.Add(new User(username, user.DisplayName, hasher.HashPassword(user, password), role));
        }

        await db.SaveChangesAsync();
    }
}
