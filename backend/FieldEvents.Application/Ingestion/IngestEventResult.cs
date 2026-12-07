namespace FieldEvents.Application.Ingestion;

public sealed record IngestEventResult(Guid Id, bool Duplicate);
