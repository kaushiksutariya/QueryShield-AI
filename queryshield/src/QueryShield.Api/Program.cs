using Microsoft.AspNetCore.RateLimiting;
using QueryShield.Analyzer;
using QueryShield.Core;

var builder = WebApplication.CreateBuilder(args);
var publicDemo = builder.Configuration.GetValue<bool>("QUERYSHIELD_PUBLIC_DEMO");
var maxSqlLength = publicDemo ? 8000 : SqlAnalyzer.MaxSqlLength;
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = publicDemo ? 64_000 : 512_000);
builder.Services.AddSingleton<ISqlAnalyzer, SqlAnalyzer>();
builder.Services.AddSingleton<PublicDemoAnalyzer>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddFixedWindowLimiter("analysis", limiter =>
    {
        limiter.PermitLimit = publicDemo ? 20 : 30;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();
app.MapGet("/api/v1/health", () => Results.Ok(new { status = "ok", schemaVersion = "1", publicDemo, maxSqlLength }));
app.MapPost("/api/v1/analyze", async Task<IResult> (AnalyzeRequest? request, ISqlAnalyzer analyzer,
    PublicDemoAnalyzer isolatedAnalyzer, CancellationToken cancellationToken) =>
{
    if (request?.Sql is null || string.IsNullOrWhiteSpace(request.Sql) || request.Sql.Length > maxSqlLength)
        return Results.BadRequest(new { error = $"Enter non-blank SQL, up to {maxSqlLength} characters." });
    // The public endpoint uses an isolated, time-limited process. No SQL execution.
    if (publicDemo) return await isolatedAnalyzer.AnalyzeAsync(request.Sql, cancellationToken);
    return Results.Ok(analyzer.Analyze(request.Sql));
}).RequireRateLimiting("analysis");
app.Run();
public sealed record AnalyzeRequest(string? Sql);
