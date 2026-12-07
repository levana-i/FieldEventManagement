using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using FieldEvents.Agent.Delivery;
using FieldEvents.Agent.Queue;
using FieldEvents.Agent.Reception;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

const int MaxBodyBytes = 64 * 1024;
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = MaxBodyBytes);

builder.Services.AddDbContext<QueueDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Queue")));

var sourceSecrets = builder.Configuration.GetSection("Sources").Get<Dictionary<string, string>>() ?? [];
builder.Services.AddSingleton(new HmacValidator(sourceSecrets));

var backendBaseUrl = builder.Configuration["Backend:BaseUrl"]
    ?? throw new InvalidOperationException("Backend:BaseUrl is not configured.");
var backendApiKey = builder.Configuration["Backend:ApiKey"]
    ?? throw new InvalidOperationException("Backend:ApiKey is not configured.");
builder.Services.AddHttpClient(DeliveryWorker.HttpClientName, c =>
{
    c.BaseAddress = new Uri(backendBaseUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
    c.DefaultRequestHeaders.Add("X-Agent-Key", backendApiKey);
});
if (builder.Environment.IsDevelopment())
{
    // Development only: accept the untrusted ASP.NET development certificate, for localhost only.
    builder.Services.AddHttpClient(DeliveryWorker.HttpClientName)
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (request, _, _, _) => request.RequestUri?.IsLoopback == true
        });
}
builder.Services.AddHostedService<DeliveryWorker>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<QueueDbContext>().Database.EnsureCreated();

app.UseHttpsRedirection();

app.MapPost("/api/events", async (HttpContext http, QueueDbContext db, HmacValidator validator, ILogger<Program> logger) =>
{
    // Read the raw body once; the signature is verified on these exact bytes.
    using var buffer = new MemoryStream();
    await http.Request.Body.CopyToAsync(buffer, http.RequestAborted);
    var body = buffer.ToArray();

    var sourceId = http.Request.Headers["X-Source-Id"].ToString();
    if (!validator.IsValid(sourceId, http.Request.Headers["X-Timestamp"].ToString(),
            http.Request.Headers["X-Signature"].ToString(), body, DateTimeOffset.UtcNow))
    {
        logger.LogWarning("Rejected event request: authentication failed.");
        return Results.Unauthorized();
    }

    EventRequest? request;
    try
    {
        request = JsonSerializer.Deserialize<EventRequest>(body, JsonSerializerOptions.Web);
    }
    catch (JsonException)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["body"] = ["Invalid JSON."] });
    }

    var errors = new List<ValidationResult>();
    if (request is null || !Validator.TryValidateObject(request, new ValidationContext(request), errors, validateAllProperties: true))
    {
        return Results.ValidationProblem(errors
            .SelectMany(e => e.MemberNames.DefaultIfEmpty("body").Select(m => (Member: m, Message: e.ErrorMessage ?? "Invalid.")))
            .GroupBy(e => e.Member)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()));
    }

    try
    {
        var exists = await db.Events.AnyAsync(e => e.Source == sourceId && e.ExternalId == request.ExternalId);
        if (!exists)
        {
            db.Events.Add(new PendingEvent
            {
                Source = sourceId,
                ExternalId = request.ExternalId!,
                Title = request.Title!,
                Description = request.Description ?? string.Empty,
                Location = request.Location ?? string.Empty,
                OccurredAt = request.OccurredAt!.Value,
                CreatedAt = DateTime.UtcNow,
                NextAttemptAt = DateTime.UtcNow
            });
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // A concurrent request may have inserted the same event (unique index); that is not a failure.
                db.ChangeTracker.Clear();
                if (!await db.Events.AnyAsync(e => e.Source == sourceId && e.ExternalId == request.ExternalId))
                    throw;
            }
        }
        return Results.Accepted();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to persist event to the local queue.");
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

public partial class Program;
