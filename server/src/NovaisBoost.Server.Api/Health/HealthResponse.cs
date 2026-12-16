namespace NovaisBoost.Server.Api.Health;

public sealed record HealthResponse(string Status, string Version);

public sealed record ReadinessResponse(string Status, string Db);
