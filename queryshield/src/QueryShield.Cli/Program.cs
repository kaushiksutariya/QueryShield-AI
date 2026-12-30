using System.Text.Json;
using QueryShield.Analyzer;
using QueryShield.Core;

if (args.Length is < 1 or > 2 || args[0] is "--help" or "-h")
{
    Console.Error.WriteLine("Usage: QueryShield.Cli <sql-file|-> [--fail-on-high]");
    return args.Length == 1 && (args[0] is "--help" or "-h") ? 0 : 2;
}
if (args.Length == 2 && args[1] != "--fail-on-high")
{
    Console.Error.WriteLine("Unknown option."); return 2;
}
try
{
    using TextReader reader = args[0] == "-" ? Console.In : File.OpenText(args[0]);
    char[] buffer = new char[SqlAnalyzer.MaxSqlLength + 1];
    int read = reader.ReadBlock(buffer, 0, buffer.Length);
    if (read > SqlAnalyzer.MaxSqlLength) throw new ArgumentException("Input exceeds the maximum length.");
    var result = new SqlAnalyzer().Analyze(new string(buffer, 0, read));
    Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }));
    if (result.ParseErrors.Count > 0 || result.FindingsTruncated) return 2;
    return args.Length == 2 && result.Findings.Any(f => (int)f.Severity >= (int)Severity.High) ? 1 : 0;
}
catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine("Cannot analyze input. Check path, permissions, and non-blank input size.");
    return 2;
}
