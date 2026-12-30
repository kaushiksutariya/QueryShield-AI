using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using QueryShield.Analyzer;
using QueryShield.Core;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = 512_000);
builder.Services.AddSingleton<ISqlAnalyzer, SqlAnalyzer>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddFixedWindowLimiter("analysis", limiter =>
    {
        limiter.PermitLimit = 30;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});
var app = builder.Build();
app.UseRateLimiter();
app.MapGet("/api/v1/health", () => Results.Ok(new { status = "ok", schemaVersion = "1" }));
app.MapPost("/api/v1/analyze", (AnalyzeRequest? request, ISqlAnalyzer analyzer) =>
{
    if (request?.Sql is null || string.IsNullOrWhiteSpace(request.Sql) ||
        request.Sql.Length > SqlAnalyzer.MaxSqlLength)
        return Results.BadRequest(new { error = $"Enter non-blank SQL, up to {SqlAnalyzer.MaxSqlLength} characters." });
    // Never execute SQL or include it in logs or response diagnostics.
    return Results.Ok(analyzer.Analyze(request.Sql));
}).RequireRateLimiting("analysis");
app.Run();
public sealed record AnalyzeRequest(string? Sql);
