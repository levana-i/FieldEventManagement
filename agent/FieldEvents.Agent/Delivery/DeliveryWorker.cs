using System.Net;
using System.Text.Json;
using FieldEvents.Agent.Queue;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Agent.Delivery;

public class DeliveryWorker(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    ILogger<DeliveryWorker> logger) : BackgroundService
{
    public const string HttpClientName = "backend";
    private const int BatchSize = 20;
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        do
        {
            try
            {
                await DeliverDueEventsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Delivery cycle failed.");
            }
        }
        while (await WaitForNextTickAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitForNextTickAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try { return await timer.WaitForNextTickAsync(ct); }
        catch (OperationCanceledException) { return false; }
    }

    private async Task DeliverDueEventsAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QueueDbContext>();
        var client = httpClientFactory.CreateClient(HttpClientName);

        var now = DateTime.UtcNow;
        var due = await db.Events
            .Where(e => e.Status == DeliveryStatus.Pending && e.NextAttemptAt <= now)
            .OrderBy(e => e.NextAttemptAt)
            .Take(BatchSize)
            .ToListAsync(ct);

        foreach (var pending in due)
        {
            pending.AttemptCount++;
            var (outcome, error) = await SendAsync(client, pending, ct);

            switch (outcome)
            {
                case Outcome.Delivered:
                    pending.Status = DeliveryStatus.Delivered;
                    pending.LastError = null;
                    await db.SaveChangesAsync(ct);
                    logger.LogInformation("Delivered event {Source}/{ExternalId} after {Attempts} attempt(s).",
                        pending.Source, pending.ExternalId, pending.AttemptCount);
                    break;

                case Outcome.Rejected:
                    pending.Status = DeliveryStatus.Failed;
                    pending.LastError = error;
                    await db.SaveChangesAsync(ct);
                    logger.LogError("Event {Source}/{ExternalId} rejected by backend and will not be retried: {Reason}",
                        pending.Source, pending.ExternalId, error);
                    break;

                default:
                    pending.LastError = error;
                    pending.NextAttemptAt = DateTime.UtcNow + Backoff(pending.AttemptCount);
                    await db.SaveChangesAsync(ct);
                    logger.LogWarning(
                        "Delivery of {Source}/{ExternalId} failed (attempt {Attempts}): {Reason}. Next attempt at {NextAttemptAt:O}.",
                        pending.Source, pending.ExternalId, pending.AttemptCount, error, pending.NextAttemptAt);
                    return; // stop the batch so the backend is not flooded
            }
        }
    }

    private static TimeSpan Backoff(int attemptCount)
    {
        var seconds = Math.Pow(2, Math.Min(attemptCount, 20));
        return TimeSpan.FromSeconds(Math.Min(seconds, MaxBackoff.TotalSeconds));
    }

    private enum Outcome { Delivered, Rejected, Retry }

    private async Task<(Outcome, string?)> SendAsync(HttpClient client, PendingEvent pending, CancellationToken ct)
    {
        try
        {
            using var response = await client.PostAsJsonAsync("api/ingestion/events", new
            {
                source = pending.Source,
                externalId = pending.ExternalId,
                title = pending.Title,
                description = pending.Description,
                location = pending.Location,
                occurredAt = pending.OccurredAt
            }, ct);

            var status = response.StatusCode;
            if (status is HttpStatusCode.OK or HttpStatusCode.Created)
                return (Outcome.Delivered, null);

            if (status is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                return (Outcome.Rejected, $"HTTP {(int)status}: {Truncate(body)}");
            }

            return (Outcome.Retry, $"HTTP {(int)status}");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return (Outcome.Retry, ex is TaskCanceledException ? "timeout" : $"connection error: {ex.Message}");
        }
    }

    private static string Truncate(string text) => text.Length <= 500 ? text : text[..500];
}
