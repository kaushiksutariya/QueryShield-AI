using System.Text.Json.Serialization;
namespace QueryShield.Core;

[JsonConverter(typeof(JsonStringEnumConverter<Severity>))]
public enum Severity { Info, Low, Medium, High, Critical }
public sealed record Span(int Line, int Column, int Offset, int Length);
public sealed record Finding(string RuleId, Severity Severity, string Confidence,
    string Message, Span Span, string Recommendation);
public sealed record SyntaxDiagnostic(int Number, int Line, int Column, int Offset);
public sealed record AnalysisResult(string SchemaVersion, int? Score, bool FindingsTruncated,
    IReadOnlyList<SyntaxDiagnostic> ParseErrors, IReadOnlyList<Finding> Findings);
public interface ISqlAnalyzer { AnalysisResult Analyze(string sql); }
