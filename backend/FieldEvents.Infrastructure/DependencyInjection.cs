using FieldEvents.Application.Auth;
using FieldEvents.Application.Events;
using FieldEvents.Application.Ingestion;
using FieldEvents.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FieldEvents.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("FieldEvents")
            ?? throw new InvalidOperationException("Connection string 'FieldEvents' is not configured.");

        services.AddDbContext<FieldEventsDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IEventIngestionStore, EventIngestionStore>();
        services.AddScoped<EventIngestionService>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEventQueries, EventQueries>();
        services.AddScoped<IEventCommands, EventCommands>();
        return services;
    }
}
