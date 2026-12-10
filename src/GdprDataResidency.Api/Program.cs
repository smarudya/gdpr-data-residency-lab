using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using GdprDataResidency;
using GdprDataResidency.Api;
using GdprDataResidency.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ResidencyExceptionHandler>();
builder.Services.AddSingleton(sp =>
{
    var section = builder.Configuration.GetSection("Residency");
    // Fail at startup, not at first write, when the home region is missing or unknown.
    if (!Enum.TryParse<DataRegion>(section["HomeRegion"], ignoreCase: true, out var home) || !Enum.IsDefined(home))
        throw new InvalidOperationException("Residency:HomeRegion must be one of EU, AU, US.");
    return new ResidencyPolicy(home, section.GetValue("Strict", defaultValue: true));
});
builder.Services.AddSingleton<ConcurrentDictionary<Guid, StoredRecord>>();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseApiSecurityHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/residency", (ResidencyPolicy policy) =>
    Results.Ok(new { home = policy.Home.ToString(), strict = policy.Strict }));

app.MapPost("/records", (CreateRecord request, ResidencyPolicy policy,
    ConcurrentDictionary<Guid, StoredRecord> store, ILogger<Program> logger) =>
{
    if (string.IsNullOrWhiteSpace(request.SubjectEmail) || request.SubjectEmail.Length > 254)
        return Results.Problem(statusCode: StatusCodes.Status400BadRequest, detail: "subjectEmail is required (max 254 chars).");

    policy.EnsureWrite(request.TargetRegion);

    var record = new StoredRecord(Guid.NewGuid(), request.TargetRegion);
    store[record.Id] = record;

    // Personal data reaches the log only after redaction.
    logger.LogInformation("Stored record {RecordId} for {Subject} in {Region}",
        record.Id, PiiRedactor.Redact(request.SubjectEmail), record.Region);

    // The response deliberately omits the email: callers already have it, logs and caches should not.
    return Results.Created($"/records/{record.Id}", record);
});

app.Run();

public sealed record CreateRecord(string? SubjectEmail, DataRegion TargetRegion);

public sealed record StoredRecord(Guid Id, DataRegion Region);

public partial class Program;
