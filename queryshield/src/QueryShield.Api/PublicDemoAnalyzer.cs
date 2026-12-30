using System.Diagnostics;
using System.Text.Json;

namespace QueryShield.Analyzer;

// Public demo: one short-lived parser worker at a time. No database or SQL execution.
public sealed class PublicDemoAnalyzer
{
    private readonly SemaphoreSlim gate = new(1, 1);
    public async Task<IResult> AnalyzeAsync(string sql, CancellationToken requestCancellation)
    {
        if (!await gate.WaitAsync(0, requestCancellation))
            return Results.Json(new { error = "Demo is busy. Try again shortly." }, statusCode: 429);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(requestCancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        var token = timeout.Token;
        using var process = new Process();
        try
        {
            process.StartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            process.StartInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "worker", "QueryShield.Cli.dll"));
            process.StartInfo.ArgumentList.Add("-");
            process.StartInfo.Environment["DOTNET_GCHeapHardLimit"] = "0x08000000";
            if (!process.Start()) return Unavailable();
            var outputTask = process.StandardOutput.ReadToEndAsync(token);
            var errorTask = process.StandardError.ReadToEndAsync(token);
            await process.StandardInput.WriteAsync(sql.AsMemory(), token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(token);
            var output = await outputTask;
            _ = await errorTask; // Never expose or log worker output.
            // Exit 2 is also used for structured parse diagnostics.
            if (process.ExitCode is not (0 or 2) || output.Length > 300_000) return Unavailable();
            using var document = JsonDocument.Parse(output);
            if (!document.RootElement.TryGetProperty("schemaVersion", out _)) return Unavailable();
            return Results.Content(output, "application/json");
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or
            InvalidOperationException or System.ComponentModel.Win32Exception or JsonException)
        {
            return Unavailable();
        }
        finally
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            gate.Release();
        }
    }

    private static IResult Unavailable() => Results.Json(
        new { error = "Demo analysis was interrupted or exceeded its resource budget. Try a smaller script." },
        statusCode: 503);
}
